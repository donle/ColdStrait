using System;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Isolate placement, merging and search cost for a 143-strong force on each bank.
public static class ReachDispatch{
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic;
    const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic;
    public static string Run()=>Check(false);
    public static string Visits()=>Check(true);
    static string Check(bool sample){
        var t=ReachTerrain.Shared;
        var plan=new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,false,7).WithLanding(t.hints[0],t.hints[5]);
        var s=new Skirmish(plan){phase=Phase.Running};
        typeof(FieldBenchmark).GetMethod("AssembleReach",Static).Invoke(null,new object[]{s});
        var aim=(Func<Skirmish,int,int,Vector2>)typeof(FieldBenchmark).GetMethod("AimReach",Static).CreateDelegate(typeof(Func<Skirmish,int,int,Vector2>));
        var arrange=(Action<Vector2,Formation,bool,bool,ushort>)typeof(Skirmish).GetMethod("Arrange",Instance).CreateDelegate(typeof(Action<Vector2,Formation,bool,bool,ushort>),s);
        var dispatch=(Func<FieldOrder,bool,Troop,int>)typeof(Skirmish).GetMethod("Dispatch",Instance).CreateDelegate(typeof(Func<FieldOrder,bool,Troop,int>),s);
        var group=(List<Troop>)typeof(Skirmish).GetField("group",Instance).GetValue(s);
        var route=typeof(MarchSlot).GetField("route",Instance);
        var search=s.grid.GetType().GetField("search",Instance).GetValue(s.grid);
        var stamp=search.GetType().GetField("stamp",Instance);
        var sb=new StringBuilder();
        int calls=sample?1:7;
        var inspect=search.GetType().GetField("inspect",Instance);
        string Point(int id)=>(id%351-175)+","+(id/351-140);
        Action<int,int,int,int,int,int> record=(start,end,room,delay,n,cost)=>
            sb.AppendLine($"   {Point(start)}>{Point(end)} room{room} +{delay} visit={n} cost={cost}");
        for(int j=0;j<180;j++)s.Tick(Skirmish.Step);
        for(int i=0;i<(sample?10:20);i++){
            int side=i%2;
            var ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive).Select(u=>u.id).ToArray();
            var order=new FieldOrder{action=Directive.Attack,point=aim(s,i/2,side),squad=ids};
            if(sample)inspect.SetValue(search,record);
            s.Execute(order,side);
            if(sample)inspect.SetValue(search,null);
            long start=0,launch=0;
            int Read(string k)=>(int)typeof(Skirmish).GetField(k,Instance).GetValue(s);
            var old=Read("tightTests");var old2=Read("berthTests");var old3=Read("slotFailures");
            int before=(int)stamp.GetValue(search);
            for(int k=0;k<calls;k++){
                long t0=Stopwatch.GetTimestamp();
                arrange(order.point,Formation.Wedge,false,false,0);
                long t1=Stopwatch.GetTimestamp();
                dispatch(order,false,null);
                start+=t1-t0;launch+=Stopwatch.GetTimestamp()-t1;
            }
            int after=(int)stamp.GetValue(search);
            var sizes=group.GroupBy(u=>route.GetValue(u.march)).Select(g=>g.Count());
            double scale=1000.0/(Stopwatch.Frequency*calls);
            sb.AppendLine($"D{i+1} slots={start*scale:F3} routes={launch*scale:F3} calls={(after-before)/calls} tight={(Read("tightTests")-old)/calls} far={(Read("berthTests")-old2)/calls} fail={(Read("slotFailures")-old3)/calls} pieces={string.Join("/",sizes)}");
            for(int j=0;j<45;j++)s.Tick(Skirmish.Step);
        }
        return sb.ToString();
    }
}
