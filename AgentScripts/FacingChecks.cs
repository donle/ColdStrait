using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Strait;
using Object=UnityEngine.Object;
public static class FacingChecks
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
            c.Begin(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7));
            await Frames(14);c.Team(0);
            var s=c.Battle;
            var army=s.units.Where(u=>u.selected).ToArray();
            void HoldAt(Vector2 pos,bool hold){
                var state=new MouseState{position=c.Project(pos)};
                InputSystem.QueueStateEvent(mouse,hold?state.WithButton(MouseButton.Right):state);
            }
            Vector2 point=new(-65,24);
            HoldAt(point,true);await Frames(3);
            HoldAt(point+Vector2.up*5,true);await Frames(4);
            Check(c.SettingFront&&c.FrontCode==1&&army.All(u=>!u.directed),"preview "+c.SettingFront+"/"+c.FrontCode+" screen "+c.Cursor+" @"+c.Ground(c.Cursor));
            await Tap(Key.C);
            Check(c.Shape==Formation.Line&&c.SettingFront,"rotate with C");
            HoldAt(point+Vector2.up*5,false);await Frames(4);
            Check(!c.Pointing&&army.All(u=>u.directed&&u.march.facing.y>.998),"ordered heading");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftShift));await Frames(2);
            var p2=new Vector2(-43,-4);
            HoldAt(p2,true);await Frames(2);
            HoldAt(p2+Vector2.right*5,true);await Frames(2);
            Check(c.SettingFront&&c.FrontCode==91&&c.Appending,"east "+c.FrontCode+"/"+c.Appending);
            InputSystem.QueueStateEvent(kb,new KeyboardState());
            HoldAt(p2+Vector2.right*5,false);await Frames(4);
            Check(army.All(u=>u.waypoints.Count==1&&u.waypoints.Peek().formation.facing.x>.99f),"right with Shift");
            HoldAt(point,true);await Frames(2);
            HoldAt(point+Vector2.left*8,true);await Frames(2);
            await Tap(Key.Escape);
            HoldAt(point+Vector2.left*8,false);await Frames(3);
            Check(!c.Pointing&&s.phase==Phase.Running&&army.All(u=>u.waypoints.Count==1),"cancel");
            c.Team(1);c.OpenMine();c.Destination(s.layout.ore[4]);
            c.Team(2);c.OpenMine();c.Destination(s.layout.ore[6]);
            c.Team(3);c.Send(Vector2.zero,true);
            c.Team(4);c.Send(s.points[2].pos,true);
            c.Team(6);c.Send(s.points[1].pos,true);
            c.Team(5);c.Send(new Vector2(-3,6),false);
            c.SelectAll();
            c.Choose(Kind.Kite);
            Tick(s,930);
            Check(s.Refinery(4)!=null&&s.Refinery(6)!=null,"two forward bases "+s.MineCount());
            c.SelectAll();c.Pause();
            Check(c.CanSave&&c.SaveGame(),"write");
            var r=FieldRecord.Read(false);
            Check(r.plan.Wide&&r.plan.extraGroups==7&&r.commands.Count>=9&&r.commands.Exists(e=>e.order.direction==91),"persisted heading");
            var checksum=DuelLink.Signature(s);
            var saveCount=c.Selected;
            Check(c.LoadGame(),"resume");
            for(int i=0;c.Loading&&i<480;i++)await Awaitable.NextFrameAsync();
            Check(!c.Loading&&c.Battle.ticks==r.until&&DuelLink.Signature(c.Battle)==checksum&&c.Battle.MineCount()>=3
                &&c.Selected==saveCount&&c.TeamStatus(1).count==10,"world state after resume "+c.Selected+"/"+saveCount+" delta ticks "+(c.Battle.ticks-r.until));
            return $"PASS right-drag anchor, north and queued east, Shift edge, C, Escape, two outposts, save + resume {r.until} ticks / {r.commands.Count} commands / {c.Selected} selected.";
        }finally{
            c.Title();
            InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=routing;settings.backgroundBehavior=background;
            FieldRecord.EndTrial();
        }
    }
}
