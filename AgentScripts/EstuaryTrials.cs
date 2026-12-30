using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Strait;
using Grid=Strait.Grid;

public static class EstuaryTrials
{
    static Skirmish Round(int size=7,Operation mode=Operation.Control){
        return new Skirmish(new BattlePlan(mode,Sector.Delta,Challenge.Regular,true,size)){phase=Phase.Running};
    }
    static string Fail(bool test,string why){
        if(!test)throw new Exception(why);
        return "";
    }
    static bool trace;
    public static string Trace(){trace=true;return MoveTrial(8,Formation.Wedge,1,new Vector2(60,0),85,true);}
    static string MoveTrial(int wings,Formation formation,int split,Vector2 point,int seconds=68,bool logDetails=false,bool blockade=false){
        var s=Round(wings-1);
        s.units.RemoveAll(u=>u.side==1||u.kind==Kind.Mule);
        s.Refresh();
        var troops=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        var origin=troops.Select(u=>u.pos).ToArray();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<wings;i+=split){
            var ids=troops.Skip(i*10).Take(split*10).Select(u=>u.id).ToArray();
            Fail(s.Execute(new FieldOrder{action=Directive.Move,formation=formation,squad=ids,point=point},0),"move rejected");
        }
        double planning=clock.Elapsed.TotalMilliseconds;clock.Restart();
        var goals=troops.Select(u=>u.goal).ToArray();
        Fail(goals.Distinct().Count()==troops.Length,"double booked");
        int count=0,finish=0,blocked=0,stalled=0,peak=0;
        var east=new int[seconds/10];
        var histories=troops.Select(u=>new System.Text.StringBuilder()).ToArray();
        var times=new List<double>();
        for(int i=0;i<seconds*30;i++){
            if(blockade&&i==420){
                foreach(float z in new float[]{-8,0,8}){
                    var at=new Vector2(32,z);
                    s.Spawn(Kind.Dynamo,0,at);
                }
                s.Refresh();
            }
            long t=clock.ElapsedTicks;
            s.Tick(Skirmish.Step);
            times.Add((clock.ElapsedTicks-t)*1000d/System.Diagnostics.Stopwatch.Frequency);
            if(trace&&i%120==119)for(int j=0;j<troops.Length;j++){
                var u=troops[j];
                histories[j].Append((i+1)/30+"@"+u.pos.ToString("F0")+"->"+(u.path.Count>0?u.path[^1].ToString("F0"):"-")+" ");
            }
            if(i%300==299)east[i/300]=troops.Count(u=>point.x>10?u.pos.x>38:u.pos.x> -25);
            int still=0;
            foreach(var u in troops){
                if(u.directed)still++;
                if(!s.grid.Free(u.pos))blocked++;
            }
            if(still==0&&finish==0)finish=i+1;
            if(i==299)stalled=troops.Where((u,j)=>u.directed&&Vector2.Distance(origin[j],u.pos)<4).Count();
            if(i%15==0){
                int pairs=0;
                for(int j=1;j<troops.Length;j++)for(int k=0;k<j;k++)
                    if((troops[j].pos-troops[k].pos).sqrMagnitude<.65f)pairs++;
                peak=Math.Max(pairs,peak);count+=pairs;
            }
        }
        times.Sort();
        int close=troops.Count(u=>goals.Any(v=>(u.pos-v).sqrMagnitude<4));
        int far=troops.Count(u=>goals.All(v=>(u.pos-v).sqrMagnitude>36));
        int reached=troops.Count(u=>Vector2.Distance(u.pos,point)<30);
        var log=$"{wings*10} / {formation} / {wings/split} orders / {point} near {reached} close {close} far {far} stalled {stalled} pending {troops.Count(u=>u.directed)} finish {finish/30f:F1}s blocked {blocked} contacts {count}/{peak} east [{string.Join(",",east)}] plan {planning:F1}ms, tick {times.Average():F3}ms p99 {times[(int)(times.Count*.99)]:F2} peak {times.Last():F1}\n";
        if(trace)for(int j=0;j<troops.Length;j++)if(troops[j].directed)log+="\n"+troops[j].kind+" "+goals[j].ToString("F0")+": "+histories[j]+"\n";
        if(logDetails)log+=string.Join("\n",troops.Select((u,j)=>(u,j)).Where(t=>t.u.directed||goals.All(v=>(t.u.pos-v).sqrMagnitude>25)).Take(14).Select(t=>$" {t.u.kind} {t.u.pos:F0} => {goals[t.j]:F0} / {Vector2.Distance(t.u.pos,goals[t.j]):F1} (path {t.u.path.Count})"))+"\n";
        return log;
    }
    public static string Columns()=>MoveTrial(4,Formation.Column,4,new Vector2(65,4),72,true)+MoveTrial(4,Formation.Line,4,new Vector2(58,-49),72,true);
    public static string Mass()=>MoveTrial(4,Formation.Wedge,4,new Vector2(63,2),70,true)+MoveTrial(8,Formation.Wedge,1,new Vector2(60,0),80,true)+MoveTrial(8,Formation.Line,8,new Vector2(63,49),85,true);
    public static string Ambush()=>MoveTrial(3,Formation.Wedge,3,new Vector2(61,0),90,true,true);
    public static string Geography(){
        var s=Round();
        var g=s.grid;
        var log=new System.Text.StringBuilder();
        var roads=new List<Vector2>();
        int cells=0;
        for(int z=-s.layout.Z;z<=s.layout.Z;z++)
            for(int x=-s.layout.X;x<=s.layout.X;x++){
                var p=new Vector2(x,z);
                if(!g.Ground(p))continue;
                Fail(g.Ground(-p)&&g.Material(-p)==g.Material(p),"asymmetric ground "+p);
                cells++;
            }
        log.AppendLine($"passable {cells}, army {s.troops[0]}+{s.troops[1]}");
        foreach(var u in s.units){
            if(!u.building)Fail(g.Free(u.pos),"blocked "+u.kind+" "+u.pos);
            else if(!g.Lot(u.pos,u.spec.radius))log.AppendLine("bad lot "+u.kind+u.pos);
            if(u.side==0)Fail(s.units.Any(v=>v.kind==u.kind&&v.pos==-u.pos),"unpaired "+u.pos);
        }
        var start=new Vector2(-77,0);
        foreach(var end in s.layout.ore.Concat(new[]{new Vector2(79,3),new Vector2(77,-62)})){
            g.Path(start,end,roads,5);
            Fail(roads.Count>0&&(roads[0]-end).sqrMagnitude<.1,"disconnected mine "+end);
            var a=start;
            float length=0;
            foreach(var b in roads.AsEnumerable().Reverse()){
                Fail(g.Clear(a,b),"cutting "+a+b);
                length+=Vector2.Distance(a,b);a=b;
            }
        }
        foreach(float y in new[]{-49,-26,0,25,49}){
            foreach(int side in new[]{-1,1}){
                var a=new Vector2(43,y)*side;
                var b=new Vector2(21,y)*side;
                g.Path(a,b,roads,3);
                Fail(roads.Count>0&&roads[0]==b,"crossing "+y);
                log.AppendLine($"lane {a}: "+string.Join(" > ",roads.AsEnumerable().Reverse().Select(p=>p.ToString("F0"))));
            }
        }
        return log.ToString();
    }
}
