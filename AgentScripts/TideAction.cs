using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// An active side against the actual AI. The only changes after ordinary
// setup are accepted orders and fixed ticks. No overlays or stat changes.
public static class TideAction{
    static string Battle(Operation mode,int a,int b,Opening force,int wings,Challenge ai=Challenge.Regular){
        var chart=ReachTerrain.Tide;
        var plan=new BattlePlan(mode,Sector.Tide,ai,false,wings-1)
            .WithLanding(chart.hints[a],chart.hints[b],force);
        if(!plan.ValidStart)throw new Exception("bad seed");
        var s=new Skirmish(plan){phase=Phase.Running};
        var home=s.layout.Base(0);var east=s.layout.Base(1);
        bool control=plan.Capture,defend=plan.Defence;
        var forward=control?s.layout.Point(1):east;
        int accepted=0;int kills=0;
        var stream=new List<FieldRecord.Entry>();
        bool Send(Directive action,Vector2 point,params Troop[] squad){
            var o=new FieldOrder{action=action,point=point,squad=squad.Select(t=>t.id).ToArray(),formation=Formation.Wedge};
            if(!s.Execute(o,0))return false;
            stream.Add(new FieldRecord.Entry{step=s.ticks,order=o});accepted++;return true;
        }
        bool Command(Directive action,Kind kind,Vector2 p,int building=0){
            var o=new FieldOrder{action=action,kind=kind,point=p,target=building};
            if(!s.Execute(o,0))return false;
            stream.Add(new FieldRecord.Entry{step=s.ticks,order=o});accepted++;return true;
        }
        bool Place(Kind kind,Vector2 near){
            if(s.funds[0]<kind.Info().price)return false;
            for(int r=5;r<35;r++)for(int j=0;j<32;j++){
                float angle=j*Mathf.PI/16;
                var p=near+new Vector2(Mathf.Round(Mathf.Cos(angle)*r),Mathf.Round(Mathf.Sin(angle)*r));
                if(!s.layout.Contains(p)||s.Invalid(kind,p,0,true)!=null)continue;
                return Command(Directive.Build,kind,p);
            }
            return false;
        }
        Troop[] Squad()=>s.units.Where(u=>u.side==0&&u.alive&&u.weapon&&!u.building&&!u.kind.Vessel()).ToArray();
        Troop[] Fleet()=>s.units.Where(u=>u.side==0&&u.alive&&u.kind.Vessel()&&u.weapon&&u.OilOrder<0).ToArray();
        bool Buy(Kind k,int site=0)=>Command(Directive.Buy,k,default,site);
        var landing=s.Closest(home,0,Kind.Ferry);
        var cutter=s.Closest(home,0,Kind.Cutter);
        Vector2 rig=chart.channels.fields.OrderBy(o=>(home-o).sqrMagnitude).First();
        if(landing!=null){
            Send(Directive.Prospect,rig,cutter);
            var flank=control?s.layout.Point(1):ReachTerrain.Position(chart.hints[2]);
            Send(defend?Directive.Unload:Directive.Charter,defend?home:flank,landing);
            Place(Kind.Dynamo,home);
            Buy(Kind.Torpedo);Buy(Kind.Cutter);
            Buy(Kind.Mule);
        }else{
            Command(Directive.Build,Kind.Shipyard,s.layout.docks[0].sea);
            Command(Directive.Build,Kind.Smelter,chart.Lot(plan.landingA,0));
            Place(Kind.Dynamo,home);
            Place(Kind.Barracks,home);
        }
        var troops=Squad();
        if(control){
            Send(Directive.Attack,s.points[0].pos,troops.Take(20).ToArray());
            Send(Directive.Attack,s.points[2].pos,troops.Skip(20).ToArray());
        }else if(!defend&&troops.Length>0)Send(Directive.Attack,east,troops);
        int highest=0,sites=0,ships=0,peakScore=0,shots=0;
        bool delivered=false,overseas=false,trained=false;
        Troop barracks=null;
        for(int sec=0;sec<450&&s.phase==Phase.Running;sec++){
            for(int j=0;j<30&&s.phase==Phase.Running;j++){
                s.Tick(Skirmish.Step);
                foreach(var t in s.shots)if(t.source.side==0&&t.source.kind.Marine()&&t.t<=Skirmish.Step/t.duration)shots++;
            }
            if(s.phase!=Phase.Running)break;
            if(s.funds[0]<0||s.troops[0]>144)throw new Exception("overspend");
            sites=Math.Max(sites,s.Count(Kind.Derrick));
            ships=Math.Max(ships,Fleet().Length);
            highest=Math.Max(highest,s.troops[0]+s.troops[1]);
            peakScore=Math.Max(peakScore,s.points.Count(p=>p.owner==0));
            if(landing!=null&&landing.alive&&landing.Load==0)delivered=true;
            if(sec%3!=0)continue;
            if(plan.Build&&s.Count(Kind.Shipyard)>0){
                if(s.Count(Kind.Cutter)==0&&s.funds[0]>350&&sec%9==0)Buy(Kind.Cutter);
                if(s.offshoreIncome[0]==0&&s.Count(Kind.Derrick,0,true)==0&&Fleet().Length>0)Send(Directive.Prospect,rig,Fleet()[0]);
                if(s.Count(Kind.Foundry,0,true)==0&&s.funds[0]>880)Place(Kind.Foundry,home);
            }
            if(s.funds[0]>550&&s.Count(Kind.Dynamo)==s.Count(Kind.Dynamo,0,true)&&s.capacity[0]-s.drain[0]<35)Place(Kind.Dynamo,home);
            var yards=s.units.Where(u=>u.alive&&u.side==0&&u.kind==Kind.Shipyard&&!u.constructing).ToArray();
            if(yards.Length>1){
                var far=yards.Last();
                overseas=true;
                if(barracks==null){
                    if(Place(Kind.Barracks,far.mooring.land)){
                        barracks=s.units.Last(u=>u.side==0&&u.kind==Kind.Barracks);
                        Command(Directive.SiteRally,0,forward,barracks.id);
                        if(control&&!trained)Send(Directive.Attack,forward,Squad().Where(u=>Vector2.Distance(u.pos,far.pos)<25).ToArray());
                    }
                }else if(sec%6==0&&barracks.alive&&!barracks.constructing&&s.funds[0]>450){
                    if(Buy(Kind.Grenadier,barracks.id))trained=true;
                }
            }
            if(sec>=12&&s.Count(Kind.Relay,0,true)==0&&s.funds[0]>=975&&s.capacity[0]-s.drain[0]>=40)Place(Kind.Relay,home);
            if(defend&&s.funds[0]>=650&&s.Count(Kind.Sentry,0,true)<8&&!s.Low()){
                int post=s.Count(Kind.Sentry,0,true);
                Place(Kind.Sentry,home+(east-home).normalized*(12+post%2*4)+Vector2.up*(post%4-2)*7);
            }
            if(defend){
                var nearest=s.units.Where(u=>u.alive&&u.side==1&&!u.building&&!u.kind.Vessel()&&u.visible)
                    .OrderBy(u=>(u.pos-home).sqrMagnitude).FirstOrDefault();
                if(nearest!=null&&(nearest.pos-home).sqrMagnitude<34*34){
                    var cover=Squad().Where(u=>!u.engaged&&!u.directed&&(u.pos-nearest.pos).sqrMagnitude>10*10).ToArray();
                    if(cover.Length>0)Send(Directive.Attack,nearest.pos,cover);
                }else if(sec%18==0)
                    Send(Directive.Attack,home+(east-home).normalized*10,Squad().Where(u=>!u.engaged&&(u.pos-home).sqrMagnitude>22*22).ToArray());
            }
            if(s.funds[0]>1050&&ships<9&&sec%12==0)Buy(s.Count(Kind.Relay)>0&&sec%24==0?Kind.Monitor:Kind.Cutter);
            if(sec%15==0){
                var patrols=Fleet();
                if(sites<3&&s.funds[0]>=855&&patrols.Length>=1){
                    int well=Enumerable.Range(0,10).Where(i=>s.Platform(i,0)==null).OrderBy(i=>(s.Sea.fields[i]-patrols[0].pos).sqrMagnitude).DefaultIfEmpty(-1).First();
                    if(well>=0)Send(Directive.Prospect,s.Sea.fields[well],patrols[0]);
                }
                if(Fleet().Length>0)Send(Directive.Attack,control?s.layout.Point(2):defend?rig:s.layout.docks[1].sea,Fleet());
            }
            if(s.queue.Count<5&&s.funds[0]>=(plan.Build&&s.Count(Kind.Foundry)==0?1750:615)){
                if(s.Count(Kind.Foundry)>0)Buy(sec%9==0&&s.Count(Kind.Relay)>0?Kind.Volley:Kind.Lancer);
                else Buy(Kind.Grenadier);
            }
            if(sec%12==0&&!defend&&(!plan.Build||sec>96)){
                var idle=Squad().Where(u=>!u.directed&&!u.engaged&&(!control||s.points.All(p=>(u.pos-p.pos).sqrMagnitude>64))).ToArray();
                var goal=control?s.points.OrderBy(p=>p.owner==0?1:0).ThenBy(p=>(home-p.pos).sqrMagnitude).First().pos:east;
                if(idle.Length>0)Send(Directive.Attack,goal,idle);
            }
            if(sec%12==0&&s.repairReady[0]<=s.time){
                var damaged=Squad().Where(u=>u.hp<u.spec.hp*.6f).OrderByDescending(u=>u.spec.hp-u.hp).FirstOrDefault();
                if(damaged!=null)Send(Directive.Repair,damaged.pos);
            }
            kills=s.kills;
        }
        var second=new Skirmish(plan){phase=Phase.Running};
        for(int j=0;second.ticks<s.ticks;){
            while(j<stream.Count&&stream[j].step==second.ticks)if(!second.Execute(stream[j++].order,0))throw new Exception("order divergence");
            if(second.phase!=Phase.Running)throw new Exception("phase divergence");
            second.Tick(Skirmish.Step);
        }
        if(DuelLink.Signature(s)!=DuelLink.Signature(second)||s.phase!=second.phase)throw new Exception("replay divergence");
        return $"{LandingCode.Write(plan)} {s.phase} {s.result} {s.time:F1}s score {s.score[0]:0}/{s.score[1]:0} towers={peakScore} kills={kills} orders={accepted} oil={sites} +{s.offshoreIncome[0]} ships={ships} landing={delivered} base={overseas} trained={trained} shots={shots} max={highest} replay={DuelLink.Signature(s)}";
    }
    public static string Run()=>Battle(Operation.Control,0,4,Opening.Armour,4);
    public static string Assault()=>Battle(Operation.Assault,0,4,Opening.Combined,4);
    public static string Armour()=>Battle(Operation.Assault,0,4,Opening.Armour,4);
    public static string Siege()=>Battle(Operation.Siege,0,4,Opening.Combined,1);
    public static string Frontier()=>Battle(Operation.Frontier,0,4,Opening.Combined,1);
}
