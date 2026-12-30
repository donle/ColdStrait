using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Scripted solo players. Use the same accepted orders and stock budgets
// as a real game, no extra spawns, scouting data or changes to combat.
public static class ReachMatches {
    static string Play(string code,bool economic,int limit=900,bool defend=false,string series="MATCH"){
        var balance=series=="MIRROR"||series=="HOLDOUT"?new Balance():null;
        if(!LandingCode.Read(code,false,out var plan))throw new Exception(code);
        var record=series=="REBUILD"?new FieldRecord{plan=plan}:null;
        var s=new Skirmish(plan){phase=Phase.Running};
        var hq=s.layout.Base(0);var enemy=s.layout.Base(1);
        var map=s.layout.terrain;
        int start=map.Drop(plan,0),commands=0,peak=0,sites=0,mines=0,blocked=0;
        int repeat=0,extra=0,first=0,source=0;
        var nearest=Enumerable.Range(2,18).OrderBy(i=>(s.layout.ore[i]-hq).sqrMagnitude).ToArray();
        bool Send(Directive order,Vector2 p=default,int[] units=null,Kind k=Kind.Rifle,int id=0){
            var entry=new FieldOrder{action=order,point=p,squad=units,kind=k,target=id};
            if(!s.Execute(entry,0))return false;
            record?.Track(s,entry);
            commands++;return true;
        }
        int[] Idle(int n=144)=>s.units.Where(t=>t.side==0&&t.alive&&!t.building&&t.weapon&&!t.engaged&&!t.directed&&t.escort==null)
            .OrderBy(t=>(t.pos-hq).sqrMagnitude).Take(n).Select(t=>t.id).ToArray();
        bool Build(Kind k,Vector2 origin){
            if(s.funds[0]<k.Info().price||s.Need(k)!=null)return false;
            for(int r=0;r<=26;r++)
                for(int j=0;j<Math.Max(1,r*7);j++){
                    Vector2 p=origin;
                    if(r>0)p+=new Vector2(Mathf.Round(Mathf.Sin(j*6.283185f/(7*r))*r),Mathf.Round(Mathf.Cos(j*6.283185f/(7*r))*r));
                    if(s.Invalid(k,p,0,true)==null&&Send(Directive.Build,p,k:k))return true;
                }
            return false;
        }
        void Think(int time){
            if(plan.Build&&source<4){
                var stages=new[]{Kind.Smelter,Kind.Dynamo,Kind.Barracks,Kind.Foundry};
                if(Build(stages[source],map.Lot(start,new[]{0,4,3,2}[source])))source++;
                return;
            }
            if(s.Low())Build(Kind.Dynamo,hq);
            if(time%12==0){
                var core=s.headquarters[0];
                if(core.hp<core.spec.hp&&!core.repair)Send(Directive.Maintain,id:core.id);
                if(core.hp<core.spec.hp*.86f&&s.repairReady[0]<=s.time)Send(Directive.Repair,hq);
            }
            if(economic&&extra<2&&time>=(plan.Build?36:3)&&s.funds[0]>=1400){
                var detachment=Idle(5);
                if(detachment.Length>=4&&Send(Directive.Expand,s.layout.ore[nearest[extra]],detachment))extra++;
            }
            if(s.Count(Kind.Mule,0)<2&&s.funds[0]>=760&&time<30&&!s.queue.AnyMule()){
                Send(Directive.Buy,k:Kind.Mule);
            }
            if(s.funds[0]>=1600&&s.Count(Kind.Foundry,0,true)<(economic?3:2)&&time>=12){
                var front=s.Refinery(nearest[0]);
                Build(Kind.Foundry,front!=null&&!front.constructing?front.pos:hq);
            }
            if(s.funds[0]>1100&&time>20&&s.Count(Kind.Barracks,0,true)<2)
                Build(Kind.Barracks,hq);
            if(plan.Defence){
                if(s.Count(Kind.Sentry,0,true)<5&&s.funds[0]>=840)
                    Build(Kind.Sentry,hq+(enemy-hq).normalized*14);
                if(defend){
                    if(time==0)Send(Directive.Rally,s.grid.Spawn(hq+(enemy-hq).normalized*14));
                    if(time>21&&s.funds[0]>1610&&s.Count(Kind.Relay,0,true)==0)
                        Build(Kind.Relay,hq);
                    foreach(var u in s.units)if(u.side==0&&u.alive&&u.building&&!u.constructing&&
                        !u.repair&&u.hp<u.spec.hp*.80f&&s.funds[0]>=200)Send(Directive.Maintain,id:u.id);
                    var threat=s.units.Where(u=>u.side==1&&u.spotted&&u.alive&&!u.building&&u.weapon&&
                        (u.pos-hq).sqrMagnitude<32*32).OrderBy(u=>(u.pos-hq).sqrMagnitude-(u.kind==Kind.Volley?480:0)).FirstOrDefault();
                    if(threat!=null){
                        int[] defenders=Idle(24);
                        if(defenders.Length>=3)Send(Directive.Attack,threat.pos,defenders);
                        if(s.repairReady[0]<=time&&s.headquarters[0].hp<s.headquarters[0].spec.hp*.73f)
                            Send(Directive.Repair,hq);
                    }
                    if(s.Count(Kind.Relay,0)>0&&s.funds[0]>=1550&&s.queue.Count<4&&
                       s.Count(Kind.Volley,0)*4<s.Count(Kind.Lancer,0)+3)Send(Directive.Buy,k:Kind.Volley);
                }
            }
            if(s.queue.Count<5){
                if(s.funds[0]>=Kind.Lancer.Info().price)Send(Directive.Buy,k:Kind.Lancer);
                if(s.funds[0]>=250)Send(Directive.Buy,k:repeat++%3==0?Kind.Rifle:Kind.Grenadier);
            }
            if(plan.Defence||time<(plan.Build?57:6))return;
            if(plan.Capture){
                foreach(var point in s.points.OrderBy(p=>(p.pos-hq).sqrMagnitude)){
                    if(point.owner==0&&!point.contested)continue;
                    var squad=Idle(12);
                    if(squad.Length>=5)Send(Directive.Attack,point.pos,squad);
                }
                return;
            }
            var troop=Idle();
            if(troop.Length>=(time>=180?6:10))Send(Directive.Attack,enemy,troop);
            if(time>60&&time%12==0&&s.scanReady[0]<=time)Send(Directive.Scan,enemy);
        }
        for(int tick=0;tick<30*limit&&s.phase==Phase.Running;tick++){
            if(tick%90==0)Think(tick/30);
            s.Tick(Skirmish.Step);
            if(tick%30!=0)continue;
            if(tick%300==0)balance?.Sample(s);
            peak=Math.Max(peak,s.troops[0]+s.troops[1]);
            mines=Math.Max(mines,s.MineCount(0));sites=Math.Max(sites,s.structures[0]);
            if(first==0&&s.kills+s.losses>0)first=tick/30;
            foreach(var u in s.units)if(!u.building&&u.alive&&!s.grid.Free(u.pos))blocked++;
        }
        if(record!=null){
            // Store only the human player's accepted orders. All opponent
            // production, capture assignments and site choices must repeat.
            record.until=s.ticks;
            record.signature=DuelLink.Signature(s);
            var copy=JsonUtility.FromJson<FieldRecord>(JsonUtility.ToJson(record));
            var replay=new Skirmish(copy.plan){phase=Phase.Running};
            for(int i=0;i<copy.until&&replay.phase==Phase.Running;i++){
                copy.Feed(replay);
                replay.Tick(Skirmish.Step);
            }
            int signature=DuelLink.Signature(replay);
            if(replay.ticks!=copy.until||s.phase==Phase.Running||replay.phase!=s.phase||replay.result!=s.result||
               signature!=copy.signature||copy.commands.Count!=commands||s.kills!=replay.kills||s.losses!=replay.losses||
               !s.score.SequenceEqual(replay.score)||!s.funds.SequenceEqual(replay.funds)||!s.troops.SequenceEqual(replay.troops))
                throw new Exception("Replay changed the outcome of "+code);
            return $"REBUILD {code} ticks={s.ticks} orders={commands} signature={signature} result={s.phase}.{s.result} kills={s.kills} losses={s.losses}\n";
        }
        return $"{series} {code} rule={plan.mode} level={plan.difficulty} expansion={economic} time={s.time:F1} result={s.phase}.{s.result} orders={commands} first={first} peak={peak} sites={sites} mines={mines} kills={s.kills} losses={s.losses} blocked={blocked} towers={s.score[0]:F0}/{s.score[1]:F0}{balance}\n";
    }
    static bool AnyMule(this TrainingLine queue){
        for(int i=0;i<queue.Count;i++)if(queue[i].kind==Kind.Mule)return true;
        return false;
    }
    static string Set(int level){
        var output=new StringBuilder();
        foreach(var pair in new[]{("-22,84/-45,-94",true),("-122,76/-109,-5",false),("113,78/10,-52",true),("84,-64/-122,76",false)})
        foreach(int mode in new[]{1,2,3,4}){
            string cfg=mode==3?"11":mode==4?"12":mode==2?"43":pair.Item2?"44":"42";
            output.Append(Play($"R41/{pair.Item1}/{mode}{level}{cfg}",pair.Item2));
        }
        return output.ToString();
    }
    public static string Defence(){
        var output=new StringBuilder();
        for(int level=1;level<=3;level++)
        foreach(var pair in new[]{"-22,84/-45,-94","-122,76/-109,-5","113,78/10,-52","84,-64/-122,76"})
            output.Append(Play($"R41/{pair}/4{level}12",true,defend:true).Replace("MATCH ","GUARD "));
        return output.ToString();
    }
    // Count only the public outcome and sampled economy. The player script
    // never sees the opponent's stock, queue, unscouted units or statistics.
    sealed class Balance {
        int samples;
        readonly int[] tanks=new int[2],soldiers=new int[2],idle=new int[2],pads=new int[2],
            idleAtHome=new int[2],lack=new int[2],bank=new int[2],live=new int[2],guns=new int[2],stop=new int[2];
        public void Sample(Skirmish s){
            samples++;
            for(int i=0;i<2;i++){
                live[i]+=s.troops[i];bank[i]+=s.funds[i];
                pads[i]+=s.Count(Kind.Foundry,i);tanks[i]+=s.Count(Kind.Lancer,i);
                guns[i]+=s.Count(Kind.Volley,i);
                if(s.Low(i))lack[i]++;
                foreach(var u in s.units)if(u.side==i&&!u.building&&u.weapon&&u.alive&&u.escort==null){
                    if(u.kind.Infantry())soldiers[i]++;
                    if(u.engaged||u.directed)continue;
                    idle[i]++;
                    if((u.pos-s.layout.Base(i)).sqrMagnitude<37*37)idleAtHome[i]++;
                    if(s.points.Any(p=>p.owner==i&&(p.pos-u.pos).sqrMagnitude<9*9))stop[i]++;
                }
            }
        }
        public override string ToString(){
            string Mean(int[] pair)=>FormattableString.Invariant($"{pair[0]/(float)samples:F1}/{pair[1]/(float)samples:F1}");
            return $" mean={Mean(live)} foot={Mean(soldiers)} tanks={Mean(tanks)} arty={Mean(guns)} bank={Mean(bank)} idle={Mean(idle)} home={Mean(idleAtHome)} towersIdle={Mean(stop)} low={lack[0]}/{lack[1]} plants={Mean(pads)}";
        }
    }

