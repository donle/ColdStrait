using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Strait;

// Repeat planning on a frozen battlefield. No rendered frames or player input.
public static class TideDispatch {
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic;
    static double Measure(Action task,int calls=25){
        task();
        var watch=Stopwatch.StartNew();
        for(int i=0;i<calls;i++)task();
        return watch.Elapsed.TotalMilliseconds/calls;
    }
    static Skirmish Prepare(){
        var m=ReachTerrain.Tide;
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Tide,Challenge.Regular,false,7)
            .WithLanding(m.hints[0],m.hints[4])){phase=Phase.Running};
        typeof(FieldBenchmark).GetMethod("AssembleReach",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s});
        for(int i=0;i<180;i++)s.Tick(Skirmish.Step);
        return s;
    }
    // Repeat the same alternating destinations at full strength. Retain
    // each unit's previous order for the next change of target, with no
    // clock ticks, casualties, camera or rendering in the timed interval.
    public static string Redirect(){
        var s=Prepare();
        var map=ReachTerrain.Tide;
        var aims=map.hints.Select(i=>ReachTerrain.Position(i)).ToArray();
        var orders=new FieldOrder[aims.Length*2];
        for(int i=0;i<orders.Length;i++){
            int side=i%2;
            var ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive&&!u.kind.Vessel()).Select(u=>u.id).ToArray();
            if(ids.Length!=135)throw new Exception("formation strength "+ids.Length);
            orders[i]=new FieldOrder{action=Directive.Attack,squad=ids,
                point=aims[(i/2+side*4+4)%8],formation=Formation.Wedge};
        }
        var elapsed=new List<double>(200);
        int digest=0;
        long samples=0;
        double scale=1000d/Stopwatch.Frequency;
        for(int lap=-1;lap<20;lap++){
            for(int i=0;i<orders.Length;i++){
                long start=Stopwatch.GetTimestamp();
                bool ok=s.Execute(orders[i],i%2);
                long dt=Stopwatch.GetTimestamp()-start;
                if(!ok)throw new Exception("command rejected");
                if(lap<0)continue;
                samples+=dt;
                elapsed.Add(dt*scale);
                digest=unchecked(digest*397^DuelLink.Signature(s));
            }
        }
        elapsed.Sort();
        return FormattableString.Invariant($"PASS {elapsed.Count} redirects, 135 units, digest {digest}, mean {samples*scale/elapsed.Count:F3}ms median {elapsed[elapsed.Count/2-1]:F3}ms p95 {elapsed[elapsed.Count*95/100-1]:F3}ms slowest {elapsed[^1]:F3}ms");
    }
    public static string Run(){
        var s=Prepare();
        T Use<T>(string name) where T:Delegate=>(T)Delegate.CreateDelegate(typeof(T),s,typeof(Skirmish).GetMethod(name,Instance));
        var arrange=Use<Action<Vector2,Formation,bool,bool,ushort>>("Arrange");
        var dispatch=Use<Func<FieldOrder,bool,Troop,int>>("Dispatch");
        var group=(List<Troop>)typeof(Skirmish).GetField("group",Instance).GetValue(s);
        var plan=typeof(MarchSlot).GetField("route",Instance);
        string lines="";
        foreach(int side in new[]{0,1}){
            int[] ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive&&!u.kind.Vessel()).Select(u=>u.id).ToArray();
            var order=new FieldOrder{action=Directive.Attack,squad=ids,point=s.layout.Base(1-side)};
            int visited=0,calls=0;
            var search=typeof(Strait.Grid).GetField("search",Instance).GetValue(s.grid);
            var inspect=search.GetType().GetField("inspect",Instance);
            Action<int,int,int,int,int,int> log=(fromCell,toCell,width,delay,n,cost)=>{calls++;visited+=n;};
            inspect.SetValue(search,log);
            long start=Stopwatch.GetTimestamp();
            if(!s.Execute(order,side))throw new Exception("order");
            double first=(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency;
            inspect.SetValue(search,null);lines+=$"walks {calls} visited={visited} ";
            double all=Measure(()=>s.Execute(order,side));
            double berth=Measure(()=>arrange(order.point,Formation.Wedge,false,false,0));
            double launch=Measure(()=>dispatch(order,false,null));
            lines+=$"side {side}, {ids.Length} troops. First {first:F2}, avg {all:F2}ms. Berths {berth:F2}, dispatch {launch:F2}. ";
            foreach(var wing in group.GroupBy(u=>plan.GetValue(u.march))){
                lines+=wing.Count()+" via "+(wing.Key?.GetType().GetProperty("Destination",Instance)?.GetValue(wing.Key)??"none")+" ";
            }
            lines+="\n";
        }
        return lines;
    }
}
