using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Strait;

public static class GrandColumn
{
    static Skirmish Ready(){
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true,7)){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        int n=0;
        for(int j=0;j<180&&s.troops[0]<144;j++){
            var p=new Vector2(-90+j/10*6,48+(j%10-5)*3.9f);
            if(!s.grid.Free(p)||s.grid.Room(p)<2||s.grid.Shore(p)!=2)continue;
            var k=(n++%10) switch{0 or 1=>Kind.Lancer,2=>Kind.Kite,3=>Kind.Volley,4 or 5=>Kind.Grenadier,_=>Kind.Rifle};
            var u=s.Spawn(k,0,p);u.heading=u.aim=90;
        }
        if(s.troops[0]!=144)throw new Exception("starting cap "+s.troops[0]);
        foreach(var u in s.units)if(!u.building)u.selected=u.kind!=Kind.Mule;
        return s;
    }
    static double Max(double a,double b)=>Math.Max(a,b);
    public static string Forecast(){
        var s=Ready();
        var act=(Action<Vector2,Formation,List<Vector2>,bool,ushort>)Delegate.CreateDelegate(typeof(Action<Vector2,Formation,List<Vector2>,bool,ushort>),
            s,typeof(Skirmish).GetMethod("ShowFormation",BindingFlags.NonPublic|BindingFlags.Instance));
        var slots=new List<Vector2>(144);
        var test=Stopwatch.StartNew();
        double max=0;
        var slow=Vector2.zero;
        var times=new List<double>();
        for(int t=0;t<120;t++){
            Vector2 target=new(108*Mathf.Cos(t*.271f),76*Mathf.Sin(t*.156f));
            test.Restart();act(target,(Formation)(t%3),slots,false,0);
            double ms=test.Elapsed.TotalMilliseconds;
            if(ms>max){max=ms;slow=target;}
            times.Add(ms);
            if(slots.Count!=143||slots.Distinct().Count()!=143)throw new Exception("double-booked berths at "+target+" n="+slots.Distinct().Count());
        }
        times.Sort();
        return $"143 unit cursor preview, mean {times.Average():F2}ms p50 {times[60]:F2}ms p95 {times[113]:F2}ms max {max:F2}ms at {slow}";
    }
    static string Trial(int num,bool queue,bool trace=false){
        var s=Ready();
        var group=s.units.Where(u=>u.selected).ToArray();
        var point=new Vector2(63,-3);
        var clock=Stopwatch.StartNew();
        double max=0;
        for(int j=0;j<group.Length;j+=num){
            var squad=group.Skip(j).Take(num).Select(u=>u.id).ToArray();
            if(queue){
                s.Execute(new FieldOrder{action=Directive.Move,squad=squad,point=new Vector2(-61,49),formation=Formation.Column},0);
                s.Execute(new FieldOrder{action=Directive.Move,squad=squad,point=new Vector2(11,50),formation=Formation.Wedge,append=true},0);
            }
            var start=clock.Elapsed.TotalMilliseconds;
            s.Execute(new FieldOrder{action=Directive.Move,squad=squad,point=point,formation=Formation.Wedge,append=queue},0);
            max=Max(max,clock.Elapsed.TotalMilliseconds-start);
        }
        double planning=clock.Elapsed.TotalMilliseconds;
        var goals=group.Select(u=>u.LastStop).ToArray();
        if(goals.Distinct().Count()!=143)throw new Exception("double booked, only "+goals.Distinct().Count()+" unique");
        int blocked=0,collision=0,finish=0,ready=0,steady=0;
        var hist=new List<int>();
        var times=new List<double>();
        string info="";
        object State(Troop u,string key)=>typeof(Troop).GetField(key,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(u);
        for(int k=0;k<30*(queue?205:165);k++){
            clock.Restart();s.Tick(Skirmish.Step);times.Add(clock.Elapsed.TotalMilliseconds);
            if(k%30==29){
                int east=group.Count(u=>s.grid.Shore(u.pos)==3);
                if(k%300==299)hist.Add(east);
                if(ready==0&&east==143)ready=k+1;
                if(group.All(u=>!u.directed)&&east==143){
                    if(finish==0)finish=k+1;
                    if(steady==0)steady=k+1;
                }else steady=0;
                if(trace&&k>2000&&k%300==299&&num==12){
                    var hull=group.FirstOrDefault(u=>u.directed);
                    if(hull!=null)info+=" #"+hull.id+" r"+hull.reroute.ToString("F1")+" yaw"+hull.heading.ToString("F0")+" via "+string.Join(" ",hull.path.TakeLast(3).Select(p=>p.ToString("F1")))+$" at {hull.pos:F2} anchor{hull.march?.anchor} wait{State(hull,"waiting")} delayed{State(hull,"delayed"):F1} shifts{State(hull,"shifts")} shore{s.grid.Shore(hull.pos)} vs {s.grid.Shore(hull.goal)} mat{s.grid.Material(hull.pos)}"+"\n";
                }
                if(trace&&k>2100&&k%180==179)info+=(k+1)/30+"s "+string.Join(", ",group.Where(u=>u.directed).Select(u=>u.id+" "+u.pos.ToString("F0")+" to "+u.goal.ToString("F0")+" via "+(u.path.Count==0?"-":u.path[^1].ToString("F0"))))+"\n";
            }
            foreach(var u in group)if(!s.grid.Free(u.pos))blocked++;
            if(k%15==14){
                for(int a=1;a<group.Length;a++)for(int b=0;b<a;b++)
                    if((group[a].pos-group[b].pos).sqrMagnitude<.49f)collision++;
            }
        }
        times.Sort();
        int near=group.Count(u=>(u.pos-point).sqrMagnitude<38*38);
        int crossed=group.Count(u=>s.grid.Shore(u.pos)==3);
        return $"143/{num} queue {queue} planning {planning:F1}ms peak order {max:F1}ms, tick {times.Average():F2}ms p99 {times[(int)(times.Count*.99)]:F2}ms peak {times.Last():F1}ms. East {crossed} near {near}, initial east slots {goals.Count(p=>s.grid.Shore(p)==3)}, all crossed at {ready/30f:F0}s, finish {finish/30f:F0}s stable {steady/30f:F0}s. Pending {group.Count(u=>u.directed)}, blocked {blocked}, contacts {collision}. History [{string.Join(",",hist)}]\n"+info+string.Join(", ",group.Where(u=>u.directed||s.grid.Shore(u.pos)!=3).Take(12).Select(u=>u.id+" "+u.kind+" "+u.pos.ToString("F0")+" => "+u.goal.ToString("F0")))+"\n";
    }
    public static string Run()=>Trial(143,false)+Trial(12,false)+Trial(143,true);
    public static string SplitLog()=>Trial(12,false,true);
    public static string Log()=>Trial(143,true,true);
}
