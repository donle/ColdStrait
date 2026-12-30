using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace Strait
{
    // Opt-in, in-player benchmark. The normal menu and every ordinary match
    // use the same camera, rendering, particles, AI, input and simulation code.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FieldBenchmark : MonoBehaviour
    {
        public static bool Running{get;private set;}
        static long sim,visual,hud;
        internal static long Stamp()=>Running?Stopwatch.GetTimestamp():0;
        internal static void Simulation(long stamp){if(Running)sim+=Stamp()-stamp;}
        internal static void Scene(long stamp){if(Running)visual+=Stamp()-stamp;}
        internal static void Interface(long stamp){if(Running)hud+=Stamp()-stamp;}
#if UNITY_STANDALONE && !UNITY_EDITOR
        static bool Has(string option)=>Array.IndexOf(Environment.GetCommandLineArgs(),option)>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){
            if(!Has("-straitBenchmark"))return;
            Running=true;
            new GameObject("Performance trial").AddComponent<FieldBenchmark>();
        }

        // Timestamp the actual player loop, including the gap after submitting
        // the frame. Do not write to disk or format strings during the sample.
        struct Segment
        {
            public long origin, afterOrders, beforeCamera, afterCamera, end, input;
            public double elapsed, frame;
            public float zoom;
            public int shots, priorShots;
            public bool focused;
            public double command, simulation, scene, ui;
            public string Describe(string name){
                long from=origin;
                double Since(long when)=>when==0?-1:(when-from)*1000d/Stopwatch.Frequency;
                return FormattableString.Invariant($"STRAIT interval={name} at={elapsed:F3} ms={frame:F3} afterOrders={Since(afterOrders):F3} beforeCamera={Since(beforeCamera):F3} afterCamera={Since(afterCamera):F3} end={Since(end):F3} input={Since(input):F3} orderMs={command:F3} simMs={simulation:F3} sceneMs={scene:F3} hudMs={ui:F3} shots={priorShots}-{shots} zoom={zoom:F1} focused={focused}");
            }
        }
        // Fixed wall-clock buckets reveal slow stretches beyond the first
        // few outliers. Count a frame in the second in which it began.
        // The gap contains all work between WaitForEndOfFrame and the next
        // dynamic input pass, including presentation and frame pacing.
        struct Window
        {
            public int frames,missed,gaps,background,wait;
            public double total,peak,gapSum,gapPeak,simulation,visual;
            public float scale;
            public bool reduced;
            public void Add(double frame,Segment segment,double unit,long sim,long scene,FrameBudget video){
                frames++;total+=frame;peak=Math.Max(peak,frame);
                if(frame>16.667)missed++;
                if(!segment.focused)background++;
                if(segment.end>0&&segment.input>=segment.end){
                    double d=(segment.input-segment.end)*unit;
                    gapSum+=d;gapPeak=Math.Max(gapPeak,d);gaps++;
                    if(d>16.667)wait++;
                }
                simulation+=sim*unit;visual+=scene*unit;scale=video.Scale;
                reduced=FrameBudget.Economical;
            }
            public string Describe(string name,int second){
                double gap=gaps>0?gapSum/gaps:-1;
                return FormattableString.Invariant($"STRAIT window={name} second={second} n={frames} elapsedMs={total:F3} fps={frames*1000d/total:F2} missed={missed} maxMs={peak:F3} gaps={gaps} gapMeanMs={gap:F3} gapMaxMs={gapPeak:F3} gapMissed={wait} simMeanMs={simulation/frames:F3} sceneMeanMs={visual/frames:F3} background={background} scale={scale:F2} reduced={reduced}");
            }
        }
        Segment current;
        void OnEnable(){
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Before;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=After;
            UnityEngine.InputSystem.InputSystem.onBeforeUpdate+=OnInput;
        }
        void OnDisable(){
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Before;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=After;
            UnityEngine.InputSystem.InputSystem.onBeforeUpdate-=OnInput;
        }
        void Before(UnityEngine.Rendering.ScriptableRenderContext context,Camera lens){
            if(c&&lens==c.Lens)current.beforeCamera=Stamp();
        }
        void After(UnityEngine.Rendering.ScriptableRenderContext context,Camera lens){
            if(c&&lens==c.Lens)current.afterCamera=Stamp();
        }
        IEnumerator LastPass(){
            var end=new WaitForEndOfFrame();
            while(Running){
                yield return end;
                current.end=Stamp();
            }
        }
        void OnInput(){
            if(UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType==
                UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic)current.input=Stamp();
        }

        BattleCommand c;
        readonly int[] serial=new int[2];
        int reinforcements;
        static readonly Kind[] force={Kind.Rifle,Kind.Kite,Kind.Lancer,Kind.Grenadier,Kind.Lancer,Kind.Kite,Kind.Volley};
        static double Clock=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
        IEnumerator Start(){
            c=FindAnyObjectByType<BattleCommand>();
            if(!c){Debug.LogError("STRAIT no commander");Application.Quit(2);yield break;}
            StartCoroutine(LastPass());
            AudioListener.volume=0;
            c.Video.Set(Has("-straitLow")?1:Has("-straitFine")?2:0,false);
            yield return null;yield return null;
            Debug.Log($"STRAIT system={SystemInfo.processorType} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} ramMiB={SystemInfo.systemMemorySize} pixels={Screen.width}x{Screen.height} quality={c.Video.Name} cap={Application.targetFrameRate} sync={QualitySettings.vSyncCount} version={Application.unityVersion}");
            bool quick=Has("-straitQuick");
            var theatre=Has("-straitTide")?Sector.Tide:Has("-straitReach")?Sector.Reach:Sector.Delta;
            if(Has("-straitWest"))yield return Trial("west",Sector.Delta,0,quick?20:55);
            else if(Has("-straitRedirect"))yield return Trial("redirect",theatre,0,30);
            else if(Has("-straitMarch"))yield return Trial("march",theatre,0,quick?30:90);
            else if(Has("-straitIndustry"))yield return Trial("industry",theatre,144,quick?36:108);
            else if(Has("-straitMass"))yield return Trial("mass",theatre,144,quick?20:180);
            else if(theatre==Sector.Tide)yield return Trial(Has("-straitChart")?"chart":"tide",theatre,0,quick?30:90);
            else if(theatre==Sector.Reach)yield return Trial(Has("-straitChart")?"chart":"reach",theatre,0,quick?36:100);
            else if(Has("-straitEstuary"))yield return Trial("estuary",Sector.Delta,0,quick?22:90);
            else if(Has("-straitDelta"))yield return Trial("delta",Sector.Delta,0,quick?18:60);
            else if(Has("-straitSoak"))yield return Trial("soak",Sector.Basin,64,180);
            else if(Has("-straitMatch"))yield return Trial("match",Sector.Harbour,0,50);
            else{
                yield return Trial("pass",Sector.Glacier,0,quick?6:15);
                yield return Trial("harbour",Sector.Harbour,32,quick?10:25);
                yield return Trial("island",Sector.Basin,64,quick?12:30);
            }
            Debug.Log("STRAIT completed");Application.Quit();
        }
#endif
#if UNITY_STANDALONE || UNITY_EDITOR
        // Continuously replace casualties on both sides, so the last frames
        // are as demanding as the first. These spawns exist only in the trial.
        // Sample a wider, asymmetric battle. All reinforcement, reconstruction
        // and site seeding here is exclusive to the opt-in stress tests.
        static Vector2 AimReach(Skirmish s,int pair,int side){
            var f=s.layout;
            return (pair%5) switch{
                0=>f.Base(1-side),
                1=>f.ore[side==0?10:3],
                2=>f.ore[side==0?8:5],
                3=>f.ore[side==0?12:7],
                _=>f.Point(side==0?1:2)
            };
        }
        static void AssembleReach(Skirmish s){
            for(int side=0;side<2;side++){
                int n=0;
                var centre=s.layout.Base(side);
                var axis=s.layout.Base(1-side)-centre;
                float yaw=Mathf.Atan2(axis.x,axis.y)*Mathf.Rad2Deg;
                for(int ring=3;ring<=21&&s.troops[side]<s.ArmyLimit;ring++){
                    for(int j=0;j<ring*6&&s.troops[side]<s.ArmyLimit;j++){
                        float a=j*Mathf.PI/(ring*3);
                        var p=centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*ring*5.9f;
                        if(s.grid.Room(p)<2||s.grid.Shore(p)!=s.grid.Shore(centre)||s.Closest(p,side,null,2.3f)!=null)continue;
                        var k=(n++%10) switch{0 or 1=>Kind.Lancer,2=>Kind.Kite,3=>Kind.Volley,4 or 5=>Kind.Grenadier,_=>Kind.Rifle};
                        var u=s.Spawn(k,side,p);
                        u.heading=u.oldHeading=u.aim=u.oldAim=yaw;
                    }
                }
                if(s.troops[side]!=s.ArmyLimit)throw new InvalidOperationException("Deployment area not large enough");
            }
            s.Reveal();
        }
#endif
#if UNITY_STANDALONE && !UNITY_EDITOR
        static void DevelopReach(Skirmish s){
            var f=s.layout;
            // Pair each development with a vein, a clear haul road, two real
            // truck lanes and the same occupancy checks as the game.
            for(int i=2;i<f.ore.Length;i++){
                Vector2 vein=f.ore[i];
                int owner=(vein-f.Base(0)).sqrMagnitude<(vein-f.Base(1)).sqrMagnitude?0:1;
                bool built=false;
                for(int ring=11;!built&&ring<=18;ring++)for(int j=0;j<48;j++){
                    float a=j*Mathf.PI/24;
                    var q=vein+new Vector2(Mathf.Round(Mathf.Cos(a)*ring),Mathf.Round(Mathf.Sin(a)*ring));
                    if(!s.grid.Lot(q,Kind.Smelter.Info().radius)||!s.grid.Clear(vein,q,2))continue;
                    if(s.Closest(q,0,null,5.9f)!=null||s.Closest(q,1,null,5.9f)!=null||s.NearestMine(q,8)>=0)continue;
                    var refinery=s.Spawn(Kind.Smelter,owner,q);
                    refinery.deposit=i;built=true;break;
                }
            }
            s.Refresh();
            for(int side=0;side<2;side++){
                for(int i=0;i<f.ore.Length;i++){
                    var plant=s.Refinery(i,side);
                    if(plant==null)continue;
                    var vein=f.ore[i];
                    var axis=(vein-plant.pos).normalized;
                    var right=new Vector2(axis.y,-axis.x);
                    for(int j=s.Workers(side,i);j<2;j++){
                        var point=s.grid.Spawn(vein-axis*1.6f+right*(j==0?-2:2));
                        var truck=s.Spawn(Kind.Mule,side,point);
                        truck.home=plant;truck.deposit=i;
                    }
                }
            }
            Kind[] cycle={Kind.Dynamo,Kind.Foundry,Kind.Barracks,Kind.Sentry,Kind.Dynamo,Kind.Relay,Kind.Sentry};
            for(int side=0;side<2;side++){
                var home=f.Base(side);
                var opposite=f.Base(1-side);
                for(int pass=0;pass<6&&s.structures[side]<s.SiteLimit;pass++){
                    for(int radius=1;radius<=19&&s.structures[side]<s.SiteLimit;radius++)
                        for(int j=0;j<radius*6&&s.structures[side]<s.SiteLimit;j++){
                            float a=(j+pass*.23f)*Mathf.PI/(radius*3);
                            var p=home+new Vector2(Mathf.Round(Mathf.Cos(a)*radius*9),Mathf.Round(Mathf.Sin(a)*radius*9));
                            if((p-home).sqrMagnitude>(p-opposite).sqrMagnitude||!f.Contains(p))continue;
                            var k=pass>2?Kind.Sentry:cycle[s.structures[side]%cycle.Length];
                            if(s.Invalid(k,p,side)==null)s.Spawn(k,side,p);
                        }
                }
            }
            s.Refresh();
            Debug.Log($"STRAIT developments={s.MineCount(0)+s.MineCount(1)} sites={s.structures[0]}/{s.structures[1]} workers={s.Count(Kind.Mule,0)+s.Count(Kind.Mule,1)}");
        }
        static Vector2 ApproachReach(FieldLayout f,int side,int j,out Vector2 target){
            int id=(j%3) switch{0=>3,1=>4,_=>8};
            var gate=f.terrain.gates[id];
            float sign=(Vector2.Dot(f.Base(0)-gate.centre,gate.axis)>0?1:-1)*(side==0?1:-1);
            int k=j/3;
            var flank=gate.Right*((k*7)%19-9)*3.9f;
            target=gate.centre-gate.axis*(sign*8);
            return gate.centre+gate.axis*(sign*(9+(k/19%4)*5))+flank;
        }
        void TourReach(float elapsed){
            float t=elapsed%36;
            float height=t<7?144:t<14?16:t<21?31:t<30?20:144;
            if(height!=requested){c.MoveLens(height-requested);requested=height;}
            var f=c.Battle.layout;
            c.LookAt(t<7||t>=30?Vector2.zero:t<14?f.Passage(3)+Vector2.right*Mathf.Sin(t)*8:
                t<21?f.Base(0)+Vector2.right*Mathf.Sin(t*.72f)*26:
                Vector2.Lerp(f.Passage(8),f.Passage(4),(t-21)/9));
        }
        static readonly Vector2 anchorage=new(-9,1);
        readonly int[] buoy=new int[2];
        // Sustain a mixed sea and land engagement. Introduce replacement
        // ships on open, unoccupied water along the five river approaches.
        void SupplyShips(Skirmish s,int side){
            int available=0;
            foreach(var u in s.units)if(u.alive&&u.side==side&&u.kind.Vessel())available++;
            int quota=Math.Min(56-available,s.ArmyLimit-s.troops[side]);
            int attempts=0;
            while(quota>0&&attempts++<1100){
                int j=buoy[side]++%580;
                float heading=((j*77)%291)*(.5f*Mathf.PI/145)-.75f+(side==0?0:Mathf.PI);
                var direction=new Vector2(Mathf.Cos(heading),Mathf.Sin(heading));
                var home=anchorage+direction*(13+(j%17)*3.5f);
                if(!s.lanes.Free(home)||s.Closest(home,0,null,2.25f)!=null||s.Closest(home,1,null,2.25f)!=null)continue;
                var aim=s.lanes.Nearest(anchorage-direction*10);
                var hull=s.Spawn((j%5) switch{0=>Kind.Monitor,1 or 3=>Kind.Torpedo,_=>Kind.Cutter},side,home);
                hull.aim=hull.oldAim=hull.heading=hull.oldHeading=Mathf.Atan2(-direction.x,-direction.y)*Mathf.Rad2Deg;
                hull.Go(aim,true);
                reinforcements++;quota--;
            }
        }
        void Reinforce(bool opening){
            var s=c.Battle;
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                if(opening){
                    var wing=new int[10];int platoon=0,n=0;
                    foreach(var u in s.units){
                        if(u.side!=side||!u.weapon||u.building||!u.alive||u.kind.Vessel())continue;
                        wing[n++]=u.id;
                        if(n!=10)continue;
                        s.Execute(new FieldOrder{action=Directive.Attack,squad=wing,
                            point=s.plan.FreeStart?s.layout.Passage((platoon%3) switch{0=>3,1=>4,_=>8}):new Vector2(-6*dir,(platoon%3-1)*47+platoon/3*3)},side);
                        n=0;platoon++;
                    }
                }
                if(s.plan.Sea&&s.troops[side]<s.ArmyLimit)SupplyShips(s,side);
                int attempts=0;
                while(s.troops[side]<s.ArmyLimit&&attempts++<250){
                    // Keep the island and both approaches in play. Stagger
                    // spawns and keep adjacent chassis apart at introduction.
                    int j=serial[side]++;
                    float z=(j*7%31-15)*4.28f;
                    var p=new Vector2(8+(j/31%3)*6,z)*dir;
                    var target=new Vector2(-7*dir,p.y*.83f);
                    if(s.plan.FreeStart)p=ApproachReach(s.layout,side,j,out target);
                    if(s.grid.Room(p)<2||s.Closest(p,side,null,2)!=null||s.Closest(p,1-side,null,2)!=null)continue;
                    var t=s.Spawn(force[(reinforcements/2)%force.Length],side,p);
                    t.heading=t.aim=t.oldAim=t.oldHeading=s.plan.FreeStart?Mathf.Atan2(target.x-p.x,target.y-p.y)*Mathf.Rad2Deg:-dir*90;
                    t.Go(target,true);
                    reinforcements++;
                }
            }
            if(opening){s.Reveal();c.SelectAll();}
        }
        // Dispatch the two full armies during sampling, including the cost of
        // assigning destinations. No casualty replacement or speed-up in this test.
        static void Assemble(Skirmish s){
            for(int side=0;side<2;side++){
                int n=0;
                for(int j=0;j<180&&s.troops[side]<s.ArmyLimit;j++){
                    var p=new Vector2(-90+j/10*6,48+(j%10-5)*3.9f)*(side==0?1:-1);
                    if(s.grid.Room(p)<2||s.grid.Shore(p)!=side+2)continue;
                    var k=(n++%10) switch{0 or 1=>Kind.Lancer,2=>Kind.Kite,3=>Kind.Volley,4 or 5=>Kind.Grenadier,_=>Kind.Rifle};
                    var u=s.Spawn(k,side,p);
                    u.heading=u.oldHeading=u.aim=u.oldAim=side==0?90:-90;
                }
                if(s.troops[side]!=s.ArmyLimit)throw new InvalidOperationException("Insufficient space for a full army");
            }
            s.Reveal();
        }
        // A second opt-in load test includes the cost of an expanded economy.
        // Seed both banks with completed works and a pair of trucks per field.
        // Normal games never run this code or receive these buildings.
        static void Develop(Skirmish s){
            Vector2[] pads={new(-95,47),new(-94,-53),new(-43,23),new(-24,-30),new(-15,72)};
            for(int side=0;side<2;side++){
                int sign=side==0?1:-1;
                for(int j=0;j<pads.Length;j++){
                    var refinery=s.Spawn(Kind.Smelter,side,pads[j]*sign);
                    refinery.deposit=2+j*2+side;
                }
            }
            s.Refresh();
            for(int side=0;side<2;side++)for(int i=side;i<s.layout.ore.Length;i+=2){
                var plant=s.Refinery(i,side);
                var vein=s.layout.ore[i];
                var dir=(vein-plant.pos).normalized;
                var lateral=new Vector2(dir.y,-dir.x);
                for(int lane=i<2?1:0;lane<2;lane++){
                    var position=s.grid.Spawn(vein-dir*1.6f+lateral*(lane==0?-2:2));
                    var truck=s.Spawn(Kind.Mule,side,position);
                    truck.deposit=i;truck.home=plant;
                }
            }
            // Standard footprint, spacing, bank and adjacency checks are applied.
            Kind[] cycle={Kind.Dynamo,Kind.Foundry,Kind.Barracks,Kind.Sentry,Kind.Dynamo,Kind.Relay,Kind.Sentry};
            for(int side=0;side<2;side++){
                int sign=side==0?1:-1;
                for(int pass=0;pass<16&&s.structures[side]<s.SiteLimit;pass++)
                    for(int x=-106+(pass%2*4+pass/4%2*2);x<=-46;x+=9)
                        for(int z=-71+(pass/2%2*4+pass/8*2);z<=71&&s.structures[side]<s.SiteLimit;z+=9){
                            var p=new Vector2(x,z)*sign;
                            if(DeltaTerrain.Road(p)<-1)continue;
                            var k=cycle[s.structures[side]%cycle.Length];
                            if(s.Invalid(k,p,side)==null)s.Spawn(k,side,p);
                        }
                // Use the smaller turret footprint to fill out remaining lots.
                for(int x=-107;x<=-46&&s.structures[side]<s.SiteLimit;x++)
                    for(int z=-72;z<=72&&s.structures[side]<s.SiteLimit;z++){
                        var p=new Vector2(x,z)*sign;
                        if(DeltaTerrain.Road(p)>=-1&&s.Invalid(Kind.Sentry,p,side)==null)s.Spawn(Kind.Sentry,side,p);
                    }
            }
            s.Refresh();
        }

        // Exercise the transition from an overview to the individual rigs
        // at a point of contact, then inspect the busy production districts.
        float requested;
        void Flyover(float elapsed){
            float t=elapsed%36;
            float height=t<7?78:t<14?13.5f:t<21?26:t<30?12.5f:78;
            if(height!=requested){c.MoveLens(height-requested);requested=height;}
            c.LookAt(t<7||t>=30?Vector2.zero:
                t<14?new Vector2(-5+Mathf.Sin(t)*6,0):
                t<21?new Vector2(-79,Mathf.Sin(t*.8f)*37):
                new Vector2(-2,49*Mathf.Cos((t-21)*.36f)));
        }
        void Deploy(int limit,bool opening){
            if(limit==144){Reinforce(opening);return;}
            var s=c.Battle;
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                while(s.troops[side]<limit){
                    int i=serial[side]++;
                    var p=new Vector2((opening?6:13)+(i/12%5)*2.82f,i%12*3.65f-20)*dir;
                    var u=s.Spawn(force[i%force.Length],side,s.grid.Spawn(p));
                    u.Go(new Vector2(-6*dir,p.y*.23f),true);reinforcements++;
                }
                if(!opening)continue;
                foreach(var u in s.units)
                    if(u.side==side&&!u.building&&u.weapon)u.Go(new Vector2(-dir*7,u.pos.y*.28f),true);
            }
            if(opening){s.Reveal();c.SelectAll();}
        }

        struct DispatchSample
        {
            public int count,tickCount;
            public double seconds,command,frame,simulation,scene,interfaceTime;
        }
        // Real-time retargeting test. First orders match the two-army benchmark.
        // Then send both sides to changing flanks while still in transit.
        static Vector2 Objective(int pair)=>(pair%5) switch {
            1=>new(63,49), 2=>new(67,-49), 3=>new(63,12), 4=>new(76,-15), _=>new(63,-3)
        };
        static double Peak(List<double> samples)=>samples.Count==0?0:samples[^1];
        IEnumerator Trial(string name,Sector sector,int count,int duration){
            // Sample a regular three-squad opening before the two sustained combat trials.
            bool large=sector>=Sector.Delta,west=name=="west",tide=sector==Sector.Tide,reach=sector==Sector.Reach||tide,chart=name=="chart";
            double restored=0;
            if(west){
                double stamp=Clock;
                c.TakeOver();
                while(c.Loading)yield return null;
                if(!c.CanAct||c.Battle.ticks!=3600||c.Selected!=25||c.Battle.MineCount()!=6||
                    c.Battle.troops[0]+c.Battle.troops[1]!=249||c.Rate!=.5f){
                    Debug.LogError("STRAIT aborted handover");Application.Quit(3);yield break;
                }
                restored=(Clock-stamp)*1000;
                requested=c.Zoom;
            }else if(tide){
                var m=ReachTerrain.Tide;
                var plan=new BattlePlan(Operation.Control,sector,Challenge.Regular,extraGroups:name=="tide"?3:7);
                c.Begin(plan.WithLanding(m.hints[0],m.hints[4]));
            }else if(reach){
                var m=ReachTerrain.Shared;
                var plan=new BattlePlan(Operation.Control,sector,Challenge.Regular,extraGroups:name=="reach"?3:7);
                c.Begin(name=="reach"||chart?plan:plan.WithLanding(m.hints[0],m.hints[5]));
            }else c.Begin(name=="delta"?BattlePlan.Quick:new BattlePlan(Operation.Control,sector,Challenge.Regular,extraGroups:large?7:count==0?2:0));
            reinforcements=serial[0]=serial[1]=buoy[0]=buoy[1]=0;
            bool industry=name=="industry",redirect=name=="redirect",march=redirect||name=="march";
            var orders=new DispatchSample[redirect?20:march?2:0];
            int issued=0;
            double peakOrder=0,orderFrame=0;
            if(march){
                if(reach)AssembleReach(c.Battle);else Assemble(c.Battle);
                c.SelectAll();c.Overview();
            }else if(count>0){
                if(industry){
                    if(reach)DevelopReach(c.Battle);else Develop(c.Battle);
                    c.Overview();requested=reach?144:Mathf.Clamp(124/Mathf.Max(1,c.Lens.aspect),78,BattleCommand.MaxLens);
                }
                else{c.MoveLens((large?51:count==64?36:23)-c.Zoom);c.LookAt(default);}
                if(reach&&!industry)c.LookAt(tide?anchorage:c.Battle.layout.Passage(3));
                Deploy(count,true);
            }else if(reach){
                for(int i=0;i<=c.Battle.plan.extraGroups;i++){
                    c.Team(i);
                    if(i==0){
                        c.OpenOutpost();c.Destination(ReachTerrain.Position(c.Battle.plan.Chart.hints[1]));
                    }else if(i<=2){
                        c.OpenMine();c.Destination(c.Battle.layout.ore[i==1?14:7]);
                    }else c.Send(c.Battle.points[(i-3)%3].pos,true);
                }
                if(tide){
                    c.SelectFleet();c.SelectKind(Kind.Cutter);
                    c.OilMode();c.Destination(c.Battle.Sea.fields[8]);
                    c.SelectFleet();c.SelectKind(Kind.Ferry);
                    c.BeachMode();c.Destination(c.Battle.layout.Point(1));
                    c.SelectFleet();
                }else c.SelectAll();
                c.MoveLens((chart?62:39)-c.Zoom);
                if(chart)c.Ui.ToggleMap();
            }else if(large&&!west){
                for(int i=0;i<=c.Battle.plan.extraGroups;i++){
                    c.Team(i);
                    if(i<2){
                        c.OpenMine();c.Destination(c.Battle.layout.ore[i==0?6:4]);
                    }else c.Send(i<=3?Vector2.zero:c.Battle.points[i%3].pos,true);
                }
                c.SelectAll();c.MoveLens((name=="delta"?29:47)-c.Zoom);
            }else if(name=="match"){
                for(int j=0;j<3;j++){c.Team(j);c.Send(c.Battle.points[j].pos,true);}
                c.SelectAll();
            }else if(!west)c.SelectAll();
            var s=c.Battle;
            var intervals=new List<double>(duration*160);
            var timings=new FrameTiming[1];
            var logic=new List<double>(duration*40);
            var actors=new List<double>(duration*160);
            var panels=new List<double>(duration*160);
            double unit=1000d/Stopwatch.Frequency;
            double maxSimulation=0,maxScene=0,maxUi=0;
            double hudPeak=0,hudPeakAt=0,scanHud=0,scanFrame=0;
            string hudMessage=null;
            var gpu=new List<double>(duration*160);
            var main=new List<double>(duration*160);
            var render=new List<double>(duration*160);
            bool capture=Has("-straitScreens");
            double warm=Clock;
            while(Clock-warm<5){
                if(capture&&Clock-warm>2){
                    string folder=System.IO.Path.GetDirectoryName(Application.consoleLogPath);
                    string prefix=System.IO.Path.GetFileNameWithoutExtension(Application.consoleLogPath);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,prefix+"-"+name+".png"));
                    capture=false;
                }
                if(count>0)Deploy(count,false);
                yield return null;
            }
            int width=Screen.width,height=Screen.height;
            Debug.Log(FormattableString.Invariant($"STRAIT sampling={name} resolution={width}x{height} zoom={c.Zoom:F1}"));
            int fewest=int.MaxValue,most=0,peakShots=0,active=0,slow=0;
            int resized=0,streak=0,longestStreak=0,unfocused=0;
            float minScale=c.Video.Scale,maxScale=c.Video.Scale;
            int gc=GC.CollectionCount(0);
            int peakSites=0,lowSites=int.MaxValue,openingRevenue=s.earned;
            var origin=c.ModelCounts;
            if(tide)Debug.Log($"STRAIT fleet={name} ships={s.units.FindAll(q=>q.alive&&q.kind.Vessel()).Count} embarked={s.units.FindAll(q=>q.aboard!=null).Count} troops={s.troops[0]}/{s.troops[1]}");
            long startAlloc=GC.GetAllocatedBytesForCurrentThread();
            // Capture the surrounding work without logging inside the timing loop.
            double longest=0,at=0,withGC=0,withBirth=0;
            int lsTick=0,lsCreated=0,lsReused=0,lsGc=0,lastGC=gc,previousTick=s.ticks;
            var previousModels=origin;
            long initialMemory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            ulong latest=0;
            sim=visual=hud=0;
            double firstShot=-1;
            double firstVolleyFrame=-1,firstVolleyCamera=-1;
            // Retain up to 24 slow intervals plus the single worst frame.
            var gaps=new Segment[24];
            var windows=new Window[duration];
            int retained=0;
            Segment worstInterval=default;
            current=new Segment{origin=Stamp(),priorShots=s.shots.Count,focused=Application.isFocused};
            double start=current.origin/(double)Stopwatch.Frequency,last=start;
            while(last-start<duration){
                if(name=="soak"||name=="mass"||industry||march){
                    // Keep the load steady beyond the usual control victory.
                    for(int side=0;side<2;side++){
                        s.score[side]=0;
                        var hq=s.headquarters[side];
                        hq.hp=hq.spec.hp;
                    }
                }
                if(count>0)Deploy(count,false);
                FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,timings)>0){
                    FrameTiming timing=timings[0];
                    if(timing.frameStartTimestamp!=latest){
                        latest=timing.frameStartTimestamp;
                        if(timing.gpuFrameTime>0)gpu.Add(timing.gpuFrameTime);
                        if(timing.cpuMainThreadFrameTime>0)main.Add(timing.cpuMainThreadFrameTime);
                        if(timing.cpuRenderThreadFrameTime>0)render.Add(timing.cpuRenderThreadFrameTime);
                    }
                }
                float t=(float)(last-start);
                var motion=new Vector2(Mathf.Sin(t*.47f),Mathf.Cos(t*.33f));
                bool ordered=false;
                if(march){
                    if(issued<orders.Length&&t>=1+issued*1.5f){
                        var aim=reach?AimReach(s,issued/2,issued%2):Objective(issued/2);
                        orders[issued].seconds=t;
                        orders[issued].count=(issued%2==0?c.Selected:0);
                        long stamp=Stamp();
                        if(issued%2==0)c.Send(aim,true);
                        else{
                            int[] army=s.units.FindAll(u=>u.side==1&&u.alive&&!u.building&&u.weapon)
                                .ConvertAll(u=>u.id).ToArray();
                            orders[issued].count=army.Length;
                            s.Execute(new FieldOrder{action=Directive.Attack,squad=army,point=reach?aim:-aim},1);
                        }
                        orders[issued].command=(Stamp()-stamp)*unit;
                        peakOrder=Math.Max(peakOrder,orders[issued].command);
                        issued++;ordered=true;
                    }
                    c.LookAt(Vector2.zero);
                    if(s.scanReady[0]<=s.time&&t>18)s.Execute(new FieldOrder{action=Directive.Scan,point=Vector2.zero},0);
                }else if(industry){
                    if(reach)TourReach(t);else Flyover(t);
                }
                else if(west){
                    // Timed movement through the actual save. No score
                    // overrides, forced visibility or additional units.
                    if(intervals.Count==0){
                        c.Team(0);c.Send(new Vector2(-34,1),true);
                        c.Team(1);c.Send(new Vector2(7,49),true);
                        c.Team(2);c.Send(new Vector2(5,-49),true);
                        c.Team(0);c.Speed();
                    }
                    float target=t<5||t>=33?60:t<18?16:30;
                    if(target!=requested){c.MoveLens(target-requested);requested=target;}
                    c.LookAt(t<5||t>=33?new Vector2(-26,-1):t<18?new Vector2(-49,0):new Vector2(-23,t<25?49:-49));
                }else if(tide&&count>0){
                    c.LookAt(anchorage+motion*9);
                }else if(reach&&count>0){
                    c.LookAt(s.layout.Passage(t%24<8?3:t%24<16?4:8)+motion*6);
                }else if(large&&count==0){
                    if(reach){
                        var end=t<34?s.layout.Passage(2):s.layout.Point(t%45<15?0:t%45<30?1:2);
                        c.LookAt(Vector2.Lerp(s.layout.Base(0),end,t/19)+motion*9);
                        if(chart){
                            bool display=t%18<12;
                            if(display!=c.Ui.MapOpen)c.Ui.ToggleMap();
                            if((t%18<7)!=(c.Aim==OrderAim.Outpost))c.OpenOutpost();
                        }
                    }else c.LookAt(Vector2.Lerp(new Vector2(-45,0),Vector2.zero,t/14f)+
                        new Vector2(motion.x*10,motion.y*(name=="delta"?15:39)));
                    if(s.queue.Count<3&&s.funds[0]>700)
                        s.Order(s.ticks%3==0?Kind.Lancer:s.ticks%2==0?Kind.Rifle:Kind.Grenadier);
                    if(s.scanReady[0]<=s.time)s.Execute(new FieldOrder{action=Directive.Scan,point=c.Centre},0);
                }else c.LookAt(count==0&&name!="match"?new Vector2(-13,-5)+motion*6:motion*(count==64?4:9));
                if(count>0&&t>2&&s.scanReady[0]<=s.time)s.Execute(new FieldOrder{action=Directive.Scan,point=Vector2.zero},0);
                current.afterOrders=Stamp();
                yield return null;
                long returned=Stamp();
                double now=returned/(double)Stopwatch.Frequency,dt=(now-last)*1000;last=now;
                if(firstShot<0&&s.shots.Count>0)firstShot=now-start;
                // The simulation advances before the coroutine resumes. Its
                // freshly drawn projectiles render in the following interval.
                if(firstVolleyFrame<0&&current.priorShots>0){
                    firstVolleyFrame=dt;
                    if(current.afterCamera>=current.beforeCamera&&current.beforeCamera>0)
                        firstVolleyCamera=(current.afterCamera-current.beforeCamera)*unit;
                }
                if(dt>16.667||dt>longest){
                    current.elapsed=now-start;current.frame=dt;current.zoom=c.Zoom;
                    current.shots=s.shots.Count;
                    current.command=ordered?orders[issued-1].command:0;
                    current.simulation=sim*unit;current.scene=visual*unit;current.ui=hud*unit;
                    if(dt>longest)worstInterval=current;
                    if(dt>16.667&&retained<gaps.Length)gaps[retained++]=current;
                }
                windows[Math.Min(windows.Length-1,(int)t)].Add(dt,current,unit,sim,visual,c.Video);
                if(!current.focused)unfocused++;
                current=new Segment{origin=returned,priorShots=s.shots.Count,focused=Application.isFocused};
                intervals.Add(dt);
                if(ordered){
                    orderFrame=Math.Max(orderFrame,dt);
                    orders[issued-1].frame=dt;
                    orders[issued-1].tickCount=s.ticks-previousTick;
                    orders[issued-1].simulation=sim*unit;
                    orders[issued-1].scene=visual*unit;
                    orders[issued-1].interfaceTime=hud*unit;
                }
                if(sim>0)logic.Add(sim*unit);
                actors.Add(visual*unit);panels.Add(hud*unit);
                if(hud*unit>hudPeak){
                    hudPeak=hud*unit;hudPeakAt=now-start;
                    hudMessage=s.messageUntil>s.time?s.message:null;
                }
                if(s.radarUntil[0]>s.time+9.68f){
                    scanHud=Math.Max(scanHud,hud*unit);
                    scanFrame=Math.Max(scanFrame,dt);
                }
                if(dt>longest){maxSimulation=sim*unit;maxScene=visual*unit;maxUi=hud*unit;}
                sim=visual=hud=0;
                if(Screen.width!=width||Screen.height!=height)resized++;
                if(dt>16.667){
                    slow++;longestStreak=Math.Max(longestStreak,++streak);
                }else streak=0;
                var models=c.ModelCounts;
                int collections=GC.CollectionCount(0);
                if(collections!=lastGC)withGC=Math.Max(withGC,dt);
                if(models.born!=previousModels.born)withBirth=Math.Max(withBirth,dt);
                if(dt>longest){
                    at=now-start;longest=dt;
                    lsTick=s.ticks-previousTick;lsCreated=models.born-previousModels.born;
                    lsReused=models.reused-previousModels.reused;lsGc=collections-lastGC;
                }
                previousTick=s.ticks;lastGC=collections;previousModels=models;
                if(s.phase!=Phase.Running){Debug.LogError("STRAIT aborted trial "+name);Application.Quit(3);yield break;}
                int sum=s.troops[0]+s.troops[1];
                fewest=Math.Min(fewest,sum);most=Math.Max(most,sum);
                int sites=s.structures[0]+s.structures[1];
                peakSites=Math.Max(peakSites,sites);lowSites=Math.Min(lowSites,sites);
                peakShots=Math.Max(peakShots,s.shots.Count);if(s.shots.Count!=0)active++;
                minScale=Math.Min(minScale,c.Video.Scale);maxScale=Math.Max(maxScale,c.Video.Scale);
            }
            int n=intervals.Count, worst=int.MaxValue;
            double cumulative=0;
            for(int l=0,r=0;r<n;r++){
                cumulative+=intervals[r];
                if(cumulative<1000)continue;
                while(l<r&&cumulative-intervals[l]>=1000)cumulative-=intervals[l++];
                worst=Math.Min(worst,r-l+1);
            }
            long endMemory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            var final=c.ModelCounts;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-startAlloc;
            string alloc=bytes>0?(bytes/1048576.0).ToString("F2",System.Globalization.CultureInfo.InvariantCulture):"unavailable";
            // Emit only after timing to avoid perturbing the frames under test.
            for(int i=0;i<windows.Length;i++)if(windows[i].frames>0)Debug.Log(windows[i].Describe(name,i+1));
            for(int i=0;i<retained;i++)Debug.Log(gaps[i].Describe(name));
            if(retained==0||worstInterval.elapsed>gaps[retained-1].elapsed)Debug.Log(worstInterval.Describe(name));
            for(int i=0;i<issued;i++){
                var o=orders[i];
                Debug.Log(FormattableString.Invariant($"STRAIT dispatch={name} number={i+1} side={i%2} seconds={o.seconds:F3} commanded={o.count} costMs={o.command:F3} frameMs={o.frame:F3} ticks={o.tickCount} simMs={o.simulation:F3} sceneMs={o.scene:F3} hudMs={o.interfaceTime:F3}"));
            }
            Debug.Log(FormattableString.Invariant($"STRAIT trace={name} firstShotAt={firstShot:F3} volleyFrameMs={firstVolleyFrame:F3} volleyCameraMs={firstVolleyCamera:F3} restoreMs={restored:F2} created={final.born-origin.born} reused={final.reused-origin.reused} mainAllocatedMiB={alloc} maxWithGCms={withGC:F3} maxWithSpawnms={withBirth:F3} worstAtSec={at:F2} worstTicks={lsTick} worstGC={lsGc} worstCreated={lsCreated} worstReused={lsReused} orders={issued} orderMs={peakOrder:F3} orderFrameMs={orderFrame:F3} hudPeakMs={hudPeak:F3} hudPeakAtSec={hudPeakAt:F2} scanHudMs={scanHud:F3} scanFrameMs={scanFrame:F3} hudNotice={hudMessage??"none"}"));
            string P95(List<double> records){
                if(records.Count==0)return "unavailable";
                records.Sort();
                return records[(int)((records.Count-1)*.95)].ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
            }
            Debug.Log($"STRAIT timings={name} samples={main.Count}/{render.Count}/{gpu.Count} main95ms={P95(main)} render95ms={P95(render)} gpu95ms={P95(gpu)} sim95ms={P95(logic)} scene95ms={P95(actors)} hud95ms={P95(panels)} maxFrameSim={maxSimulation:F2} maxFrameScene={maxScene:F2} maxFrameHud={maxUi:F2} mainPeakMs={Peak(main):F3} renderPeakMs={Peak(render):F3} gpuPeakMs={Peak(gpu):F3} simPeakMs={Peak(logic):F3} scenePeakMs={Peak(actors):F3} allocatedMiB={initialMemory/1048576}-{endMemory/1048576}");
            intervals.Sort();
            double Percentile(double p)=>intervals[Math.Max(0,(int)Math.Ceiling(p*n)-1)];
            double tail=0;int one=Math.Max(1,(int)Math.Ceiling(n*.01));
            for(int j=0;j<one;j++)tail+=intervals[n-j-1];
            Debug.Log(FormattableString.Invariant($"STRAIT result={name} seconds={last-start:F2} n={n} fps={n/(last-start):F2} low1={1000*one/tail:F2} worst1s={worst} p50ms={Percentile(.5):F3} p95ms={Percentile(.95):F3} p99ms={Percentile(.99):F3} p999ms={Percentile(.999):F3} maxms={intervals[n-1]:F3} over16ms={100.0*slow/n:F2}% missed={slow} streak={longestStreak} resized={resized} gc0={GC.CollectionCount(0)-gc} units={fewest}-{most} buildings={lowSites}-{peakSites} revenue={s.earned-openingRevenue} new={reinforcements} shotsMax={peakShots} firingFrames={active*100/n}% scale={minScale:F2}-{maxScale:F2} sector={sector} unfocused={unfocused}"));
        }
#endif
    }
}
