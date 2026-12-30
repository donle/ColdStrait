using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using Strait;

public sealed class ForceCost
{
    readonly int[] serial=new int[2];
    int reinforcements;
    readonly Kind[] force={Kind.Rifle,Kind.Kite,Kind.Lancer,Kind.Grenadier,Kind.Lancer,Kind.Kite,Kind.Volley};
    readonly Skirmish match=new(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7)){phase=Phase.Running};
        void Reinforce(bool opening){
            var s=match;
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                if(opening){
                    var wing=new int[10];int platoon=0,n=0;
                    foreach(var u in s.units){
                        if(u.side!=side||!u.weapon||u.building)continue;
                        wing[n++]=u.id;
                        if(n!=10)continue;
                        s.Execute(new FieldOrder{action=Directive.Attack,squad=wing,
                            point=new Vector2(-6*dir,(platoon%3-1)*47+platoon/3*3)},side);
                        n=0;platoon++;
                    }
                }
                int attempts=0;
                while(s.troops[side]<s.ArmyLimit&&attempts++<250){
                    // Keep the island and both approaches in play. Stagger
                    // spawns and keep adjacent chassis apart at introduction.
                    int j=serial[side]++;
                    float z=(j*7%31-15)*4.28f;
                    var p=new Vector2(8+(j/31%3)*6,z)*dir;
                    if(s.grid.Room(p)<2||s.Closest(p,side,null,2)!=null||s.Closest(p,1-side,null,2)!=null)continue;
                    var t=s.Spawn(force[(reinforcements/2)%force.Length],side,p);
                    t.heading=t.aim=t.oldAim=t.oldHeading=-dir*90;
                    t.Go(new Vector2(-7*dir,p.y*.83f),true);
                    reinforcements++;
                }
            }
            if(opening){s.Reveal();}
        }

    T Act<T>(string name) where T:Delegate=>(T)Delegate.CreateDelegate(typeof(T),match,typeof(Skirmish).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic));
    public static string Run()=>new ForceCost().Profile(true);
    public static string Compare()=>new ForceCost().Profile(false);
    string Profile(bool sample){
        Reinforce(true);
        var times=new List<double>();
        var watch=Stopwatch.StartNew();
        var hashes=new List<int>();
        var peaks=new List<(int frame,double time)>();
        double before=watch.Elapsed.TotalMilliseconds;
        for(int j=0;j<900;j++){
            Reinforce(false);
            if(j==210)match.Execute(new FieldOrder{action=Directive.Scan,point=Vector2.zero},0);
            double t=watch.Elapsed.TotalMilliseconds;
            match.Tick(Skirmish.Step);
            var cost=watch.Elapsed.TotalMilliseconds-t;
            times.Add(cost);peaks.Add((j,cost));
            if(j%150==149)hashes.Add(DuelLink.Signature(match));
        }
        double all=watch.Elapsed.TotalMilliseconds-before;
        times.Sort();
        var text=$"spawn {reinforcements} total {all:F0}ms. Tick avg {times.Average():F3} p50 {times[450]:F2} p95 {times[855]:F2} p99 {times[891]:F2} max {times[899]:F2}. Hash [{string.Join(",",hashes)}].\n";
        text+="Worst ticks: "+string.Join(" ",peaks.OrderByDescending(p=>p.time).Take(8).Select(p=>p.frame+"@"+p.time.ToString("F1")))+"\n";
        if(!sample)return text;
        void Cost(string name,Action active,int total=70){
            active();
            long t=watch.ElapsedTicks;
            for(int i=0;i<total;i++)active();
            text+=name+" "+((watch.ElapsedTicks-t)*1000d/(total*Stopwatch.Frequency)).ToString("F4")+"ms ";
        }
        var target=Act<Func<Troop,Troop>>("Target");
        var traffic=Act<Action>("Traffic");
        var separate=Act<Action<float>>("Separate");
        var revise=Act<Action>("ReviseRanks");
        var weapons=match.units.Where(u=>u.weapon).ToArray();
        Cost("traffic",traffic);
        Cost("reveal",match.Reveal);
        Cost("target",()=>{foreach(var u in weapons)target(u);});
        Cost("revise",revise);
        Cost("separate",()=>separate(Skirmish.Step));
        Cost("refresh",match.Refresh,20);
        return text;
    }
}
