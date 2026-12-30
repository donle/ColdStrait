// Copy this file and HudAudit.cs to a disposable test build only.
// The player creates its own virtual pointer and captures real game frames.
// It never reads, loads or saves the player's combat progress.
#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Strait
{
    public sealed partial class BattleCommand {
        internal void DryRun(){record=null;}
        internal bool Dispatch(FieldOrder order)=>Issue(order);
        internal void CameraTest(Vector2 p,float size,float bearing=0,bool snap=true){
            wanted=p;orientation=bearing;height=size;
            if(snap){Centre=p;Bearing=bearing;Zoom=size;}
        }
    }
    public sealed partial class CommandPanel {
        internal void Catalog(Kind asset,bool index=false){
            if(!Archive)Open(Page.Armoury);
            game.Review(asset);
            if(index)IndexPage(true);
        }
        internal void OilSelector(){
            sector=Sector.Tide;mode=Operation.OilRush;
            Open(Page.Operation);
        }
        internal void AdmiraltyRoom(){
            linkSector=Sector.Tide;linkRule=Operation.OilRush;
            Open(Page.Link);
        }
        internal string Sounding()=>mapOrder.text;
        internal bool OilClear(Vector2 oil)=>!issuePanel.gameObject.activeInHierarchy||
            issueText.text.Contains("左击派舰")&&!RectTransformUtility.RectangleContainsScreenPoint(issuePanel,game.ProjectSea(oil),null);
        internal void NavalGuide(){ToggleGuide();Reference(false,false,true);}
        internal void LessonStart()=>SeaDrill();
        internal void LessonPress()=>Direct();
        internal void SizeTest(int n){uiSize=n;FitControls();}
    }
    public sealed partial class TideReview:MonoBehaviour {
        static bool Has(string arg)=>Array.IndexOf(Environment.GetCommandLineArgs(),arg)>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach(){
            if(!Has("-tideReview"))return;
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            if(Mouse.current!=null)InputSystem.DisableDevice(Mouse.current);
            if(Keyboard.current!=null)InputSystem.DisableDevice(Keyboard.current);
            new GameObject("Tide runtime tests").AddComponent<TideReview>();
        }
        BattleCommand c;
        string folder;
        Mouse mouse;
        Keyboard keyboard;
        Vector2 field;
        void Click(Vector2 at,bool right=false)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=at}.WithButton(right?MouseButton.Right:MouseButton.Left));
        void CursorAt(Vector2 at)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=at});
        void KeyState(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        IEnumerator Delay(int count){for(int frame=0;frame<count;frame++)yield return null;}
        IEnumerator Snap(string id,int wait=19,bool hud=false){
            yield return Delay(wait);
            if(hud)Debug.Log("TIDE.AUDIT "+id+" "+HudAudit.Run());
            var path=Path.Combine(folder,id+".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("TIDE.SCENE "+id+" "+Screen.width+" "+Screen.height+" "+c.Battle.ticks+" "+c.Battle.phase);
            yield return Delay(4);
        }
        static void Validate(bool ready,string why){if(!ready)throw new Exception("TIDE.QA "+why);}
        IEnumerator Start(){
            Application.logMessageReceived+=(text,_,type)=>{if(type==LogType.Exception||type==LogType.Error)Application.Quit(2);};
            folder=Path.GetDirectoryName(Application.consoleLogPath);
            c=FindAnyObjectByType<BattleCommand>();
            AudioListener.volume=0;
            c.Video.Set(Has("-tideAuto")?0:2,false);
            Time.captureFramerate=60;
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            field=new Vector2(Screen.width*.76f,Screen.height*.43f);
            CursorAt(field);yield return Delay(3);
            c.Ui.SizeTest(Has("-tideLarge")?2:1);
            if(Has("-tideMovie"))yield return Movie();
            else if(Has("-tideGuns"))yield return Shelling();
            else if(Has("-tideOil"))yield return OilMatch();
            else if(Has("-tideLesson"))yield return Lesson();
            else if(Has("-tideGallery"))yield return Gallery();
            else yield return Screens();
            yield return Delay(6);Debug.Log("TIDE.SUCCESS");Application.Quit();
        }
        IEnumerator Shelling(){
            KeyState(Key.F8);yield return null;KeyState();yield return Delay(16);
            var plot=FindAnyObjectByType<LandingChart>();
            foreach(bool near in new[]{true,false}){
                string code=near?"T51/-117,72/-31,85/1241":"T51/-117,72/20,89/1241";
                Validate(c.Ui.ImportLanding(code),"import");
                yield return Delay(8);
                var site=near?new Vector2(-31,85):new Vector2(20,89);
                CursorAt(plot.rectTransform.TransformPoint(plot.Pin(site)));
                yield return Snap(near?"Exposure":"Inland",24);
                Validate(plot.Comparison!=null&&plot.Comparison.Contains(near?"橙区":"超出")&&
                    c.Ui.ScenarioCode==code,"guns "+plot.Comparison);
                Debug.Log("TIDE.SHORE "+code+" "+plot.Comparison);
            }
            CursorAt(plot.rectTransform.TransformPoint(plot.Pin(ReachTerrain.Tide.channels.fields[1])));
            yield return Snap("OilCourse",18);
            Validate(plot.FriendlyRoute>0&&plot.RivalRoute>0,"return to oil");
            Validate(c.Ui.ImportLanding("T51/-117,72/-31,85/1241"),"live range");
            KeyState(Key.LeftShift,Key.Enter);yield return null;KeyState();yield return Delay(24);
            Validate(c.Ui.MapOpen&&c.OrdersHeld,"planning");c.DryRun();
            var chart=FindObjectsByType<RadarChart>().Single(u=>u.large&&!u.preview);
            CursorAt(chart.rectTransform.TransformPoint(chart.At(c.Battle.layout.Base(1))));
            yield return Snap("TargetZone",24);
            Validate(c.Ui.Sounding().Contains("橙区")&&c.Ui.Sounding().Contains("可见设施"),c.Ui.Sounding());
            Debug.Log("TIDE.SHORE Live "+c.Ui.Sounding());
            KeyState(Key.Digit9);yield return null;KeyState();yield return Delay(5);
            c.SelectKind(Kind.Cutter);
            CursorAt(chart.rectTransform.TransformPoint(chart.At(c.Battle.Sea.fields[0])));
            yield return Snap("OilContext",21);
            Validate(c.Ui.Sounding().Contains("右击"),"context "+c.Ui.Sounding());
            c.OilMode();
            yield return Snap("OilAim",21);
            Validate(c.Ui.Sounding().Contains("左击派舰"),"aim "+c.Ui.Sounding());
        }
        IEnumerator Lesson(){
            c.Ui.NavalGuide();
            yield return Snap("NavyDrill",24);
            c.Ui.LessonStart();c.DryRun();
            yield return Snap("FirstTask",36,true);
            c.Ui.LessonPress();
            yield return Snap("FirstOil",54,true);
            var s=c.Battle;
            Validate(c.Ui.Recommendation.HasValue&&c.Aim==OrderAim.Prospect,"first oil cue");
            c.Destination(c.Ui.Recommendation.Value);
            yield return Snap("NewCutter",36,true);
            c.Ui.LessonPress();
            yield return Snap("Launching",38,true);
            for(int i=0;i<30*6;i++)s.Tick(Skirmish.Step);
            yield return Delay(38);
            c.Ui.LessonPress();
            yield return Snap("SecondOil",48,true);
            Validate(c.Ui.Recommendation.HasValue&&c.Aim==OrderAim.Prospect,"second oil cue");
            c.Destination(c.Ui.Recommendation.Value);
            yield return Delay(39);
            c.Ui.LessonPress();
            yield return Delay(36);
            Validate(c.Ui.Recommendation.HasValue&&c.Aim==OrderAim.Charter,"landing cue");
            var target=c.Ui.Recommendation.Value;
            CursorAt(c.ProjectSea(target));
            yield return Snap("Expedition",32,true);
            c.Destination(target);
            for(int i=0;i<30*19;i++)s.Tick(Skirmish.Step);
            yield return Snap("Guard",36,true);
            c.Ui.LessonPress();
            for(int i=0;i<30*8;i++)s.Tick(Skirmish.Step);
            yield return Delay(39);
            c.Ui.LessonPress();yield return Snap("ThirdOil",47,true);
            Validate(c.Ui.Recommendation.HasValue&&c.Aim==OrderAim.Prospect&&c.Focus.kind==Kind.Torpedo,"third oil cue");
            var oil=c.Ui.Recommendation.Value;Validate(c.Ui.OilClear(oil),"obscured field");c.Destination(oil);
            for(int i=0;i<30*41;i++)s.Tick(Skirmish.Step);
            yield return Snap("LessonEnd",37,true);
            Validate(s.Count(Kind.Shipyard)==2&&s.Count(Kind.Derrick)==3&&!s.Low(),"lesson outcome");
            Debug.Log($"TIDE.LESSON {s.time} {s.score[0]}/{s.score[1]}");
        }
        IEnumerator OilMatch(){
            var map=ReachTerrain.Tide;
            c.Ui.OilSelector();
            yield return Snap("Custom",38);
            c.Title();yield return Delay(5);
            c.Ui.AdmiraltyRoom();
            yield return Snap("Lobby",28);
            c.Title();yield return Delay(5);
            KeyState(Key.F8);yield return null;KeyState();
            yield return Delay(9);
            var plan=BattlePlan.OilFields.WithLanding(map.hints[0],map.hints[4]);
            Validate(c.Ui.ScenarioCode==LandingCode.Write(BattlePlan.OilFields),"F8 oil");
            Validate(c.Ui.ImportLanding(LandingCode.Write(plan)),"oil code");
            yield return Snap("Petroleum",23);
            KeyState(Key.Enter);yield return null;KeyState();
            yield return Snap("OilOpening",41,true);
            Validate(c.CanAct&&c.Battle.plan.Oil,"launch oil");
            var s=c.Battle;
            c.DryRun();
            c.Team(8);c.SelectKind(Kind.Cutter);
            c.OilMode();c.Destination(s.Sea.fields[0]);
            var ferry=s.Closest(default,0,Kind.Ferry);
            c.Team(8);c.SelectKind(Kind.Ferry);
            c.HarbourMode();
            c.Destination(ReachTerrain.Position(map.hints[2]));
            yield return Delay(6);
            c.ToggleOrderPause();c.Ui.ToggleMap();yield return Snap("OilOrders",31);
            c.Ui.ToggleMap();c.ToggleOrderPause();
            c.SelectFleet();c.SelectKind(Kind.Cutter);c.Speed();
            var centre=s.Sea.fields[0];
            c.CameraTest(centre,11,23);
            for(int i=0;i<1250&&s.score[0]<2;i++)yield return null;
            Validate(s.score[0]>=2,"oil");
            c.InspectStructure(s.Platform(0));
            c.CameraTest(centre,8.2f,40);
            yield return Snap("OilPlatform",17,true);
            for(int i=0;i<1050&&(ferry.Load>0||s.Count(Kind.Shipyard)<2);i++)yield return null;
            Validate(ferry.Load==0&&s.Count(Kind.Shipyard)==2,"beachhead");
            c.Team(8);c.SelectKind(Kind.Ferry);c.CameraTest(ferry.pos,12,-30);
            yield return Snap("Beachhead",22,true);
            if(Has("-tideResult"))yield return Contest(s);
        }
        IEnumerator Contest(Skirmish s){
            // This capture uses actual paid orders. No diagnostic build
            // writes a recording to the normal player's replay slot.
            var centre=s.layout.Base(0);
            bool built=false;
            for(int i=8;i<26&&!built;i++)for(int z=-i;z<=i&&!built;z++){
                var p=centre+new Vector2(i,z);
                if(s.Invalid(Kind.Dynamo,p)==null)
                    built=c.Dispatch(new FieldOrder{action=Directive.Build,kind=Kind.Dynamo,point=p});
            }
            Validate(built,"build dynamo");
            var basePort=s.Closest(centre,0,Kind.Shipyard);
            var outPort=s.Closest(ReachTerrain.Position(s.plan.Chart.hints[2]),0,Kind.Shipyard);
            for(int k=0;k<4;k++){
                var port=k%2==0?basePort:outPort;
                Validate(c.Dispatch(new FieldOrder{action=Directive.Buy,kind=Kind.Cutter,target=port.id}),"build cutter");
            }
            c.SelectFleet();
            c.CameraTest(s.Sea.fields[8],22);
            int step=0;
            while(s.phase==Phase.Running&&s.ticks<5900){
                var fleet=s.units.Where(u=>u.side==0&&u.alive&&u.kind.Vessel()).ToArray();
                foreach(var ship in fleet){
                    if(ship.kind!=Kind.Cutter||ship.directed||ship.OilOrder>=0||ship.engaged||s.funds[0]<650)continue;
                    var claim=new[]{1,2,7,8,0,6}.Where(i=>s.Platform(i,0)==null&&fleet.All(u=>u.OilOrder!=i))
                        .OrderBy(i=>(ship.pos-s.Sea.fields[i]).sqrMagnitude).DefaultIfEmpty(-1).First();
                    if(claim>=0)c.Dispatch(new FieldOrder{action=Directive.Prospect,squad=new[]{ship.id},point=s.Sea.fields[claim]});
                }
                if(++step==68)yield return Snap("OilRace",3,true);
                yield return Delay(18);
            }
            Validate(s.result==EndReason.Petroleum,"petroleum conclusion "+s.phase+" "+s.result);
            yield return Snap("OilResult",47);
            Debug.Log("TIDE.RESULT "+s.Report);
        }
        IEnumerator Gallery(){
            c.Ui.Catalog(Kind.Monitor,true);
            yield return Snap("Gallery",36);c.Ui.CloseIndex();
            foreach(var kind in BattleCommand.Showcase.Where(k=>k.Marine())){
                c.Ui.Catalog(kind);
                yield return Snap(kind.ToString(),25);
                if(kind==Kind.Torpedo||kind==Kind.Monitor||kind==Kind.Battery){
                    c.TryPose(RiflePreview.Fire);yield return Snap("Test"+kind,49);
                }
                if(kind==Kind.Ferry){c.TryPose(RiflePreview.Fire);yield return Snap("Ramp",56);}
            }
            c.Ui.Catalog(Kind.Lancer);yield return Snap("Land");
        }
        IEnumerator Screens(){
            var chart=ReachTerrain.Tide;
            var setup=BattlePlan.Seaway.WithLanding(chart.hints[0],chart.hints[4]);
            yield return Snap("Home",44);
            KeyState(Key.F8);yield return null;KeyState();
            yield return Delay(5);
            Validate(c.Ui.ImportLanding(LandingCode.Write(setup)),"setup");
            yield return Snap("Deployment",34);
            var plot=FindAnyObjectByType<LandingChart>();
            CursorAt(plot.rectTransform.TransformPoint(plot.Pin(chart.channels.fields[8])));
            yield return Snap("Survey",17);
            CursorAt(field);
            KeyState(Key.Enter);yield return null;KeyState();
            yield return Snap("Start",33,true);
            Validate(c.Plan.Sea&&c.CanAct,"launch");
            var s=c.Battle;
            var ferry=s.Closest(default,0,Kind.Ferry);
            var cutter=s.Closest(default,0,Kind.Cutter);
            var yard=s.Closest(default,0,Kind.Shipyard);
            var dock=yard.mooring;
            c.SelectAll();
            yield return Snap("Army",22,true);
            c.Port();CursorAt(field);
            yield return Snap("Shipyard",37,true);
            var tile=GameObject.Find("Supply 5").GetComponent<RectTransform>();
            CursorAt(tile.TransformPoint(tile.rect.center));
            yield return Snap("Supply",23,true);
            c.Ui.Fold();CursorAt(field);
            c.CameraTest(dock.sea+dock.Facing*3,10,38);
            c.Team(8);
            yield return Snap("Harbour",20,true);
            c.SelectKind(Kind.Ferry);c.CameraTest(ferry.pos,5.6f,-39);
            yield return Snap("Close",24,true);
            c.Ui.ToggleWheel(true);
            yield return Snap("Wheel",26);
            c.Ui.ToggleWheel();
            c.Ui.NavalGuide();
            yield return Snap("Manual",18);c.Ui.ToggleGuide();
            c.Home();c.Team(8);
            c.Choose(Kind.Battery);yield return Delay(37);
            var bay=s.Sea.ports.FirstOrDefault(m=>s.Invalid(Kind.Battery,m.sea,0,true)==null&&
                (m.sea-dock.sea).sqrMagnitude<640);
            if(bay.Valid)CursorAt(c.ProjectSea(bay.sea));
            yield return Snap("BatterySite",24);
            c.CancelPlace();
            c.Team(8);c.SelectKind(Kind.Cutter);
            c.OilMode();c.Destination(s.Sea.fields[8]);
            c.Team(8);c.SelectKind(Kind.Ferry);c.BeachMode();
            c.Destination(ReachTerrain.Position(chart.hints[2]));
            c.Team(8);c.ToggleOrderPause();c.Ui.ToggleMap();
            yield return Snap("Chart",34);
            KeyState(Key.LeftAlt,Key.O);yield return null;KeyState();yield return Delay(3);
            var overlay=FindObjectsByType<RadarChart>().Single(v=>v.large&&!v.preview);
            var landing=ReachTerrain.Position(chart.hints[2]);
            CursorAt(overlay.rectTransform.TransformPoint(overlay.At(landing)));
            Validate(c.Aim==OrderAim.Charter,"expected harbour mode");
            yield return Snap("PlanPort",32);
            c.CancelPlace();CursorAt(field);
            KeyState(Key.LeftAlt);yield return Snap("Relief",20);KeyState();
            c.Ui.ToggleMap();c.ToggleOrderPause();
            c.CameraTest(cutter.pos,9.2f,33);
            for(int i=0;i<58;i++){c.LookAt(cutter.pos);yield return null;}
            yield return Snap("Sailing",3);
            if(Has("-tideShort"))yield break;
            var planned=s.ExpeditionPort(ReachTerrain.Position(chart.hints[2]));
            c.CameraTest(planned.land,20,6);
            c.HarbourMode();yield return Delay(7);
            CursorAt(c.Project(planned.land,.15f));
            yield return Snap("HarbourSite",34);c.CancelPlace();
            c.Title();yield return Delay(9);
            var start=new BattlePlan(Operation.Frontier,Sector.Tide,Challenge.Regular).WithLanding(chart.hints[0],chart.hints[4]);
            c.Begin(start);yield return Snap("Frontier",25,true);
            c.Port();yield return Delay(35);CursorAt(c.ProjectSea(c.Battle.layout.docks[0].sea));
            yield return Snap("PortSite");
            c.Title();yield return Delay(8);
            c.Begin(new BattlePlan(Operation.Control,Sector.Tide,Challenge.Regular,false,7).WithLanding(chart.hints[0],chart.hints[4],Opening.Armour));
            CursorAt(field);yield return Snap("MaxInitial",20,true);
            c.SelectAll();yield return Snap("MaxSelected",18,true);
            c.Ui.ToggleMap();yield return Snap("ControlSea");
            c.Ui.ToggleMap();
            c.Title();yield return Delay(8);
            c.Begin(BattlePlan.OpenField);c.Ui.Tab(false);
            yield return Snap("Legacy",28,true);
            c.Title();yield return Delay(8);
            yield return Gallery();
        }

    }
}
#endif
