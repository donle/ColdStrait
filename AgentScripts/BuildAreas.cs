using System;
using System.Linq;
using System.Diagnostics;
using UnityEngine;
using Strait;
using Grid=Strait.Grid;
public static class BuildAreas
{
    public static string Cost(){
        var cells=new byte[(Grid.X*2+1)*(Grid.Z*2+1)];
        var watch=new Stopwatch();
        var output=new System.Text.StringBuilder();
        foreach(Sector map in Enum.GetValues(typeof(Sector)))foreach(int scale in map<Sector.Delta?new[]{0}:new[]{0,48}){
            var s=new Skirmish(new BattlePlan(Operation.Control,map,Challenge.Regular,true,7),
                GameObject.Find("Basin 09").transform){phase=Phase.Running};
            var random=new System.Random(102);int sites=0;
            for(int n=0;n<1200&&sites<scale;n++){
                var p=new Vector2(random.Next(-109,110),random.Next(-74,75));
                if(!s.grid.Lot(p,2.4f)||s.units.Any(u=>Grid.Near(u.pos,p,6)))continue;
                s.Spawn(sites%5==0?Kind.Smelter:Kind.Dynamo,0,p);sites++;
            }
            s.Refresh();s.Reveal();
            output.Append($"{map} +{sites} ");
            foreach(var kind in new[]{Kind.Sentry,Kind.Foundry,Kind.Smelter,Kind.Dynamo,Kind.Barracks,Kind.Relay}){
                watch.Restart();s.BuildMask(kind,cells);double cold=watch.Elapsed.TotalMilliseconds;
                watch.Restart();for(int j=0;j<30;j++)s.BuildMask(kind,cells);
                output.Append($"{kind}={cold:F2}/{watch.Elapsed.TotalMilliseconds/30:F2} ");
            }
            output.AppendLine();
        }
        return output.ToString();
    }
    public static string Run(){
        var cells=new byte[(Grid.X*2+1)*(Grid.Z*2+1)];
        int total=0,valid=0;
        double slowest=0,warm=0,before=0;
        foreach(Sector map in Enum.GetValues(typeof(Sector)))foreach(int player in new[]{0,1}){
            var s=new Skirmish(new BattlePlan(Operation.Control,map,Challenge.Regular,true,7),
                GameObject.Find("Basin 09").transform,player){phase=Phase.Running};
            if(s.plan.Wide){
                var random=new System.Random(102);
                int sites=0;
                for(int n=0;n<1200&&sites<48;n++){
                    var p=new Vector2(random.Next(-109,110),random.Next(-74,75));
                    if(!s.grid.Lot(p,2.4f)||s.units.Any(u=>Grid.Near(u.pos,p,6)))continue;
                    s.Spawn(sites%5==0?Kind.Smelter:Kind.Dynamo,player,p);
                    sites++;
                }
                s.Refresh();s.Reveal();
                s.Spawn(Kind.Kite,1-player,s.headquarters[player].pos+Vector2.down*9).spotted=false;
            }
            foreach(var kind in new[]{Kind.Sentry,Kind.Foundry,Kind.Smelter,Kind.Dynamo,Kind.Barracks,Kind.Relay}){
                var watch=Stopwatch.StartNew();
                s.BuildMask(kind,cells);
                slowest=Math.Max(slowest,watch.Elapsed.TotalMilliseconds);
                watch.Restart();
                for(int i=0;i<10;i++)s.BuildMask(kind,cells);
                warm=Math.Max(warm,watch.Elapsed.TotalMilliseconds/10);
                watch.Restart();
                for(int z=-s.layout.Z;z<=s.layout.Z;z++)for(int x=-s.layout.X;x<=s.layout.X;x++){
                    var p=new Vector2(x,z);
                    int k=(z+Grid.Z)*(Grid.X*2+1)+x+Grid.X;
                    var reason=s.Invalid(kind,p,preview:true);
                    if((cells[k]==255)!=(reason==null))throw new Exception($"{map} {player} {kind} mismatch at {p} {cells[k]} reason {reason}");
                    if(cells[k]>0)valid++;
                    total++;
                }
                before=Math.Max(before,watch.Elapsed.TotalMilliseconds);
            }
        }
        return $"PASS {total:N0} positions, 6 footprints, both sides, {valid:N0} legal, worst cold {slowest:F2}ms, warm {warm:F2}ms vs full naive {before:F2}ms";
    }
}
