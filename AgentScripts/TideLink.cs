using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Strait;

// Both ends use the same message reader and simulation tick as LAN play.
// Only listen on the local machine. No sockets survive the test session.
public static class TideLink
{
    static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
    public static Task<string> Run()=>Play(Operation.Assault);
    public static Task<string> Oil()=>Play(Operation.OilRush);
    static async Task<string> Play(Operation rule){
        using var server=new DuelLink();
        using var client=new DuelLink();
        var chart=ReachTerrain.Tide;
        var plan=new BattlePlan(rule,Sector.Tide,Challenge.Regular,true,4)
            .WithLanding(chart.hints[0],chart.hints[4],Opening.Armour);
        server.Listen(plan,"127.0.0.1");Check(server.Busy,server.Problem);
        client.Join("127.0.0.1",server.Code);
        for(int i=0;i<160&&server.Busy&&(client.State!=DuelLink.Mode.Ready||server.State!=DuelLink.Mode.Ready);i++){
            server.Pump(null);client.Pump(null);await Task.Yield();
        }
        Check(server.State==DuelLink.Mode.Ready&&client.State==DuelLink.Mode.Ready,"room "+server.Problem+" "+client.Problem);
        Check(LandingCode.Write(client.Plan)==LandingCode.Write(plan)&&client.Plan.duel,"settings");
        server.Start();client.Start();
        var a=new Skirmish(server.Plan,null,0){phase=Phase.Running};
        var b=new Skirmish(client.Plan,null,1){phase=Phase.Running};
        var links=new[]{server,client};var peers=new[]{a,b};
        int[] delivered=new int[2],aboard=new int[2],orders=new int[2];
        int compares=0;string trace="";
        foreach(var g in peers){
            int side=g.player;
            var link=links[side];
            var ship=g.Closest(default,side,Kind.Cutter);
            var ferry=g.Closest(default,side,Kind.Ferry);
            var yard=g.Closest(default,side,Kind.Shipyard);
            var oil=g.Sea.fields.OrderBy(p=>(ship.pos-p).sqrMagnitude).First();
            Check(link.Queue(new FieldOrder{action=Directive.Prospect,squad=new[]{ship.id},point=oil}),"send prospect");
            Check(link.Queue(new FieldOrder{action=Directive.Buy,kind=Kind.Ferry,target=yard.id}),"send buy");
            Check(link.Queue(new FieldOrder{action=Directive.Buy,kind=Kind.Torpedo,target=yard.id}),"escort");
            var beach=g.Beachhead(g.layout.Base(side));
            Check(link.Queue(new FieldOrder{action=Directive.Unload,squad=new[]{ferry.id},point=beach.land}),"unload");
            Check(link.Queue(new FieldOrder{action=Directive.SiteRally,target=yard.id,point=yard.mooring.launch}),"local flag");
            // A foreign producer never changes teams.
            Check(link.Queue(new FieldOrder{action=Directive.Recycle,target=g.Closest(default,1-side,Kind.Shipyard).id}),"foreign producer");
        }
        for(int frame=0;frame<(plan.Oil?7800:4200)&&a.phase==Phase.Running;frame++){
            foreach(var s in peers){
                int side=s.player;
                if(frame%300==0){
                    var ship=s.units.Last(u=>u.side==side&&u.alive&&u.kind==Kind.Ferry);
                    trace+=$"\n{side} {frame/30}s {ship.pos} to {ship.goal} {ship.Load} sail={ship.Underway} land={ship.Landing} load={ship.Loading} charter={ship.HarbourOrder.Valid} d={ship.travel:F1}";
                }
                if(frame==3340){
                    var transport=s.units.Last(u=>u.side==side&&u.alive&&u.kind==Kind.Ferry);
                    Check(links[side].Queue(new FieldOrder{action=Directive.Charter,squad=new[]{transport.id},
                        point=ReachTerrain.Position(chart.hints[side==0?2:6])}),"charter");
                }
                if(frame==480){
                    var ship=s.units.Last(u=>u.alive&&u.side==side&&u.kind==Kind.Ferry);
                    var team=s.units.Where(u=>u.alive&&u.side==side&&u.kind.Infantry())
                        .OrderBy(u=>(u.pos-ship.pos).sqrMagnitude).Take(8).Select(u=>u.id).ToArray();
                    Check(links[side].Queue(new FieldOrder{action=Directive.Board,squad=team,target=ship.id}),"board");
                }
                if(frame%30==0){
                    var craft=s.units.Where(u=>u.alive&&u.side==side&&u.kind==Kind.Ferry).ToArray();
                    if(frame>500&&craft.Length>=2&&craft[1].Passengers>aboard[side])aboard[side]=craft[1].Passengers;
                    if(frame>500&&aboard[side]==8&&orders[side]==0){
                        var ids=s.units.Where(u=>u.side==side&&u.alive&&u.kind.Vessel()).Select(u=>u.id).ToArray();
                        var away=ReachTerrain.Position(chart.hints[side==0?2:6]);
                        Check(links[side].Queue(new FieldOrder{action=Directive.Unload,point=away,squad=ids}),"escort");
                        orders[side]=frame;
                    }
                    if(orders[side]>0&&craft.Length>=2&&craft[1].Passengers==0&&delivered[side]==0)delivered[side]=frame;
                }
            }
            server.Pump(a);server.Tick(a);client.Pump(b);
            Check(server.Playing&&client.Playing,"transport "+frame+" "+server.Problem+" "+client.Problem);
            if(frame%120==0){
                for(int j=0;j<8&&a.ticks!=b.ticks;j++){client.Pump(b);await Task.Yield();}
            }
            if(a.ticks==b.ticks&&frame%30==0){Check(DuelLink.Signature(a)==DuelLink.Signature(b),"state "+frame);compares++;}
            if(frame%45==0)await Task.Yield();
        }
        for(int i=0;i<64&&a.ticks!=b.ticks;i++){client.Pump(b);await Task.Yield();}
        Check(a.ticks==b.ticks&&DuelLink.Signature(a)==DuelLink.Signature(b),"final");
        var message=$"Tide LAN local {LandingCode.Write(plan)} {a.ticks} ticks {compares} checks, {a.completed}/{b.completed} produced, {a.offshoreIncome[0]}/{a.offshoreIncome[1]} petroleum, {aboard[0]}/{aboard[1]} embarked, unloaded at {delivered[0]}/{delivered[1]}, state {DuelLink.Signature(a)} {a.phase}/{b.phase} yards={a.Count(Kind.Shipyard,0,true)}/{b.Count(Kind.Shipyard,1,true)} batches={a.score[0]}/{b.score[1]} first={orders[0]}/{orders[1]}";
        foreach(var g in peers){
            int side=g.player;
            Check(g.Count(Kind.Shipyard)>=1&&g.completed==2&&g.offshoreIncome[side]>0&&delivered[side]>0,message+trace);
        }
        if(plan.Oil)Check(a.result==EndReason.Petroleum&&a.phase!=b.phase&&b.result==a.result,message);
        return message;
    }
}
