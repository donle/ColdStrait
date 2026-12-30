using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using Strait;

public static class TideChecks
{
    static void Check(bool condition,string reason){
        if(!condition)throw new Exception("Tide: "+reason);
    }
    static Skirmish New(int wings=0,int local=0,Operation mode=Operation.Assault){
        var p=new BattlePlan(mode,Sector.Tide,Challenge.Regular,true,wings);
        var g=new Skirmish(p,null,local);
        g.phase=Phase.Running;
        return g;
    }
    static Troop One(Skirmish g,Kind k,int side=0)=>g.units.Find(u=>u.kind==k&&u.alive&&u.side==side);
    static void Step(Skirmish g,int ticks){
        for(int i=0;i<ticks;i++){
            g.Tick(Skirmish.Step);
            foreach(var u in g.units){
                if(!u.alive||u.building)continue;
                if(u.kind.Vessel()){
                    if(!g.lanes.Free(u.pos))throw new Exception("grounded "+u.kind+u.pos+" at "+g.ticks);
                }else if(!g.grid.Free(u.pos))throw new Exception("land unit blocked "+u.kind+u.pos+" at "+g.ticks);
            }
        }
    }
    static bool Cmd(Skirmish g,Directive act,Troop u,Vector2 point,int target=0)=>g.Execute(new FieldOrder{
        action=act,point=point,squad=new[]{u.id},target=target},u.side);
    public static string Run(){
        var g=New(3);
        string code=LandingCode.Write(g.plan);
        var cutter=One(g,Kind.Cutter);
        var ship=One(g,Kind.Ferry);
        var dock=One(g,Kind.Shipyard);
        Check(g.structures[0]==6&&g.troops[0]==49,"strength "+g.structures[0]+"/"+g.troops[0]);
        Check(dock.mooring.Valid&&ship.Load==8&&ship.Passengers==6,"wrong embarkation");
        int[] troops=new int[ship.Passengers];
        for(int n=0;n<troops.Length;n++){
            var u=ship.Passenger(n);troops[n]=u.id;
            Check(!u.alive&&u.hp>0&&!u.visible&&g.Find(u.id)==null,"hidden unit "+u.id);
        }
        Check(g.Need(Kind.Monitor)!=null,"power gate");
        var aim=g.Sea.fields[1];
        Check(Cmd(g,Directive.Prospect,cutter,aim),"prospect");
        Check(g.Execute(new FieldOrder{action=Directive.SiteRally,target=dock.id,point=g.Sea.fields[2]},0),"dock rally");
        Check(g.Order(Kind.Torpedo,0,dock.id),"new hull");
        var beach=new Vector2(41,15);
        Check(Cmd(g,Directive.Unload,ship,beach),"release");
        int sailed=0,revenue=0,landed=0;
        for(int i=0;i<120;i++){
            Step(g,30);
            if(sailed==0&&One(g,Kind.Torpedo)!=null){
                var escort=One(g,Kind.Torpedo);
                Check(escort.trainedBy==dock&&escort.directed&&(escort.goal-g.Sea.fields[2]).magnitude<8,"rally lost");
                sailed=i+1;
            }
            if(revenue==0&&g.offshoreIncome[0]>0)revenue=i+1;
            if(landed==0&&ship.Passengers==0){landed=i+1;break;}
        }
        Check(landed!=0,"missing landing "+ship.pos+" goal "+ship.goal+" moving "+ship.directed+" left "+ship.Passengers);
        int zone=g.grid.Shore(beach);
        foreach(int i in troops){
            var grunt=g.Find(i);
            Check(grunt!=null&&grunt.hp>0&&g.grid.Shore(grunt.pos)==zone,"lost "+i+" "+grunt?.pos+" should be "+zone);
        }
        Check(g.Execute(new FieldOrder{action=Directive.Board,target=ship.id,squad=troops},0),"re-board");
        int load=0;
        for(int i=0;i<70;i++){
            Step(g,30);
            if(ship.Load==8){load=i+1;break;}
        }
        Check(ship.Load==8,"not reloaded "+ship.Load+" at "+ship.pos+" toward "+ship.goal);
        if(revenue==0){Step(g,900);if(g.offshoreIncome[0]>0)revenue=g.ticks/30;}
        Check(revenue>0,"no oil "+cutter.pos+" aim "+aim+" goal "+cutter.goal+" task "+cutter.OilOrder);
        Check(sailed>0,"no torpedo");
        return $"PASS {code} launched={sailed}s oil={revenue}s (+{g.offshoreIncome[0]}) landed={landed}s reboard={load}s soldiers/vehicle={ship.Passengers}/{ship.Load}";
    }
    public static string Dock(){
        var g=New(0,0,Operation.Frontier);
        var pier=g.layout.docks[0];
        Check(g.Count(Kind.Shipyard)==0&&!g.Order(Kind.Cutter),"shortcut");
        Check(!g.Place(Kind.Derrick,Vector2.zero)&&!g.Place(Kind.Shipyard,g.layout.Base(0)),"illegal site");
        int cash=g.funds[0];
        Check(g.Place(Kind.Shipyard,pier.sea),"dock construction "+g.message);
        Check(g.funds[0]==cash-Kind.Shipyard.Info().price,"payment");
        Check(!g.Place(Kind.Shipyard,pier.sea),"overlap");
        Step(g,280);
        Check(g.Order(Kind.Cutter),"patrol");
        Check(g.Order(Kind.Ferry),"ferry");
        Step(g,400);
        Check(g.Count(Kind.Ferry)==1&&g.Count(Kind.Cutter)==1,"launch");
        Vector2 pad=Vector2.zero;
        foreach(var p in g.Sea.ports){
            if(g.Invalid(Kind.Battery,p.sea)!=null)continue;
            pad=p.sea;break;
        }
        Check(pad!=Vector2.zero&&g.Place(Kind.Battery,pad),"battery");
        Step(g,220);
        Check(g.Count(Kind.Battery)==1&&!g.Low(),"power");
        var first=One(g,Kind.Shipyard);
        var route=g.grid.Shore(first.mooring.land);
        int linked=0;
        for(int x=-175;x<=175;x++)for(int z=-140;z<=140;z++){
            var p=new Vector2(x,z);
            if((p-g.layout.Base(0)).sqrMagnitude<35*35||(p-pier.sea).sqrMagnitude>26*26)continue;
            if(g.Invalid(Kind.Barracks,p)!=null)continue;
            Check(g.grid.Shore(p)==route,"cross-shore supply");
            linked++;
        }
        return "PASS dock, battery, production, +"+linked+" shore pads";
    }
    public static string Trace(){
        var g=New(0,0,Operation.Frontier);
        var gate=g.layout.terrain.gates[9];
        var sea=g.lanes;
        var a=sea.Nearest(gate.centre-gate.Right*(gate.width*.5f+7));
        var b=sea.Nearest(gate.centre+gate.Right*(gate.width*.5f+7));
        var ship=g.Spawn(Kind.Cutter,0,a);
        var log=new StringBuilder();
        foreach(var end in new[]{b,a}){
            Cmd(g,Directive.Move,ship,end);
            log.AppendLine("course "+ship.goal);
            int t0=g.ticks;
            while(ship.directed&&g.ticks<t0+335){
                Step(g,1);
                if((ship.pos-end).magnitude>6)continue;
                if((g.ticks-t0)%10==0||!ship.directed){
                    var next=ship.path.Count>0?ship.path[ship.path.Count-1]:end;
                    log.AppendLine($"{g.ticks} {ship.pos:F3} {ship.heading:0.0} speed {ship.motion:0.00} next {next} path={ship.path.Count} clear={sea.Clear(ship.pos,next)}/{sea.Clear(ship.pos,end)}");
                }
            }
        }
        return log.ToString();
    }
    public static string Bridge(){
        var g=New(0,0,Operation.Frontier);
        var t=g.layout.terrain;
        var log=new StringBuilder();
        int total=0;
        foreach(var gate in t.gates){
            if(gate.width<=0)continue;
            var sea=g.lanes;
            var a=sea.Nearest(gate.centre-gate.Right*(gate.width*.5f+7));
            var b=sea.Nearest(gate.centre+gate.Right*(gate.width*.5f+7));
            var ship=g.Spawn(Kind.Cutter,0,a);
            var on=g.Spawn(Kind.Lancer,0,gate.centre);on.Hold();
            int arrived=0;
            foreach(var end in new[]{b,a}){
                Cmd(g,Directive.Move,ship,end);
                int t0=g.ticks;
                while(ship.directed&&g.ticks<t0+480)Step(g,1);
                Check((ship.pos-end).sqrMagnitude<2,"failed crossing "+gate.centre+" "+ship.pos+" <> "+end);
                Check((on.pos-gate.centre).sqrMagnitude<1,"surface pushed");
                arrived++;total++;
            }
            log.Append(gate.centre+" ");
            ship.hp=on.hp=0;Step(g,2);
        }
        return "PASS bridge crossings with parked tanks "+total+" "+log;
    }
}
