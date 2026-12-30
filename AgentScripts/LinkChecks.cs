using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Strait;

// Uses loopback only. No port is exposed on an external network during this test.
public static class LinkChecks
{
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
    public static Task<string> Run()=>Compare(false);
    public static Task<string> Delta()=>Compare(true);
    public static Task<string> Reach()=>Compare(true,true);
    static async Task<string> Compare(bool wide,bool reach=false){
        using var server=new DuelLink();
        using var client=new DuelLink();
        var plan=new BattlePlan(Operation.Control,wide?Sector.Delta:Sector.Glacier,Challenge.Regular,true,wide?7:0);
        if(reach){
            var terrain=ReachTerrain.Shared;
            plan=new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7).WithLanding(
                terrain.Nearest(new Vector2(98,78)),terrain.Nearest(new Vector2(-32,-93)),Opening.Industry);
        }
        int Deposit(int owner)=>reach?owner==0?7:11:owner+2;
        async Task Start(bool wrong=false){
            server.Listen(plan,"127.0.0.1");Check(server.Busy,server.Problem);
            client.Join("127.0.0.1",wrong?server.Code==111111?222222:111111:server.Code);
            for(int i=0;i<120&&server.Busy&&(client.State!=DuelLink.Mode.Ready||server.State!=DuelLink.Mode.Ready);i++){
                server.Pump(null);client.Pump(null);await Task.Yield();
            }
            if(wrong){Check(!server.Busy,"wrong code accepted");client.Close();return;}
            Check(server.State==DuelLink.Mode.Ready&&client.State==DuelLink.Mode.Ready,"handshake failed "+server.Problem+" "+client.Problem);
            Check(client.Plan.mode==plan.mode&&client.Plan.sector==plan.sector&&client.Plan.extraGroups==plan.extraGroups,"settings mismatch");
            Check(client.Plan.landingA==plan.landingA&&client.Plan.landingB==plan.landingB&&client.Plan.opening==plan.opening,"force or release site mismatch");
            server.Start();client.Start();
        }
        await Start(true);await Start();
        var a=new Skirmish(server.Plan,null,0){phase=Phase.Running};
        var b=new Skirmish(client.Plan,null,1){phase=Phase.Running};
        Check(a.headquarters[0].visible&&!b.headquarters[0].visible,"independent visibility");
        foreach(var s in new[]{a,b}){
            var link=s==a?server:client;
            var list=s.units.Where(u=>u.side==s.player&&u.weapon&&!u.building).Select(u=>u.id).ToArray();
            int dir=s.player==0?-1:1;
            var factory=s.Closest(default,s.player,Kind.Foundry);
            link.Queue(new FieldOrder{action=Directive.Rally,point=new Vector2(13,7)*dir,target=factory.id});
            link.Queue(new FieldOrder{action=Directive.Rally,point=new Vector2(16,10)*dir,append=true});
            link.Queue(new FieldOrder{action=Directive.Hold,squad=new[]{list[0]}});
            link.Queue(new FieldOrder{action=Directive.Patrol,squad=new[]{list[1]},point=reach?s.layout.Base(s.player)+Vector2.up*14:new Vector2(20,4)*dir});
            link.Queue(new FieldOrder{action=Directive.Patrol,squad=new[]{list[1]},point=reach?s.layout.Base(s.player)+Vector2.right*15:new Vector2(23,15)*dir,append=true});
            if(wide){
                Check(list.Length==(reach?78:80),"deployment");
                if(reach){
                    var pad=ReachTerrain.Position(ReachTerrain.Shared.hints[s.player==0?2:1]);
                    Check(link.Queue(new FieldOrder{action=Directive.SiteRally,target=factory.id,point=pad}),"local flag");
                    Check(s.CampError(pad)==null,"camp "+s.CampError(pad));
                    Check(link.Queue(new FieldOrder{action=Directive.Establish,point=pad,squad=list.Skip(20).Take(6).ToArray()}),"relay");
                }
                Check(link.Queue(new FieldOrder{action=Directive.Expand,point=s.layout.ore[Deposit(s.player)],squad=list.Skip(2).Take(8).ToArray()}),"ore");
                Check(link.Queue(new FieldOrder{action=Directive.Move,point=new Vector2(55,14)*dir,squad=list.Skip(10).Take(10).ToArray(),
                    direction=(ushort)(dir<0?91:271),formation=Formation.Line}),"direction");
            }
            link.Queue(new FieldOrder{action=Directive.Attack,squad=list.Skip(reach?26:wide?20:2).ToArray(),point=default});
            link.Queue(new FieldOrder{action=Directive.Buy,kind=Kind.Lancer});
            link.Queue(new FieldOrder{action=Directive.Scan,point=default});
        }
        client.Queue(new FieldOrder{action=Directive.Recycle,target=a.Closest(default,0,Kind.Foundry).id});
        var record=new System.Text.StringBuilder();
        int frames=reach?2400:wide?1500:900;
        for(int i=0;i<frames;i++){
            server.Pump(a);server.Tick(a);client.Pump(b);
            Check(server.Playing&&client.Playing,"dropped "+i+" "+server.Problem+" "+client.Problem);
            if(reach&&(i%150==0||i+1==frames)){
                record.AppendLine($"t={i+1} relays={a.Count(Kind.Relay,0,true)}/{a.Count(Kind.Relay,1,true)} ready={a.Count(Kind.Relay,0)}/{a.Count(Kind.Relay,1)}");
                foreach(var camp in a.outposts){
                    record.AppendLine($"  camp {camp.side} {camp.pad} waiting={camp.waiting} contested={camp.contested}");
                    foreach(var u in a.units)if(u.escort==camp||(u.pos-camp.pad).sqrMagnitude<8*8)
                        record.AppendLine($"  {u.kind} {u.id} at {u.pos} to {u.goal} going={u.directed} escort={u.escort==camp} last={u.LastStop}");
                }
                if(i+1==frames)System.IO.File.WriteAllText("Logs/ReachNetwork.txt",record.ToString());
            }
            if(i==12&&reach)Check(a.outposts.Count==2,"pending outposts");
            if(i==30&&wide){
                for(int side=0;side<2;side++){
                    int count=a.units.Count(u=>u.side==side&&u.march!=null&&u.march.facing.x*(side==0?1:-1)>.99999f);
                    Check(count>=10,"front lost on side "+side+" / "+count);
                }
            }
            if(i%45==0)await Task.Yield();
        }
        for(int i=0;i<32&&a.ticks!=b.ticks;i++){client.Pump(b);await Task.Yield();}
        Check(b.ticks==a.ticks&&DuelLink.Signature(a)==DuelLink.Signature(b),"tick mismatch "+a.ticks+"/"+b.ticks);
        Check(a.Count(Kind.Foundry)==1&&b.completed==1&&a.completed==1,"production or ownership failed");
        foreach(var s in new[]{a,b}){
            var member=s.units.First(x=>x.side==s.player&&(reach?x.weapon&&!x.building:wide?x.kind==Kind.Kite:x.kind==Kind.Lancer));
            if(wide)Check(s.Refinery(Deposit(s.player))?.constructing==false&&s.Workers(s.player,Deposit(s.player))>=1,"mine not linked "+s.player);
            if(reach)Check(s.Count(Kind.Relay)>0&&s.outposts.Count==0,"outpost unreachable "+s.player);
            if(reach)Check(s.Closest(default,s.player,Kind.Foundry).localFlag==ReachTerrain.Position(ReachTerrain.Shared.hints[s.player==0?2:1]),"local rally lost");
            Check(s.rally.HasValue&&s.armourFlag[s.player].HasValue&&s.RallyFor(Kind.Foundry)!=s.rally,"flags not replicated");
            Check(member.holding&&s.units.Any(x=>x.side==s.player&&x.Patrolling&&x.patrol.Count==3),$"hold/patrol dropped side={s.player} hold={member.holding} patrol={s.units.Count(u=>u.side==s.player&&u.Patrolling)}");
        }
        client.Queue(new FieldOrder{action=Directive.Withdraw});
        for(int i=0;i<60&&b.phase==Phase.Running;i++){
            server.Pump(a);server.Tick(a);client.Pump(b);await Task.Yield();
        }
        Check(a.phase==Phase.Victory&&b.phase==Phase.Defeat,"end states "+a.phase+" "+b.phase);
        client.Close();server.Close();await Start();client.Close();
        for(int i=0;i<60&&server.Playing;i++){server.Pump(a);await Task.Yield();}
        Check(server.State==DuelLink.Mode.Dropped,"lost client");
        return "PASS • rejected bad code, joined, both production queues, branch rally, hold, patrol extension, owner isolation, combat, visibility, "+frames+" matching ticks, withdrawal and disconnect"+(reach?", two hand-picked bases, industrial opening, 156 troops, 2 mines, 2 outposts, 2 independent flags":wide?", two 80-unit wings, directed lines and two expansions":"");
    }
}
