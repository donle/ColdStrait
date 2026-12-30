using System;
using System.Linq;
using UnityEngine;
using Strait;

// Put the flag or an idle vehicle directly over a future outpost. Only
// friendly free units can clear it, with the real movement and hold commands.
public static class ReachWorksites {
    static void Check(bool ok,string msg){if(!ok)throw new Exception("Worksite: "+msg);}
    static Skirmish Game(){
        var t=ReachTerrain.Shared;
        var plan=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,0)
            .WithLanding(t.hints[0],t.hints[5]);
        return new Skirmish(plan){phase=Phase.Running};
    }
    static void RunFor(Skirmish s,int count){for(int i=0;i<count*30;i++)s.Tick(Skirmish.Step);}
    static bool Send(Skirmish s,int side,Directive action,Troop t,Vector2 p=default)
        =>s.Execute(new FieldOrder{action=action,squad=new[]{t.id},point=p},side);
    public static string Loading(){
        string result="";
        foreach(var force in new[]{Opening.Armour,Opening.Industry}){
            var t=ReachTerrain.Shared;
            var p=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,7)
                .WithLanding(t.Nearest(new Vector2(-81,101)),t.Nearest(new Vector2(-5,101)),force);
            var s=new Skirmish(p){phase=Phase.Running};
            RunFor(s,65);
            int n=force==Opening.Industry?2:1;
            Check(s.earned>=340*6*n&&s.Staffed(0)==n,"starved bay "+s.earned+" "+s.Staffed(0));
            result+=$" {force} {s.Staffed(0)} working, income {s.earned}.";
            var truck=s.units.First(u=>u.kind==Kind.Mule&&u.side==0);
            var target=s.grid.Spawn(new Vector2(-106,80));
            Check(Send(s,0,Directive.Move,truck,target),"send mule");
            var aim=truck.goal;int tick=0;
            while(truck.directed&&tick++<30*75)s.Tick(Skirmish.Step);
            if(truck.directed||(truck.pos-aim).sqrMagnitude>=36){
                string near=string.Join(" ",s.units.Where(v=>v!=truck&&v.side==0&&(v.pos-truck.pos).sqrMagnitude<100)
                    .Select(v=>$"{v.kind}{v.id}:{v.pos}"));
                throw new Exception($"trapped truck {force} {truck.pos} toward {aim} yaw={truck.heading} next {string.Join(" ",truck.path.TakeLast(4))} near {near} power {t.Lot(p.landingA,4)}");
            }
            int income=s.earned;RunFor(s,70);
            Check(s.earned>=income+340*(n==1?4:12),"no further income "+force+" "+(s.earned-income)+" "+truck.pos);
            result+=$" Left yard in {tick/30f:F1}s and earned {s.earned-income} after resuming.";
        }
        return "PASS 65s west inlet."+result;
    }
    public static string Run(){
        int cleared=0,holds=0,privatePlans=0;
        var map=ReachTerrain.Shared;
        foreach(int hint in new[]{2,3,4,5,7,8}){
            Vector2 pad=ReachTerrain.Position(map.hints[hint-1]);
            foreach(bool hold in new[]{false,true}){
                var s=Game();
                var blocker=s.Spawn(Kind.Lancer,0,pad);
                var crew=s.Spawn(Kind.Grenadier,0,pad+Vector2.right*8);
                s.Refresh();
                if(hold)Check(Send(s,0,Directive.Hold,blocker),"hold");
                Check(Send(s,0,Directive.Establish,crew,pad),"order "+hint+" "+s.CampError(pad));
                Check(s.outposts.Count==1,"before arrival");
                if(hold){
                    RunFor(s,8);
                    Check(blocker.holding&&blocker.pos==pad&&s.outposts.Count==1&&s.outposts[0].waiting,
                        "displaced an explicit guard at "+hint);
                    Check(Send(s,0,Directive.Halt,blocker),"halt");
                    holds++;
                }
                RunFor(s,21);
                Check(s.Count(Kind.Relay,0)>0&&s.outposts.Count==0&&s.grid.Free(blocker.pos)&&
                    (blocker.pos-pad).sqrMagnitude>4*4,"blocked "+hint+" "+blocker.pos);
                cleared++;
            }
            var a=Game();var b=Game();
            var friend=a.units.First(u=>u.side==0&&!u.building&&u.weapon);
            Check(Send(a,0,Directive.Establish,friend,pad),"fog order");
            var enemy=a.units.First(u=>u.side==1&&!u.building&&u.weapon);
            Check(Send(a,1,Directive.Move,enemy,pad)&&Send(b,1,Directive.Move,b.Find(enemy.id),pad),"enemy move");
            Check((enemy.LastStop-b.Find(enemy.id).LastStop).sqrMagnitude<.001f,"fog leak");
            privatePlans++;
        }
        return $"PASS {cleared} worksites cleared, {holds} explicit holds preserved, {privatePlans} hidden plans unaffected";
    }
}
