using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Strait;

// Exercise both navigators after dynamic construction. A change to an
// unrelated coastline must not recall every unit or reset its turn.
public static class TideRoutes {
    static void Require(bool ok,string message){
        if(!ok)throw new Exception(message);
    }
    static Skirmish Empty(){
        var m=ReachTerrain.Tide;
        var plan=new BattlePlan(Operation.Frontier,Sector.Tide,Challenge.Regular,true)
            .WithLanding(m.hints[0],m.hints[4]);
        return new Skirmish(plan){phase=Phase.Running};
    }
    public static string Run(){
        var s=Empty();
        var home=s.layout.Base(0);
        var v=s.lanes;
        var g=s.grid;
        var map=s.layout.terrain;
        int sea=v.Revision,land=g.Revision;
        // Keep five points of clear dry ground. Start and end well beyond
        // the footprint of the station about to be built.
        Vector2 pad=Vector2.zero;
        for(int x=-17;x<=17&&pad==Vector2.zero;x++)
            for(int z=-17;z<=17;z++){
                var p=home+new Vector2(x,z);
                if(s.Invalid(Kind.Dynamo,p)!=null||g.Room(p)<6)continue;
                if(!g.Clear(p+Vector2.left*8,p+Vector2.right*8))continue;
                pad=p;break;
            }
        Require(pad!=Vector2.zero,"station plot");
        var active=s.Spawn(Kind.Lancer,0,pad+Vector2.left*8);
        var resting=s.Spawn(Kind.Rifle,0,s.grid.Spawn(s.layout.Point(2)));
        active.Go(pad+Vector2.right*8,true);
        resting.Go(s.layout.ore[6],true);
        foreach(var u in new[]{active,resting}){
            g.Path(u.pos,u.goal,u.path,1);
            Require(u.path.Count>0,"initial road");
            u.reroute=6;
        }
        var passage=resting.path.ToArray();
        var field=s.Sea.fields[8];
        var near=v.Nearest(field+Vector2.left*7);
        var far=v.Nearest(field+Vector2.right*7);
        var hull=s.Spawn(Kind.Cutter,0,near);
        var recon=s.Spawn(Kind.Torpedo,0,s.Sea.fields[1]);
        hull.Go(far);
        recon.Go(s.Sea.fields[0]);
        Require(v.Route(recon.pos,recon.goal,recon.path)&&v.Route(hull.pos,hull.goal,hull.path),"initial courses");
        var course=recon.path.ToArray();var crossing=hull.path.ToArray();
        Require(s.Place(Kind.Dynamo,pad,0),"power station "+s.message);
        Require(g.Revision==land+1&&v.Revision==sea,"wrong layer");
        Require(active.path.Count==0&&active.reroute==0,"blocked tank");
        Require(resting.path.SequenceEqual(passage)&&resting.reroute==6,"reset distant infantry");
        Require(recon.path.SequenceEqual(course)&&hull.path.SequenceEqual(crossing),"shore to sea leak");
        Require(s.Place(Kind.Derrick,field,0),"derrick "+s.message);
        Require(v.Revision==sea+1&&g.Revision==land+1,"sea to shore leak");
        Require(hull.path.Count==0&&recon.path.SequenceEqual(course),"affected vessel");
        Require(!v.Clear(near,far)&&resting.path.SequenceEqual(passage),"unrelated road");
        int steps=0;
        for(;steps<480&&((hull.pos-far).sqrMagnitude>1||(active.pos-(pad+Vector2.right*8)).sqrMagnitude>1);steps++)s.Tick(Skirmish.Step);
        Require(steps<480,"unresolved "+hull.pos+" "+active.pos);
        var oil=s.Platform(8);
        Require(oil!=null&&s.Salvage(oil)&&v.Clear(near,far)&&g.Revision==land+1,"reopen oil lane");
        var station=s.units.Single(u=>u.kind==Kind.Dynamo&&u.side==0);
        Require(s.Salvage(station),"recycle power station");
        Require(g.Clear(active.pos,pad)&&v.Revision==sea+2,"reopen road "+v.Revision+" vs "+(sea+2));
        return $"PASS dock and ground revisions independent, 2 blocked units detoured in {steps} ticks, 2 distant routes kept, 2 reopened";
    }
    public static string Banks(){
        var s=Empty();var m=s.layout.terrain;
        var rng=new System.Random(46219);
        var list=new List<Vector2>(60);
        int[] tolls=new int[11];
        Vector2 Point(int bank){
            while(true){
                var p=ReachTerrain.Position(m.Site(rng.Next(m.Count)));
                if(s.grid.Free(p)&&s.grid.Shore(p)==bank)return p;
            }
        }
        int total=0,empty=0;float longest=0;
        for(int a=1;a<=5;a++)for(int b=1;b<=5;b++){
            for(int i=0;i<64;i++){
                var from=Point(a);var to=Point(b);
                for(int j=1;j<=10;j++)tolls[j]=rng.Next(3)==0?62:0;
                var costs=i%3==1?null:tolls;
                int margin=i%2==0?6:2;
                s.grid.Path(from,to,list,margin,false,costs);
                var p=from;
                float length=0;
                for(int j=list.Count-1;j>=0;j--){
                    Require(s.grid.Clear(p,list[j]),"corner cut on "+a+" to "+b+" leg "+i+" "+p+" -> "+list[j]);
                    length+=Vector2.Distance(p,list[j]);p=list[j];
                }
                if(length==0)empty++;
                Require((p-to).sqrMagnitude<.1f,"unreachable bank "+a+" to "+b);
                longest=Math.Max(longest,length);total++;
            }
        }
        return $"PASS {total} paths 25 bank pairs, margins 2/6, varied crossing costs, zero-length {empty}, longest {longest:F1}m";
    }
}
