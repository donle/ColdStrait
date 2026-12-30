using System;
using System.Linq;
using UnityEngine;
using Strait;

public static class TideTactics
{
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
    static Skirmish Start(bool empty=false){
        var map=ReachTerrain.Tide;
        var plan=new BattlePlan(empty?Operation.Frontier:Operation.Assault,Sector.Tide,Challenge.Regular,true,4)
            .WithLanding(map.hints[0],map.hints[4]);
        return new Skirmish(plan){phase=Phase.Running};
    }
    static void Go(Skirmish s,int frames){
        for(int i=0;i<frames;i++){
            s.Tick(Skirmish.Step);
            foreach(var u in s.units){
                if(u.aboard!=null){
                    Check(u.hp>0&&!u.alive&&u.aboard.alive&&!u.visible,"inconsistent passenger");
                    continue;
                }
                if(u.alive&&u.kind.Vessel()&&!s.lanes.Free(u.pos))throw new Exception("stranded "+u.pos);
            }
        }
    }
    static bool Send(Skirmish s,Directive action,Vector2 p,params Troop[] group)=>s.Execute(new FieldOrder{
        action=action,point=p,squad=group.Select(u=>u.id).ToArray(),formation=Formation.Line},0);
    public static string Run(){
        var s=Start();
        var yard=s.Closest(default,0,Kind.Shipyard);
        for(int i=0;i<3;i++)Check(s.Order(i==1?Kind.Torpedo:Kind.Cutter,0,yard.id),"buy");
        Go(s,30*17);
        var fleet=s.units.Where(x=>x.kind.Vessel()&&x.side==0&&x.alive).ToArray();
        Check(fleet.Length==5,"launch count "+fleet.Length);
        var boat=fleet.First(u=>u.kind==Kind.Ferry);
        var oil=s.Sea.fields[8];
        Check(Send(s,Directive.Prospect,oil,fleet),"oil");
        var tender=fleet.Single(u=>u.OilOrder==8);
        Check(tender!=boat&&fleet.All(u=>u.directed),"oil convoy");
        Check(fleet.All(u=>u==tender||(u.goal-tender.goal).sqrMagnitude>20),"reserved berth");
        Go(s,30*68);
        Check(s.offshoreIncome[0]>0,"fields offline "+tender.pos+" "+s.message);
        var rig=s.Platform(8);
        Check(rig!=null&&rig.side==0&&!rig.constructing,"platform");
        int income=s.offshoreIncome[0];
        Go(s,300);Check(s.offshoreIncome[0]==income+2*Skirmish.OilYield,"ten seconds");
        var landing=ReachTerrain.Position(s.plan.Chart.hints[2]);
        Check(Send(s,Directive.Unload,landing,fleet),"beach");
        Check(boat.Landing&&fleet.All(u=>u.directed),"escort deployment");
        Check(fleet.All(u=>u==boat||(u.goal-boat.goal).sqrMagnitude>20),"slip clearance");
        Go(s,30*90);
        Check(boat.Load==0,"failed landing "+boat.pos+" "+boat.goal+" "+s.message);
        var site=s.ExpeditionPort(landing);
        Check(site.Valid&&site.coast==s.grid.Shore(landing)&&(site.sea-yard.pos).sqrMagnitude>2500,"overseas pier "+boat.pos);
        Check(Send(s,Directive.Charter,landing,fleet)&&boat.HarbourOrder.Valid,"chart voyage");
        for(int t=0;t<75&&s.Count(Kind.Shipyard)<2;t++)Go(s,30);
        Check(s.Count(Kind.Shipyard)==2,"overseas yard");
        Vector2 pad=default;
        for(int x=-26;x<=26&&pad==default;x++)for(int y=-26;y<=26;y++){
            var p=site.sea+new Vector2(x,y);
            if(s.Invalid(Kind.Barracks,p)==null&&s.grid.Shore(p)==site.coast){pad=p;break;}
        }
        Check(pad!=default&&s.Place(Kind.Barracks,pad),"supply line");
        Go(s,170);
        var camp=s.Closest(pad,0,Kind.Barracks);
        Check(camp!=null&&(camp.pos-pad).sqrMagnitude<1&&s.Order(Kind.Rifle,0,camp.id),"overseas troops");
        Go(s,200);Check(s.units.Any(u=>u.trainedBy==camp&&u.alive),"inland production");
        Check(s.Salvage(s.Closest(default,0,Kind.Dynamo))&&s.Low(),"power");
        int dry=s.offshoreIncome[0];Go(s,300);Check(s.offshoreIncome[0]==dry,"offline payout");
        return $"PASS 5-ship screen, {tender.kind} opened 09, +180/10s powered, +0/10s low power, 6 landed, pier {site.sea} barracks {pad} trained";
    }
    public static string Charter(){
        var s=Start();
        var fleet=s.units.Where(u=>u.kind.Vessel()&&u.side==0).ToArray();
        var ferry=fleet.Single(u=>u.kind==Kind.Ferry);
        var ids=Enumerable.Range(0,ferry.Passengers).Select(j=>ferry.Passenger(j).id).ToArray();
        int funds=s.funds[0];
        var landing=ReachTerrain.Position(s.plan.Chart.hints[2]);
        var pier=s.ExpeditionPort(landing);
        Check(pier.Valid,"survey");
        Check(!Send(s,Directive.Charter,landing,fleet.Single(u=>u!=ferry)),"non-ferry");
        Check(Send(s,Directive.Charter,landing,fleet)&&ferry.HarbourOrder.Valid,"plan");
        Check(funds==s.funds[0]&&Send(s,Directive.Halt,default,fleet)&&!ferry.HarbourOrder.Valid&&funds==s.funds[0],"cancel");
        Check(Send(s,Directive.Charter,landing,fleet),"start again");
        Check((ferry.HarbourOrder.sea-pier.sea).sqrMagnitude<.01f,"preview mismatch");
        int time=0;
        while((ferry.Load>0||s.Count(Kind.Shipyard)!=2)&&time<160){time++;Go(s,30);}
        Check(ferry.Load==0&&s.Count(Kind.Shipyard)==2,"remote construction "+time+" "+ferry.pos+" "+ferry.goal+" "+s.message);
        var yard=s.Closest(pier.sea,0,Kind.Shipyard);
        Check((yard.pos-pier.sea).sqrMagnitude<.1f&&ids.All(id=>s.Find(id)!=null&&s.grid.Shore(s.Find(id).pos)==pier.coast),"wrong coast");
        Check(s.Order(Kind.Torpedo,0,yard.id),"navy");Go(s,200);
        Check(s.units.Any(u=>u.trainedBy==yard&&u.kind==Kind.Torpedo&&s.lanes.Free(u.pos)),"failed to launch");
        return $"PASS cancelled, resumed, {time}s 6 delivered, base and fleet at {yard.pos} bank {pier.coast}";
    }
    public static string Convoy()=>Wave(false);
    public static string Wing()=>Wave(true);
    static string Wave(bool batch){
        var s=Start();
        var site=s.Closest(default,0,Kind.Shipyard);
        for(int i=0;i<3;i++)Check(s.Order(Kind.Ferry,0,site.id),"order");
        Go(s,30*23);
        var fleet=s.units.Where(u=>u.kind==Kind.Ferry&&u.side==0).ToArray();
        Check(fleet.Length==4,"4 carriers");
        var infantry=s.units.Where(u=>u.side==0&&u.alive&&u.kind.Infantry()).ToArray();
        var fighters=batch?infantry.Take(6).Concat(s.units.Where(u=>u.side==0&&u.alive&&u.kind.Seats()==3).Take(6)).Select(u=>u.id).ToArray():
            infantry.Take(24).Select(u=>u.id).ToArray();
        if(batch){
            var reserve=s.Spawn(Kind.Ferry,0,s.Sea.fields[0]);
            reserve.Hold();s.Refresh();
            Check(fighters.Length==12&&s.Execute(new FieldOrder{action=Directive.BoardFleet,target=fleet[1].id,squad=fighters},0),"batch");
            Check(fleet.Skip(1).All(u=>u.Loading)&&!reserve.Loading&&reserve.holding,"used reserve");
            Check(s.message.Contains("24"),s.message);
        }
        else for(int i=1;i<4;i++){
            Check(s.Execute(new FieldOrder{action=Directive.Board,target=fleet[i].id,squad=fighters.Skip((i-1)*8).Take(8).ToArray()},0),"board");
        }
        int wait=0;
        while(wait<125&&!fleet.All(u=>u.Load==8)){Go(s,30);wait++;}
        Check(fleet.All(u=>u.Load==8),"loading "+string.Join("/",fleet.Select(u=>u.Load+" "+u.pos+"->"+u.goal)));
        var target=ReachTerrain.Position(s.plan.Chart.hints[2]);
        Check(Send(s,Directive.Unload,target,fleet),"landing");
        float nearest=100;
        foreach(var a in fleet)foreach(var b in fleet)if(a!=b)nearest=Math.Min(nearest,(a.goal-b.goal).magnitude);
        Check(nearest>=6,"beach occupied "+nearest);
        int unload=0;
        while(unload<155&&fleet.Any(u=>u.Load!=0)){Go(s,30);unload++;}
        Check(fleet.All(u=>u.Load==0),"delivery "+string.Join("/",fleet.Select(u=>u.Load+" "+u.pos+"->"+u.goal)));
        Check(fighters.All(id=>s.Find(id)!=null&&s.grid.Shore(s.Find(id).pos)==s.grid.Shore(target)),"transport wrong bank");
        return $"PASS batch={batch}, 4 ferry landings, 32 berths {fighters.Length+6} troops. Embark {wait}s, delivery {unload}s, nearest objective {nearest:F1}";
    }
    public static string Weapons(){
        var s=Start(true);
        var field=s.Sea.fields[8];
        var gun=s.Spawn(Kind.Torpedo,0,field);
        var other=s.Spawn(Kind.Rifle,1,s.grid.Spawn(field+new Vector2(5,-4)));
        var clock=0;
        s.Refresh();
        Go(s,140);Check(other.hp==other.spec.hp&&s.shots.All(t=>t.source!=gun),"torpedo hit land");
        var enemy=s.Spawn(Kind.Ferry,1,s.lanes.Nearest(field+new Vector2(8,2)));
        s.Refresh();
        while(enemy.alive&&clock<420){Go(s,15);clock+=15;}
        Check(!enemy.alive&&gun.kills==1&&other.hp==other.spec.hp,"surface warfare "+enemy.hp+" "+clock);
        var monitor=s.Spawn(Kind.Monitor,0,s.lanes.Nearest(other.pos));
        s.Refresh();Go(s,135);Check(!other.alive&&monitor.kills==1,"shore suppression "+monitor.pos+" "+other.pos);
        return $"PASS torpedoes ignored shore. Ferry neutralized at {clock/30f}s. Monitor hit infantry.";
    }
}
