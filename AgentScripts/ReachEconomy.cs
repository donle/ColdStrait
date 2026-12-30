using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;
using Grid=Strait.Grid;

// Field orders only. For uncontested site measurements remove the other army
// and its starting buildings, leaving the victory objective alive off-grid.
public static class ReachEconomy
{
    static Skirmish Isolated(int hint,int other,int groups=0,Operation mode=Operation.Assault,Opening type=Opening.Combined){
        var t=ReachTerrain.Shared;
        var plan=new BattlePlan(mode,Sector.Reach,Challenge.Regular,true,groups).WithLanding(t.hints[hint-1],t.hints[other-1],type);
        if(!plan.ValidStart)throw new Exception($"invalid {hint}/{other}");
        var s=new Skirmish(plan){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=0);s.Refresh();
        return s;
    }
    static void Advance(Skirmish s,float seconds){
        for(int n=0;n<Math.Round(seconds*30);n++)s.Tick(Skirmish.Step);
    }
    static void Require(bool b,string cause){if(!b)throw new Exception(cause);}
    static int[] Party(Skirmish s,int take=8,int skip=0)=>s.units.Where(u=>!u.building&&u.side==0&&u.weapon).Skip(skip).Take(take).Select(u=>u.id).ToArray();
    static bool Call(Skirmish s,Directive action,Vector2 at,int[] squad=null)=>s.Execute(new FieldOrder{action=action,point=at,squad=squad},0);
    static Vector2 Site(Skirmish s,Vector2 around,Kind kind,bool remote=false,float min=0,float max=29){
        for(int i=0;i<max;i++)
            for(int n=0;n<Math.Max(1,i*7);n++){
                float a=n*6.283185f/Math.Max(1,i*7);
                Vector2 p=around+new Vector2(Mathf.Round(Mathf.Sin(a)*i),Mathf.Round(Mathf.Cos(a)*i));
                if(!s.layout.Contains(p)||(p-around).magnitude<min)continue;
                if((remote?s.CampError(p):s.Invalid(kind,p))==null&&(remote||s.grid.Linked(around,p)))return p;
            }
        throw new Exception($"no site for {kind} near {around}");
    }
    public static string Mines()=>Deposits(false);
    public static string Columns()=>Deposits(true);
    static string Deposits(bool columns){
        var output=new StringBuilder();
        int failures=0,paid=0;
        for(int i=2;i<20;i++){
            int a=columns?4:i%2==0?1:6,b=columns?2:i%2==0?6:1;
            var s=Isolated(a,b,columns?3:0,Operation.Control);
            var ore=s.layout.ore[i];
            Require(Call(s,Directive.Expand,ore,Party(s,columns?40:6)),"order "+i);
            var plan=s.expeditions[0,i].pad;
            float started=0,first=0;
            while(s.time<260){
                Advance(s,.5f);
                var u=s.Refinery(i);
                if(u==null&&s.expeditions[0,i]==null)break;
                if(u!=null&&started==0)started=s.time;
                if(s.RecentCargo(i)>0){first=s.time;break;}
                if(started!=0&&s.time>started+55)break;
            }
            Advance(s,25);
            int value=s.RecentCargo(i);
            var mine=s.Refinery(i);
            bool pass=first>0&&s.Staffed(i)==1&&value>=s.YieldAt(i)*2&&value%s.YieldAt(i)==0;
            if(!pass)failures++;else paid+=value;
            output.AppendLine($"MINE start={a} crew={(columns?40:6)} deposit={i+1} rich={s.layout.Rich(i)} build={started} first={first} receipts={value} staffed={s.Staffed(i)} valid={pass}"+(pass?"":$" pad={plan} ore={ore} actual={mine?.pos} message={s.message}"));
        }
        return output+$"Failures={failures} income={paid}";
    }
    static void Disband(Skirmish s,int[] squad){foreach(var id in squad)s.Find(id).hp=0;}
    public static string Reversals(){
        var s=Isolated(1,6,2);
        var p=Site(s,s.layout.Base(1),Kind.Relay,true);
        var squad=Party(s);
        int start=s.funds[0];
        Require(!Call(s,Directive.Establish,p),"no squad");
        Require(Call(s,Directive.Establish,p,squad)&&s.funds[0]==start-Skirmish.OutpostCost&&s.outposts.Count==1,"payment");
        Require(Call(s,Directive.Establish,p+Vector2.up)&&s.funds[0]==start+3*(s.ticks/30)&&s.outposts.Count==0,"cancel");
        Require(Call(s,Directive.Establish,p,squad)&&Call(s,Directive.Halt,default,squad),"halt");
        Advance(s,.5f);
        Require(s.funds[0]==start+3*(s.ticks/30)&&s.outposts.Count==0,"recall refund");
        Require(Call(s,Directive.Establish,p,squad)&&Call(s,Directive.Move,s.layout.Base(0),squad),"reassign");
        Advance(s,.5f);
        Require(s.funds[0]==start+3*(s.ticks/30)&&s.outposts.Count==0,"reassign refund");
        Require(Call(s,Directive.Establish,p,squad),"disband");Disband(s,squad);Advance(s,.5f);
        Require(s.funds[0]==start+3*(s.ticks/30)&&s.outposts.Count==0,"casualty refund");
        squad=Party(s);
        Require(Call(s,Directive.Establish,p,squad),"deadline");
        s.outposts[0].deadline=s.time+.4f;Advance(s,.5f);
        Require(s.funds[0]==start+3*(s.ticks/30)&&s.outposts.Count==0,"timeout refund");
        s.funds[0]=Skirmish.OutpostCost-1;
        Require(!Call(s,Directive.Establish,p,squad)&&s.outposts.Count==0,"below cost");
        s.funds[0]=start;
        var hidden=s.Spawn(Kind.Relay,1,p);
        s.Refresh();s.Reveal();
        Require(!hidden.spotted&&s.CampError(p)==null&&Call(s,Directive.Establish,p,squad),"hidden site leaked");
        hidden.spotted=true;
        Require(Call(s,Directive.Establish,p)&&s.funds[0]==start&&s.CampError(p)!=null,"visible site");
        return $"PASS payment {Skirmish.OutpostCost}, cancel, halt, move, casualty, deadline, minimum funds and hidden footprint";
    }

