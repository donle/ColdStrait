using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Strait;
using Object=UnityEngine.Object;
public static class EstuaryChecks
{
    static void Check(bool state,string name){if(!state)throw new Exception("River delta: "+name);}
    static void Tick(Skirmish s,int n){for(int i=0;i<n;i++)s.Tick(Skirmish.Step);}
    public static string Terrain(){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true)){phase=Phase.Running};
        var g=s.grid;
        var u=s.Spawn(Kind.Rifle,0,new Vector2(-65,48));
        Check(g.High(u.pos)&&s.Vision(u)==u.sight+4,"hill vision");
        Check(!g.High(Vector2.zero)&&DeltaTerrain.Height(new Vector2(-4,49))==2.21f,"summit");
        Check(!DeltaTerrain.Level(new Vector2(-52,48),3.5f),"slope foundations");
        foreach(int sign in new[]{1,-1})foreach(int lane in new[]{0,1,-1}){
            var at=new Vector2(DeltaTerrain.Pier(sign,lane),DeltaTerrain.Lane(lane));
            Check(g.Material(at)==Surface.Bridge&&DeltaTerrain.Height(at)==0,"deck");
        }
        var a=new Vector2(-18,11);var b=new Vector2(-18,24);
        Check(g.Free(a)&&g.Free(b)&&!g.Direct(a,b),"ridge occludes "+g.Free(a)+g.Free(b));
        var sentry=s.Spawn(Kind.Sentry,0,a);var enemy=s.Spawn(Kind.Lancer,1,b);
        enemy.Hold();s.Refresh();s.Reveal();
        Check(enemy.spotted,"observation");
        Tick(s,45);
        Check(!sentry.engaged&&!enemy.engaged&&enemy.hp==enemy.spec.hp,"direct fire");
        var gun=s.Spawn(Kind.Volley,0,a+Vector2.left*4);gun.Hold();
        s.Reveal();Tick(s,68);
        Check(enemy.hp<enemy.spec.hp,"indirect fire");
        Vector2 p=new(-67,-17);
        Check(g.Material(p)==Surface.Marsh&&g.Speed(p,true)>g.Speed(p,false),"wetland");
        var infantry=s.Spawn(Kind.Rifle,0,p);
        var bullet=s.Spawn(Kind.Rifle,1,p+Vector2.up*4);
        infantry.Hold();bullet.Hold();s.Reveal();Tick(s,24);
        Check(infantry.hp==infantry.spec.hp-8,"20% direct damage reduction / "+infantry.hp);
        return "PASS paired elevated terraces, foundations, six decks, direct fire occlusion, arcing fire, infantry cover";
    }

    static async Task Frames(int n){for(int i=0;i<n;i++)await Awaitable.NextFrameAsync();}
    public static async Task<string> Controls(){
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
            float error=0;
            void Camera(){
                for(int z=24;z<70;z++)for(int x=-92;x<22;x++){
                    var p=new Vector2(x,z);
                    error=Mathf.Max(error,Vector2.Distance(c.Ground(c.Project(p)),p));
                }
            }
            Camera();Check(error<.08f,"height projection "+error);
            await Tap(Key.Digit1);await Tap(Key.O);
            Check(c.Selected==10&&c.Aim==OrderAim.Expansion,"O command "+c.Aim);
            await Tap(Key.Tab);Check(c.Ui.MapOpen,"map layer");
            var map=Object.FindObjectsByType<RadarChart>().First(l=>l.large&&!l.preview);
            Canvas.ForceUpdateCanvases();
            Vector2 ore=map.rectTransform.TransformPoint(map.At(s.layout.ore[4]));
            Check(map.MineUnder(ore)==4,"map coordinate "+map.MineUnder(ore));
            map.OnPointerDown(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=ore});
            await Frames(4);
            Check(!c.Ui.MapOpen&&s.expeditions[0,4]!=null,"map dispatch");
            await Tap(Key.F5);await Frames(20);
            Check((c.Centre-s.layout.ore[0]).magnitude<34,"mine cycle "+c.Centre);
            c.OpenMine();c.Destination(s.layout.ore[4]);
            Check(s.expeditions[0,4]==null,"cancel");
            await Tap(Key.Home);await Frames(44);
            Camera();Check(error<.08f&&c.Zoom>60,"map overview "+error+"/"+c.Zoom);
            await Tap(Key.Space);await Frames(30);
            var truck=s.units.Find(u=>u.side==0&&u.kind==Kind.Mule);
            void Click(Vector2 at,MouseButton button){
                InputSystem.QueueStateEvent(mouse,new MouseState{position=at}.WithButton(button));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=at});
            }
            Click(c.Project(truck.pos,1),MouseButton.Left);await Frames(3);
            Check(c.Focus==truck,"truck selection "+c.Focus?.kind);
            Click(c.Project(s.layout.ore[6]),MouseButton.Right);await Frames(3);
            Check(truck.deposit==6,"truck assignment "+truck.deposit);
            c.Battle.funds[0]=50000;
            var site=s.units.Find(u=>u.side==0&&u.kind==Kind.Foundry);
            Click(c.Project(site.pos,1),MouseButton.Left);await Frames(4);
            Check(c.Focus==site,"factory click");
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.LeftShift));await Frames(2);
            c.Choose(Kind.Lancer);await Frames(2);InputSystem.QueueStateEvent(kb,new KeyboardState());
            Check(s.queue.Count==5&&s.queue[0].preference==site.id,"shift order "+s.queue.Count);
            for(int j=0;j<24;j++)s.Order(Kind.Rifle);
            c.Ui.Tab(true);await Frames(7);
            Check(s.queue.Count>20,"queue");c.Ui.Fold();
            c.SelectAll();c.FrameSelection();c.MoveMode();await Frames(5);
            return $"PASS 40-unit quick start, O, Tab dispatch, F5, Home, F2, worker route, factory pin, Shift batch, 29 orders. Max tilt error {error:F4}.";
        }finally{
            c.Title();
            InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=routing;settings.backgroundBehavior=background;
            FieldRecord.EndTrial();
        }
    }
}
