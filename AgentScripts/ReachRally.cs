using System;
using System.Linq;
using UnityEngine;
using Strait;

// Independent rally flags. Run in edit mode without rendering or AI.
public static class ReachRally{
    static void Check(bool condition,string reason){if(!condition)throw new Exception(reason);}
    public static string Run(){
        var data=ReachTerrain.Shared;
        Vector2 Pin(int i)=>ReachTerrain.Position(data.hints[i-1]);
        int paid=0,arrived=0;
        for(int side=0;side<=1;side++){
            var p=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,0).WithLanding(data.hints[0],data.hints[5]);
            var s=new Skirmish(p){phase=Phase.Running};
            s.funds[side]=100000;
            var baseFlag=Pin(side==0?2:5);var localFlag=Pin(3);
            var common=Pin(8);
            bool Set(Directive action,int target,Vector2 at=default,bool fill=false,int team=-1)=>s.Execute(
                new FieldOrder{action=action,target=target,point=at,append=fill},team<0?side:team);
            var plant=s.Closest(default,side,Kind.Foundry);
            var front=s.Spawn(Kind.Foundry,side,Pin(4));
            s.Spawn(Kind.Dynamo,side,Pin(7));s.Refresh();
            Check(!Set(Directive.SiteRally,front.id,localFlag,false,1-side),"enemy claim");
            Check(!Set(Directive.SiteRally,s.headquarters[side].id,localFlag),"HQ claim");
            Check(!Set(Directive.SiteRally,0,localFlag),"missing site");
            Check(Set(Directive.Rally,plant.id,baseFlag)&&Set(Directive.SiteRally,front.id,localFlag),"flag placement");
            Check(Set(Directive.Rally,0,common,true),"fill");
            Check(s.DestinationFor(front)==localFlag&&s.DestinationFor(plant)==baseFlag&&s.flags[side]==common,"hierarchy");
            Check(s.Order(Kind.Lancer,side,front.id,true)&&s.Order(Kind.Lancer,side,plant.id,true),"production");
            var assigned=new System.Collections.Generic.HashSet<int>();
            for(int tick=0;tick<5100;tick++){
                s.Tick(Skirmish.Step);
                if(tick%10!=0)continue;
                foreach(var unit in s.units.Where(t=>t.side==side&&t.trainedBy!=null)){
                    if(!assigned.Add(unit.id))continue;
                    Vector2 goal=unit.trainedBy==front?localFlag:baseFlag;
                    Check(s.DestinationFor(unit)==goal&&(unit.LastStop-goal).sqrMagnitude<17*17,"mix-up "+unit.id);
                }
            }
            var recruits=s.units.Where(t=>t.side==side&&t.trainedBy!=null).ToList();
            Check(recruits.Count==10&&recruits.Count(t=>t.trainedBy==front)==5,"per-site training "+recruits.Count);
            paid+=assigned.Count;
            arrived+=recruits.Count(t=>!t.directed&&(t.pos-s.DestinationFor(t).Value).sqrMagnitude<20*20);
            var local=recruits.First(t=>t.trainedBy==front);
            Check(Set(Directive.ClearSiteRally,front.id)&&s.DestinationFor(local)==baseFlag,"restore branch");
            Check(Set(Directive.SiteRally,front.id,localFlag)&&Set(Directive.Rally,0,common)&&s.DestinationFor(local)==common&&front.localFlag==null,"replace");
            Set(Directive.SiteRally,front.id,localFlag);
            Check(Set(Directive.ClearRally,0)&&s.DestinationFor(local)==null,"clear all");
            Set(Directive.Rally,plant.id,baseFlag);Set(Directive.SiteRally,front.id,localFlag);
            front.hp=0;s.Refresh();
            Check(!Set(Directive.SiteRally,front.id,common)&&s.DestinationFor(local)==baseFlag,"lost factory");
        }
        Check(arrived==20,"arrived "+arrived+"/"+paid);
        return $"PASS {paid} tanks, {arrived} arrived, four factories, two players, distinct destinations, ownership, replacement, withdrawal, loss";
    }
}
