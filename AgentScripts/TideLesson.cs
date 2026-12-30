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
public static class TideLesson
{
    static void Check(bool ok,string message){if(!ok)throw new Exception("Tide lesson: "+message);}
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
            object Field(string n)=>typeof(CommandPanel).GetField(n,System.Reflection.BindingFlags.NonPublic|
                System.Reflection.BindingFlags.Instance).GetValue(c.Ui);
            async Task Hit(Component obj){
                var r=(RectTransform)obj.transform;
                Check(r.gameObject.activeInHierarchy,"hidden "+r.name);
                await Click(r.TransformPoint(r.rect.center),MouseButton.Left);
            }
            string Current()=>((TMPro.TMP_Text)Field("taskTitle")).text+" / "+((TMPro.TMP_Text)Field("taskAction")).text;
            async Task See(string words){
                float deadline=Time.realtimeSinceStartup+2;
                while(!Current().Contains(words)&&Time.realtimeSinceStartup<deadline)await Frames(2);
                Check(Current().Contains(words),words+" expected "+Current()+" / "+c.Battle.message);
            }
            Task Coach()=>Hit(GameObject.Find("Instruction").GetComponent<UnityEngine.UI.Image>());
            async Task<Vector2> Target(){
                await See("左击");
                Check(c.Ui.Recommendation.HasValue,"marker "+Current());
                var p=c.Ui.Recommendation.Value;
                await Frames(22);
                var xy=c.ProjectSea(p);
                Check(xy.x>25&&xy.x<Screen.width-25&&xy.y>50&&xy.y<Screen.height-50,"seat "+xy);
                if(c.Aim==OrderAim.Prospect){
                    var tip=(TMPro.TMP_Text)Field("issueText");
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=xy});
                    float end=Time.realtimeSinceStartup+1.5f;
                    do{await Frames(2);}while((!tip.isActiveAndEnabled||!tip.text.Contains("左击派舰"))&&Time.realtimeSinceStartup<end);
                    Check(tip.isActiveAndEnabled&&tip.text.Contains("左击派舰"),"wrong oil tip "+tip.text);
                    xy=c.ProjectSea(p);
                }
                await Click(xy,MouseButton.Left);return p;
            }
            await Tap(Key.F1);
            Check(c.Ui.Guide,"guide F1");
            await Hit((Component)Field("navyTab"));
            await Hit((Component)Field("drillKey"));await Frames(12);
            var s=c.Battle;
            Check(!c.Ui.Guide&&s.phase==Phase.Running&&s.plan.Oil&&c.Rate==.5f&&c.Training,"start drill");
            async Task Step(int seconds){
                for(int j=0;j<seconds*30&&s.phase==Phase.Running;j++)s.Tick(Skirmish.Step);
                await Frames(4);
            }
            var boat=s.Closest(default,0,Kind.Ferry);
            var cutter=s.Closest(default,0,Kind.Cutter);
            await See("抢占");await Coach();
            Check(c.Aim==OrderAim.Prospect&&c.Focus==cutter,"first cutter");
            var field=await Target();
            int first=s.Sea.Oil(field);
            Check(cutter.OilOrder==first||s.Platform(first,0)!=null,"first oil "+Current()+" / "+s.message);
            await See("点此生产燕鸥");await Coach();
            Check(s.queue.Count==1&&s.queue[0].kind==Kind.Cutter,"launch");
            c.Refund();
            Check(s.queue.Count==0,"cancel production");
            await See("点此生产燕鸥");await Coach();
            await Step(6);await See("抢占");await Coach();
            Check(c.Focus.kind==Kind.Cutter&&c.Focus!=cutter,"new cutter");
            var field2=await Target();
            Check(field2!=field,"duplicate tender");
            await See("建港");await Coach();
            Check(c.Focus==boat&&c.Aim==OrderAim.Charter,"ferry");
            var pier=await Target();
            Check(boat.HarbourOrder.Valid,"expedition "+s.message+" "+pier);
            int coast=boat.HarbourOrder.coast;
            Check(coast!=s.layout.docks[0].coast,"same bank");
            for(int j=0;j<12&&s.Count(Kind.Derrick,0)<2;j++)await Step(5);
            await See("点此生产箭鲨");await Coach();
            Check(s.queue.Count==1&&s.queue[0].kind==Kind.Torpedo,"guard");
            for(int j=0;j<18&&s.Count(Kind.Torpedo)==0;j++)await Step(4);
            await See("抢第三处油田");await Coach();
            Check(c.Focus.kind==Kind.Torpedo,"escort");
            var field3=await Target();
            Check(field3!=field2&&field3!=field,"third well");
            for(int j=0;j<24&&(s.Count(Kind.Shipyard)<2||s.Count(Kind.Derrick)<3);j++)await Step(4);
            await See("演练完成");
            Check(s.Count(Kind.Shipyard)==2&&boat.Load==0&&!s.Low()&&s.Count(Kind.Derrick)==3&&s.Count(Kind.Torpedo)==1&&s.score[0]>0,"practical outcome "+Current());
            await Coach();Check(!((Component)Field("coach")).gameObject.activeSelf&&!c.Ui.Recommendation.HasValue,"dismiss");
            var proof=$"PASS F1 navy drill: {first+1:00}+{s.Sea.Oil(field2)+1:00}+{s.Sea.Oil(field3)+1:00} wells, cancel and rebuild, expedition {pier} bank {coast}, cargo off, guard and power at {s.time:0.0}s, {s.score[0]}/{s.score[1]}";
            await Tap(Key.T);Check(c.Rate==1,"speed T");
            await Step(180);
            Check(s.phase==Phase.Victory&&s.result==EndReason.Petroleum&&s.score[0]>=s.plan.Target,"drill could not win "+s.phase+" "+s.score[0]+"/"+s.score[1]);
            proof+=$", {s.phase} at {s.time:F1}s {s.score[0]}/{s.score[1]}";
            c.Title();await Frames(3);
            var map=ReachTerrain.Tide;
            var plan=BattlePlan.OilFields.WithLanding(map.hints[1],map.hints[3]);
            c.Begin(plan);await Frames(5);
            Check(!((Component)Field("coach")).gameObject.activeSelf,"unexpected tutor regular");
            c.Title();await Frames(3);
            plan.difficulty=Challenge.Recruit;c.Begin(plan);await Frames(6);
            var sea=c.Battle;var ferry=sea.Closest(default,0,Kind.Ferry);
            c.Team(8);c.SelectKind(Kind.Ferry);c.HarbourMode();c.Destination(ReachTerrain.Position(map.hints[4]));
            Check(ferry.HarbourOrder.Valid,"independent port");
            await See("抢占");await Coach();
            Check(c.Aim==OrderAim.Prospect&&c.Focus.kind==Kind.Cutter,"other opener");
            await Frames(10);await Click(c.ProjectSea(c.Focus.pos),MouseButton.Right);
            Check(c.Aim==OrderAim.None&&ferry.HarbourOrder.Valid,"cancel without losing other orders");
            await Hit(GameObject.Find("Dismiss tutor").GetComponent<UnityEngine.UI.Image>());
            Check(!((Component)Field("coach")).gameObject.activeSelf&&!c.Ui.Recommendation.HasValue,"early exit");
            return proof+" T, regular hidden, custom landing, port first, cancel & dismiss";
        }finally{
            c.Title();InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;FieldRecord.EndTrial();
        }
    }
}
