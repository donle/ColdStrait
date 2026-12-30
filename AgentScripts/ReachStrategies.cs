using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Switch which shore the computer owns. Its early objective choices and
// defences must follow the public terrain and the new HQ, not a fixed compass.
public static class ReachStrategies {
    static string Cases(Operation mode) {
        var terrain=ReachTerrain.Shared;
        var output=new StringBuilder();
        int[] opposite={6,1,8,7,1,4,3,2};
        foreach(var level in new[]{Challenge.Regular,Challenge.Veteran}){
            var shapes=new HashSet<int>();
            int mobilised=0,covered=0,pairs=0;
            for(int i=0;i<8;i++){
                var game=new BattlePlan(mode,Sector.Reach,level,false,3)
                    .WithLanding(terrain.hints[opposite[i]-1],terrain.hints[i],(Opening)(i%4));
                if(!game.ValidStart)throw new Exception("Invalid strategy setup "+i);
                var s=new Skirmish(game){phase=Phase.Running};
                int total=0,mask=0;
                var dispatched=new int[3];
                for(int t=1;t<=30*27;t++){
                    s.Tick(Skirmish.Step);
                    if(t!=30*5||!game.Capture)continue;
                    foreach(var u in s.units){
                        if(u.side!=1||u.building||!u.directed||!u.weapon||u.march==null)continue;
                        for(int j=0;j<3;j++){
                            if((u.march.anchor-s.points[j].pos).sqrMagnitude>.1f)continue;
                            dispatched[j]++;
                            mask|=1<<j;total++;
                        }
                    }
                }
                var home=s.layout.Base(1);
                int defences=s.units.Count(u=>u.side==1&&u.alive&&u.kind==Kind.Sentry&&
                    (u.pos-home).sqrMagnitude<24*24);
                if(mask!=0)shapes.Add(mask);
                if(total>=20&&dispatched.Count(n=>n>0)==2)mobilised++;
                if(defences>0)covered++;
                if(s.Count(Kind.Mule,1)>=2)pairs++;
                output.AppendLine($"TACTIC code={LandingCode.Write(game)} rule={mode} level={level} base={i+1} a={dispatched[0]} b={dispatched[1]} c={dispatched[2]} guns={defences} trucks={s.Count(Kind.Mule,1)}");
            }
            output.AppendLine($"TOTAL {mode} {level} different={shapes.Count} twoTowers={mobilised} covered={covered} twoTrucks={pairs}");
            if(mode==Operation.Control&&(shapes.Count<2||mobilised<7)||mode==Operation.Assault&&covered<6||pairs<7)
                throw new Exception("Unexpected opening choices "+output.ToString());
        }
        return output.ToString();
    }
    public static string Run()=>Cases(Operation.Control)+Cases(Operation.Assault);
}
