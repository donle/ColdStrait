using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Validate navigation and the build preview against the current baked map.
// This lives outside Assets so no test runner is included in a release.
public static class TideCoasts{
    static Skirmish Start(Operation op=Operation.Assault,bool duel=true){
        var chart=ReachTerrain.Tide;
        var plan=new BattlePlan(op,Sector.Tide,Challenge.Regular,duel,3).WithLanding(chart.hints[0],chart.hints[4]);
        return new Skirmish(plan){phase=Phase.Running};
    }
    public static string Trace(){
        string report="";
        foreach(var mode in new[]{Operation.Siege,Operation.Control,Operation.Assault}){
            var s=Start(mode,false);
            var home=s.layout.Base(0);
            var boat=s.Closest(home,0,Kind.Ferry);
            var scout=s.Closest(home,0,Kind.Cutter);
            bool Issue(Troop t,Directive what,Vector2 point)=>s.Execute(new FieldOrder{action=what,point=point,squad=new[]{t.id}},0);
            var landing=mode==Operation.Control?s.layout.Point(1):mode==Operation.Siege?home:ReachTerrain.Position(s.plan.Chart.hints[6]);
            Issue(scout,Directive.Prospect,s.Sea.fields[0]);
            Issue(boat,mode==Operation.Siege?Directive.Unload:Directive.Charter,landing);
            report+=$"\n{mode} {boat.pos} to {boat.goal} {boat.HarbourOrder.sea} {s.message}";
            for(int i=0;i<5100&&s.phase==Phase.Running;i++){
                s.Tick(Skirmish.Step);
                if(i%450==149||boat.Load==0||!boat.alive)report+=$"\n {s.time:F1} {boat.pos} ->{boat.goal} move={boat.directed} hp={boat.hp} berth={boat.Landing} load={boat.Load} plan={boat.HarbourOrder.Valid} yard={s.Count(Kind.Shipyard,0,true)}";
                if(boat.Load==0||!boat.alive)break;
            }
        }
        return report;
    }
    public static string Run(){
        var s=Start();
        int changed=0,invalid=0,forbidden=0,missed=0,total=0,wrong=0,bad=0;
        var sea=s.Sea;
        var coverage=new BuildCoverage(Kind.Shipyard);
        int length=coverage.size,mid=length/2;
        var mask=new byte[(Strait.Grid.X*2+1)*(Strait.Grid.Z*2+1)];
        s.BuildMask(Kind.Shipyard,mask,true);
        var from=s.layout.docks[0].launch;
        var path=new List<Vector2>();
        string sample="";
        foreach(var p in sea.ports){
            int id=(int)p.sea.x+Strait.Grid.X+((int)p.sea.y+Strait.Grid.Z)*(Strait.Grid.X*2+1);
            if(!sea.Water(p.launch)||!sea.Water(p.sea)||s.grid.Shore(p.land)!=p.coast||s.grid.Shore(p.sea)!=0)bad++;
            if((s.SnapHarbour(Kind.Shipyard,p.sea)-p.sea).sqrMagnitude>0)changed++;
            bool legal=mask[id]==255;
            if((s.ExpeditionPort(p.sea).sea==p.sea)!=legal)invalid++;
            if(!legal)continue;
            total++;
            if(!s.lanes.Route(from,p.launch,path)){
                missed++;
                if(sample.Length<150)sample+=" "+p.sea;
            }
            coverage.Refresh(s.layout.terrain,p.sea);
            int options=0;
            for(int y=0;y<length;y++)for(int x=0;x<length;x++)if(coverage.pixels[y*length+x]!=0){
                var dry=p.sea+new Vector2(x-mid,y-mid);
                if(s.grid.Shore(dry)!=p.coast||!s.grid.Linked(p.land,dry))wrong++;
                if(s.grid.Lot(dry,Kind.Barracks.Info().radius))options++;
            }
            if(options==0)forbidden++;
        }
        if(bad+missed+changed+invalid+wrong+forbidden!=0||total<1400)
            throw new Exception($"unusable ports {bad}/{missed}/{changed}/{invalid}/{wrong}/{forbidden}, total={total} {sample}");
        return $"survey {sea.ports.Length} pairs. Bad input={bad} missed={missed}/{total} displaced={changed} invalid preview={invalid} shore mismatch={wrong} no pads={forbidden} unreachable={sample}";
    }
    public static string Beach(){
        var s=Start();
        var sea=s.Sea;
        int missing=0,shallow=0,wrong=0;
        float far=0;
        foreach(var b in sea.beaches){
            var q=s.ExpeditionPort(b.land);
            if(!q.Valid){missing++;continue;}
            float d=(b.sea-q.sea).magnitude;
            if(d>18)shallow++;
            far=Math.Max(d,far);
            if(b.coast!=q.coast)wrong++;
        }
        if(missing+wrong!=0||far>62||sea.beaches.Length<2800)
            throw new Exception($"beachhead {missing}/{wrong}, radius={far}");
        return $"beaches={sea.beaches.Length} missing={missing} shallow={shallow} opposite={wrong} farthest={far:F2}";
    }
}
