using System;
using System.Linq;
using UnityEngine;
using Strait;
public static class EstuaryMatches
{
    static string Match(Operation op,int size,Challenge level,bool active,int duration=500){
        var s=new Skirmish(new BattlePlan(op,Sector.Delta,level,false,size)){phase=Phase.Running};
        int max=s.units.Count,peakSites=0,peakMines=0,blocked=0,tries=0;
        int stage=0;
        bool Place(Kind kind,Vector2 where)=>s.Place(kind,where);
        void Command(int tick){
            if(op==Operation.Frontier&&stage<4){
                var kinds=new[]{Kind.Smelter,Kind.Dynamo,Kind.Barracks,Kind.Foundry};
                var sites=new Vector2[]{new(-92,9),new(-100,-13),new(-80,-17),new(-78,0)};
                if(Place(kinds[stage],sites[stage]))stage++;
                return;
            }
            var idle=s.units.Where(u=>u.side==0&&u.weapon&&!u.building&&!u.engaged&&u.escort==null&&!u.directed).ToArray();
            if(s.time>=7&&tries<3&&s.funds[0]>=1050&&idle.Length>=5){
                int goal=new[]{6,2,8}[tries];
                if(s.Execute(new FieldOrder{action=Directive.Expand,squad=idle.Take(5).Select(u=>u.id).ToArray(),point=s.layout.ore[goal]},0))tries++;
            }
            if(s.Low())foreach(var p in new Vector2[]{new(-100,-22),new(-103,-2),new(-94,-25),new(-97,19),new(-87,16)})if(Place(Kind.Dynamo,p))break;
            if(s.queue.Count<5){
                s.Order(Kind.Lancer);
                s.Order(tick%2==0?Kind.Rifle:Kind.Grenadier);
            }
            if(s.plan.Defence||tick%3!=0)return;
            if(s.time<11||s.plan.Build&&s.time<60)return;
            if(!s.plan.Capture){
                int[] attack=s.units.Where(u=>u.side==0&&u.weapon&&!u.building&&u.escort==null&&!u.directed&&!u.engaged).Select(u=>u.id).ToArray();
                if(attack.Length>=8)s.Execute(new FieldOrder{action=Directive.Attack,squad=attack,point=s.headquarters[1].pos},0);
            }else{
                foreach(var point in s.points){
                    if(point.owner==0&&!point.contested)continue;
                    var wing=s.units.Where(u=>u.side==0&&u.weapon&&!u.building&&!u.directed&&!u.engaged&&u.escort==null).Take(9).Select(u=>u.id).ToArray();
                    if(wing.Length>0)s.Execute(new FieldOrder{action=Directive.Attack,squad=wing,point=point.pos},0);
                }
            }
        }
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<duration*30&&s.phase==Phase.Running;i++){
            if(active&&i%90==0)Command(i/90);
            s.Tick(Skirmish.Step);
            if(i%30==0){
                max=Math.Max(max,s.troops[0]+s.troops[1]);
                peakMines=Math.Max(peakMines,s.MineCount(1));peakSites=Math.Max(peakSites,s.structures[1]);
                foreach(var u in s.units)if(!u.building&&!s.grid.Free(u.pos))blocked++;
            }
        }
        return $"{op} {level} {(active?"active":"idle")} {size}x10 {s.phase}/{s.result} {s.time:F0}s waves {s.waves} score {s.score[0]:F0}/{s.score[1]:F0} mines {s.MineCount(0)}/{peakMines} sites {peakSites} force {s.troops[0]}/{s.troops[1]} peak {max} blocked {blocked} cas {s.kills}/{s.losses} core {s.headquarters[0].hp}/{s.headquarters[1].hp} {watch.Elapsed.TotalSeconds:F1}s CPU\n";
    }
    public static string Run(){
        string text="";
        foreach(var mode in new[]{Operation.Assault,Operation.Control,Operation.Frontier,Operation.Siege})
            foreach(bool active in new[]{false,true})text+=Match(mode,3,Challenge.Regular,active);
        return text;
    }
    public static string Veterans()=>Match(Operation.Assault,7,Challenge.Veteran,true)+Match(Operation.Frontier,0,Challenge.Veteran,true)+Match(Operation.Siege,0,Challenge.Veteran,true);
    public static string Stories()=>Match(Operation.Control,7,Challenge.Recruit,true)+Match(Operation.Siege,0,Challenge.Recruit,true)+Match(Operation.Frontier,0,Challenge.Recruit,true);
}
