using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using Strait;

// A round trip with eight squads. First spread to different shores, exchange
// positions across the map, then receive independent orders to the same venue.
// No opponent or combat to mask unreachable units. This is an editor workload.
public static class ReachRegroup {
    static string Trial(int home,int units,int dest,bool enRoute) {
        var map=ReachTerrain.Shared;
        var pair=BattlePlan.OpenField.WithLanding(map.hints[home-1],map.hints[dest-1]);
        pair.extraGroups=7;pair.duel=true;
        if(!pair.ValidStart)throw new Exception("Invalid deployment");
        var s=new Skirmish(pair){phase=Phase.Running};
        if(units>80)typeof(FieldBenchmark).GetMethod("AssembleReach",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{s});
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        var army=s.units.Where(u=>!u.building&&u.weapon).ToArray();
        if(army.Length!=units)throw new Exception("Army missing");
        var platoons=new List<int[]>();
        for(int j=0;j<8;j++)platoons.Add(army.Skip(units*j/8).Take(units*(j+1)/8-units*j/8).Select(u=>u.id).ToArray());
        var result=new StringBuilder();
        int invalid=0;
        for(int phase=0;phase<3;phase++){
            var orders=new Dictionary<int,Vector2>();
            for(int j=0;j<8;j++){
                var g=platoons[j];
                int goal=phase==2?dest-1:(j+phase*4)%8;
                Vector2 target=ReachTerrain.Position(map.hints[goal]);
                foreach(int unit in g)orders.Add(unit,target);
                if(!s.Execute(new FieldOrder{action=Directive.Move,formation=(Formation)((phase+j)%3),point=target,squad=g},0))
                    throw new Exception("Rejected valid move");
            }
            int duplicate=army.Length-army.Select(u=>u.LastStop).Distinct().Count();
            int time=0,quiet=0;
            bool interrupt=enRoute&&phase<2;
            int limit=interrupt?30*(phase==0?22:15):30*290;
            for(int t=1;t<=limit;t++){
                s.Tick(Skirmish.Step);
                if(t%6!=0)continue;
                time=t;int count=0;
                foreach(var u in army) {
                    if(!s.grid.Free(u.pos))invalid++;
                    if(u.directed)count++;
                }
                quiet=count==0?quiet+6:0;
                if(quiet>=180)break;
            }
            int pending=0,wrong=0,overlap=0;
            float farthest=0;
            foreach(var u in army){
                var goal=orders[u.id];
                if(u.directed)pending++;
                if(s.grid.Shore(goal)!=s.grid.Shore(u.pos))wrong++;
                farthest=Math.Max(farthest,(goal-u.pos).magnitude);
                foreach(var v in army)if(v.id<u.id&&(u.pos-v.pos).magnitude<(u.spec.radius+v.spec.radius)*.82f)overlap++;
            }
            result.AppendLine(FormattableString.Invariant($"GATHER start={home} to={dest} n={units} redirect={enRoute} step={phase} interrupted={interrupt} took={(time-quiet)/30f:F1} overlap={overlap} duplicate={duplicate} invalid={invalid} pending={pending} wrong={wrong} far={farthest:F1}"));
            if(!interrupt&&pending>0){
                foreach(var u in army.Where(u=>u.directed).Take(3))
                    result.AppendLine($"  #{u.id} {u.kind} at {u.pos} aimed {u.goal} order {orders[u.id]}");
            }
        }
        return result.ToString();
    }
    public static string Run()=>Trial(3,80,8,false)+Trial(1,80,6,false)+Trial(4,80,7,true)+Trial(7,80,2,true);
    public static string Mass()=>Trial(3,143,8,false)+Trial(1,143,6,false)+Trial(6,143,1,true)+Trial(4,143,7,true);
}
