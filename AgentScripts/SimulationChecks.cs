using System;
using System.Collections.Generic;
using System.Text;
using Strait;
using UnityEngine;

// Run from the project root, with ColdStrait.unity open:
// unity command script run --file AgentScripts/SimulationChecks.cs --entry SimulationChecks.Run
public static class SimulationChecks
{
    static Transform Basin=>GameObject.Find("Basin 09")?.transform;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception("Regression: "+name);
    }
    static Skirmish New(Operation mode, Sector sector=Sector.Basin,Challenge challenge=Challenge.Regular,bool duel=false,int extra=0){
        return new Skirmish(new BattlePlan(mode,sector,challenge,duel,extra),Basin){phase=Phase.Running};
    }
    static void Step(Skirmish s,int count){
        for(int i=0;i<count&&s.phase==Phase.Running;i++)s.Tick(Skirmish.Step);
    }
    static bool Build(Skirmish s,Kind kind,int side=0){
        int m=side==0?-1:1;
        foreach(var v in new Vector2[]{new(35,24),new(24,20),new(40,22),new(16,18),new(22,9),new(40,14),new(28,26),new(30,6),new(16,10)}){
            if(s.Invalid(kind,m*v,side)==null&&s.Execute(new FieldOrder{action=Directive.Build,kind=kind,point=m*v},side))return true;
        }
        for(int i=-10;i<32;i++)for(int j=46;j>=4;j--){
            var p=new Vector2(m*j,m*i);
            if(s.Invalid(kind,p,side)==null&&s.Execute(new FieldOrder{action=Directive.Build,kind=kind,point=p},side))return true;
        }
        return false;
    }
    static void Mechanics(){
        var s=New(Operation.Assault);
        Check(s.funds[0]==2950&&s.units.Count==29&&s.drain[0]==30&&s.capacity[0]==45,"standard start");
        Check(!s.Place(Kind.Beacon,new Vector2(-34,-24)),"no free relay exploit");
        Check(s.Need(Kind.Lancer)!=null&&!s.Order(Kind.Lancer),"tank prerequisite");
        Check(Build(s,Kind.Dynamo),"power site");Step(s,188);
        Check(s.capacity[0]==165&&Build(s,Kind.Foundry),"power and factory");Step(s,277);
        int cash=s.funds[0];
        Check(s.Order(Kind.Lancer)&&s.Cancel()&&s.funds[0]==cash,"full refund");
        Check(s.Order(Kind.Lancer)&&s.Order(Kind.Kite),"queue");Step(s,45);
        var f=s.Closest(Vector2.zero,0,Kind.Foundry);
        Check(s.Salvage(f),"sell producer");
        float mark=s.progress;Step(s,60);Check(s.progress==mark&&s.Need(Kind.Lancer)!=null,"producer destroyed stalls");
        Check(s.Cancel(0,1)&&s.progress==mark&&s.queue.Peek()==Kind.Lancer,"cancel tail");
        Check(Build(s,Kind.Foundry),"rebuild factory");Step(s,486);
        Check(s.Count(Kind.Lancer)==3&&s.queue.Count==0&&s.earned>=340,"resume and mining");
        s.funds[0]=6000;
        foreach(var k in new[]{Kind.Relay,Kind.Sentry,Kind.Barracks})Check(Build(s,k),"place "+k);
        Step(s,260); Check(s.Low()&&s.drain[0]==170,"low power");Check(Build(s,Kind.Dynamo),"restore grid");Step(s,200);
        Check(!s.Low()&&s.capacity[0]==285,"restored");
        s.phase=Phase.Paused;mark=s.time;Step(s,100);Check(s.time==mark&&!s.Order(Kind.Kite),"paused");
        var r=New(Operation.Assault,Sector.Basin,Challenge.Recruit);
        Check(r.funds[0]==4750&&r.waveTime==170,"beginner");
        var t=new RadioPost(default);for(int i=0;i<151;i++)t.Step(1,Skirmish.Step);
        Check(t.owner==0,"capture");for(int i=0;i<100;i++)t.Step(3,Skirmish.Step);
        Check(t.owner==0&&t.control==1&&t.contested,"contest");for(int i=0;i<302;i++)t.Step(2,Skirmish.Step);
        Check(t.owner==1,"recapture");
        r.headquarters[0].hp-=500;
        var repair=new FieldOrder{action=Directive.Repair,point=r.headquarters[0].pos};
        Check(r.Execute(repair,0)&&r.headquarters[0].hp==2000&&!r.Execute(repair,0),"repair and cooldown");
        Check(!r.See(r.headquarters[1].pos)&&r.Execute(new FieldOrder{action=Directive.Scan,point=r.headquarters[1].pos},0)
            &&r.See(r.headquarters[1].pos),"scan");
        Step(r,310);Check(!r.See(r.headquarters[1].pos),"scan expires");
        foreach(Sector sec in Enum.GetValues(typeof(Sector))){
            var duel=New(Operation.Frontier,sec,Challenge.Regular,true);
            Check(duel.units.Count==4&&duel.funds[0]==duel.funds[1],"fair start "+sec);
            Step(duel,1050);
            Check(duel.earned>0&&duel.funds[1]>4300,"both can mine without factory "+sec);
            var control=New(Operation.Control,sec);
            foreach(var p in control.points){
                foreach(int side in new[]{0,1}){
                    var scout=control.Closest(default,side,Kind.Kite);
                    control.grid.Route(scout,p.pos);
                    Check(scout.path.Count!=0&&(scout.path[0]-p.pos).magnitude<6,"accessible post "+sec+" "+p.pos);
                }
            }
        }
    }
    static void Bot(Skirmish s,int second){
        // Every intervention uses the public orders accepted by the human controller.
        if(s.Count(Kind.Smelter,0,true)==0)Build(s,Kind.Smelter);
        else if(s.Count(Kind.Dynamo,0,true)==0||s.Low()&&s.Count(Kind.Dynamo,0,true)<3)Build(s,Kind.Dynamo);
        else if(s.Count(Kind.Foundry,0,true)==0&&s.Count(Kind.Dynamo)>0)Build(s,Kind.Foundry);
        else if(s.Count(Kind.Barracks,0,true)==0)Build(s,Kind.Barracks);
        else if(s.plan.Defence&&s.Count(Kind.Sentry,0,true)<3&&s.funds[0]>900)Build(s,Kind.Sentry);
        else if(second>12&&s.Count(Kind.Relay,0,true)==0&&s.funds[0]>=900)Build(s,Kind.Relay);
        if(s.queue.Count<2&&s.Count(Kind.Foundry)>0){
            var k=s.Count(Kind.Mule)==0?Kind.Mule:s.completed%4==2&&s.Count(Kind.Relay)>0?Kind.Volley:
                s.completed%3==1&&s.Count(Kind.Barracks)>0?Kind.Grenadier:Kind.Lancer;
            s.Execute(new FieldOrder{action=Directive.Buy,kind=k},0);
        }
        int cursor=0;
        var hold=new Vector2(-22,-11);
        foreach(var u in s.units)if(u.side==0&&u.alive){
            if(u.building&&u.hp<u.spec.hp*.8f&&!u.repair)
                s.Execute(new FieldOrder{action=Directive.Maintain,target=u.id},0);
            if(u.hp<u.spec.hp*.59f&&s.repairReady[0]<=s.time)
                s.Execute(new FieldOrder{action=Directive.Repair,point=u.pos},0);
            if(!u.weapon||u.building||second%4!=0)continue;
            var dest=s.plan.Capture?s.points[cursor++%3].pos:s.plan.mode==Operation.Signal?Vector2.zero:
                s.plan.Defence?hold:second<24?new Vector2(-5,-3):s.headquarters[1].pos;
            if(!u.engaged)s.Execute(new FieldOrder{action=Directive.Attack,squad=new[]{u.id},point=dest},0);
        }
    }
    public static string Match(int scenario,int map,bool active,int difficulty=1,int extra=0){
        var s=New((Operation)scenario,(Sector)map,(Challenge)difficulty,false,extra);
        // Open skirmishes have no time limit. Allow 30 simulated minutes to
        // distinguish a long two-sided fight from a stalled scenario.
        for(int i=0;i<1800&&s.phase==Phase.Running;i++){
            if(active)Bot(s,i);
            Step(s,30);
        }
        return $"{s.plan.mode} {s.plan.sector} {(active?"push":"idle")} {s.phase}/{s.result} {s.time:F1}s, K{s.kills} L{s.losses} mined {s.earned} score {s.score[0]:F0}-{s.score[1]:F0} waves {s.waves} troops {s.troops[0]}-{s.troops[1]}";
    }
    public static string Expanded(){
        Check(Basin,"open ColdStrait scene");
        var data=new StringBuilder("Three army sizes / single-player and LAN\n");
        for(int extra=0;extra<=2;extra++)for(int map=0;map<3;map++)for(int op=0;op<=1;op++){
            int n=10+extra*10;
            foreach(bool duel in new[]{true,false}){
                var s=New((Operation)op,(Sector)map,Challenge.Regular,duel,extra);
                Check(s.troops[0]==n+1&&s.troops[1]==n+1-(duel||op==1?0:2),"count "+map+" "+n);
                foreach(var u in s.units)if(!u.building){
                    Check(s.grid.Free(u.pos),"stranded "+u.id);
                    if(duel)Check(s.units.Exists(v=>v.kind==u.kind&&v.side!=u.side&&
                        (u.pos+v.pos).sqrMagnitude<.01f),"mirror "+map+" "+u.kind+" "+u.pos);
                }
                if(op==0)Check(Build(s,Kind.Dynamo)&&Build(s,Kind.Dynamo,1),"power blocked");
            }
            if(extra==0)continue;
            for(int level=0;level<=2;level++){
                string match=Match(op,map,true,level,extra);
                Check(!match.Contains("Running/"),"unresolved "+n+" "+(Challenge)level+" "+match);
                data.AppendLine($"{n} {(Challenge)level} {match}");
            }
        }
        return data.ToString();
    }

    public static string Matrix(){
        Check(Basin,"open ColdStrait scene");
        var data=new StringBuilder("Active orders on every map / difficulty\n");
        for(int level=0;level<3;level++){
            for(int op=0;op<7;op++){
                for(int map=0;map<(op<4?3:1);map++){
                    string match=Match(op,map,true,level);
                    data.AppendLine($"{(Challenge)level} {match}");
                    Check(!match.Contains("Running/"),"unresolved "+match);
                }
            }
        }
        return data.ToString();
    }
    public static string Run(){
        Check(Basin,"open ColdStrait scene");
        Mechanics();
        var data=new StringBuilder("Economy / routes / objectives / orders OK\n");
        for(int i=0;i<7;i++){
            data.AppendLine(Match(i,i%3,true));data.AppendLine(Match(i,i%3,false));
        }
        return data.ToString();
    }
}
