using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Strait;
using Object=UnityEngine.Object;

// Play mode. Check the visible recruitment controls in a fresh checkout.
public static class DesktopChecks
{
    static void Need(bool ok,string why){if(!ok)throw new Exception("Desktop: "+why);}
    static async Task Frames(int count){while(count-->0)await Awaitable.NextFrameAsync();}
    static Vector2 Tile(int n,Kind kind){
        var go=GameObject.Find("Supply "+n);
        Need(go,"missing tile "+n);
        var rect=go.GetComponent<RectTransform>();
        var texts=go.GetComponentsInChildren<TMPro.TMP_Text>();
        Need(texts.Any(t=>t.text==kind.Info().name)&&texts.Any(t=>t.text==kind.Info().price.ToString()),"caption "+kind);
        Need(go.GetComponentsInChildren<RawImage>().Any(t=>t.texture),"portrait "+kind);
        var point=rect.TransformPoint(rect.rect.center);
        Need(point.x>=0&&point.x<Screen.width&&point.y>=0&&point.y<Screen.height,"offscreen "+kind);
        return point;
    }
    public static async Task<string> Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Need(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"start on title screen");
        var input=InputSystem.settings;
        var previous=input.editorInputBehaviorInPlayMode;var focus=input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        async Task Keypress(Key key){
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            await Frames(25);
        }
        async Task Click(Vector2 position){
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position});await Frames(2);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position}.WithButton(MouseButton.Left));await Frames(2);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position});await Frames(3);
        }
        FieldRecord.BeginTrial();
        try{
            c.Begin(new BattlePlan(Operation.Assault,Sector.Tide,Challenge.Regular));
            await Frames(10);
            var s=c.Battle;
            var barracks=s.Closest(default,0,Kind.Barracks);
            Need(barracks!=null,"initial barracks");
            var first=s.units.Max(u=>u.id);
            await Keypress(Key.B);Tile(3,Kind.Barracks);
            await Keypress(Key.U);
            var rifle=Tile(0,Kind.Rifle);
            var heavy=Tile(1,Kind.Grenadier);
            Need(rifle.x<heavy.x&&Mathf.Abs(rifle.y-heavy.y)<1,"infantry positions");
            await Click(rifle);await Click(heavy);
            Need(s.queue.Count==2&&s.queue[0].kind==Kind.Rifle&&s.queue[1].kind==Kind.Grenadier,
                "purchase "+s.queue.Count+" "+s.message);
            for(int i=0;i<250&&s.queue.Count>0;i++)s.Tick(Skirmish.Step);
            var born=s.units.Where(u=>u.side==0&&u.id>first&&u.kind.Infantry()).ToArray();
            Need(born.Length==2&&born.All(u=>u.trainedBy==barracks&&s.grid.Free(u.pos)),"barracks exits");
            Need((born[1].pos-born[0].pos).sqrMagnitude>1,"crowded exits");
            Need(s.queue.Count==0,"production stalled");
            return $"PASS {Screen.width}x{Screen.height} B barracks, U rifle/grenadier names, cost, icons, clicks and deployment";
        }finally{
            c.Title();
            FieldRecord.EndTrial();
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode=previous;input.backgroundBehavior=focus;
        }
    }
}
