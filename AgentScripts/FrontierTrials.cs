using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;
public static class FrontierTrials
{
    static Skirmish Round(int local=0,int groups=1){
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true,groups),null,local){phase=Phase.Running};
        s.funds[0]=s.funds[1]=60000;
        return s;
    }
    static void Check(bool test,string description){
        if(!test)throw new Exception("Frontier: "+description);
    }
    static void Step(Skirmish s,int steps){
        for(int i=0;i<steps;i++)s.Tick(Skirmish.Step);
    }
    static int[] Party(Skirmish s,int count=5)=>s.units.Where(u=>u.alive&&u.weapon&&!u.building&&u.side==s.player).Take(count).Select(u=>u.id).ToArray();
    static bool Send(Skirmish s,int i,int[] group)=>s.Execute(new FieldOrder{action=Directive.Expand,point=s.layout.ore[i],squad=group},s.player);
    public static string Mines(){
        var log=new System.Text.StringBuilder();
        for(int side=0;side<2;side++)for(int idx=2;idx<12;idx++){
            var s=Round(side);
            s.units.RemoveAll(u=>u.side!=side);
            s.Refresh();
            var ids=Party(s);
            int before=s.funds[side];
            Check(Send(s,idx,ids),"dispatch "+idx);
            Check(s.funds[side]==before-920,"charge");
            Check(s.Refinery(idx)==null,"instant construction");
            for(int i=0;i<4500&&s.Refinery(idx)==null;i++)Step(s,1);
            var plant=s.Refinery(idx);
            if(plant==null){log.AppendLine($"ERROR {side}/{idx} no refinery at {s.time:F1} for {s.layout.ore[idx]}, "+string.Join(",",ids.Select(id=>s.Find(id)?.pos.ToString("F0"))));continue;}
            float started=s.time;
            Check(plant.constructing&&s.expeditions[side,idx]==null,"groundbreaking");
            Step(s,320);
            var worker=s.units.Find(u=>u.side==side&&u.kind==Kind.Mule&&u.deposit==idx);
            Check(worker!=null&&!plant.constructing,"commission "+idx);
            int at=s.earned;
            var miner=s.units.First(u=>u.side==side&&u.kind==Kind.Mule&&u!=worker);
            miner.Hold();
            Step(s,1200);
            int amount=s.earned-at;
            log.AppendLine($"{side}/{idx} starts {started:F1}s at {plant.pos:F0} ore={amount} trips={amount/s.YieldAt(idx)}");
            if(amount<s.YieldAt(idx)||amount%s.YieldAt(idx)!=0)log.AppendLine("ERROR cargo "+worker.pos+" for "+s.layout.ore[idx]);
        }
        return log.ToString();
    }
    public static string Escorts(){
        string text="";
        foreach(int n in new[]{1,10,40,80}){
            foreach(int i in new[]{2,4,6,8,10}){
                var s=Round(0,Math.Max(0,n/10-1));
                s.units.RemoveAll(u=>u.side==1);
                s.Refresh();
                var ids=Party(s,n);
                Check(Send(s,i,ids),"dispatch "+i);
                for(int t=0;t<2700&&s.Refinery(i)==null;t++)s.Tick(Skirmish.Step);
                text+=$"{n} / {i} at {s.time:F1}s "+(s.Refinery(i)==null?"FAIL":"built");
                if(s.Refinery(i)!=null){
                    s.units.Find(u=>u.kind==Kind.Mule).Hold();
                    int m=s.earned;
                    Step(s,1500);
                    text+=" cargo "+(s.earned-m);
                    if(s.earned==m){
                        var w=s.units.First(u=>u.deposit==i&&u.kind==Kind.Mule);
                        text+=$" FAIL {s.Refinery(i).pos} -> {w.pos}, ore {w.ore}, path {w.path.Count}";
                    }
                }
                text+="\n";
            }
        }
        return text;
    }
    public static string Run(){
        var s=Round();
        int[] escort=Party(s);
        int full=s.funds[0];
        Check(Send(s,2,escort)&&Send(s,2,Array.Empty<int>())&&s.funds[0]==full,"cancel refund");
        Check(Send(s,2,escort),"restart");
        Check(s.Execute(new FieldOrder{action=Directive.Hold,squad=escort},0),"reassignment");
        Step(s,15);
        Check(s.expeditions[0,2]==null&&s.funds[0]==full,"recall refund");
        Check(Send(s,2,escort),"reorder");
        foreach(var id in escort)s.Find(id).hp=0;
        Step(s,15);
        Check(s.expeditions[0,2]==null&&s.funds[0]==full+3,"lost escort refund");
        var rival=s.Spawn(Kind.Lancer,1,s.layout.ore[2]+Vector2.right*8);
        rival.Hold();
        foreach(var u in s.units)u.cooldown=600;
        var party=Party(s,3);
        Check(Send(s,2,party),"contest");
        Step(s,1500);
        Check(s.expeditions[0,2]?.contested==true&&s.Refinery(2)==null,"blocked by defenders");
        rival.hp=0;Step(s,360);
        Check(s.Refinery(2)?.constructing==false,"cleared site");
        var plant=s.Refinery(2);
        var lot=Vector2.zero;
        bool ok=false;
        for(int y=-18;y<=18&&!ok;y+=2)for(int x=-18;x<=18&&!ok;x+=2){
            var p=plant.pos+new Vector2(x,y);
            if((p-plant.pos).magnitude>21||s.Invalid(Kind.Foundry,p)!=null)continue;
            if(s.Place(Kind.Foundry,p)){lot=p;ok=true;}
        }
        Check(ok,"new base influence");
        Step(s,360);
        var factory=s.Closest(lot,0,Kind.Foundry);
        Check(factory!=null&&factory.pos==lot,"forward factory");
        var truck=s.units.Find(u=>u.kind==Kind.Mule&&u.deposit==2&&u.side==0);
        Check(truck!=null&&s.Execute(new FieldOrder{action=Directive.AssignMine,squad=new[]{truck.id},point=s.layout.ore[6]},0)&&truck.deposit==6,"manual mine");
        int count=s.Count(Kind.Kite);
        s.Spawn(Kind.Dynamo,0,new Vector2(-94,-24));s.Refresh();
        Check(s.Order(Kind.Kite,0,factory.id)&&s.Order(Kind.Kite)&&s.Order(Kind.Rifle),"order");
        Step(s,30);
        Check(s.queue.Active==3&&s.queue[0].site==factory&&s.queue[1].site!=factory,"parallel");
        Step(s,95);
        Check(s.Count(Kind.Kite)==count+2&&s.queue.Count==0,"both factory gates");
        Check(s.units.Exists(u=>u.side==0&&u.kind==Kind.Kite&&(u.pos-lot).sqrMagnitude<121),"forward deployment");
        for(int i=0;i<6;i++)Check(s.Order(Kind.Kite,0,0,true),"batch "+i);
        Check(s.queue.Count==30&&!s.Order(Kind.Kite),"limit");
        int money=s.funds[0];Check(s.Cancel(0,22)&&s.funds[0]==money+310&&s.queue.Count==29,"tail cancel");
        Step(s,48);float progress=s.progress;
        s.queue[0].site.hp=0;s.Refresh();Step(s,3);
        Check(s.progress>=progress&&s.queue[0].site!=null,"transfer production after loss");
        return $"PASS expansion refunds, contest, linked base at {lot}, assignment, three lines, 30 jobs, handoff.";
    }
}