    // Pair every engagement with a second game from the other side. The
    // holdout uses different sites, army sizes and opening compositions.
    static string Survey(bool flip,bool varied){
        var sites=varied
            ?new[]{("-122,76/113,78",3,1),("113,78/124,-23",4,2),("-45,-94/84,-64",6,3),("10,-52/-109,-5",2,4),
                   ("-4,-109/130,89",5,1),("-109,-5/-22,84",3,2),("-45,-94/124,-23",6,3),("-122,76/10,-52",4,4)}
            :new[]{("-22,84/-45,-94",4,3),("-122,76/-109,-5",4,3),("113,78/10,-52",4,3),("84,-64/-122,76",4,3),
                   ("72,-5/72,71",4,3),("-122,-67/-122,90",4,3),("0,-115/0,125",4,3),("98,63/-32,-93",4,3)};
        var rows=new StringBuilder();
        for(int i=0;i<sites.Length;i++){
            var (pair,wings,arm)=sites[i];
            string[] p=pair.Split('/');
            string key=flip?p[1]+"/"+p[0]:pair;
            rows.Append(Play($"R41/{key}/23{wings}{arm}",i%2==0,series:varied?"HOLDOUT":"MIRROR"));
        }
        return rows.ToString();
    }
    public static string Positions()=>Survey(false,false);
    public static string Swapped()=>Survey(true,false);
    public static string Bays()=>Survey(false,true);
    public static string Ridges()=>Survey(true,true);
    public static string Replays(){
        var rows=new StringBuilder();
        foreach(string deploy in new[]{"-122,76/-109,-5/2343","0,-115/0,125/2343","-122,76/10,-52/2344","10,-52/-109,-5/2324"})
            rows.Append(Play("R41/"+deploy,true,series:"REBUILD"));
        return rows.ToString();
    }
    public static string Extended()=>Play("R41/113,78/10,-52/3311",true,1500);
    public static string Recruit()=>Set(1);
    public static string Run()=>Set(2);
    public static string Veteran()=>Set(3);
}
