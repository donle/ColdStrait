using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Strait;

// Repeat planning on a frozen battlefield. No rendered frames or player input.
public static class DispatchCost {
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic;
    static double Measure(Action task,int calls=25){
        task();
        var watch=Stopwatch.StartNew();
        for(int i=0;i<calls;i++)task();
        return watch.Elapsed.TotalMilliseconds/calls;
    }
    static Skirmish Prepare(){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7)){phase=Phase.Running};
        for(int side=0;side<2;side++){
            int n=0;
            for(int j=0;j<180&&s.troops[side]<s.ArmyLimit;j++){
                var p=new Vector2(-90+j/10*6,48+(j%10-5)*3.9f)*(side==0?1:-1);
                if(s.grid.Room(p)<2||s.grid.Shore(p)!=side+2)continue;
                var k=(n++%10) switch{0 or 1=>Kind.Lancer,2=>Kind.Kite,3=>Kind.Volley,4 or 5=>Kind.Grenadier,_=>Kind.Rifle};
                var u=s.Spawn(k,side,p);
                u.heading=u.oldHeading=u.aim=u.oldAim=side==0?90:-90;
            }
        }
        s.Reveal();
        for(int i=0;i<180;i++)s.Tick(Skirmish.Step);
        return s;
    }
    // Repeat the same alternating destinations at full strength. Retain
    // each unit's previous order for the next change of target, with no
    // clock ticks, casualties, camera or rendering in the timed interval.
    public static string Redirect(){
        var s=Prepare();
        var aims=new[]{new Vector2(63,-3),new Vector2(63,49),new Vector2(67,-49),
            new Vector2(63,12),new Vector2(76,-15)};
        var orders=new FieldOrder[aims.Length*2];
        for(int i=0;i<orders.Length;i++){
            int side=i%2;
            var ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive).Select(u=>u.id).ToArray();
            if(ids.Length!=143)throw new Exception("formation strength "+ids.Length);
            orders[i]=new FieldOrder{action=Directive.Attack,squad=ids,
                point=aims[i/2]*(side==0?1:-1),formation=Formation.Wedge};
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
        return FormattableString.Invariant($"PASS {elapsed.Count} redirects, 143 units, digest {digest}, mean {samples*scale/elapsed.Count:F3}ms median {elapsed[99]:F3}ms p95 {elapsed[189]:F3}ms slowest {elapsed[199]:F3}ms");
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
            int[] ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive).Select(u=>u.id).ToArray();
            var order=new FieldOrder{action=Directive.Attack,squad=ids,point=new Vector2(63,-3)*(side==0?1:-1)};
            long start=Stopwatch.GetTimestamp();
            if(!s.Execute(order,side))throw new Exception("order");
            double first=(Stopwatch.GetTimestamp()-start)*1000d/Stopwatch.Frequency;
            double all=Measure(()=>s.Execute(order,side));
            double berth=Measure(()=>arrange(order.point,Formation.Wedge,false,false,0));
            double launch=Measure(()=>dispatch(order,false,null));
            lines+=$"side {side}, {ids.Length} troops. First {first:F2}, avg {all:F2}ms. Berths {berth:F2}, dispatch {launch:F2}. ";
            foreach(var wing in group.GroupBy(u=>plan.GetValue(u.march))){
                lines+=wing.Count()+" via "+(wing.Key?.GetType().GetProperty("Destination",Instance)?.GetValue(wing.Key)??"none")+" ";
            }
            lines+="\n";
        }
        var path=new List<Vector2>(128);
        var from=new Vector2(-65,0);
        foreach(var end in new[]{new Vector2(65,0),new Vector2(80,60),new Vector2(60,-49),new Vector2(70,-66)}){
            var time=Measure(()=>s.grid.Path(from,end,path,5),50);
            lines+=$"{from}->{end} {path.Count} corners {time:F3}ms\n";
        }
        return lines;
    }
}
