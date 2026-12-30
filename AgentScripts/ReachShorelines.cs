using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Independent landing coordinates, selected by the same filter as the menu.
// Keep a rear guard and the working mine. No enemy combat to interrupt orders.
// Full batches and explicit diagnostic traces run from Unity's edit-mode CLI.
public static class ReachShorelines {
    // Measure the four separating axes of the actual oriented vehicle
    // footprints. Sampling is read-only. Include idle guards and the two bays.
    struct Hull {
        public Vector2 front,right,centre;
        public float half,width;
        public Hull(Troop u){
            float a=Mathf.Deg2Rad*u.heading;
            front=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
            right=new Vector2(front.y,-front.x);
            centre=u.pos;
            (width,half)=u.kind switch{
                Kind.Lancer=>(1.52f,2.26f),Kind.Volley=>(1.33f,2.51f),Kind.Kite=>(1.06f,1.91f),
                Kind.Mule=>(1.47f,2.84f),_=>(.44f,.47f)
            };
        }
        float Gap(Vector2 axis)=>Mathf.Abs(Vector2.Dot(front,axis))*half+Mathf.Abs(Vector2.Dot(right,axis))*width;
        public float Penetration(Hull v){
            var d=v.centre-centre;
            if(d.sqrMagnitude>7*7)return 0;
            float e=Mathf.Min(half+v.Gap(front)-Mathf.Abs(Vector2.Dot(front,d)),
                width+v.Gap(right)-Mathf.Abs(Vector2.Dot(right,d)));
            if(e<=0)return 0;
            return Mathf.Min(e,Mathf.Min(v.half+Gap(v.front)-Mathf.Abs(Vector2.Dot(v.front,d)),
                v.width+Gap(v.right)-Mathf.Abs(Vector2.Dot(v.right,d))));
        }
    }
    sealed class Contacts {
        readonly Troop[] troops;
        readonly Hull[] shapes;
        readonly int[] streak;
        public int total,peak,longest,settled,samples,affected;
        public string report="";
        public float maximum;
        public Contacts(Troop[] all){
            troops=all;shapes=new Hull[all.Length];streak=new int[all.Length*all.Length];
        }
        public void Sample(bool complete){
            if(!complete)samples++;
            int incidents=0;
            for(int i=0;i<troops.Length;i++){
                shapes[i]=new Hull(troops[i]);
                for(int j=0;j<i;j++){
                    float overlap=shapes[i].Penetration(shapes[j]);
                    if(complete){
                        if(overlap>.1f){
                            settled++;
                            string Detail(Troop t)=>$"{t.kind}/{t.id} at {t.pos:F3} yaw={t.heading:F3} goal={t.goal:F2} motion={t.motion:F3} directed={t.directed}";
                            report+=$" {overlap:F3}m "+Detail(troops[i])+" vs "+Detail(troops[j]);
                        }
                        continue;
                    }
                    maximum=Mathf.Max(maximum,overlap);
                    int k=i*troops.Length+j;
                    if(overlap<=.2f){streak[k]=0;continue;}
                    longest=Math.Max(longest,++streak[k]);
                    incidents++;
                }
            }
            peak=Math.Max(peak,incidents);total+=incidents;
            if(incidents>0)affected++;
        }
    }
    // Start normally. Stage two companies on opposite banks, then order
    // both through the very same crossing at once. The final targets, not
    // the first waypoint, are the opposite staging grounds.
    static string Meet(int id,int batch,bool detail=false,int half=40,Opening force=Opening.Combined) {
        int[,] bases={{1,3},{2,3},{2,4},{3,7},{4,5},{4,6},{2,6},{2,7},{2,8},{2,8}};
        var t=ReachTerrain.Shared;
        var gate=t.gates[id];
        var plan=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,7)
            .WithLanding(t.hints[bases[id-1,0]-1],t.hints[bases[id-1,1]-1],force);
        var s=new Skirmish(plan){phase=Phase.Running};
        if(half>40)typeof(FieldBenchmark).GetMethod("AssembleReach",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{s});
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).Take(half*2).ToArray();
        if(army.Length!=2*half)throw new Exception("Passing troop count");
        Vector2 Stage(int sign){
            int bank=s.grid.Shore(gate.centre+gate.axis*(sign*11));
            var centre=gate.centre+gate.axis*(sign*42);
            var best=Vector2.zero;float score=float.MaxValue;
            for(int i=0;i<t.Count;i++){
                var p=ReachTerrain.Position(t.Site(i));
                if(s.grid.Shore(p)!=bank||s.grid.Room(p)<4||(p-gate.centre).sqrMagnitude<30*30)continue;
                float d=(centre-p).sqrMagnitude;
                if(d<score){score=d;best=p;}
            }
            if(score==float.MaxValue)throw new Exception("Empty staging area "+id);
            return best;
        }
        var sites=new[]{Stage(-1),Stage(1)};
        if(s.grid.Shore(sites[0])==s.grid.Shore(sites[1]))throw new Exception("Gate banks");
        void Dispatch(bool swap){
            for(int wing=0;wing<2;wing++)
            for(int group=0;group<half;group+=batch){
                var members=army.Skip(wing*half+group).Take(batch).Select(u=>u.id).ToArray();
                bool Order(Vector2 p,Formation shape,bool append)=>s.Execute(new FieldOrder{
                    action=Directive.Move,point=p,formation=shape,squad=members,append=append},0);
                if(swap&&!Order(gate.centre,Formation.Column,false))throw new Exception("Bridge order");
                if(!Order(sites[swap?1-wing:wing],(Formation)((id+wing)%3),swap))
                    throw new Exception("Crossing destination");
            }
        }
        int failed=0,invalid=0;
        var contacts=new Contacts(army);
        var used=new bool[army.Length];
        var cleared=new bool[army.Length];
        int firstClear=0,lastClear=0;
        var last=army.Select(u=>u.pos).ToArray();
        var waited=new int[army.Length];
        var notes=new StringBuilder();
        int together=0,peak=0,longest=0,late=0,early=0;
        float Run(bool swap){
            Dispatch(swap);int quiet=0,ticks=0;
            for(int step=1;step<=30*230;step++){
                s.Tick(Skirmish.Step);ticks++;
                if(swap)contacts.Sample(false);
                int transit=0,a=0,b=0;
                for(int i=0;i<army.Length;i++){
                    var u=army[i];
                    if(u.directed)transit++;
                    if(!s.grid.Free(u.pos))invalid++;
                    if(!swap)continue;
                    if(t.GateAt(ReachTerrain.Cell(u.pos))==id){
                        if(!used[i]&&Mathf.Abs(Vector2.Dot(u.pos-gate.centre,gate.axis))<2.9f){
                            if(early==0)early=step;
                            late=step;used[i]=true;
                        }
                        if(i<half)a++;else b++;
                    }
                    if(used[i]&&!cleared[i]&&s.grid.Shore(u.pos)==s.grid.Shore(sites[1-i/half])){
                        cleared[i]=true;
                        if(firstClear==0)firstClear=step;
                        lastClear=step;
                    }
                    if(step%30!=0)continue;
                    if(u.directed&&(u.pos-last[i]).sqrMagnitude<.35f*.35f)waited[i]++;
                    else waited[i]=0;
                    longest=Math.Max(longest,waited[i]);last[i]=u.pos;
                }
                if(a>0&&b>0)together++;
                peak=Math.Max(peak,a+b);
                quiet=transit==0?quiet+1:0;
                if(quiet>=180)break;
            }
            for(int i=0;i<army.Length;i++){
                var u=army[i];int wing=i/half;
                var p=sites[swap?1-wing:wing];
                if(!u.directed&&s.grid.Shore(u.pos)==s.grid.Shore(p))continue;
                failed++;
                if(detail&&notes.Length<1100)
                    notes.AppendLine($"  swap {swap} wing {wing} #{u.id} {u.kind} at {u.pos} to {p} goal {u.goal} steps {u.waypoints.Count}");
            }
            return (ticks-quiet)/30f;
        }
        float stage=Run(false);
        int setup=failed;
        float cross=Run(true);
        contacts.Sample(true);
        string label=half>40?"FULLGATE":force==Opening.Armour?"STEEL":"MEET";
        var msg=FormattableString.Invariant($"{label} gate={id} batch={batch} n={army.Length} a={sites[0]:F0} b={sites[1]:F0} stage={stage:F1} cross={cross:F1} setup={setup} failed={failed-setup} invalid={invalid} hit={used.Count(x=>x)} early={early} late={late} firstClear={firstClear} lastClear={lastClear} cleared={cleared.Count(x=>x)} together={together} peak={peak} longest={longest} ticks={contacts.samples} affected={contacts.affected} pairs={contacts.total} consecutive={contacts.longest} maximum={contacts.maximum:F3} settled={contacts.settled}");
        return msg+"\n"+notes;
    }
    static string Meeting(int batch,int half=40,Opening f=Opening.Combined){
        var rows=new StringBuilder();
        for(int i=1;i<=10;i++)rows.Append(Meet(i,batch,false,half,f));
        return rows.ToString();
    }
    public static string Columns()=>Meeting(40);
    public static string Files()=>Meeting(10);
    public static string Flood()=>Meeting(10,70);
    public static string Tanks()=>Meeting(40,40,Opening.Armour);
    static string March(int seed,bool details=false,bool additional=false) {
        var t=ReachTerrain.Shared;
        var style=(Approach)(seed%4);
        var plan=t.Roll(new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,7),style,
            new System.Random(7919+seed*571));
        plan.opening=(Opening)((seed/4)%4);
        var s=new Skirmish(plan){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        var army=s.units.Where(u=>!u.building&&u.weapon).ToArray();
        int end=seed%3==0?army.Length-10:army.Length;
        var travellers=army.Take(end).ToArray();
        var goal=s.layout.Base(1);
        int bank=s.grid.Shore(goal);
        int size=seed%3==2?80:seed%3==0?10:20;
        int duplicate=0,invalid=0;
        int offset=0;
        for(int j=0;j<end;j+=size){
            var shape=(Formation)((seed/16+j/size)%3);
            var ids=travellers.Skip(j).Take(size).Select(u=>u.id).ToArray();
            if(!s.Execute(new FieldOrder{action=Directive.Move,formation=shape,point=goal,squad=ids},0))
                throw new Exception("Invalid move "+seed);
            offset+=ids.Length;
        }
        duplicate=offset-travellers.Select(x=>x.LastStop).Distinct().Count();
        float reserved=travellers.Max(x=>(x.LastStop-goal).magnitude);
        var units=s.units.Where(u=>!u.building).ToArray();
        var contacts=new Contacts(units);
        var frames=new Contacts(units);
        int ticks=0,quiet=0;
        StringBuilder trace=details?new StringBuilder():null;
        if(details) {
            foreach(var u in s.units)if(u.building||u.kind==Kind.Mule)
                trace.AppendLine($"Base {u.kind} {u.pos:F2}");
            var root=s.layout.Base(0);
            for(int z=24;z>=-24;z--){
                trace.Append($"{root.y+z,5} ");
                for(int x=-24;x<=24;x++){
                    var p=root+new Vector2(x,z);
                    int room=s.grid.Room(p);
                    trace.Append(room==0?"#":room>3?".":room.ToString());
                }
                trace.AppendLine();
            }
        }
        for(int i=1;i<=30*235;i++){
            s.Tick(Skirmish.Step);
            frames.Sample(false);
            if(i%30==0)contacts.Sample(false);
            if(i%6!=0)continue;
            ticks=i;int moving=0;
            foreach(var u in travellers){
                if(u.directed)moving++;
                if(!s.grid.Free(u.pos))invalid++;
            }
            if(details&&(i%120==0||i<=20*30&&i%15==0)){
                foreach(var u in travellers.Where(u=>u.directed).OrderByDescending(u=>(u.pos-goal).sqrMagnitude).Take(5)){
                    string next=u.path.Count>0?u.path[u.path.Count-1].ToString("F2"):"none";
                    trace.AppendLine($"{i/30} #{u.id} {u.kind} {u.pos:F2} heading {u.heading:F1} to {u.goal:F2} next {next} vel={u.motion:F2} route={string.Join(" ",u.path.AsEnumerable().Reverse().Take(5))}");
                    foreach(var v in s.units.Where(v=>u!=v&&(u.pos-v.pos).sqrMagnitude<64))
                        trace.AppendLine($"  {v.kind} {v.id} at {v.pos:F2} moving={v.directed}");
                }
            }
            quiet=moving==0?quiet+6:0;
            if(quiet>=180)break;
        }
        contacts.Sample(true);
        float furthest=travellers.Max(x=>(x.pos-goal).magnitude);
        int pending=0,wrong=0,overlap=0,remote=0;
        string failures="";
        foreach(var u in travellers){
            if(u.directed)pending++;
            if(s.grid.Shore(u.pos)!=bank)wrong++;
            if((u.pos-goal).magnitude>Mathf.Min(72,reserved+24))remote++;
            if(u.directed||s.grid.Shore(u.pos)!=bank)failures+=$" #{u.id}/{u.kind} {u.pos:F1}->{u.goal:F1}";
            foreach(var v in army)if(v!=u&&(v.id<u.id||v.id>travellers.Last().id)&&
                (u.pos-v.pos).magnitude<(u.spec.radius+v.spec.radius)*.82f)overlap++;
        }
        if(details)foreach(var u in travellers.Where(u=>u.directed)){
            int cx=Mathf.RoundToInt(u.pos.x),cz=Mathf.RoundToInt(u.pos.y);
            const System.Reflection.BindingFlags priv=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            object Attr(string key)=>typeof(Troop).GetField(key,priv)?.GetValue(u);
            trace.AppendLine($"#{u.id} centre {cx},{cz} waited={Attr("waiting")} detour={Attr("detour")} time to check {Attr("checkIn")}");
            foreach(var dest in u.path.AsEnumerable().Reverse().Take(7))
                trace.AppendLine($" turn {dest} clear={s.grid.Clear(u.pos,dest)} dist={Vector2.Distance(u.pos,dest):F2}");
            for(int z=cz+9;z>=cz-9;z--){
                trace.Append($"{z,6} ");
                for(int x=cx-13;x<=cx+13;x++){
                    var p=new Vector2(x,z);
                    int room=s.grid.Room(p);
                    var ob=s.units.FirstOrDefault(v=>(p-v.pos).sqrMagnitude<=.52f);
                    trace.Append(room==0?"#":ob==u?"X":ob!=null?(ob.id%10).ToString():room>2?".":room==1?"°":":");
                }
                trace.AppendLine();
            }
            foreach(var v in s.units.Where(v=>u!=v&&(u.pos-v.pos).sqrMagnitude<108))
                trace.AppendLine($"  {v.kind} {v.id} at {v.pos:F4} heading={v.heading:F2}");
        }
        if(details)System.IO.File.WriteAllText($"Logs/ReachShore{seed}.txt",trace.ToString());
        string label=additional?"PRESS":"SHORE";
        return FormattableString.Invariant($"{label} seed={seed} opening={LandingCode.Write(plan)} style={style} n={end} batch={size} sec={(ticks-quiet)/30f:F1} pending={pending} wrong={wrong} invalid={invalid} overlap={overlap} duplicate={duplicate} reserved={reserved:F1} far={furthest:F1} remote={remote} settled={contacts.settled} samples={contacts.samples} contacts={contacts.total} peak={contacts.peak} longest={contacts.longest} depth={contacts.maximum:F3} ticks={frames.samples} affected={frames.affected} pairs={frames.total} together={frames.peak} consecutive={frames.longest} maximum={frames.maximum:F3} first={failures.Trim()}{contacts.report}\n");
    }
    static string Cases(int from,int count=16){
        var b=new StringBuilder();
        for(int i=from;i<from+count;i++)b.Append(March(i));
        return b.ToString();
    }
    // A second stream, with all four opening policies and varying batch sizes.
    public static string Crowds(){
        var b=new StringBuilder();
        for(int i=0;i<16;i++)b.Append(March(221+29*i,additional:true));
        return b.ToString();
    }
    public static string First()=>Cases(0);
    public static string Second()=>Cases(16);
    public static string Third()=>Cases(32);
    public static string Fourth()=>Cases(48);
    public static string Fifth()=>Cases(64);
    public static string Sixth()=>Cases(80);
    public static string SecondPassA()=>Cases(96);
    public static string SecondPassB()=>Cases(112);
    public static string SecondPassC()=>Cases(128);
    public static string SecondPassD()=>Cases(144);
    public static string SecondPassE()=>Cases(160);
    public static string SecondPassF()=>Cases(176);
    public static string Bays()=>March(4,true)+March(30,true);
    public static string EastCape()=>March(47,true)+March(85,true);
    public static string Contact()=>March(22)+March(107)+March(108)+March(147)+March(158);
    public static string Run()=>March(87,true);
}