    public static string Island(){
        var s=Isolated(6,1,0,Operation.Control);
        var p=s.layout.ore[13];
        var list=Party(s,6);
        var log=new StringBuilder();
        Require(Call(s,Directive.Expand,p,list),"order");
        var job=s.expeditions[0,13];
        log.AppendLine($"ore={p} pad={job.pad} price={s.funds[0]}");
        for(int i=0;i<6;i++){
            Advance(s,8);
            log.Append($"\nT{s.time} wait={job.waiting} ");
            foreach(int id in list){
                var u=s.Find(id);log.Append($" #{id}={u.pos:F1} {(u.pos-p).magnitude:F1}m{(u.directed?"*":"")}");
            }
        }
        foreach(var u in s.units.Where(u=>!list.Contains(u.id)&&(u.pos-p).magnitude<27))
            log.Append($"\n{u.kind} {u.pos:F1} to {(u.directed?u.goal:u.pos):F1}");
        return log.ToString();
    }
    public static string Fronts(){
        var lines=new StringBuilder();
        foreach(var pair in new[]{(3,8),(1,6),(2,1),(6,4),(4,7),(7,4),(8,5),(5,1)}){
            var s=Isolated(pair.Item1,pair.Item2,1);
            Vector2 aim=s.layout.Base(1),basePoint=s.layout.Base(0);
            var p=Site(s,aim,Kind.Relay,true);
            Require(s.Invalid(Kind.Relay,p)!=null,"site already owned");
            Require(Call(s,Directive.Establish,p,Party(s,8)),"order");
            while(s.Count(Kind.Relay)==0&&s.time<260)Advance(s,1);
            if(s.Count(Kind.Relay)==0){lines.AppendLine($"FAILED {pair} {p} {s.message}");continue;}
            float built=s.time;
            var power=Site(s,p,Kind.Dynamo);
            Require(s.Place(Kind.Dynamo,power),s.message);
            var here=Site(s,p,Kind.Foundry,false,25,35);
            Require(s.Place(Kind.Foundry,here),s.message);
            while(s.Count(Kind.Foundry)<2&&s.time<built+52)Advance(s,1);
            var factory=s.Closest(here,0,Kind.Foundry);
            Require(factory!=null&&factory.pos==here,"factory");
            Require(s.Order(Kind.Lancer,0,factory.id),"order tank");
            int previous=s.units.Max(u=>u.id);
            for(int n=0;n<60*30&&s.completed==0;n++)s.Tick(Skirmish.Step);
            var tank=s.units.FirstOrDefault(u=>u.id>previous&&u.kind==Kind.Lancer);
            Require(tank!=null&&(tank.pos-here).magnitude<19&&s.grid.Free(tank.pos),"tank arrival");
            var extent=(here-basePoint).magnitude;
            lines.AppendLine($"SITE {pair.Item1}>{pair.Item2} start={basePoint} post={p} built={built} foundry={here} extent={extent:F1} lancer={tank.pos:F1} time={s.time:F1} funds={s.funds[0]}");
        }
        return lines.ToString();
    }
    public static string Inspect(){
        var s=Isolated(6,1,0,Operation.Control);
        var ore=s.layout.ore[13];var list=Party(s,6);
        Require(Call(s,Directive.Expand,ore,list),"order");
        Advance(s,18);
        var output=new StringBuilder();var r=Kind.Smelter.Info().radius;
        for(int ring=8;ring<=19;ring++){
            var stat=new int[8];
            string details="";
            for(int i=0;i<48;i++){
                float a=i*7.5f*Mathf.Deg2Rad;
                Vector2 d=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                Vector2 p=ore+new Vector2(Mathf.Round(d.x*ring),Mathf.Round(d.y*ring));
                if(!s.grid.Lot(p,r)||s.grid.Shore(ore)!=s.grid.Shore(p))continue;
                stat[0]++;
                if(!s.grid.Clear(ore,p))continue;
                stat[1]++;
                bool room=s.grid.Clear(ore,p,2);
                if(room)stat[2]++;
                if(s.points.Any(t=>(p-t.pos).magnitude<10)||s.layout.ore.Any(t=>(p-t).magnitude<7))continue;
                stat[3]++;
                var block=s.units.FirstOrDefault(t=>Grid.Near(t.pos,p,t.spec.radius+r+.69f));
                var lane=s.units.FirstOrDefault(t=>!t.building&&(ore+d*Mathf.Clamp(Vector2.Dot(t.pos-ore,d),0,ring-3)-t.pos).magnitude<4.15f);
                if(block==null)stat[4]++;
                if(lane==null)stat[5]++;
                if(block==null&&lane==null){
                    stat[6]++;if(room)stat[7]++;
                    if(details.Length<96)details+=$" {p:F0}:{(room?2:1)}";
                }
            }
            output.AppendLine($"{ring} {string.Join("/",stat)}{details}");
        }
        return output.ToString();
    }
    // Different legal pairs across all three banks, both point layouts and
    // both player orientations. Count only successful unload transactions.
    public static string Openings(){
        var log=new StringBuilder();
        var sites=ReachTerrain.Shared;
        int failures=0;
        foreach(var op in new[]{Operation.Frontier,Operation.Control,Operation.Assault}){
            int count=0,cargo=0,fields=0,workers=0;
            var dice=new System.Random(24132);
            int lowest=int.MaxValue,highest=0;
            for(int i=0;i<80;i++){
                var plan=sites.Roll(new BattlePlan(op,Sector.Reach,Challenge.Regular,true,i%4),
                    (Approach)(i%4),dice);
                plan=plan.WithLanding(plan.landingA,plan.landingB,(Opening)(i%4));
                int side=i/4%2;
                var s=new Skirmish(plan,null,side){phase=Phase.Running};
                int expected=plan.opening==Opening.Industry?2:1;
                Advance(s,29);
                var money=s.RecentCargo(side);
                if(money<(plan.Build?204:340*expected)||!plan.Build&&s.Staffed(side)!=expected){
                    failures++;log.AppendLine($"SLOW {op} {side} base={s.layout.Base(side)} vein={s.layout.ore[side]} income={money} staffed={s.Staffed(side)} expected={expected}");
                }
                cargo+=money;
                lowest=Math.Min(lowest,money);
                highest=Math.Max(highest,money);
                if(plan.Build){
                    var spot=sites.Lot(sites.Drop(plan,side),0);
                    if(s.Invalid(Kind.Smelter,spot,side)!=null)spot=Site(s,s.layout.ore[side],Kind.Smelter,false,8,13);
                    var initial=s.earned;
                    Require(s.Place(Kind.Smelter,spot,side),"build refused "+spot);
                    Advance(s,33);
                    var plant=s.Refinery(side,side);
                    if(plant==null||s.earned-initial<340||s.Staffed(side)<1){
                        failures++;log.AppendLine($"SETUP {op} {side} base={s.layout.Base(side)} spot={spot} vein={s.layout.ore[side]} income={s.earned-initial} staffed={s.Staffed(side)}");
                    }
                }
                fields+=s.MineCount(side);workers+=s.Staffed(side);count++;
            }
            log.AppendLine($"START {op} pairs={count} income={cargo} low={lowest} high={highest} mines={fields} workers={workers}");
        }
        return log+$"OPEN errors={failures}";
    }
    public static string Simultaneous(){
        var lines=new StringBuilder();
        int failed=0;
        for(int j=1;j<=8;j++){
            int[] enemy={6,4,8,7,1,1,4,3};
            var s=Isolated(j,enemy[j-1],7);
            // Ten independent orders paid out of a single test budget.
            s.funds[0]=10*Kind.Smelter.Info().price;
            var deposits=Enumerable.Range(2,18).OrderBy(i=>(s.layout.ore[i]-s.layout.Base(0)).sqrMagnitude).Take(10).ToArray();
            foreach(int i in deposits){
                int wing=Array.IndexOf(deposits,i);
                if(!Call(s,Directive.Expand,s.layout.ore[i],Party(s,8,wing*8)))lines.AppendLine($"REJECT {j} {i+1} {s.message}");
            }
            Advance(s,145);
            int paying=0;
            foreach(int i in deposits){
                if(s.RecentCargo(i)>0){paying++;continue;}
                var job=s.expeditions[0,i];
                var mine=s.Refinery(i);
                var name=job!=null?job.waiting?"needs-space":"pending":mine!=null?"no-cargo":"no-orders";
                var crew=job!=null?s.units.Where(u=>u.escort==job).ToArray():Array.Empty<Troop>();
                var closest=crew.Length>0?crew.Min(u=>(u.pos-s.layout.ore[i]).magnitude):0;
                lines.AppendLine($"BLOCK {j} {i+1} {name} vein={s.layout.ore[i]} site={job?.pad??mine?.pos} stand={s.Staffed(i)} closest={closest:F1} moving={crew.Count(u=>u.directed)}");
                failed++;
            }
            lines.AppendLine($"MULTI opening={j} sites={s.MineCount()} paying={paying} earned={s.earned} forces={s.troops[0]}");
        }
        return lines+$"MULTI errors={failed}";
    }
    public static string Detail(){
        var report=new StringBuilder();
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        foreach(int weight in new[]{125,118}){
            var s=Isolated(8,3,7);s.funds[0]=9200;
            var search=s.grid.GetType().GetField("search",flags).GetValue(s.grid);
            search.GetType().GetField("estimateWeight",flags)?.SetValue(search,weight);
            var sorted=Enumerable.Range(2,18).OrderBy(i=>(s.layout.ore[i]-s.layout.Base(0)).sqrMagnitude).Take(10).ToArray();
            for(int n=0;n<10;n++)Call(s,Directive.Expand,s.layout.ore[sorted[n]],Party(s,8,n*8));
            report.AppendLine("weight "+weight);
            for(int t=0;t<210;t+=5){
                Advance(s,5);
                var truck=s.units.FirstOrDefault(u=>u.kind==Kind.Mule&&u.deposit==18);
                if(truck==null){if(t%25==0)report.AppendLine("no truck, expected "+s.Refinery(18)?.pos);continue;}if(t<40)continue;
                if(t%25==0||t==45){
                    var np=typeof(Troop).GetField("shovel",flags).GetValue(truck);
                    var hp=typeof(Troop).GetField("hopper",flags).GetValue(truck);
                    var bay=typeof(Troop).GetField("lane",flags).GetValue(truck);
                    report.Append($"T{s.time} lane={bay} pos={truck.pos:F2} ore={truck.ore} shovel={np} hopper={hp} recent={s.RecentCargo(18)} ");
                    foreach(var item in s.units.Where(u=>u!=truck&&(u.pos-truck.pos).sqrMagnitude<7*7))report.Append($" #{item.id} {item.kind} {item.pos:F1} ");
                    report.AppendLine();
                }
            }
        }
        return report.ToString();
    }
}
