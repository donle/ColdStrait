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
public static class TideOpening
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
            await Tap(Key.LeftShift,Key.Enter);await Frames(12);
            var s=c.Battle;
            Check(c.Ui.MapOpen&&s.ticks==0,"pre-battle map open "+s.ticks);
            await Tap(Key.Digit9);Check(c.Selected==2&&c.FleetSelected,"9");
            Vector2 OnChart(Vector2 p){
                var overlay=Object.FindObjectsByType<RadarChart>().Single(u=>u.large&&!u.preview);
                return overlay.rectTransform.TransformPoint(overlay.At(p));
            }
            var boat=s.Closest(default,0,Kind.Ferry);
            var cutter=s.Closest(default,0,Kind.Cutter);
            await Click(OnChart(s.Sea.fields[0]),MouseButton.Right);
            Check(cutter.OilOrder==0&&boat.OilOrder<0,"order "+s.message);
            Check(c.Ui.MapOpen,"map closed unexpectedly after oil");
            await Tap(Key.Tab);
            Check(!c.Ui.MapOpen&&c.Selected==2,"tab after oil");
            await Tap(Key.Digit9);
            var item=Object.FindObjectsByType<UnityEngine.UI.Button>()
                .Single(u=>u.name=="Squad / Ferry").transform as RectTransform;
            await Click(item.TransformPoint(item.rect.center),MouseButton.Left);
            Check(c.Selected==1&&c.Focus==boat,"ferry filtering "+c.Selected);
            await Tap(Key.LeftAlt,Key.O);
            await Tap(Key.Tab);
            Check(c.Aim==OrderAim.Charter&&c.Ui.MapOpen,"show ports "+c.Aim);
            await Click(OnChart(ReachTerrain.Position(chart.hints[2])),MouseButton.Left);
            Check(boat.HarbourOrder.Valid&&cutter.OilOrder==0&&s.ticks==0,"simultaneous order "+s.message);
            await Tap(Key.Enter);await Frames(12);
            Check(s.ticks>0&&s.phase==Phase.Running,"release");
            await Tap(Key.F7);Check(c.Ui.SuppliesOpen&&c.Focus.kind==Kind.Shipyard,"F7");
            return $"PASS 9 RMB 01 + Tab, filter ferry, Alt+O Tab, coast {boat.HarbourOrder.sea}, pending oil {cutter.OilOrder}, paid after arrival, Enter, F7";
        }finally{
            c.Title();InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;FieldRecord.EndTrial();
        }
    }
}
