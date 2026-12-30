using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Strait;
using Object=UnityEngine.Object;
public static class MapChecks
{
    static void Check(bool state,string name){if(!state)throw new Exception("River delta: "+name);}
    static void Tick(Skirmish s,int n){for(int i=0;i<n;i++)s.Tick(Skirmish.Step);}
    static async Task Frames(int n){for(int i=0;i<n;i++)await Awaitable.NextFrameAsync();}
    public static async Task<string> Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Check(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"menu");
        var settings=InputSystem.settings;
        var routing=settings.editorInputBehaviorInPlayMode;
        var background=settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var kb=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        async Task Tap(Key key){
            InputSystem.QueueStateEvent(kb,new KeyboardState(key));
            InputSystem.QueueStateEvent(kb,new KeyboardState());
            await Frames(3);
        }
        FieldRecord.BeginTrial();
        try{
            c.Begin(BattlePlan.Quick);await Frames(10);
            var s=c.Battle;
            Check(s.plan.Wide&&s.troops[0]==41&&c.TeamStatus(3).count==10,"quick start");
            await Tap(Key.Tab);Check(c.Ui.MapOpen,"map");
            var map=Object.FindObjectsByType<RadarChart>().First(l=>l.large&&!l.preview);
            Canvas.ForceUpdateCanvases();
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftAlt));
            for(int i=0;i<180&&map.paper.material.GetFloat("_Layer")<.5f;i++)await Frames(1);
            var ink=map.paper.material;
            Check(ink.GetFloat("_Layer")>.5f&&ink.GetTexture("_Relief").width==896,
                $"alt relief layer={ink.GetFloat("_Layer")} width={ink.GetTexture("_Relief")?.width} down={kb.leftAltKey.isPressed} chart={c.Ui.MapOpen} focus={Application.isFocused}");
            InputSystem.QueueStateEvent(kb,new KeyboardState());
            for(int i=0;i<180&&map.paper.material.GetFloat("_Layer")>.5f;i++)await Frames(1);
            Check(map.paper.material.GetFloat("_Layer")<.5f,"regular chart");
            void Aim(Vector2 pos,bool right=false){
                Vector2 screen=map.rectTransform.TransformPoint(map.At(pos));
                map.OnPointerDown(new PointerEventData(EventSystem.current){
                    button=right?PointerEventData.InputButton.Right:PointerEventData.InputButton.Left,position=screen});
            }
            await Tap(Key.Digit1);
            Check(c.TeamStatus(0).active&&c.Ui.MapOpen,"group key while chart open");
            await Tap(Key.O);
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftMeta));await Frames(3);
            Aim(s.layout.ore[6]);await Frames(3);
            Check(c.Ui.MapOpen&&s.expeditions[0,6]!=null,"command O");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftMeta,Key.Digit2));
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftMeta));await Frames(3);
            Check(c.TeamStatus(1).active&&!c.TeamStatus(0).active&&c.TeamStatus(0).count==10&&
                s.units.TrueForAll(u=>!u.selected||u.escort==null),"command switches without replacing");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftShift,Key.Digit3));
            InputSystem.QueueStateEvent(kb,new KeyboardState());await Frames(3);
            Check(c.TeamStatus(2).active&&c.TeamStatus(2).count==10,"shift switches without merging");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftAlt,Key.Digit1));
            InputSystem.QueueStateEvent(kb,new KeyboardState());await Frames(3);
            Check(c.TeamStatus(0).active&&c.TeamStatus(2).count==10,"relief keeps other groups");
            await Tap(Key.Digit2);Check(c.TeamStatus(1).active,"switch 2");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftCtrl));await Frames(3);
            Aim(new Vector2(-34,-25),true);await Frames(2);
            Check(c.Ui.MapOpen&&s.units.Count(u=>u.selected&&u.directed)==10,"projected attack");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftShift));await Frames(2);
            Aim(new Vector2(-8,-29),true);await Frames(2);
            Aim(new Vector2(14,-28),true);await Frames(5);
            Check(c.Ui.MapOpen&&s.units.Count(u=>u.selected&&u.waypoints.Count==2)==10,"queued route");
            InputSystem.QueueStateEvent(kb,new KeyboardState());await Frames(2);
            var chip=GameObject.Find("Task force 3");
            var button=chip.GetComponentInChildren<EventTrigger>();
            var hit=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            button.OnPointerClick(hit);await Frames(4);
            Check(c.TeamStatus(2).active&&c.Ui.MapOpen,"chip");
            Aim(new Vector2(-20,42),true);await Frames(4);
            Check(!c.Ui.MapOpen&&s.units.Count(u=>u.selected&&u.directed)==10,"one-shot order");
            Tick(s,1740);
            Check(s.Refinery(6)?.constructing==false&&s.Staffed(6)==1&&s.RecentCargo(6)>0,"deposit 07 income "+s.time+" "+s.MineStatus(6)+" at "+s.Refinery(6)?.pos+" "+string.Join(" / ",s.units.Where(u=>u.kind==Kind.Mule||!u.building&&(s.layout.ore[6]-u.pos).magnitude<7).Select(u=>u.kind+" "+u.pos.ToString("F1")+" "+u.ore+" wp"+u.path.Count)));
            return "PASS Alt relief, command and ctrl keep chart, group keys, attack, Shift queue, chip, one-shot, "+s.MineStatus(6);
        }finally{
            c.Title();
            InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=routing;settings.backgroundBehavior=background;
            FieldRecord.EndTrial();
        }
    }
}
