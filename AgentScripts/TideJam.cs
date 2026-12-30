using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;
public static class TideJam {
    public static string Run(){
        var map=ReachTerrain.Tide;
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Tide,Challenge.Regular,true,4).WithLanding(map.hints[0],map.hints[4],Opening.Armour)){phase=Phase.Running};
        bool Issue(Directive type,int[] party,Vector2 p=default,int target=0,Kind kind=default)=>s.Execute(new FieldOrder{action=type,squad=party,point=p,target=target,kind=kind},0);
        var ship=s.Closest(default,0,Kind.Cutter);var ferry=s.Closest(default,0,Kind.Ferry);
        var yard=s.Closest(default,0,Kind.Shipyard);
        Issue(Directive.Prospect,new[]{ship.id},s.Sea.fields.OrderBy(p=>(ship.pos-p).sqrMagnitude).First());
        Issue(Directive.Buy,null,default,yard.id,Kind.Ferry);
        Issue(Directive.Buy,null,default,yard.id,Kind.Torpedo);
        Issue(Directive.Unload,new[]{ferry.id},s.Beachhead(s.layout.Base(0)).land);
        Issue(Directive.SiteRally,null,yard.mooring.launch,yard.id);
        int sent=0;
        string trace="";
        for(int f=0;f<3200;f++){
            var boat=s.units.Last(u=>u.alive&&u.side==0&&u.kind==Kind.Ferry);
            var nearby=s.units.Where(u=>u!=boat&&u.alive&&u.side==0&&u.kind.Vessel()).ToArray();
            if(f==480)Issue(Directive.Board,s.units.Where(u=>u.alive&&u.side==0&&u.kind.Infantry()).OrderBy(u=>(u.pos-boat.pos).sqrMagnitude).Take(8).Select(u=>u.id).ToArray(),default,boat.id);
            if(f>500&&f%30==0&&sent==0&&boat.Passengers==8){
                var party=s.units.Where(u=>u.alive&&u.side==0&&u.kind.Vessel()).Select(u=>u.id).ToArray();
                Issue(Directive.Unload,party,ReachTerrain.Position(map.hints[2]));
                sent=f;
                trace+="dispatch "+f;
            }
            if(sent>0&&boat.Passengers==0)return trace+" PASS t="+s.time;
            if(f==2160||f==2440||f==2652||f==2702||f==3050){
                trace+=$"\n{s.time:F1} {boat.pos} heading {boat.heading:F0} goal={boat.goal} route={string.Join(",",boat.path)}";
                foreach(var t in nearby)trace+=$"\n {t.kind} {t.pos} to {t.goal} course={t.heading:F0} moving={t.directed} path={t.path.Count}";
            }
            s.Tick(Skirmish.Step);
        }
        throw new Exception(trace+" failed to land");
    }
}
