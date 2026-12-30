using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Strait;

// A scripted player. No resources, vision or unit spawns outside the normal
// player commands. Run in Edit Mode to check the economic and victory paths.
public sealed class EstuaryStrategy
{
    readonly Skirmish s;
    readonly int size;
    readonly Vector2 home;
    readonly HashSet<int> committed=new();
    readonly int[] fields={6,2,4,10,8};
    int next,purchased;
    float rallyAt;
    bool Verbose;
    FieldRecord recording;
    bool Apply(FieldOrder order){
        if(!s.Execute(order,0))return false;
        recording?.Track(s,order);
        return true;
    }
    readonly System.Text.StringBuilder log=new();
    EstuaryStrategy(Operation mode,Challenge level,int groups){
        s=new Skirmish(new BattlePlan(mode,Sector.Delta,level,false,groups-1)){phase=Phase.Running};
        home=s.headquarters[0].pos;size=s.troops[0]-1;
    }
    bool Build(Kind kind,Vector2 where,int limit=12){
        if(s.Need(kind)!=null||s.funds[0]<kind.Info().price)return false;
        for(int r=0;r<=limit;r+=2){
            for(int n=0;n<(r==0?1:16);n++){
                var d=new Vector2(Mathf.Round(Mathf.Sin(n*.3926991f)*r),Mathf.Round(Mathf.Cos(n*.3926991f)*r));
                if(Apply(new FieldOrder{action=Directive.Build,kind=kind,point=where+d})){
                    if(Verbose)log.AppendLine($"T{s.time:F0} {kind}@{where+d}");
                    return true;
                }
            }
        }
        return false;
    }
    bool Act(Directive action,Vector2 pos,int[] ids=null,Formation f=Formation.Wedge){
        return Apply(new FieldOrder{action=action,point=pos,squad=ids,formation=f});
    }
    IEnumerable<Troop> Free()=>s.units.Where(u=>u.alive&&u.side==0&&u.weapon&&!u.building&&!u.engaged&&u.escort==null&&!committed.Contains(u.id));
    int[] Take(Vector2 p,int n)=>Free().OrderBy(u=>(p-u.pos).sqrMagnitude).Take(n).Select(u=>u.id).ToArray();
    bool Develop(){
        if(s.time<.2f)Act(Directive.Rally,new Vector2(-74,-5));
        if(s.Count(Kind.Smelter,0,true)==0){Build(Kind.Smelter,new Vector2(-92,9));return true;}
        if(s.Count(Kind.Dynamo,0,true)==0){Build(Kind.Dynamo,new Vector2(-100,-14));return true;}
        if(s.Count(Kind.Barracks,0,true)==0){Build(Kind.Barracks,new Vector2(-80,-19));return true;}
        if(s.Count(Kind.Foundry,0,true)==0){Build(Kind.Foundry,new Vector2(-78,9));return false;}
        int pendingPower=s.Count(Kind.Dynamo,0,true)-s.Count(Kind.Dynamo);
        if(s.capacity[0]+pendingPower*120-s.drain[0]<56||s.Low()&&pendingPower==0){
            if(pendingPower==0)Build(Kind.Dynamo,new Vector2(-103,-22),21);
        }
        if(next<fields.Length&&s.funds[0]>=920){
            int i=fields[next];
            var target=s.layout.ore[i];
            var ids=Take(target,i<8?3:9);
            if(ids.Length>=(i<8?2:8)&&Act(Directive.Expand,target,ids,Formation.Column))next++;
        }
        if(s.funds[0]<750)return false;
        if(s.Count(Kind.Relay,0,true)==0){Build(Kind.Relay,new Vector2(-92,-19),18);return false;}
        if(s.Count(Kind.Sentry,0,true)<(s.plan.Defence?7:3)&&s.funds[0]>780){
            var at=new Vector2(-80,-5+6*(s.Count(Kind.Sentry)%4-1));
            Build(Kind.Sentry,at,16);return false;
        }
        if(s.funds[0]>1350&&s.Count(Kind.Foundry,0,true)<3){
            var forward=s.Refinery(6);
            Build(Kind.Foundry,forward!=null&&!forward.constructing?forward.pos+Vector2.down*10:new Vector2(-105,0),21);
        }
        if(s.funds[0]>1350&&s.Count(Kind.Barracks,0,true)<3)Build(Kind.Barracks,new Vector2(-100,18),18);
        return false;
    }
    void Train(){
        foreach(var u in s.units){
            if(u.side!=0||!u.alive||u.constructing||u.kind!=Kind.Smelter||u.deposit<0)continue;
            if(s.Workers(0,u.deposit)<2&&!Enumerable.Range(0,s.queue.Count).Any(i=>s.queue[i].kind==Kind.Mule&&s.queue[i].preference==u.id)
                &&s.funds[0]>645)Apply(new FieldOrder{action=Directive.Buy,kind=Kind.Mule,target=u.id});
        }
        if(s.queue.Count>=9||s.Low())return;
        if(s.plan.Build&&s.Count(Kind.Foundry,0,true)==0&&s.funds[0]<1080)return;
        int n=Math.Min(4,Math.Max(1,s.MineCount()));
        for(int j=0;j<n;j++){
            var k=(purchased%7) switch{
                0 or 3=>Kind.Grenadier,2 or 4=>Kind.Lancer,5=>Kind.Rifle,_=>Kind.Volley
            };
            if(k==Kind.Volley&&s.Count(Kind.Relay)==0)k=s.Count(Kind.Foundry)>0?Kind.Lancer:Kind.Rifle;
            if(s.Need(k)!=null)k=Kind.Rifle;
            if(next<3&&s.MineCount()==1&&s.funds[0]<920+k.Info().price&&s.troops[0]>6)break;
            if(!Apply(new FieldOrder{action=Directive.Buy,kind=k}))break;
            purchased++;
        }
    }
    void Direct(int step){
        if(Develop())return;
        Train();
        foreach(var u in s.units)
            if(u.side==0&&u.building&&u.alive&&!u.repair&&!u.constructing&&u.hp<u.spec.hp*.8f)
                Apply(new FieldOrder{action=Directive.Maintain,target=u.id});
        if(s.repairReady[0]<=s.time){
            var victim=s.units.Where(u=>u.side==0&&u.alive&&!u.constructing&&u.hp<u.spec.hp*.62f).OrderBy(u=>(u.pos-home).sqrMagnitude).FirstOrDefault();
            if(victim!=null)Act(Directive.Repair,victim.pos);
        }
        if(step%2!=0)return;
        var enemy=s.units.Where(u=>u.visible&&u.side==1&&u.alive&&!u.building&&u.weapon)
            .OrderBy(u=>(u.pos-home).sqrMagnitude).FirstOrDefault();
        if(enemy!=null&&(enemy.pos-home).sqrMagnitude<(s.plan.Defence?60*60:36*36)){
            var ids=Take(enemy.pos,s.plan.Defence?36:17);
            if(ids.Length>=2)Act(Directive.Attack,enemy.pos,ids,Formation.Line);
            if(s.plan.Defence||(enemy.pos-home).sqrMagnitude<24*24)return;
        }
        if(s.plan.Defence)return;
        if(s.time<rallyAt)return;
        // Units that survived a push can join the next one.
        committed.RemoveWhere(id=>{
            var u=s.Find(id);
            return u==null||!u.alive||!u.directed&&!u.engaged;
        });
        if(s.plan.Capture){
            foreach(int point in new[]{0,1,2}){
                var objective=s.points[point];
                if(objective.owner==0&&!objective.contested)continue;
                var ids=Take(objective.pos,point==0?15:10);
                if(ids.Length<6)continue;
                Act(Directive.Attack,objective.pos,ids);
                foreach(int id in ids)committed.Add(id);
            }
            rallyAt=s.time+14;
        }else{
            var ids=Take(-home,52);
            int need=s.plan.Build?22:28;
            if(ids.Length<need)return;
            Act(Directive.Attack,-home,ids);
            foreach(int id in ids)committed.Add(id);
            rallyAt=s.time+14;
            if(Verbose)log.AppendLine($"T{s.time:F0} committed {ids.Length}");
        }
    }
    string Round(){
        int capacity=0,units=0,blocked=0,claimed=0,foe=0,buildings=0,active=0;
        var test=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<30*1200&&s.phase==Phase.Running;i++){
            if(i%60==0)Direct(i/60);
            s.Tick(Skirmish.Step);
            if(i%15!=0)continue;
            foreach(var u in s.units)if(u.alive&&!u.building&&!s.grid.Free(u.pos))blocked++;
            capacity=Math.Max(capacity,s.troops[0]);
            units=Math.Max(units,s.troops[0]+s.troops[1]);
            claimed=Math.Max(claimed,s.MineCount());
            foe=Math.Max(foe,s.MineCount(1));buildings=Math.Max(buildings,s.structures[0]);active=Math.Max(active,s.queue.Active);
            if(Verbose&&i%600==0)log.AppendLine($"T{s.time:F0} sites {s.structures[0]} funds {s.funds[0]} mines {s.MineCount()} force {s.troops[0]}/{s.troops[1]} free {Free().Count()} KP {s.kills}/{s.losses} core {s.headquarters[0].hp}/{s.headquarters[1].hp} queues {s.queue.Count}");
        }
        log.AppendLine($"{s.plan.mode} {s.plan.difficulty} start {size} {s.phase}/{s.result} {s.time:F1}s waves {s.waves} score {s.score[0]:F0}/{s.score[1]:F0} mines {claimed}/{foe} sites {buildings} parallel {active} income {s.earned} army {capacity} peak {units} blocked {blocked} cas {s.kills}/{s.losses} HQ {s.headquarters[0].hp}/{s.headquarters[1].hp} cpu {test.Elapsed.TotalSeconds:F2}");
        return log.ToString();
    }
    static string Sweep(Challenge c){
        string log="";
        foreach(var mode in new[]{Operation.Assault,Operation.Control,Operation.Frontier,Operation.Siege})log+=new EstuaryStrategy(mode,c,4).Round();
        return log;
    }
    // Two ways to play the large map without test reinforcements. Push
    // immediately, or bank several production cycles while defending at home.
    public static string Large(){
        var rounds=new System.Text.StringBuilder();
        foreach(var level in new[]{Challenge.Recruit,Challenge.Regular,Challenge.Veteran}){
            void Play(Operation mode,int hold){
                var round=new EstuaryStrategy(mode,level,8){rallyAt=hold};
                rounds.Append("large "+hold+" "+round.Round());
            }
            Play(Operation.Assault,0);
            Play(Operation.Control,0);
            Play(Operation.Assault,150);
            Play(Operation.Frontier,240);
        }
        return rounds.ToString();
    }
    // Recreate a mid-game from regular commands, at the last tick before
    // the player takes over. Never write to the user's save or replay slot.
    static void Survey(Skirmish s,byte[] memory){
        void Stamp(Vector2 position,float vision){
            float x=position.x+127.5f,y=position.y+127.5f;
            for(int j=Mathf.Max(0,Mathf.CeilToInt(y-vision));j<=Mathf.Min(255,y+vision);j++)
                for(int i=Mathf.Max(0,Mathf.CeilToInt(x-vision));i<=Mathf.Min(255,x+vision);i++)
                    if((x-i)*(x-i)+(y-j)*(y-j)<vision*vision){
                        int index=i+256*j;
                        memory[index>>3]|=(byte)(1<<(index&7));
                    }
        }
        foreach(var relay in s.points)if(relay.owner==0)Stamp(relay.pos,18);
        foreach(var u in s.units)if(u.alive&&u.side==0&&!u.constructing)Stamp(u.pos,s.Vision(u));
    }

    public static string Bake()=>Handover(true);
    public static string Inspect()=>Handover(false);
    static string Handover(bool write){
        var round=new EstuaryStrategy(Operation.Assault,Challenge.Regular,8){rallyAt=150};
        var s=round.s;
        var record=round.recording=new FieldRecord{
            plan=s.plan,initialFunds=2950,firstWave=85,survey=new byte[8192],handover=true,
            centre=new Vector2(-26,-1),bearing=0,zoom=60,formation=Formation.Wedge
        };
        // Deploy both flanks and the centre with real orders. Each wing
        // takes a share of the vehicles and infantry already at headquarters.
        var wingIds=new HashSet<int>[3];
        var trace=new System.Text.StringBuilder();
        void Stage(int wing,Vector2 destination){
            var pool=round.Free().Where(u=>u.pos.x< -32&&Mathf.Abs(u.pos.y)<37&&
                wingIds.All(t=>t==null||!t.Contains(u.id))).OrderBy(u=>(u.pos-destination).sqrMagnitude).ToList();
            var lead=pool.Where(u=>!u.kind.Infantry()).Take(12);
            var foot=pool.Where(u=>u.kind.Infantry()).Take(13);
            var force=lead.Concat(foot).Concat(pool).Distinct().Take(25).OrderBy(u=>u.id).Select(u=>u.id).ToArray();
            if(force.Length!=25||!round.Apply(new FieldOrder{action=Directive.Move,point=destination,
                formation=Formation.Wedge,direction=91,squad=force}))throw new Exception("staging "+wing+" available "+force.Length);
            wingIds[wing]=new HashSet<int>(force);
        }
        for(int i=0;i<3600;i++){
            if(i%60==0)round.Direct(i/60);
            if(i==30*70)Stage(1,new Vector2(-65,49));
            if(i==30*72)Stage(2,new Vector2(-66,-50));
            if(i==30*89)Stage(0,new Vector2(-59,-3));
            // Move the exposed southern picket back under refinery cover
            // before the enemy vanguard gets a clear shot across the fork.
            if(i==30*112){
                var south=new Vector2(-16,-20);
                var guard=round.Free().Where(u=>u.kind==Kind.Rifle&&(u.pos-south).sqrMagnitude<16)
                    .OrderBy(u=>(u.pos-south).sqrMagnitude).First();
                if(!write)trace.AppendLine($"cover: {guard.id} at {guard.pos}");
                if(!round.Act(Directive.Move,new Vector2(-20,-34),new[]{guard.id}))
                    throw new Exception("picket deployment");
            }
            s.Tick(Skirmish.Step);
            if(i%30==0)Survey(s,record.survey);
        }
        Survey(s,record.survey);
        var units=s.units.Where(u=>u.alive&&u.weapon&&!u.building&&u.side==0).ToList();
        trace.AppendLine($"hand {units.Count} own + {s.Count(Kind.Mule)} trucks. Combined {s.troops.Sum()} mines {s.MineCount()}, {s.structures[0]} sites, lost {s.losses}, engaged {units.Count(u=>u.engaged)}");
        if(write&&(units.Count!=125||s.Count(Kind.Mule)!=12||s.MineCount()!=6||s.structures[0]!=22||
           s.troops.Sum()!=249||s.phase!=Phase.Running||s.Low()))throw new Exception("review handover strength "+trace);
        int[] count=new int[6];
        void Assign(int wing,IEnumerable<Troop> force){
            foreach(var u in force.ToList()){
                if(!units.Remove(u))throw new Exception("duplicate wing");
                record.locals.Add(new FieldRecord.LocalUnit{id=u.id,groups=1<<wing,selected=wing==0});
                count[wing]++;
            }
        }
        for(int i=0;i<3;i++){
            var section=units.Where(u=>wingIds[i].Contains(u.id)).ToList();
            var centre=section.Aggregate(Vector2.zero,(p,u)=>p+u.pos)/section.Count;
            trace.AppendLine($"team {i+1} count {section.Count}, centre {centre:F1} radius {section.Max(u=>Vector2.Distance(centre,u.pos)):F1}, settling {section.Count(u=>u.directed)}");
            Assign(i,section);
        }
        Assign(4,units.Where(u=>u.pos.y>37||u.pos.x> -26&&u.pos.y>0));
        Assign(5,units.Where(u=>u.pos.y< -37||u.pos.x> -26));
        Assign(3,units);
        if(write&&(!count.SequenceEqual(new[]{25,25,25,26,12,12})||record.locals.Count!=125))throw new Exception("review wings "+string.Join("/",count));
        record.locals.Sort((a,b)=>a.id.CompareTo(b.id));
        record.until=s.ticks;record.signature=DuelLink.Signature(s);
        string json=JsonUtility.ToJson(record);
        var clone=JsonUtility.FromJson<FieldRecord>(json);
        var copy=new Skirmish(clone.plan){phase=Phase.Running};
        for(int i=0;i<record.until;i++){clone.Feed(copy);copy.Tick(Skirmish.Step);}
        clone.Feed(copy);
        if(DuelLink.Signature(copy)!=record.signature)throw new Exception("orders do not reproduce the battle");
        {
            var active=copy.units.Where(t=>t.side==0&&t.alive&&!t.building).ToList();
            var labels=active.ToDictionary(t=>t,t=>$"{t.id} {t.kind}@{t.pos:F1} hp {t.hp:F0}/{t.spec.hp:F0} d {t.directed}");
            for(int tick=1;tick<=150;tick++){
                copy.Tick(Skirmish.Step);
                foreach(var u in active.Where(t=>!t.alive).ToList()){
                    if(tick<=45)throw new Exception($"unavoidable casualty +{tick}: {labels[u]}");
                    if(!write)trace.AppendLine($"loss +{tick}: {labels[u]}");
                    active.Remove(u);
                }
            }
        }
        if(write){
            const string path="Assets/Resources/Front/WestBank.bytes";
            System.IO.File.WriteAllText(path,json,new System.Text.UTF8Encoding(false));
            UnityEditor.AssetDatabase.ImportAsset(path,UnityEditor.ImportAssetOptions.ForceSynchronousImport);
        }
        return trace.ToString()+$"PASS takeover {record.commands.Count} orders, {record.until} ticks, {s.troops.Sum()} mobile, 6 mines, {s.funds[0]} funds, platoons {string.Join("/",count)}, signature {record.signature}";
    }
    public static string Run()=>Sweep(Challenge.Regular);
    public static string Full()=>Sweep(Challenge.Recruit)+Sweep(Challenge.Regular)+Sweep(Challenge.Veteran);
    public static string Economy()=>new EstuaryStrategy(Operation.Frontier,Challenge.Regular,1){Verbose=true}.Round();
    public static string Fort()=>new EstuaryStrategy(Operation.Siege,Challenge.Regular,1){Verbose=true}.Round();
}
