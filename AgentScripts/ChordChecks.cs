using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Strait;
using Object=UnityEngine.Object;

// Play mode only. Queue a whole chord before the next frame to reproduce a
// quick key release during a frame stall. No device outside this test is driven.
public static class ChordChecks
{
    static async Task Frames(int count=2){
        for(int i=0;i<count;i++)await Awaitable.NextFrameAsync();
    }
    public static async Task<string> BothLayouts(){
        var game=Object.FindAnyObjectByType<BattleCommand>();
        if(!Application.isPlaying||game==null||game.Battle.phase!=Phase.Briefing)
            throw new InvalidOperationException("Start in Play mode on the main menu");
        bool current=game.ClassicKeys,stored=PlayerPrefs.HasKey("strait.keys");
        int old=PlayerPrefs.GetInt("strait.keys");
        try{
            string first=await Run();
            game.SwitchKeys();await Frames();
            string second=await Run();
            return (current?"Classic / WASD":"WASD / Classic")+" — "+first+" | "+second;
        }finally{
            if(current!=game.ClassicKeys)game.SwitchKeys();
            if(stored)PlayerPrefs.SetInt("strait.keys",old);else PlayerPrefs.DeleteKey("strait.keys");
        }
    }
    public static async Task<string> Run(){
        var game=Object.FindAnyObjectByType<BattleCommand>();
        if(!Application.isPlaying||game==null||game.Battle.phase!=Phase.Briefing)
            throw new InvalidOperationException("Start in Play mode on the main menu");
        var errors=new List<string>();int checks=0;
        void Check(bool ok,string name){checks++;if(!ok)errors.Add(name);}
        var local=InputSystem.settings;
        var routing=local.editorInputBehaviorInPlayMode;
        var background=local.backgroundBehavior;
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var pad=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(pad,new KeyboardState(keys));
        async Task Strike(Key action,params Key[] mods){
            if(mods.Length!=0)Keys(mods);
            Keys(mods.Concat(new[]{action}).ToArray());
            Keys();
            await Frames();
        }
        void Point(Vector2 p,bool right){
            var state=new MouseState{position=p};
            InputSystem.QueueStateEvent(mouse,state.WithButton(right?MouseButton.Right:MouseButton.Left));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=p});
        }
        async Task Click(Vector2 p,bool right,params Key[] mods){
            if(mods.Length!=0)Keys(mods);
            Point(p,right);
            Keys();
            await Frames();
        }
        FieldRecord.BeginTrial();
        try{
            game.Begin(new BattlePlan(Operation.Control,Sector.Glacier,Challenge.Regular,extraGroups:2));
            await Frames(8);
            var s=game.Battle;
            int Moving()=>s.units.Count(u=>u.alive&&u.side==s.player&&!u.building&&u.weapon&&u.directed);
            game.SelectAll();game.Hold();
            game.RallyMode();game.Destination(new Vector2(3,4));
            await Strike(Key.Digit1);
            Check(game.Selected==10,"recall 1, got "+game.Selected);
            await Strike(Key.Digit4,Key.LeftCtrl);
            Check(game.TeamStatus(3).count==10,"Ctrl + 4");
            await Strike(Key.Digit2);
            await Strike(Key.Digit4,Key.LeftShift);
            Check(game.TeamStatus(3).count==20,"Shift + 4");
            await Strike(Key.Digit4,Key.LeftCtrl,Key.LeftShift);
            Check(game.TeamStatus(3).count==10,"Ctrl + Shift + 4");
            await Strike(Key.Digit4);
            await Strike(Key.J);
            Check(Moving()==10,"J moved "+Moving()+" of 10");
            await Strike(Key.J,Key.LeftCtrl);
            Check(Moving()==30,"Ctrl + J moved "+Moving()+" of 30");
            game.SelectAll();game.Hold();game.Team(0);
            await Strike(Key.J,Key.LeftMeta);
            Check(Moving()==30,"Command + J moved "+Moving()+" of 30");
            game.SelectAll();game.Hold();
            await Strike(Key.Y,Key.LeftShift);
            Check(!s.rally.HasValue&&!game.PlacingFlag,"Shift + Y");
            game.CancelPlace();
            game.RallyMode();game.Destination(new Vector2(3,4));
            var site=s.Closest(default,s.player,Kind.Foundry);
            await Click(game.Project(site.pos,1),false);
            Check(game.ProducerSelected&&game.Focus==site,"select factory "+game.Focus?.kind+" at "+game.Cursor+"/"+game.Project(site.pos,1));
            game.RallyMode(true);game.Destination(new Vector2(3,-5));
            Check(s.armourFlag[s.player].HasValue,"factory flag");
            await Strike(Key.R,Key.RightShift);
            Check(!game.PlacingFlag&&!s.armourFlag[s.player].HasValue&&s.rally.HasValue,"Shift + R");
            game.CancelPlace();
            game.Team(0);
            game.Send(new Vector2(5,10),false);
            var unit=game.Focus;
            await Click(new Vector2(Screen.width*.57f,Screen.height*.59f),true,Key.LeftShift);
            Check(unit.waypoints.Count==1,"Shift + right click");
            game.SelectAll();game.Hold();
            var tank=s.units.First(u=>u.alive&&u.side==s.player&&u.kind==Kind.Lancer);
            game.Team(1);
            await Click(game.Project(tank.pos,.9f),false,Key.LeftCtrl);
            Check(game.Selected>1&&s.units.All(u=>!u.selected||u.kind==Kind.Lancer),"Ctrl + click selected "+game.Selected);
            var other=s.units.First(u=>u.alive&&u.side==s.player&&u.kind==Kind.Kite);
            await Click(game.Project(other.pos,.9f),false,Key.LeftShift);
            Check(tank.selected&&other.selected,"Shift + click");
            game.Team(0);game.Hold();
            unit=game.Focus;
            Vector2 West()=>new Vector2(Screen.width*.54f,Screen.height*.64f);
            Vector2 East()=>new Vector2(Screen.width*.69f,Screen.height*.39f);
            await Strike(game.ClassicKeys?Key.P:Key.L);
            Check(game.Aim==OrderAim.Patrol,"patrol key");
            Keys(Key.LeftShift);Point(West(),false);
            await Frames();
            Check(game.Aim==OrderAim.Patrol&&unit.patrol?.Count==2,"patrol chain started");
            Point(East(),false);Keys();
            await Frames();
            Check(game.Aim==OrderAim.None&&unit.patrol?.Count==3&&unit.Patrolling,"final queued patrol before Shift release");
            game.Hold();
            await Click(West(),true);
            Check(unit.directed&&!unit.advance&&unit.waypoints.Count==0,"plain move");
            await Strike(game.ClassicKeys?Key.A:Key.G);
            await Click(East(),false,Key.RightShift);
            Check(game.Aim==OrderAim.None&&unit.waypoints.Count==1&&unit.waypoints.Peek().fight,"queued attack");
            // A modifier pressed after J must not change a selection-only order.
            game.SelectAll();game.Hold();game.Team(0);
            Keys(Key.J);Keys();Keys(Key.RightCtrl);
            await Frames();
            Check(Moving()==10,"late modifier changed J");
            Keys();await Frames();
            await Strike(Key.Digit0,Key.RightMeta);
            Check(game.TeamStatus(9).count==10,"Command + 0");
            await Strike(Key.Digit7,Key.LeftAlt);
            Check(game.TeamStatus(9).count==0&&game.TeamStatus(0).count==0&&game.TeamStatus(6).count==10,"Alt detach");
            await Strike(Key.Digit2);
            await Strike(Key.Digit7,Key.LeftAlt,Key.RightShift);
            Check(game.TeamStatus(1).count==0&&game.TeamStatus(6).count==20,"Alt + Shift transfer");
            await Strike(Key.Digit7);
            Check(game.Selected==20,"recall transferred group");
            await Strike(Key.Digit3);
            await Strike(game.ClassicKeys?Key.H:Key.N);
            Check(s.units.Count(u=>u.selected&&u.holding)==10,"hold");
            await Strike(game.ClassicKeys?Key.S:Key.X);
            Check(s.units.All(u=>!u.selected||!u.holding&&!u.directed),"stop");
        }finally{
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(pad);
            local.editorInputBehaviorInPlayMode=routing;local.backgroundBehavior=background;
            game.Title();FieldRecord.EndTrial();
        }
        if(errors.Count>0)throw new Exception(errors.Count+"/"+checks+" failed: "+string.Join(", ",errors));
        return "PASS "+checks+" rapid chords and point orders, both Ctrl and Command";
    }
}
