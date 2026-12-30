using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using System;
using System.Linq;
using System.Threading.Tasks;
using Strait;
using Object=UnityEngine.Object;

// Play mode. Use only virtual devices and a disposable save directory.
public static class TideControls
{
    static void Check(bool ok,string message){if(!ok)throw new Exception("Tide controls: "+message);}
    static async Task Frames(int n){for(int i=0;i<n;i++)await Awaitable.NextFrameAsync();}
    public static async Task<string> Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Check(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"title");
        var settings=InputSystem.settings;
        var old=settings.editorInputBehaviorInPlayMode;var focus=settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var kb=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        async Task Tap(params Key[] keys){
            InputSystem.QueueStateEvent(kb,new KeyboardState(keys));InputSystem.QueueStateEvent(kb,new KeyboardState());
            await Frames(4);
        }
        async Task Click(Vector2 p,MouseButton button){
            InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(button));await Frames(2);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=p});await Frames(3);
        }
        FieldRecord.BeginTrial();
        try{
            await Tap(Key.F8);
            Check(c.Ui.Planning&&c.Ui.ScenarioCode.StartsWith("T51/"),"sea menu F8 "+c.Ui.ScenarioCode);
            Check(LandingCode.Read(c.Ui.ScenarioCode,false,out var opening)&&opening.Oil,"oil objective F8");
            var chart=ReachTerrain.Tide;
            var setup=BattlePlan.OilFields.WithLanding(chart.hints[0],chart.hints[4]);
            Check(c.Ui.ImportLanding(LandingCode.Write(setup)),"import");
            await Frames(6);
            var survey=Object.FindAnyObjectByType<LandingChart>();
            var deployed=FieldLayout.For(setup);
            for(int side=0;side<2;side++){
                var hq=deployed.Base(side);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=survey.rectTransform.TransformPoint(survey.Pin(hq))});
                await Frames(4);
                Check(survey.Comparison!=null&&survey.Comparison.Contains(side==0?"我方基地":"对手基地")&&
                    survey.Comparison.Contains("航道")&&survey.FriendlyRoute==0&&survey.RivalRoute==0,
                    "shoreline "+hq+" "+survey.Comparison);
                Check(c.Ui.ScenarioCode==LandingCode.Write(setup),"hover changed start");
            }
            foreach(var field in chart.channels.fields){
                InputSystem.QueueStateEvent(mouse,new MouseState{position=survey.rectTransform.TransformPoint(survey.Pin(field))});
                await Frames(4);
                Check(survey.Comparison!=null&&survey.Comparison.Contains("油")&&survey.FriendlyRoute>0&&survey.RivalRoute>0,"compare "+field+" "+survey.Comparison);
            }
            await Tap(Key.Enter);await Frames(14);
            var s=c.Battle;
            Check(s.phase==Phase.Running&&s.plan.Oil,"start");
            c.ToggleOrderPause();
            var ferry=s.Closest(default,0,Kind.Ferry);
            var cutter=s.Closest(default,0,Kind.Cutter);
            var pier=s.Closest(default,0,Kind.Shipyard);
            Check(ferry!=null&&ferry.Load==8&&cutter!=null&&pier!=null,"initial fleet");
            Check(c.TeamStatus(8).count==2&&c.TeamStatus(3).count==10,"initial groups "+c.TeamStatus(8));
            foreach(var oil in s.Sea.fields)
                Check((c.Ground(c.ProjectSea(oil))-oil).magnitude<.02f,"sea projection "+oil+" -> "+c.Ground(c.ProjectSea(oil)));
            await Tap(Key.F);Check(c.Selected==40&&!c.FleetSelected,"army "+c.Selected);
            await Tap(Key.Digit9);Check(c.Selected==2&&c.FleetSelected,"fleet");
            await Tap(Key.F7);await Frames(30);
            Check(c.Focus==pier&&c.Ui.SuppliesOpen,"port");
            Vector2 Tile(string name){
                var rt=GameObject.Find(name)?.GetComponent<RectTransform>();
                Check(rt!=null,"missing tile "+name);
                return rt.TransformPoint(rt.rect.center);
            }
            await Click(Tile("Supply 3"),MouseButton.Left);
            Check(s.queue.Count==1&&s.queue[0].kind==Kind.Cutter&&s.queue[0].preference==pier.id,"purchase "+s.queue.Count+" "+s.message);
            await Tap(Key.F8);
            Check(!c.Ui.SuppliesOpen,"fold");
            await Tap(Key.R);
            Check(c.Aim==OrderAim.BranchRally,"producer flag");
            c.Destination(s.Sea.fields[0]);
            Check(s.navalFlag[0].HasValue&&s.flags[0]==null,"side flag");
            await Tap(Key.LeftAlt,Key.R);c.Destination(s.Sea.fields[1]);
            Check(pier.localFlag.HasValue,"local");
            await Tap(Key.F6);
            Check(c.Selected==2&&c.FleetSelected,"F6");
            await Tap(Key.J);
            Check(cutter.directed&&ferry.directed,"muster");
            await Tap(Key.LeftCtrl,Key.Digit5);
            Check(c.TeamStatus(4).count==2,"control group");
            c.SelectKind(Kind.Cutter);
            Check(c.Selected==1&&c.Focus==cutter,"select cutter");
            await Tap(Key.Tab);Check(c.Ui.MapOpen,"open sea chart");
            Vector2 OnChart(Vector2 p){
                var overlay=Object.FindObjectsByType<RadarChart>().Single(u=>u.large&&!u.preview);
                return overlay.rectTransform.TransformPoint(overlay.At(p));
            }
            async Task Tip(Vector2 p,string words){
                var info=(TMPro.TMP_Text)typeof(CommandPanel).GetField("mapOrder",System.Reflection.BindingFlags.NonPublic|
                    System.Reflection.BindingFlags.Instance).GetValue(c.Ui);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=OnChart(p)});
                float end=Time.realtimeSinceStartup+1.5f;
                do{await Frames(2);}while(!info.text.Contains(words)&&Time.realtimeSinceStartup<end);
                Check(info.text.Contains(words),words+" expected, got "+info.text);
            }
            await Tip(s.layout.Base(0),"我方基地");
            await Tip(s.layout.Base(1),"对手基地");
            await Tip(s.Sea.fields[8],"右击开采");
            await Tap(Key.Tab);
            await Tap(Key.O);Check(c.Aim==OrderAim.Prospect,"O");
            await Tap(Key.Tab);Check(c.Ui.MapOpen,"aim chart");
            await Tip(s.Sea.fields[8],"左击派舰开采");
            await Click(OnChart(s.Sea.fields[8]),MouseButton.Left);
            Check(cutter.OilOrder==8,"oil order "+cutter.OilOrder+" "+s.message);
            await Tap(Key.Digit9);
            c.SelectKind(Kind.Ferry);
            await Tap(Key.O);Check(c.Aim==OrderAim.Landing,"landing");
            var beach=ReachTerrain.Position(chart.hints[2]);
            await Click(OnChart(beach),MouseButton.Left);
            Check(ferry.Landing,"disembark "+s.message);
            await Tap(Key.LeftAlt,Key.O);Check(c.Aim==OrderAim.Charter,"Alt O");
            await Click(OnChart(beach),MouseButton.Left);
            Check(!ferry.Landing&&ferry.HarbourOrder.Valid&&ferry.Load==8,"port " +s.message);
            await Tap(Key.Tab);Check(!c.Ui.MapOpen,"close");
            await Tap(Key.LeftAlt,Key.U);Check(c.Ui.SuppliesOpen,"Alt U");
            await Click(Tile("Supply 2"),MouseButton.Left);
            Check(c.Blueprint==Kind.Battery,"battery placement");
            await Tap(Key.Escape);Check(!c.Pointing,"cancel");
            await Tap(Key.F1);Check(c.Ui.Guide,"guide");await Tap(Key.F1);
            await Tap(Key.R);Check(c.Ui.WheelOpen,"wheel");await Tap(Key.Escape);
            await Tap(Key.Digit5);
            Check(c.Selected==2,"saved 5");
            int stamp=DuelLink.Signature(s);
            Check(c.SaveGame(),"save");
            c.Title();await Frames(4);
            Check(c.LoadGame(),"load");
            for(int i=0;i<240&&c.Loading;i++)await Frames(1);
            var replay=c.Battle;
            Check(replay.plan.Oil&&replay.phase==Phase.Running&&c.OrdersHeld,"restore "+replay.phase);
            Check(DuelLink.Signature(replay)==stamp&&replay.Find(ferry.id)?.HarbourOrder.Valid==true&&replay.Find(cutter.id)?.OilOrder==8,"restore orders");
            Check(c.TeamStatus(4).count==2&&c.TeamStatus(8).count==2&&c.FleetSelected,"restore teams");
            var home=replay.layout.docks[0].launch;
            var loading=new System.Collections.Generic.List<Troop>();
            for(int a=-3;a<=3&&loading.Count<3;a++)for(int b=-3;b<=3&&loading.Count<3;b++){
                var pt=home+new Vector2(a,b)*5;
                if(!replay.lanes.Free(pt)||(pt-home).magnitude>15||
                    replay.units.Any(u=>u.kind.Vessel()&&(u.pos-pt).magnitude<4.9f))continue;
                loading.Add(replay.Spawn(Kind.Ferry,0,pt));
            }
            Check(loading.Count==3,"launch");
            replay.Refresh();
            await Tap(Key.F);
            c.LookAt(home);await Frames(55);
            var hit=c.ProjectUnit(loading[0],.8f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=hit});await Frames(4);
            Check(c.Hover==loading[0],"ship hit "+c.Hover?.kind+" "+hit);
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftAlt));await Frames(2);
            await Click(hit,MouseButton.Right);
            InputSystem.QueueStateEvent(kb,new KeyboardState());await Frames(4);
            Check(loading.All(u=>u.Loading),"alt embark "+replay.message);
            return $"PASS F8 {LandingCode.Write(setup)} 2 HQs, live gun range, RMB/LMB oil cues, compare 10 fields, F6/F7/F8, 9, 40+2, yard purchase, branch & local, J, Ctrl+5, O oil/landing via chart, Alt O voyage, Alt U, battery, guide, wheel, checkpoint {stamp}, Alt+RMB 3 ships";
        }finally{
            c.Title();InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;FieldRecord.EndTrial();
        }
    }
}
