using System;
using System.Diagnostics;
using System.Text;
using Strait;
using UnityEngine;

public static class TideMatches
{
    static void Verify(bool condition,string message){
        if(!condition)throw new Exception(message);
    }
    static string Slice(int start,int n){
        var text=new StringBuilder();
        var timer=Stopwatch.StartNew();
        for(int index=start;index<n+start;index++){
            int j=index%4;
            var plan=new BattlePlan((Operation)j,Sector.Tide,(Challenge)(index/4%3),false,3);
            var chart=plan.Chart;
            var random=new System.Random(171+index);
            plan=chart.Roll(plan,(Approach)(index%4),random);
            var game=new Skirmish(plan);
            game.phase=Phase.Running;
            int launched=0,size=0,rounds=0,active=0,docks=0,rigs=0,pickups=0,posted=0,peakTroops=0,grounded=0;
            int landing=0,attack=0,newest=0;bool loaded=false;
            for(int t=0;t<30*300&&game.phase==Phase.Running;t++){
                game.Tick(Skirmish.Step);
                foreach(var s in game.shots)if(s.source.side==1&&s.source.kind.Marine()&&s.t<=Skirmish.Step/s.duration)rounds++;
                if(t%15!=0)continue;
                if(game.funds[1]<0)throw new Exception("AI debt");
                int ships=0;
                peakTroops=Math.Max(peakTroops,game.troops[1]);
                foreach(var u in game.units){
                    if(!u.alive)continue;
                    if(u.kind.Vessel()&&!game.lanes.Free(u.pos))grounded++;
                    if(u.side!=1)continue;
                    if(u.kind.Vessel()){
                        ships++;
                        if(u.trainedBy!=null&&u.id>newest){newest=u.id;launched++;}
                        if(u.OilOrder>=0)active++;
                        if(u.kind==Kind.Ferry){
                            if(u.Loading)pickups++;
                            if(u.Landing)loaded=true;
                            else if(loaded&&u.Load==0){loaded=false;landing++;}
                        }
                    }
                    if(u.kind==Kind.Battery)posted++;
                    if(!u.building&&u.weapon&&u.directed)attack++;
                }
                size=Math.Max(size,ships);
                rigs=Math.Max(rigs,game.Count(Kind.Derrick,1,true));
                docks=Math.Max(docks,game.Count(Kind.Shipyard,1,true));
            }
            text.AppendLine($"{index:00} {LandingCode.Write(plan)} {game.time:0}s {game.phase} dock={docks} naval={size}/{launched} oil={rigs}/+{game.offshoreIncome[1]} land={landing} pickup={pickups} shots={rounds} bat={posted>0} mobile={peakTroops} blocked={grounded} score={game.score[1]:0}");
            Verify(grounded==0&&peakTroops<=game.ArmyLimit&&attack!=0,"bad departure "+index);
        }
        return text+"CPU "+timer.ElapsedMilliseconds+" ms";
    }
    public static string Run()=>Slice(4,4);
    public static string Veteran()=>Slice(8,4);
    public static string Recruit()=>Slice(0,4);
}
