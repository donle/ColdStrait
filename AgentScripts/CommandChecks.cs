using System;
using System.Linq;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

// The same public command path is used by a player, the host and the replay.
public static class CommandChecks
{
    static void Expect(bool ok,string details){
        if(!ok)throw new Exception("Orders: "+details);
    }
    static Skirmish Open(int side=0,Sector land=Sector.Basin)=>new Skirmish(
        new BattlePlan(Operation.Control,land,Challenge.Regular,true),null,side){phase=Phase.Running};
    static void Advance(Skirmish s,int ticks){
        for(int i=0;i<ticks;i++)s.Tick(Skirmish.Step);
    }
    static bool Issue(Skirmish s,Troop u,Directive action,Vector2 at=default,bool append=false,int target=0)=>
        s.Execute(new FieldOrder{action=action,squad=new[]{u.id},target=target,point=at,append=append},s.player);

    static void Field(){
        var s=Open();
        // Leave one open training lane, all buildings and both production economies.
        foreach(var u in s.units)if(!u.building&&u.kind!=Kind.Mule)u.hp=0;
        Advance(s,2);
        var start=s.grid.Spawn(new Vector2(-5,-20));
        var b=s.grid.Spawn(new Vector2(5,-20));
        var c=s.grid.Spawn(new Vector2(0,-13));
        var scout=s.Spawn(Kind.Kite,0,start);
        Expect(Issue(s,scout,Directive.Patrol,b),"two point patrol");
        Expect(Issue(s,scout,Directive.Patrol,c,true),"patrol extension");
        int mask=0,changes=0;
        for(int i=0;i<720;i++){
            int last=scout.leg;
            Advance(s,1);
            if(scout.leg!=last){
                changes++;mask|=1<<last;
                Expect((scout.pos-scout.patrol[last]).sqrMagnitude<5,"missed stop "+last+" at "+scout.pos);
            }
        }
        Expect(mask==7&&changes>=6,"incomplete patrol circuit "+changes);
        Expect(Issue(s,scout,Directive.Move,b,true)&&scout.waypoints.Count==1&&!scout.Patrolling,"queued exit");
        Advance(s,300);
        Expect(!scout.directed&&(scout.pos-b).sqrMagnitude<3,"reached exit");
        Expect(Issue(s,scout,Directive.Move,start)&&Issue(s,scout,Directive.Patrol,c,true),"queued patrol");
        Expect(!scout.Patrolling&&scout.leg==-1,"patrol must wait for current order");
        Advance(s,120);
        Expect(scout.Patrolling&&scout.patrol[0]==start,"patrol starts at prior destination");
        Expect(Issue(s,scout,Directive.Hold),"hold");
        Vector2 anchored=scout.pos;
        var ally=s.Spawn(Kind.Rifle,0,anchored+new Vector2(.3f,.1f));
        var enemy=s.Spawn(Kind.Grenadier,1,anchored+Vector2.right*5);
        enemy.Hold();s.Reveal();
        Advance(s,45);
        Expect(scout.pos==anchored&&scout.alive&&scout.holding&&!scout.directed&&scout.patrol==null,"hold drift");
        Expect((ally.pos-scout.pos).sqrMagnitude>1&&enemy.hp<enemy.spec.hp,"return fire while holding");
        Expect(Issue(s,scout,Directive.Move,start)&&!scout.holding&&!scout.advance,"move releases hold");
        Expect(Issue(s,scout,Directive.Attack,b,true,enemy.id)&&scout.waypoints.Peek().enemy==enemy,"queued explicit target");
        for(int i=1;i<Troop.RouteLimit;i++)Expect(Issue(s,scout,Directive.Move,c,true),"append "+i);
        Expect(!Issue(s,scout,Directive.Move,b,true)&&scout.waypoints.Count==Troop.RouteLimit,"route limit");
        Expect(Issue(s,scout,Directive.Halt)&&!scout.directed&&!scout.holding&&scout.waypoints.Count==0,"stop");
        Expect(Issue(s,scout,Directive.Attack,c)&&scout.directed&&scout.advance,"attack move");
        var worker=s.units.First(u=>u.kind==Kind.Mule&&u.side==0);
        var point=worker.pos;
        int cargo=worker.ore;
        Expect(Issue(s,worker,Directive.Hold),"worker anchor");
        Advance(s,60);
        Expect(worker.holding&&worker.pos==point&&worker.ore==cargo,"worker suspended");
        Expect(Issue(s,worker,Directive.Halt)&&!worker.holding,"worker released");
        Expect(!Issue(s,enemy,Directive.Hold)&&!Issue(s,s.headquarters[1],Directive.Move,start),"orders need ownership");
    }

