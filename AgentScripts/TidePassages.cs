using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Ignore combat and production costs here. Start with the real amphibious
// contingent, add escorts, and stress the entrance to small coves.
public static class TidePassages {
    public static string Run()=>Exercise(0,48,Directive.Unload);
    public static string Coast()=>Exercise(48,96,Directive.Unload);
    public static string Charter()=>Exercise(0,48,Directive.Charter);
    public static string Voyage()=>Exercise(48,96,Directive.Charter);
    public static string Fields()=>Exercise(0,48,Directive.Prospect);
    static string Exercise(int first,int limit,Directive job){
        var chart=ReachTerrain.Tide;
        string failures="";
        float time=0,max=0;
        int missed=0,flank=0;
        var route=new List<Vector2>();
        for(int index=first;index<limit;index++){
            int hint=index%8;
            var plan=new BattlePlan(Operation.Assault,Sector.Tide,Challenge.Regular,true).WithLanding(chart.hints[hint],chart.hints[(hint+4)%8]);
            if(!plan.ValidStart)throw new Exception("spawn "+hint);
            var s=new Skirmish(plan){phase=Phase.Running};
            foreach(var u in s.units)if(u.side==1&&!u.building)u.hp=0;
            s.Refresh();
            var ferry=s.Closest(default,0,Kind.Ferry);
            var pickup=ferry.pos;
            int desired=2+index*7%9;
            for(int r=1;r<22&&s.units.Count(u=>u.alive&&u.kind.Vessel())<desired;r++){
                for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
                    if(Math.Max(Math.Abs(i),Math.Abs(j))!=r)continue;
                    var p=pickup+new Vector2(i,j)*5.65f;
                    if(!s.lanes.Free(p)||s.units.Any(u=>u.alive&&u.kind.Vessel()&&(p-u.pos).sqrMagnitude<24))continue;
                    if(s.units.Count(u=>u.alive&&u.kind.Vessel())>=desired)break;
                    s.Spawn(Skirmish.ShipTypes[(i+j+51)%3],0,p);
                }
            }
            var fleet=s.units.Where(u=>u.alive&&u.kind.Vessel()&&u.side==0).ToArray();
            var id=(index*737+51)%s.Sea.beaches.Length;
            var objective=s.Sea.beaches[id].land;
            if(index<8)objective=ReachTerrain.Position(chart.hints[(hint+2)%8]);
            if(job==Directive.Prospect)objective=s.Sea.fields[(index*3+7)%10];
            var order=new FieldOrder{action=job,point=objective,squad=fleet.Select(u=>u.id).ToArray(),formation=(Formation)(index%3)};
            if(!s.Execute(order,0))throw new Exception("rejected "+index+" "+s.message);
            var active=job==Directive.Prospect?fleet.First(u=>u.OilOrder>=0):ferry;
            var dock=active.goal;
            s.lanes.Route(active.pos,active.goal,route);
            var last=active.pos;float metres=0;
            for(int j=route.Count-1;j>=0;j--){metres+=(last-route[j]).magnitude;last=route[j];}
            bool Ready()=>job==Directive.Prospect?s.Platform((index*3+7)%10)!=null:s.Count(Kind.Shipyard,0,true)>=(job==Directive.Charter?2:1)&&ferry.Load==0;
            int seconds=0;
            for(;seconds<136&&!Ready()&&s.phase==Phase.Running;seconds++){
                for(int j=0;j<30;j++)s.Tick(Skirmish.Step);
                if(fleet.Any(u=>!s.lanes.Free(u.pos)))throw new Exception("stranded "+index);
            }
            if(!Ready()){
                missed++;
                if(failures.Length<1770)failures+="\n"+index+" "+pickup+" > "+objective+" "+active.pos+"->"+active.goal+" yard="+dock+" load="+active.Load+" "+s.message+" near="+string.Join(" ",fleet.Where(u=>u!=active&&(u.pos-active.pos).sqrMagnitude<15*15).Select(u=>u.pos.ToString()));
            }
            if(seconds>metres/active.spec.speed+18)flank++;
            time+=seconds;max=Math.Max(max,seconds);
        }
        var result=$"{job} {first}-{limit-1}, missing={missed} mean={time/(limit-first):F1}s max={max:F1}s >18s delay={flank}"+failures;
        if(missed!=0)throw new Exception(result);
        return result;
    }
}
