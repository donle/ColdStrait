using System;
using System.Linq;
using UnityEngine;
using Strait;

public static class TideOil
{
    static void Check(bool ok,string why){if(!ok)throw new Exception("TideOil "+why);}
    static BattlePlan Plan(bool duel=true,Challenge skill=Challenge.Regular){
        var map=ReachTerrain.Tide;
        return new BattlePlan(Operation.OilRush,Sector.Tide,skill,duel,3).WithLanding(map.hints[0],map.hints[4]);
    }
    static Skirmish Game()=>new Skirmish(Plan()){phase=Phase.Running};
    static void Advance(Skirmish s,int n){for(int i=0;i<n;i++)s.Tick(Skirmish.Step);}
    public static string Run(){
        int pairs=0;
        foreach(bool duel in new[]{false,true})for(int size=0;size<8;size++)
        for(int level=0;level<3;level++)for(int k=0;k<4;k++){
            var plan=Plan(duel,(Challenge)level);
            plan.extraGroups=size;plan.opening=(Opening)k;
            var code=LandingCode.Write(plan);
            Check(LandingCode.Read(code,duel,out var actual)&&actual.Oil&&!actual.Story&&actual.Sized&&
                actual.Target==40&&actual.extraGroups==size&&actual.opening==plan.opening&&actual.duel==duel&&
                actual.difficulty==plan.difficulty&&LandingCode.Write(actual)==code,"roundtrip "+code);
            Check(!LandingCode.Read(code.Replace("T51","R41"),duel,out _),"legacy accepted oil");
            Check(BattlePlan.NextRule(Operation.Assault,-1,Sector.Tide,duel)==Operation.OilRush,"selector");
            Check(BattlePlan.NextRule(Operation.OilRush,1,Sector.Tide,duel)==Operation.Assault,"cycle");
            pairs++;
        }
        var g=Game();
        var first=g.Spawn(Kind.Derrick,0,g.Sea.fields[8]);g.Spawn(Kind.Derrick,1,g.Sea.fields[9]);g.Refresh();
        Advance(g,149);
        Check(g.score[0]==0&&g.score[1]==0,"early");
        Advance(g,1);
        Check(g.score[0]==1&&g.score[1]==1&&g.offshoreIncome[0]==90&&g.offshoreIncome[1]==90,"payout");
        Advance(g,39*150);
        Check(g.phase==Phase.Running&&g.score[1]==g.plan.Target&&g.score[0]==40,"premature victory");
        Check(g.Salvage(first),"recycle");
        Advance(g,150);
        Check(g.phase==Phase.Defeat&&g.result==EndReason.Petroleum&&g.score[1]==41,"overtime");
        var h=Game();
        h.Spawn(Kind.Derrick,0,h.Sea.fields[0]);h.Spawn(Kind.Derrick,0,h.Sea.fields[8]);h.Refresh();
        Advance(h,150*20);
        Check(h.phase==Phase.Victory&&h.result==EndReason.Petroleum&&h.offshoreIncome[0]==3600,"victory");
        var y=Game();
        y.Spawn(Kind.Derrick,0,y.Sea.fields[8]);y.Refresh();
        var plant=y.Closest(default,0,Kind.Dynamo);
        Check(y.Salvage(plant),"dynamo");
        Advance(y,150);
        Check(y.Low()&&y.score[0]==0&&y.offshoreIncome[0]==0,"low power");
        y.Spawn(Kind.Dynamo,0,plant.pos);y.Refresh();Advance(y,150);
        Check(!y.Low()&&y.score[0]==1&&y.offshoreIncome[0]==90,"recovery");
        return $"PASS {pairs} codes, 40/40 overtime -> 40/41 defeat, 2 rigs -> victory {h.time}s, 0 on power cut then +90. {LandingCode.Write(h.plan)}";
    }
    static string Compete(bool human,Challenge skill){
        var plan=Plan(false,skill);
        var s=new Skirmish(plan){phase=Phase.Running};
        int fields=0,enemy=0,guns=0,kills=0,accepted=0,boat=0;
        if(human){
            for(int j=0;j<5;j++)s.Order(j==1?Kind.Torpedo:Kind.Cutter);
            var centre=s.layout.Base(0);
            bool placed=false;
            for(int i=8;i<26&&!placed;i++)for(int z=-i;z<=i&&!placed;z++){
                var p=centre+new Vector2(i,z);
                if(s.Invalid(Kind.Dynamo,p)==null)placed=s.Place(Kind.Dynamo,p);
            }
            Check(placed,"power pad");
            var ground=s.units.Where(u=>u.side==0&&u.alive&&u.weapon&&!u.building&&!u.kind.Vessel()).Select(u=>u.id).ToArray();
            s.Execute(new FieldOrder{action=Directive.Attack,point=s.layout.Point(0),squad=ground.Take(12).ToArray()},0);
        }
        int[] preferences={0,1,8,7,2};
        for(int t=0;t<12000&&s.phase==Phase.Running;t++){
            s.Tick(Skirmish.Step);
            if(t%30!=0)continue;
            fields=Math.Max(fields,s.Count(Kind.Derrick));
            enemy=Math.Max(enemy,s.Count(Kind.Derrick,1));
            guns=Math.Max(guns,s.Count(Kind.Battery,1));
            kills=Math.Max(kills,s.kills);boat=Math.Max(boat,s.Count(Kind.Torpedo,1));
            if(!human)continue;
            var working=s.units.Where(u=>u.side==0&&u.kind.Vessel()&&u.alive).ToArray();
            foreach(var u in working){
                if(u.kind!=Kind.Cutter||u.directed||u.OilOrder>=0||u.engaged||s.funds[0]<650)continue;
                int field=preferences.Where(i=>s.Platform(i,0)==null&&working.All(v=>v.OilOrder!=i)).DefaultIfEmpty(-1).First();
                if(field>=0&&s.Execute(new FieldOrder{action=Directive.Prospect,point=s.Sea.fields[field],squad=new[]{u.id}},0))accepted++;
            }
            if(t%540==0){
                if(s.funds[0]>1350)s.Order(t%1080==0?Kind.Cutter:Kind.Torpedo);
                foreach(var guard in working.Where(u=>u.kind==Kind.Torpedo&&!u.directed&&!u.engaged))
                    s.Execute(new FieldOrder{action=Directive.Attack,point=s.Sea.fields[8],squad=new[]{guard.id}},0);
            }
        }
        Check(s.phase!=Phase.Running,"stalemate");
        return $"{skill} active={human} {s.phase} {s.result} at {s.time:F1}s score={s.score[0]}/{s.score[1]} sites={fields}/{enemy} accepted={accepted} enemy battery={guns} torpedo={boat} sunk/defeated={kills}";
    }
    public static string Active()=>Compete(true,Challenge.Regular);
    public static string Opponent()=>Compete(false,Challenge.Recruit)+" | "+Compete(false,Challenge.Regular)+" | "+Compete(false,Challenge.Veteran);
}
