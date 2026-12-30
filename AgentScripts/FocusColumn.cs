using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// A distant command post revealed by reconnaissance is a legitimate
// right-click target. Include the cost of both dispatch and the first tick.
public static class FocusColumn
{
    static string Strike(int size,bool split,bool radar=true,bool lockOn=true,bool moving=false){
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true,size/10-1)){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side==1&&u.kind!=Kind.Bastion);
        var victim=moving?s.Spawn(Kind.Lancer,1,new Vector2(73,-2)):s.headquarters[1];
        s.Refresh();
        var army=s.units.Where(u=>u.side==0&&u.weapon&&!u.building).ToArray();
        s.sweep[0]=victim.pos; s.radarUntil[0]=radar?95:10;s.Reveal();
        if(!victim.spotted)throw new Exception("target absent");
        int n=split?10:size;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<army.Length;i+=n){
            if(!s.Execute(new FieldOrder{action=Directive.Attack,point=victim.pos,target=lockOn?victim.id:0,
                squad=army.Skip(i).Take(n).Select(u=>u.id).ToArray()},0))throw new Exception("refused");
        }
        if(lockOn&&army.Any(u=>u.target!=victim))throw new Exception("no lock");
        double order=timer.Elapsed.TotalMilliseconds;
        var times=new List<double>();int bad=0,following=0;
        var gates=new int[10];int hits=0,peak=0;
        int[,] lane=new int[size,2];
        for(int i=0;i<2600&&s.phase==Phase.Running&&victim.alive;i++){
            if(moving&&i>0){
                victim.pos=new Vector2(73+6*Mathf.Sin(i*.003f),-2+Mathf.Sin(i*.004f)*12);
            }
            timer.Restart();s.Tick(Skirmish.Step);times.Add(timer.Elapsed.TotalMilliseconds);
            if(i%4!=0)continue;
            int middle=0;
            for(int j=0;j<size;j++){
                var u=army[j];
                if(!s.grid.Free(u.pos))bad++;
                if(u.target!=null&&!u.target.spotted)following++;
                if(u.engaged)hits++;
                if(Mathf.Abs(u.pos.y)<11&&u.pos.x> -42&&u.pos.x< -22)middle++;
                int side=u.pos.x>0?1:0;
                if(lane[j,side]==0&&Mathf.Abs(u.pos.x-(side==0?-1:1)*DeltaTerrain.Channel(u.pos.y*(side==0?-1:1)))<1){
                    int k=Mathf.Clamp(Mathf.RoundToInt(u.pos.y/25)+2,0,4);
                    lane[j,side]=k+1;gates[side*5+k]++;
                }
            }
            peak=Math.Max(peak,middle);
        }
        int separated=0;
        for(int i=0;i<size;i+=10)for(int r=0;r<2;r++){
            var xs=Enumerable.Range(i,10).Select(j=>lane[j,r]).Where(x=>x>0).ToArray();
            if(xs.Length>0)separated+=xs.Length-xs.GroupBy(v=>v).Max(g=>g.Count());
        }
        double first=times[0];times.Sort();
        return $"FOCUS {size} in {n}s radar{radar} focus{lockOn} moving{moving} {s.phase} {s.time:F1}s hp{victim.hp} hits{hits} mid{peak} split{separated} wrong{bad} invisible{following} gates[{string.Join("/",gates)}] orderms{order:F1} first{first:F1} p99{times[(int)(times.Count*.99)]:F2} max{times.Last():F1}\n";
    }
    public static string Run()=>Strike(40,false)+Strike(80,false)+Strike(80,true)+Strike(80,true,false)
      +Strike(80,true,true,false)+Strike(80,false,true,true,true);
}
