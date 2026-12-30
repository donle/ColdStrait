// Run many producers to the same flag, or to two contrasting branch flags.
// Isolate a stream of reinforcements from enemy fire and existing troop orders.
using System;
using System.Linq;
using UnityEngine;
using Strait;
using System.Collections.Generic;

public static class Muster
{
    static string Check(int n,Vector2 at,Vector2 foot,bool wall=false,bool trace=false){
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true)){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=0||!u.building);
        s.troops[0]=s.troops[1]=0;s.funds[0]=200000;
        s.Spawn(Kind.Dynamo,0,new Vector2(-103,27));
        s.Spawn(Kind.Dynamo,0,new Vector2(-93,-39));
        for(int j=0;j<3;j++){
            s.Spawn(Kind.Foundry,0,new Vector2(-70+j*12,43));
            s.Spawn(Kind.Barracks,0,new Vector2(-66+j*11,-48));
        }
        s.Refresh();
        if(!s.Execute(new FieldOrder{action=Directive.Rally,point=at},0))throw new Exception("rally");
        if(!s.Execute(new FieldOrder{action=Directive.Rally,point=foot,target=s.units.First(u=>u.kind==Kind.Barracks).id},0))throw new Exception("rally foot");
        int last=0,close=0,t=0,invalid=0,peak=0,grace=0,near=0;
        var flags=new List<int>();var record="";
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var times=new List<double>();int ordered=0;
        for(;t<6300;t++){
            if(t%15==0)while(s.queue.Count<25&&ordered<n){
                var kind=((ordered/5)%4) switch{0=>Kind.Rifle,1=>Kind.Kite,2=>Kind.Grenadier,_=>Kind.Lancer};
                if(!s.Order(kind,0,0,true))throw new Exception("production "+s.message+" / "+s.troops[0]+" + "+s.queue.Count);
                ordered+=5;
            }
            if(wall&&t==960){
                foreach(float z in new float[]{-8,0,8})s.Spawn(Kind.Dynamo,0,new Vector2(32,z));
                s.Refresh();
            }
            clock.Restart();s.Tick(Skirmish.Step);times.Add(clock.Elapsed.TotalMilliseconds);
            if(t%15!=14)continue;
            if(last==0&&s.completed>=n)last=t;
            var wave=s.units.Where(u=>!u.building).ToArray();near=0;
            int moving=0,deck=0;
            for(int j=0;j<wave.Length;j++){
                var u=wave[j];
                var dest=u.kind.Infantry()?foot:at;
                if(!s.grid.Free(u.pos))invalid++;
                if((u.pos-dest).sqrMagnitude<29*29)near++;
                if(u.directed)moving++;
                if(s.grid.Material(u.pos)==Surface.Bridge)deck++;
                for(int i=0;i<j;i++)if((wave[i].pos-u.pos).sqrMagnitude<.65f)close++;
            }
            peak=Math.Max(peak,deck);
            if(trace&&t%300==299)record+=" "+(t/30+1)+"s near"+near+" "+string.Join(", ",wave.Where(v=>v.directed).Take(4).Select(v=>v.id+"@"+v.pos.ToString("F0")+" ->"+v.goal.ToString("F0")))+"\n";
            if(t%600==599)flags.Add(near);
            if(moving==0&&last>0){
                if(++grace>=18)break;
            }else grace=0;
        }
        var pending=s.units.Where(u=>!u.building&&u.directed).ToArray();
        var army=s.units.Where(u=>!u.building).ToArray();
        float Radius(Troop u)=>(u.pos-(u.kind.Infantry()?foot:at)).magnitude;
        int bankErrors=army.Count(u=>s.grid.Shore(u.pos)!=s.grid.Shore(u.kind.Infantry()?foot:at));
        float p90=army.Select(Radius).OrderBy(v=>v).ElementAt(n*9/10);
        times.Sort();
        if(trace)record+="distant "+string.Join(" ",s.units.Where(u=>!u.building&&(u.pos-at).sqrMagnitude>29*29).Select(u=>u.id+"@"+u.pos.ToString("F0")+" on"+s.grid.Shore(u.pos)))+"\n";
        return $"MUSTER {n} wall{wall} at{at:F0}/{foot:F0} near {near} pending {pending.Length} finish {t/30}s last trained {last/30}s peak deck {peak}, banks {bankErrors}, p90 {p90:F1} max {army.Max(Radius):F1}, invalid {invalid}, contacts {close}, tick ms {times.Average():F2} p99 {times[(int)(times.Count*.99)]:F2} max {times.Last():F2} history[{string.Join(",",flags)}]\n"+record+
            string.Join(", ",pending.Take(6).Select(u=>u.id+"@"+u.pos.ToString("F1")+" ->"+u.goal.ToString("F0")))+"\n";
    }
    public static string Run()=>Check(80,new(6,2),new(6,2))+Check(100,new(62,0),new(62,0))
        +Check(100,new(62,0),new(62,0),true)+Check(100,new(62,49),new(57,-49))+Check(140,new(18,5),new(18,5));
    public static string Blockade()=>Check(100,new(62,0),new(62,0),true,true);
    public static string Detail()=>Check(140,new(18,5),new(18,5),false,true);
}
