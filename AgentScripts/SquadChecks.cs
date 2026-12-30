using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Strait;

// Edit mode. Flooding an order with duplicate IDs or stale membership
// must not change the layout of a later move, escort or queued leg.
public static class SquadChecks
{
    static void Need(bool ok,string msg){if(!ok)throw new Exception("Roster: "+msg);}
    public static string Run(){
        var plan=new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,7);
        var a=new Skirmish(plan){phase=Phase.Running};
        var b=new Skirmish(plan){phase=Phase.Running};
        var army=a.units.Where(u=>u.side==0&&u.alive&&u.weapon&&!u.building).ToArray();
        Need(army.Length==80,"strength");
        int[] excluded=army.Where((u,i)=>i%9==0).Select(u=>u.id).ToArray();
        int lookups=0,frames=0,accepted=0;
        void TestIds(Skirmish s){
            int previous=0;
            foreach(var u in s.units){
                Need(u.id>previous,"ID order");
                previous=u.id;
            }
            for(int i=-2;i<=previous+2;i++){
                Need(s.Find(i)==s.units.FirstOrDefault(u=>u.id==i&&u.alive),"unit "+i);
                lookups++;
            }
        }
        void Step(int count){
            for(int i=0;i<count;i++){
                a.Tick(Skirmish.Step);b.Tick(Skirmish.Step);frames++;
                Need(DuelLink.Signature(a)==DuelLink.Signature(b),"tick "+frames);
            }
        }
        foreach(var game in new[]{a,b}){
            foreach(var id in excluded)game.Find(id).hp=0;
            TestIds(game);
        }
        Step(2);
        foreach(var game in new[]{a,b}){
            TestIds(game);
            for(int i=0;i<5;i++)game.Spawn(Kind.Kite,0,game.grid.Spawn(new Vector2(-60,42+i*4)));
            TestIds(game);
        }
        var preview=(Action<Vector2,Formation,List<Vector2>,bool,ushort>)Delegate.CreateDelegate(
            typeof(Action<Vector2,Formation,List<Vector2>,bool,ushort>),b,
            typeof(Skirmish).GetMethod("ShowFormation",BindingFlags.Instance|BindingFlags.NonPublic));
        var slots=new List<Vector2>();
        int[] ids=a.units.Where(u=>u.alive&&u.side==0&&u.weapon&&!u.building).OrderByDescending(u=>u.pos.y)
            .ThenBy(u=>u.id).Select(u=>u.id).ToArray();
        int[] foreign=a.units.Where(u=>u.side==1&&!u.building).Take(12).Select(u=>u.id).ToArray();
        foreach(var s in new[]{a,b})
            Need(!s.Execute(new FieldOrder{action=Directive.Move,point=new Vector2(-20,-38),
                squad=foreign.Concat(excluded).ToArray()},0),"foreign order");
        void Issue(Directive action,int[] selected,Vector2 p,Formation shape,bool append=false){
            var command=new FieldOrder{action=action,point=p,formation=shape,append=append,squad=selected};
            Need(a.Execute(command,0),"original "+action);
            foreach(var u in b.units)u.selected=!u.building&&u.side==0&&(u.id+frames)%3==0;
            preview(-p,Formation.Line,slots,!append,168);
            var dirty=foreign.Concat(selected.Take(2)).Concat(excluded).Concat(selected)
                .Concat(selected.Reverse().Take(20)).Concat(new[]{a.headquarters[0].id,int.MaxValue,0}).ToList();
            if(action==Directive.Expand)
                dirty.Insert(1,a.units.First(u=>u.side==0&&u.kind==Kind.Mule).id);
            command.squad=dirty.ToArray();
            Need(b.Execute(command,0),"augmented "+action);
            Need(DuelLink.Signature(a)==DuelLink.Signature(b),"dispatch "+action);
            accepted++;
        }
        Issue(Directive.Move,ids,new Vector2(73,0),Formation.Wedge);
        Step(415);
        foreach(var s in new[]{a,b}){
            for(int z=-2;z<=2;z++)s.Spawn(Kind.Dynamo,0,new Vector2(32,z*6));
            s.Refresh();
        }
        Step(90);
        Issue(Directive.Move,ids,new Vector2(-60,47),Formation.Line);
        Issue(Directive.Move,ids,new Vector2(-83,-40),Formation.Column,true);
        Step(70);
        Issue(Directive.Hold,ids.Take(13).ToArray(),default,Formation.Line);
        Issue(Directive.Expand,ids.Skip(13).Take(10).ToArray(),a.layout.ore[6],Formation.Column);
        Issue(Directive.Attack,ids.Skip(23).ToArray(),new Vector2(0,48),Formation.Wedge);
        Step(720);TestIds(a);TestIds(b);
        return $"PASS {lookups} ordered ID matches, {accepted} filtered squads, {frames} equal ticks, signature {DuelLink.Signature(a)}";
    }
}
