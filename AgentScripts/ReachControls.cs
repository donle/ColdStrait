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
public static class ReachControls
{
    static void Check(bool ok,string message){if(!ok)throw new Exception("Reach controls: "+message);}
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
            var map=ReachTerrain.Shared;
            await Tap(Key.F7);
            Check(c.Ui.Planning,"F7");
            string original=c.Ui.ScenarioCode;
            Check(original.Length>12,"opening code");
            Check(c.Ui.ImportLanding("R41/113,78/-122,76/23624")&&c.Ui.ScenarioCode=="R41/113,78/-122,76/23624","restore mode");
            Check(!c.Ui.ImportLanding("R41/113,78/113,78/23624")&&c.Ui.ScenarioCode=="R41/113,78/-122,76/23624","reject overlapping bases");
            const string compareCode="R41/-22,84/-45,-94/2244";
            Check(c.Ui.ImportLanding(compareCode),"compare");
            await Frames(3);
            var survey=Object.FindAnyObjectByType<LandingChart>();
            var field=FieldLayout.For(BattlePlan.OpenField.WithLanding(map.hints[2],map.hints[7]));
            async Task Hover(Vector2 position){
                var px=survey.rectTransform.TransformPoint(survey.Pin(position));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=px});
                await Frames(3);
            }
            for(int i=0;i<23;i++){
                var at=i<20?field.ore[i]:field.Point(i-20);
                await Hover(at);
                string id=i<2?(i==0?"我方主矿":"对手主矿"):i<20?$"{i+1:00} 号":"中继塔";
                Check(survey.Comparison!=null&&survey.Comparison.StartsWith(id)&&survey.FriendlyRoute>0&&survey.RivalRoute>0,
                    "comparison "+i+" "+survey.Comparison);
                Check(c.Ui.ScenarioCode==compareCode,"hover changed landing");
                if(i==14)Check(survey.RivalRoute>survey.FriendlyRoute+60,"rich seam comparison");
            }
            await Hover(new Vector2(-169,-130));
            Check(survey.Comparison==null,"comparison left on empty land");
            async Task Switch(string label){
                var button=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(u=>u.name==label);
                var rt=(RectTransform)button.transform;
                await Click(rt.TransformPoint(rt.rect.center),MouseButton.Left);
            }
            const string edge="R41/-4,-109/-22,84/12832";
            const string end="R41/-4,-109/130,89/12832";
            Check(c.Ui.ImportLanding(edge),"rival filter");
            await Frames(3);
            await Switch("上一种重选策略");
            Check(c.Ui.ScenarioCode==edge&&survey.ShowingCandidates&&survey.Candidates==1,
                  "unique rival "+survey.Candidates+" "+c.Ui.ScenarioCode);
            await Tap(Key.Digit9);
            Check(c.Ui.ScenarioCode==end,"unique rival shortcut "+c.Ui.ScenarioCode);
            await Switch("保留我方基地");
            Check(c.Ui.ScenarioCode==end,"only one legal rival");
            await Switch("下一种重选策略");
            Check(c.Ui.ScenarioCode==end&&survey.ShowingCandidates&&survey.Candidates>10000,"return to all");
            await Switch("保留我方基地");
            Check(c.Ui.ScenarioCode.StartsWith("R41/-4,-109/")&&c.Ui.ScenarioCode.EndsWith("/12832")&&
                  c.Ui.ScenarioCode!=end,"locked rival button");
            Check(c.Ui.ImportLanding(original),"return to original");
            // The commander can remember a previous mixed or resource opening.
            Check(c.Ui.ImportLanding("R41/-22,84/-45,-94/2241"),"four fresh combined teams");
            await Tap(Key.Digit1);await Tap(Key.LeftShift,Key.Digit6);
            await Tap(Key.Escape);Check(!c.Ui.Planning,"Escape");
            await Tap(Key.F7);await Frames(6);
            var board=Object.FindAnyObjectByType<LandingChart>();
            Check(board!=null&&board.distance>200,"landing path "+board?.distance);
            Vector2 Pixel(Vector2 p)=>board.rectTransform.TransformPoint(board.Pin(p));
            Vector2 a=ReachTerrain.Position(map.Nearest(new Vector2(98,78)));
            Vector2 b=ReachTerrain.Position(map.Nearest(new Vector2(-32,-93)));
            await Click(Pixel(a),MouseButton.Left);
            await Click(Pixel(b),MouseButton.Right);
            await Tap(Key.Enter);await Frames(15);
            var s=c.Battle;
            Check(s.plan.FreeStart&&s.troops[0]==41&&c.TeamStatus(3).count==10,"formation / "+s.plan.sector);
            Check((s.layout.Base(0)-a).magnitude<1.7f&&(s.layout.Base(1)-b).magnitude<1.7f,
                "free placement "+a+"="+s.layout.Base(0)+" "+b+"="+s.layout.Base(1));
            Check((c.Centre-s.layout.Base(0)).magnitude<24,"spawn camera "+c.Centre);
            float error=0;
            void Sample(){
                for(int z=-135;z<135;z+=2)for(int x=-170;x<170;x+=2){
                    var p=new Vector2(x,z);if(!s.grid.Ground(p))continue;
                    error=Mathf.Max(error,(c.Ground(c.Project(p))-p).magnitude);
                }
            }
            Sample();
            var foundry=s.Closest(default,0,Kind.Foundry);
            await Click(c.Project(foundry.pos,1),MouseButton.Left);
            Check(c.Focus==foundry,"pick factory");
            await Tap(Key.LeftAlt,Key.R);
            Check(c.Aim==OrderAim.SiteRally,"site rally shortcut");
            var localFlag=ReachTerrain.Position(map.hints[2]);
            c.Destination(localFlag);
            Check(foundry.localFlag==localFlag&&s.armourFlag[0]==null,"independent flag");
            await Tap(Key.LeftAlt,Key.LeftShift,Key.R);
            Check(foundry.localFlag==null&&c.Aim==OrderAim.None,"clear local flag");
            await Tap(Key.LeftAlt,Key.R);c.Destination(localFlag);
            await Tap(Key.Digit1);await Tap(Key.LeftShift,Key.O);
            Check(c.Selected==10&&c.Aim==OrderAim.Outpost,"Shift O "+c.Selected+"/"+c.Aim);
            await Tap(Key.Tab);Check(c.Ui.MapOpen,"Tab");
            var radar=Object.FindObjectsByType<RadarChart>().First(r=>r.large&&!r.preview);
            Canvas.ForceUpdateCanvases();
            Vector2 Chart(Vector2 p)=>radar.rectTransform.TransformPoint(radar.At(p));
            for(int i=0;i<s.layout.ore.Length;i++){
                var vein=s.layout.ore[i];var px=Chart(vein);
                Check(radar.MineUnder(px)==i,"chart deposit "+i+" at "+px);
            }
            var pad=ReachTerrain.Position(map.hints[1]);
            Check(s.CampError(pad)==null,"candidate "+s.CampError(pad));
            radar.OnPointerDown(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=Chart(pad)});
            await Frames(3);
            Check(!c.Ui.MapOpen&&s.CampAt(pad)!=null&&s.outposts.Count==1,"dispatch");
            await Tap(Key.Digit2);await Tap(Key.O);
            c.Destination(s.layout.ore[15]);
            Check(s.expeditions[0,15]!=null,"15th index");
            await Tap(Key.Home);await Frames(45);Sample();
            Check(c.Zoom>132,"zoom "+c.Zoom);
            c.Pause();await Frames(3);
            var signature=DuelLink.Signature(s);
            Check(c.SaveGame(),"save");
            c.Title();await Frames(6);
            Check(c.LoadGame(),"restore");
            int limit=0;while(c.Loading&&++limit<180)await Frames(1);
            Check(c.Battle.plan.FreeStart&&c.Battle.phase==Phase.Running&&
                c.Battle.layout.Base(0)==s.layout.Base(0)&&c.Battle.layout.Base(1)==s.layout.Base(1)&&
                c.Battle.CampAt(pad)!=null&&c.Battle.expeditions[0,15]!=null,"restored plan and orders");
            Check(c.Battle.Find(foundry.id)?.localFlag==localFlag,"restored local flag");
            await Tap(Key.LeftShift,Key.Space);await Frames(47);
            Check((c.Centre-pad).magnitude<3&&c.Zoom<29,"focus outpost "+c.Centre+" "+c.Zoom);
            await Tap(Key.Space);await Frames(44);
            Check((c.Centre-a).magnitude<26,"reset to custom HQ");
            Check(error<.12f,"height projection "+error);
            return $"PASS F7 compare 23 approaches, locked home, unique rival, 9, 1 Shift+6 Esc, arbitrary pair {s.layout.Base(0)} & {s.layout.Base(1)}, Shift+O Tab, O, 20 veins, Alt R / Shift Alt R, Home, Shift Space, Space, four teams, save / restore {signature} projection {error:F4}";
        }finally{
            c.Title();InputSystem.RemoveDevice(kb);InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;FieldRecord.EndTrial();
        }
    }
}