    static void Reinforce(int side,Sector sector){
        var s=Open(side,sector);
        var h=s.Closest(default,side,Kind.Barracks);
        var f=s.Closest(default,side,Kind.Foundry);
        var foreign=s.Closest(default,1-side,Kind.Foundry);
        bool Send(Directive action,Vector2 p=default,Troop u=null,Kind kind=default)=>
            s.Execute(new FieldOrder{action=action,point=p,target=u?.id??0,kind=kind},side);
        var common=s.grid.Spawn(new Vector2(4,-7));
        var foot=s.grid.Spawn(new Vector2(-6,4));
        var armour=s.grid.Spawn(new Vector2(9,7));
        Expect(Send(Directive.Rally,common)&&s.rally==common,"common flag");
        Expect(Send(Directive.Rally,foot,h)&&Send(Directive.Rally,armour,f),"branch flag");
        Expect(!Send(Directive.ClearRally,default,foreign)&&!Send(Directive.Rally,common,s.headquarters[side]),"invalid sites");
        Expect(!s.flags[1-side].HasValue&&!s.infantryFlag[1-side].HasValue&&!s.armourFlag[1-side].HasValue,"flag visibility");
        int first=s.units.Max(u=>u.id);
        Expect(Send(Directive.Buy,kind:Kind.Rifle)&&Send(Directive.Buy,kind:Kind.Lancer),"queue");
        Advance(s,280);
        var spawned=s.units.Where(u=>u.side==side&&u.id>first).ToArray();
        string where=sector+" side "+side;
        Expect(spawned.Length==2,"production count "+where);
        void Dispatch(Troop u,Kind expected,Troop site,Vector2 flag){
            Expect(u.kind==expected&&u.trainedBy==site&&s.DestinationFor(u)==flag,"wrong production flag "+where);
            // The free-start maps put these test flags on a narrow river bank.
            // A tank can occupy a neighbouring rank (3.76 x 5.55 m) to clear the
            // water's edge and other troops. The rally flag itself must not move.
            bool offset=s.plan.FreeStart&&!u.kind.Infantry();
            Expect(s.grid.Free(u.goal)&&(offset?Vector2.Distance(u.goal,flag)<=6.71f:u.goal==flag),
                $"reinforcement dispatch {where} {expected}, flag {flag}, slot {u.goal}");
        }
        Dispatch(spawned[0],Kind.Rifle,h,foot);
        Dispatch(spawned[1],Kind.Lancer,f,armour);
        Expect(Vector2.Distance(spawned[0].goal,spawned[1].goal)>2.3f,"overlapping reinforcements "+where);
        Expect(Send(Directive.ClearRally,default,h)&&s.RallyFor(Kind.Barracks)==common&&s.RallyFor(Kind.Foundry)==armour,"branch fallback");
        Expect(Send(Directive.Rally,foot)&&s.RallyFor(Kind.Foundry)==foot&&s.rally==foot,"global replacement");
        Expect(Send(Directive.ClearRally)&&s.rally==null&&s.RallyFor(Kind.Foundry)==null,"clear all");
        Expect(Send(Directive.Rally,armour,f)&&s.RallyFor(Kind.Barracks)==null,"armour only");
        Expect(s.Execute(new FieldOrder{action=Directive.Rally,point=common,append=true},side)
            &&s.RallyFor(Kind.Barracks)==common&&s.RallyFor(Kind.Foundry)==armour,"J preserves a separate armour route");
        Expect(Send(Directive.ClearRally)&&Send(Directive.Rally,foot,h),"infantry only");
        Expect(s.Execute(new FieldOrder{action=Directive.Rally,point=common,append=true},side)
            &&s.RallyFor(Kind.Foundry)==common&&s.RallyFor(Kind.Barracks)==foot,"J preserves an infantry route");
    }
    public static string Run(){
        Field();
        foreach(Sector sector in Enum.GetValues(typeof(Sector)))for(int side=0;side<2;side++)Reinforce(side,sector);
        return "PASS: free move, attack move, patrol loops and queued exit, hold under fire and traffic, worker release, route cap, queued target, stop, branch and shared flags, reinforcements on all six maps from both sides";
    }
}
