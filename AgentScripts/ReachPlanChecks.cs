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
public static class ReachPlanChecks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception("Orders paused: "+message);}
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
            await Tap(Key.F7);
            Check(c.Ui.ImportLanding("R41/-22,84/-45,-94/2244"),"test case");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftShift,Key.Enter));await Frames(3);
            Check(c.OrdersHeld&&c.Selected==8&&c.Ui.MapOpen,"shift-enter, selected="+c.Selected+" map="+c.Ui.MapOpen);
            InputSystem.QueueStateEvent(kb,new KeyboardState());await Frames(12);
            var s=c.Battle;
            Check(s.ticks==0&&s.time==0&&s.phase==Phase.Running,"first tick");
            var radar=Object.FindObjectsByType<RadarChart>().First(r=>r.large&&!r.preview);
            Canvas.ForceUpdateCanvases();
            Vector2 Chart(Vector2 point)=>radar.rectTransform.TransformPoint(radar.At(point));
            async Task Order(Vector2 point)=>await Click(Chart(point),MouseButton.Left);
            int atStart=s.funds[0];
            var pad=ReachTerrain.Position(ReachTerrain.Shared.hints[1]);
            await Tap(Key.LeftShift,Key.O);await Order(pad);
            Check(s.outposts.Count==1&&c.Ui.MapOpen&&s.funds[0]==atStart-920,"first camp");
            for(int n=0;n<2;n++){
                await Tap(n==0?Key.Digit2:Key.Digit3);await Tap(Key.O);
                int deposit=n==0?14:7;
                await Order(s.layout.ore[deposit]);
                Check(c.Ui.MapOpen&&s.expeditions[0,deposit]!=null,"mine "+deposit);
            }
            await Tap(Key.Digit4);
            await Click(Chart(s.layout.Point(1)),MouseButton.Right);
            Check(c.Ui.MapOpen&&c.Selected==10&&s.units.Count(u=>u.selected&&u.directed)==10,"chart attack");
            await Frames(10);
            var markers=radar.GetComponentsInChildren<RectTransform>().Where(r=>r.name.StartsWith("Order ")).ToArray();
            Check(markers.Length==4,"four destination flags, found "+markers.Length);
            Check(markers.All(p=>markers.All(q=>p==q||(p.anchoredPosition-q.anchoredPosition).magnitude>21)),"overlapping numbers");
            // Cancel and redirect one job before the first tick.
            await Tap(Key.Digit2);await Tap(Key.O);await Order(s.layout.ore[14]);
            Check(s.expeditions[0,14]==null&&s.funds[0]==atStart-1840,"refund");
            await Tap(Key.O);await Order(s.layout.ore[14]);
            await Tap(Key.Tab);await Frames(40);
            Check(!c.Ui.MapOpen&&c.OrdersHeld&&s.ticks==0&&s.funds[0]==atStart-2760&&s.earned==0,"frozen economy");
            Check(s.units.Count(u=>u.side==0&&u.directed&&u.weapon)==38,"all assigned");
            int zero=DuelLink.Signature(s);
            c.Pause();Check(c.CanSave&&c.SaveGame(),"save at zero");
            var rec=FieldRecord.Read(false);
            Check(rec!=null&&rec.heldRate==1&&rec.until==0&&rec.commands.Count==6&&rec.commands.All(item=>item.step==0),"zero record");
            c.Title();await Frames(5);
            Check(!c.OrdersHeld&&c.LoadGame(),"open zero record");
            for(int i=0;i<60&&c.Loading;i++)await Frames(1);
            await Frames(18);s=c.Battle;
            Check(!c.Loading&&c.OrdersHeld&&s.ticks==0&&DuelLink.Signature(s)==zero&&c.Selected==10,"restore zero");
            await Tap(Key.Tab);await Tap(Key.Enter);await Frames(15);
            Check(!c.OrdersHeld&&!c.Ui.MapOpen&&s.ticks>0&&s.outposts.Count==1,"execute");
            await Tap(Key.T);Check(c.Rate==2,"double speed");
            await Tap(Key.LeftShift,Key.T);int held=s.ticks;
            await Frames(18);Check(c.OrdersHeld&&s.ticks==held,"hold live");
            await Tap(Key.Digit4);c.Hold();await Frames(4);
            Check(s.units.Count(u=>u.selected&&u.holding)==10,"hold command");
            Check(c.SaveGame(),"save held");rec=FieldRecord.Read(false);
            Check(rec.heldRate==2&&rec.until==held&&rec.commands.Count==7,"midgame record");
            int sig=rec.signature;
            c.Title();await Frames(4);Check(c.LoadGame(),"restore midgame");
            for(int i=0;i<120&&c.Loading;i++)await Frames(1);
            await Frames(8);s=c.Battle;
            Check(c.Rate==2&&s.ticks==held&&c.OrdersHeld&&DuelLink.Signature(s)==sig,"match restored");
            await Tap(Key.LeftShift,Key.T);await Frames(16);
            Check(!c.OrdersHeld&&s.ticks>held&&c.Rate==2,"resume and keep speed");
            c.Pause();Check(c.SaveGame(),"live save");rec=FieldRecord.Read(false);
            var copy=new Skirmish(rec.plan,GameObject.Find("Basin 09").transform,0,rec.initialFunds,rec.firstWave){phase=Phase.Running};
            for(int i=0;i<rec.until;i++){rec.Feed(copy);copy.Tick(Skirmish.Step);}
            rec.Feed(copy);
            Check(DuelLink.Signature(copy)==rec.signature&&rec.heldRate==0,"reconstruction");
            c.Title();await Frames(7);
            await Tap(Key.F7);Check(c.Ui.ImportLanding("R41/-122,-67/-122,90/3211"),"builder code");
            var prepare=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(u=>u.name=="先布令");
            prepare.onClick.Invoke();await Frames(10);
            Check(c.OrdersHeld&&!c.Ui.MapOpen&&c.Battle.plan.Build&&c.Battle.ticks==0,"builder");
            c.Choose(Kind.Smelter);
            var site=c.Battle.layout.terrain.Lot(c.Plan.landingA,0);
            await Click(c.Project(site),MouseButton.Left);
            Check(c.Battle.ticks==0&&c.Battle.units.Any(u=>u.side==0&&u.kind==Kind.Smelter&&u.constructing),"builder foundation");
            var run=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(u=>u.name=="执行布令");
            run.onClick.Invoke();await Frames(15);
            Check(!c.OrdersHeld&&c.Battle.ticks>0,"manual launch");
            return $"PASS Shift+Enter, 38 assigned on 4 fronts at tick 0, 2760 spent, cancel and reissue, reload {zero}, Shift+T at tick {held}, 2x, 7-command reconstruction {rec.signature}, same-shore foundation and two UI buttons";
        }finally{
            c.Title();InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;FieldRecord.EndTrial();
        }
    }
}
