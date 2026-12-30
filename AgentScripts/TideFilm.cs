using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;
using System.Collections.Generic;

#if UNITY_STANDALONE && !UNITY_EDITOR
namespace Strait
{
    // In-player production footage. The first match uses only regular orders.
    // Later shots have arranged forces. Movement, damage, HUD and camera are live.
    public sealed partial class TideReview
    {
        readonly WaitForEndOfFrame submitted=new();
        int frame;
        bool samples;
        Texture2D recording;
        string output;
        // Standalone builds can return zero AudioRenderer frames. Write only
        // non-musical cues and engine levels for a frame-accurate offline mix.
        StreamWriter cues;
        bool inTake;
        AudioSource[] loops;
        Skirmish source;
        readonly Dictionary<ActionFx,int> last=new();
        void PrepareMix(){
            if(!Has("-tideSound"))return;
            c.Sound.music=0;c.Sound.effects=.59f;c.Sound.wind=.26f;
            loops=FindObjectsByType<AudioSource>().Where(a=>a.clip!=null&&
                (a.clip.name=="Surf"||a.clip.name=="Screw"||a.clip.name=="Tracks")).ToArray();
            cues=new StreamWriter(Path.Combine(folder,"cues.csv"),false);
            cues.WriteLine("frame,clip,volume,pan,pitch");
        }
        void Cue(string name,float level,float pan=0,float pitch=1){
            cues.WriteLine(FormattableString.Invariant($"{frame},{name},{level:F4},{pan:F4},{pitch:F4}"));
        }
        void SoundEvent(ActionFx action,Vector2 at,Kind k){
            if(cues==null||!inTake||action==ActionFx.Income)return;
            int gap=action==ActionFx.Shot?4:action==ActionFx.Move?9:7;
            if(last.TryGetValue(action,out var when)&&frame-when<gap)return;
            var p=at-c.Centre;
            float range=Mathf.Max(15,c.Zoom*1.95f);
            float gain=Mathf.Clamp01(1-p.magnitude/range);
            bool ui=action==ActionFx.Move||action==ActionFx.Build||action==ActionFx.Capture;
            if(gain==0&&!ui)return;
            last[action]=frame;
            if(ui){Cue(action==ActionFx.Move?"Latch":"Confirm",.18f);return;}
            var axis=Quaternion.Euler(0,c.Bearing,0)*Vector3.right;
            float pan=Mathf.Clamp((p.x*axis.x+p.y*axis.z)/range,-.72f,.72f);
            float pitch=.91f+(frame%15)*.012f;
            bool light=k==Kind.Rifle||k==Kind.Kite||k==Kind.Cutter;
            if(action==ActionFx.Shot){
                Cue(k==Kind.Torpedo?"Tube":light?"Burst":"Cannon",gain*(light?.24f:.63f),pan,pitch);
            }else if(action==ActionFx.Impact)Cue("Impact",gain*.24f,pan,pitch);
            else if(action==ActionFx.Destroy){
                Cue("Hulk",gain*.44f,pan,pitch);
                if(k.Vessel())Cue("Breakwater",gain*.55f,pan,pitch);
            }
        }
        void FinishMix(){
            if(cues==null)return;
            if(source!=null)source.fx-=SoundEvent;
            cues.Dispose();cues=null;
            Debug.Log($"TIDE.AUDIO non-musical events, {frame} frames");
        }
        void OnDisable()=>FinishMix();
        void Save(){
            recording.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            byte[] jpg=recording.EncodeToJPG(96);
            File.WriteAllBytes(Path.Combine(output,$"tide-{frame:00000}.jpg"),jpg);
        }
        IEnumerator Take(string name,int length,Action<float> track){
            Debug.Log($"TIDE.SHOT {name} first={frame} length={length} tick={c.Battle.ticks}");
            if(cues!=null){
                if(source!=c.Battle){
                    if(source!=null)source.fx-=SoundEvent;
                    source=c.Battle;source.fx+=SoundEvent;
                }
                last.Clear();Cue("Cut",0);
            }
            for(int i=0;i<length;i++){
                inTake=true;
                track(i/(float)(length-1));
                yield return null;
                if(cues!=null)foreach(var a in loops)
                    Cue(a.clip.name,a.isPlaying?a.volume:0,a.panStereo,a.pitch);
                if(!samples||i%42==14||i==length-1){
                    yield return submitted;
                    Save();
                }
                inTake=false;frame++;
            }
        }
        IEnumerator Movie(){
            samples=Has("-tideStill");
            output=Path.Combine(folder,"Frames");
            Directory.CreateDirectory(output);
            Time.captureFramerate=60;
            PrepareMix();
            recording=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            CursorAt(new Vector2(Screen.width*.91f,Screen.height*.39f));
            var map=ReachTerrain.Tide;
            var landing=ReachTerrain.Position(map.hints[2]);
            c.Begin(BattlePlan.Seaway.WithLanding(map.hints[0],map.hints[4]));
            var s=c.Battle;
            var cutter=s.Closest(default,0,Kind.Cutter);
            var ferry=s.Closest(default,0,Kind.Ferry);
            var dock=s.layout.docks[0];
            var berth=s.ExpeditionPort(landing);
            var field=s.Sea.fields[0];
            var home=s.layout.Base(0);
            c.CameraTest(home,32,-14);yield return Delay(24);
            var start=c.Centre;
            c.Team(8);
            yield return Take("Estuary",198,k=>{
                float t=Mathf.SmoothStep(0,1,k);
                c.CameraTest(Vector2.Lerp(start,dock.sea+dock.Facing*3,t),Mathf.Lerp(32,10,t),Mathf.Lerp(-14,38,t),false);
            });
            c.ToggleOrderPause();c.Ui.ToggleMap();yield return Delay(24);
            var radar=FindObjectsByType<RadarChart>().Single(a=>a.large&&!a.preview);
            Vector2 Chart(Vector2 q)=>radar.rectTransform.TransformPoint(radar.At(q));
            c.SelectKind(Kind.Cutter);c.OilMode();c.Destination(field);
            c.Team(8);c.SelectKind(Kind.Ferry);c.HarbourMode();
            CursorAt(Chart(landing));yield return Delay(16);
            yield return Take("Chart",157,k=>{if(Math.Abs(k-.66f)<.0031f&&c.Pointing)c.Destination(landing);});
            if(c.Pointing)c.Destination(landing);
            Validate(ferry.HarbourOrder.Valid,"movie harbour");
            CursorAt(new Vector2(Screen.width*.94f,Screen.height*.32f));
            c.Ui.ToggleMap();c.ToggleOrderPause();
            c.Team(8);
            c.CameraTest(dock.sea+dock.Facing*3,10,38);
            yield return Take("Cast off",232,k=>{
                c.CameraTest(Vector2.Lerp(cutter.pos,ferry.pos,.61f+.39f*Mathf.SmoothStep(0,1,k*1.55f)),10+1.8f*k,38-23*k,false);
            });
            c.Team(8);c.SelectKind(Kind.Cutter);
            for(int i=0;i<720&&s.Platform(0)==null;i++){c.CameraTest(cutter.pos,9,15,false);yield return null;}
            var rig=s.Platform(0);
            Validate(rig!=null,"derrick");
            c.CameraTest(field,9.6f,-28);
            yield return Take("Oilfield",469,k=>{
                c.CameraTest(Vector2.Lerp(field,cutter.pos,.28f),9.6f+3*k,-28+36*k,false);
            });
            c.Team(8);c.SelectKind(Kind.Ferry);
            for(int i=0;i<2400&&(ferry.pos-berth.sea).sqrMagnitude>36*36;i++){
                c.CameraTest(ferry.pos,12,-34,false);
                yield return null;
            }
            c.CameraTest(ferry.pos,10,-39);
            yield return Take("Convoy",206,k=>{
                c.CameraTest(ferry.pos,10+2.3f*k,-39+26*k,false);
            });
            for(int i=0;i<720&&!ferry.Landing&&ferry.Load!=0;i++)yield return null;
            var shore=ferry.passage?.beach??s.Beachhead(berth.land);
            var target=Vector2.Lerp(shore.sea,shore.land,.57f);
            c.CameraTest(target,14,22);
            yield return Take("Landing",397,k=>{
                var pivot=ferry.Load>0?Vector2.Lerp(ferry.pos,target,.56f):target;
                c.CameraTest(pivot,Mathf.Lerp(14,9,k),22-47*k,false);
            });
            Validate(ferry.Load==0,"troops still on board "+ferry.pos+" "+ferry.goal);
            for(int i=0;i<420&&s.Count(Kind.Shipyard)<2;i++)yield return null;
            var yard=s.Closest(berth.sea,0,Kind.Shipyard);
            Validate((yard.pos-berth.sea).sqrMagnitude<9,"remote shipyard");
            c.InspectStructure(yard);c.Choose(Kind.Torpedo);c.Ui.Fold();
            c.CameraTest(Vector2.Lerp(berth.sea,target,.36f),14,-20);
            yield return Take("Remote base",427,k=>c.CameraTest(Vector2.Lerp(berth.sea,target,.36f),14+6*k,-20+27*k,false));
            c.Title();yield return Delay(8);
            yield return Crossing(map);
            c.Title();yield return Delay(8);
            yield return Midway(map);
            FinishMix();Destroy(recording);
            Debug.Log($"TIDE.MOVIE frames={frame}");
        }
        IEnumerator Crossing(ReachTerrain map){
            c.Begin(new BattlePlan(Operation.Frontier,Sector.Tide,Challenge.Regular)
                .WithLanding(map.hints[0],map.hints[4]));
            var s=c.Battle;
            var gate=map.gates[5];
            for(int row=0;row<4;row++){
                var p=s.lanes.Nearest(gate.centre-gate.Right*(14+row*7));
                var ship=s.Spawn(row==0?Kind.Cutter:row==2?Kind.Monitor:Kind.Torpedo,0,p);
                var yaw=Mathf.Atan2(gate.Right.x,gate.Right.y)*Mathf.Rad2Deg;
                ship.heading=ship.oldHeading=ship.aim=ship.oldAim=yaw;
                ship.Go(s.lanes.Nearest(gate.centre+gate.Right*(35-row*7)));
            }
            for(int j=0;j<10;j++){
                var p=gate.centre-gate.axis*(7+j/2*5)+gate.Right*(j%2==0?2.9f:-2.9f);
                var tank=s.Spawn(j%4==1?Kind.Kite:Kind.Lancer,0,s.grid.Spawn(p));
                var yaw=Mathf.Atan2(gate.axis.x,gate.axis.y)*Mathf.Rad2Deg;
                tank.heading=tank.oldHeading=tank.aim=tank.oldAim=yaw;
                tank.Go(gate.centre+gate.axis*(28-j/2*4.5f)+gate.Right*(j%2==0?2.9f:-2.9f));
            }
            s.Refresh();s.Reveal();
            c.CameraTest(gate.centre,20,29);yield return Delay(3);
            yield return Take("Two levels",293,k=>{
                c.CameraTest(gate.centre+gate.Right*(k-.5f)*17,Mathf.Lerp(20,13,k),29-56*k,false);
            });
        }
        IEnumerator Midway(ReachTerrain map){
            c.Begin(new BattlePlan(Operation.Control,Sector.Tide,Challenge.Regular,false,3)
                .WithLanding(map.hints[0],map.hints[4]));
            var s=c.Battle;
            var pivot=new Vector2(-7,0);
            int arrivals=0;
            for(int side=0;side<2;side++){
                var rig=s.Spawn(Kind.Derrick,side,s.Sea.fields[8+side]);
                s.Refresh();
                for(int j=0;j<36&&arrivals<(side+1)*11;j++){
                    float u=side==0?-1:1;
                    var home=pivot+new Vector2((8+j/5*6.3f)*u,(j%5-2)*6.1f-u*1.5f);
                    var site=s.lanes.Nearest(home);
                    if(s.Closest(site,0,null,3)!=null||s.Closest(site,1,null,3)!=null)continue;
                    var k=arrivals%6;
                    var hull=s.Spawn(k==2||k==5?Kind.Torpedo:k==3||k==4?Kind.Monitor:Kind.Cutter,side,site);
                    var goal=s.lanes.Nearest(pivot+new Vector2(-u*(9+j/5),home.y*.63f));
                    float bearing=Mathf.Atan2(goal.x-site.x,goal.y-site.y)*Mathf.Rad2Deg;
                    hull.heading=hull.oldHeading=hull.aim=hull.oldAim=bearing;
                    hull.Go(goal,true);arrivals++;
                }
            }
            s.Refresh();s.Reveal();
            Validate(arrivals>=17,"combat load "+arrivals);
            s.Execute(new FieldOrder{action=Directive.Scan,point=pivot},0);
            c.CameraTest(pivot,23,12);yield return Delay(10);
            yield return Take("Basin",532,k=>{
                float t=Mathf.SmoothStep(0,1,k);
                float size=23-10*Mathf.Sin(Mathf.PI*k);
                c.CameraTest(pivot+new Vector2(-2+5*k,1-3*k),size,12-51*t,false);
            });
        }
    }
}
#endif
