// Standalone preview harness. Only copy to Assets/Scripts for a disposable QA build.
// Include EstuaryReview.cs, PanelChecks.cs and HudAudit.cs with this file.
// -straitAtlas captures a cross-section of the shipping UI at a specified screen size.
// -straitEstuaryReel with -straitReel records an estuary operation.
// Never add to the release. Peer check exclusively listens on the loopback interface.
// -straitReel records the real game camera and audio mix using fixed capture timing.
// Add -straitOrders to -straitReel for a 32 second, real Input System walkthrough.
// -straitPeer <uniqueName> [-straitHost] starts one end of a local, two-process test.
#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.InputSystem.LowLevel;
using static Strait.Palette;

namespace Strait
{
    // Only in the demonstration player. An in-game input legend for the separate
    // hands-on tutorial recording. No panel or simulated devices ship with the game.
    public sealed partial class CommandPanel
    {
        RectTransform keyPanel;
        TMPro.TextMeshProUGUI keyName,keyAction,keyDetail;
        RawImage finger;
        Texture2D pointerImage;
        float legendStart;
        public void CaptionKeys(string key,string action,string detail){
            if(!keyPanel){
                keyPanel=Box(safe,"Input legend",-465,-167,440,82,1,0);
                Film(keyPanel,Palette.Dark.Opacity(.972f),false,13);
                Plate(keyPanel,0,12,3,58,Palette.Gold);
                PanelFace(keyPanel,15,15,123,52,Palette.Gold).cut=6;
                keyName=Text(keyPanel,"",16,13,121,54,23,Palette.Dark,Centred,true);
                keyAction=Text(keyPanel,"",156,8,264,33,21,Palette.Paper,TMPro.TextAlignmentOptions.MidlineLeft,true);
                keyDetail=Text(keyPanel,"",156,41,264,32,16,Palette.Aqua);
                Limit(keyName,17);Limit(keyAction,17);Limit(keyDetail,13);
                keyPanel.SetAsLastSibling();
            }
            keyName.text=key;keyAction.text=action;keyDetail.text=detail;
            legendStart=Time.unscaledTime;
        }
        public void Finger(Vector2 screen,string icon){
            if(!finger){
                pointerImage=Resources.Load<Texture2D>("Front/Orders/Pointer");
                finger=Photo(safe,0,0,29,29,pointerImage);
            }
            finger.texture=icon=="Pointer"?pointerImage:Resources.Load<Texture2D>("Front/Orders/"+icon);
            finger.rectTransform.pivot=icon=="Pointer"?new Vector2(.06f,.94f):new Vector2(.5f,.5f);
            finger.rectTransform.position=screen;
            if(keyPanel)keyPanel.anchoredPosition=new Vector2(-465+31*(1-Mathf.SmoothStep(0,1,(Time.unscaledTime-legendStart)*6)),167);
        }
        public int Lesson=>drilling?step:-1;
    }
    public sealed partial class ReleaseCheck : MonoBehaviour
    {
        static string[] Args=>Environment.GetCommandLineArgs();
        static bool Has(string key)=>Array.IndexOf(Args,key)>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){
            if(!Has("-straitReel")&&!Has("-straitPeer")&&!Has("-straitAtlas"))return;
            Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            if(Mouse.current!=null)InputSystem.DisableDevice(Mouse.current);
            if(Keyboard.current!=null)InputSystem.DisableDevice(Keyboard.current);
            new GameObject("Whiteout preview").AddComponent<ReleaseCheck>();
        }
        string folder,prefix;
        BattleCommand c;
        IEnumerator Start(){
            folder=Path.GetDirectoryName(Application.consoleLogPath);
            prefix=Path.GetFileNameWithoutExtension(Application.consoleLogPath);
            c=FindAnyObjectByType<BattleCommand>();
            bool pair=Has("-straitPeer");
            AudioListener.volume=0;
            c.Video.Set(pair||Has("-straitAuto")?0:2,false);
            yield return null;yield return null;
            if(pair)yield return LinkTrial();
#if REACH_REVIEW
            else if(Has("-straitAtlas")&&Has("-straitReach"))yield return ReachAtlas();
#endif
            else if(Has("-straitAtlas"))yield return Atlas();
            else yield return Record();
        }
        void Fail(string note){Debug.LogError("REVIEW "+note);Application.Quit(3);}
        IEnumerator LinkTrial(){
            bool host=Has("-straitHost");
            string room=Args[Array.IndexOf(Args,"-straitPeer")+1];
            if(!System.Text.RegularExpressions.Regex.IsMatch(room,@"^[A-Za-z0-9_-]{4,40}$")){Fail("name");yield break;}
            string invite=Path.Combine(folder,"check-"+room+".tmp");
            float start=Time.realtimeSinceStartup;
            var link=c.Link;
            if(host){
                var plan=new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,7);
#if REACH_REVIEW
                if(Has("-straitReach"))plan=ReachVersus();
#endif
                link.Listen(plan,"127.0.0.1");
                if(!link.Busy){Fail(link.Problem);yield break;}
                using(var f=new FileStream(invite,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var w=new StreamWriter(f))w.Write(link.Code);
            }else{
                while(!File.Exists(invite)&&Time.realtimeSinceStartup-start<15)yield return null;
                if(!File.Exists(invite)){Fail("lobby timeout");yield break;}
                yield return null;
                link.Join("127.0.0.1",int.Parse(File.ReadAllText(invite)));
            }
            while(link.Busy&&!link.Playing&&Time.realtimeSinceStartup-start<32)yield return null;
            if(host)File.Delete(invite);
            if(!link.Playing){Fail("join "+link.Problem);yield break;}
#if REACH_REVIEW
            if(Has("-straitReach")){yield return ReachTrial(host);yield break;}
#endif
            var b=c.Battle;int side=b.player;
            if(side!=(host?0:1)||b.troops[side]!=81||c.TeamStatus(7).count!=10||b.headquarters[1-side].visible){
                Fail("side, group or fog");yield break;
            }
            Debug.Log($"PEER connected side={side} {b.plan.sector} groups={b.plan.extraGroups+1} time={b.time} camera={c.Centre}, {c.Bearing}, {c.Zoom}");
            int dir=side==0?-1:1;
            c.SelectAll();c.Choose(Kind.Lancer);
            c.RallyMode();c.Destination(new Vector2(55,9)*dir);
            c.Team(4);c.OpenMine();c.Destination(b.layout.ore[2+side]);
            c.Team(3);c.DemoFront(new Vector2(52,-21)*dir,(ushort)(side==0?91:271));
            c.Team(0);c.Hold();
            c.Team(1);c.PatrolMode();c.Destination(new Vector2(18,1)*dir);
            bool gathered=false,orders=false,paused=false,resumed=false,check=false,leave=false;
            while(b.phase==Phase.Running&&Time.realtimeSinceStartup-start<70){
                if(!link.Playing){Fail("lost partner "+link.Problem);yield break;}
                if(!gathered&&b.ticks>=4&&b.rally.HasValue){
                    c.Team(2);c.Regroup();c.SelectAll();gathered=true;
                }
                if(b.ticks>=14&&!orders){
                    int hold=b.units.FindAll(u=>u.side==side&&u.holding).Count;
                    int patrol=b.units.FindAll(u=>u.side==side&&u.Patrolling).Count;
                    int move=b.units.FindAll(u=>u.side==side&&u.directed&&!u.Patrolling&&u.weapon&&!u.building&&!u.holding).Count;
                    Debug.Log($"PEER orders side={side} flag={b.rally} hold={hold} patrol={patrol} regroup={move}");
                    if(!gathered||!b.rally.HasValue||hold!=10||patrol<9||move<8){Fail("initial command state");yield break;}
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,prefix+"-start.png"));
                    for(int j=0;j<3;j++){c.Team(j);c.Send(b.points[j].pos,true);}
                    c.SelectAll();c.SupportMode(Support.Sweep);c.CallSupport(default);
                    c.LookAt(default);orders=true;
                }
                if(b.ticks>110&&!paused){c.Pause();paused=c.OnlineMenu;}
                if(b.ticks>160&&!resumed){c.Pause();resumed=!c.OnlineMenu&&b.phase==Phase.Running;}
                if(b.ticks>=645&&!check){
                    check=true;
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,prefix+"-battle.png"));
                    Debug.Log($"PEER fighting tick={b.ticks} built={b.completed} kills={b.kills} lost={b.losses} menu={paused}/{resumed}");
                }
                if(b.ticks>=1200&&!host&&!leave){c.Withdraw();leave=true;}
                yield return null;
            }
            var plant=b.Refinery(2+side);
            Debug.Log($"PEER expansion side={side} plant={plant?.pos} crews={b.Staffed(2+side)} cash={b.RecentCargo(2+side)}");
            if(!check||!paused||!resumed||b.completed!=1||b.kills+b.losses==0||plant==null||plant.constructing||
                b.phase!=(host?Phase.Victory:Phase.Defeat)||b.result!=EndReason.Surrender){
                Fail($"final phase={b.phase} reason={b.result} built={b.completed}");yield break;
            }
            Debug.Log($"PEER PASS tick={b.ticks} signature={DuelLink.Signature(b)} outcome={b.phase} {b.result} K={b.kills} L={b.losses}");
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,prefix+"-end.png"));
            yield return new WaitForSecondsRealtime(.38f);
            Application.Quit();
        }

        void Show(int n){
            c.Title();
            string label=new[]{"快速开战","自定义对战","双人对战","剧情战役","军械库","设置"}[n];
            var t=GameObject.Find(label)?.GetComponentInParent<UnityEngine.EventSystems.EventTrigger>();
            if(t!=null){
                var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                t.OnPointerEnter(e);
                if(n!=0)t.OnPointerClick(e);
            }else Debug.LogWarning("REVIEW missing control "+label);
        }
        void Sequence(int frame,int fps){
            bool Cue(float t)=>frame==Mathf.RoundToInt(t*fps);
            if(Cue(1.15f))c.Ui.Navigate(1);
            if(Cue(1.68f))c.Ui.ConfirmKey();
            if(Cue(2.34f))c.Ui.Navigate(1);
            if(Cue(2.83f))c.Ui.Adjust(1);
            if(Cue(3.33f))GameObject.Find("增加初始部队").GetComponent<Button>().onClick.Invoke();
            if(Cue(4.33f))c.Ui.ConfirmKey();
            if(Cue(5.1f))c.SelectAll();
            if(Cue(6.2f))c.Ui.ToggleWheel(true);
            if(Cue(7.6f)){c.Ui.ToggleWheel();c.FormationNext();}
            if(Cue(7.77f)){c.RallyMode();c.Destination(new Vector2(-6,-4));}
            for(int j=0;j<3;j++)if(Cue(8+j*.51f)){
                c.Team(j);
                c.Send(c.Battle.points[j].pos,true);
            }
            if(Cue(9.48f)){c.SelectAll();c.LookAt(new Vector2(-7,-4));}
            if(Cue(10.12f)){c.Ui.Tab(true);c.Choose(Kind.Lancer);}
            if(Cue(10.77f))c.Choose(Kind.Kite);
            if(Cue(11.2f))c.Choose(Kind.Rifle);
            if(Cue(12.04f)){c.Ui.Fold();c.SupportMode(Support.Sweep);c.CallSupport(default);}
            if(Cue(12.62f))c.LookAt(default);
            if(Cue(13.12f))c.Ui.ToggleMap();
            if(Cue(14.64f))c.Ui.ToggleMap();
            if(Cue(15.1f)){c.MoveLens(-7f);c.LookAt(new Vector2(2,1));}
            if(Cue(17.5f))c.Overview();
            if(Cue(19.6f))Show(3);
            if(Cue(21.7f)){
                c.Begin(new BattlePlan(Operation.Lifeline,Sector.Harbour,Challenge.Regular));
                var fx=c.Battle.fx;c.Battle.fx=null;
                for(int j=0;j<2250;j++)c.Battle.Tick(Skirmish.Step);
                c.Battle.fx=fx;c.LocateShip();
            }
            if(Cue(23.5f))c.MoveLens(-4);
            if(Cue(25.48f))Show(4);
            if(Cue(26.1f))c.TryPose(RiflePreview.Fire);
            if(Cue(28.2f))c.CompareRival();
            if(Cue(29.1f))c.TryPose(RiflePreview.Walk);
            if(Cue(30.28f)){c.Review(Kind.Rifle);c.TryPose(RiflePreview.Walk);}
            if(Cue(31.3f))c.TryPose(RiflePreview.Fire);
            if(Cue(32.88f)){
                c.Begin(new BattlePlan(Operation.Control,Sector.Harbour,Challenge.Veteran,false,2));
                c.SelectAll();c.FormationNext();c.Send(new Vector2(5,1),true);
                c.LookAt(new Vector2(-10,-6));c.Speed();
            }
            if(Cue(34.24f)){c.LookAt(default);c.SupportMode(Support.Sweep);c.CallSupport(default);}
            if(Cue(35.88f)){c.Speed();c.MoveLens(-8.5f);}
            if(Cue(37.3f))c.MoveLens(-4.4f);
            if(Cue(39.3f))c.Speed();
            if(Cue(40.1f))c.MoveLens(13f);
            if(Cue(42.5f))c.Overview();
            if(Cue(44.3f))Show(0);
        }
        Keyboard pad;
        Mouse mouse;
        void Teach(int frame,int fps){
            if(pad==null){
                pad=InputSystem.AddDevice<Keyboard>();
                mouse=InputSystem.AddDevice<Mouse>();
            }
            bool Cue(float t)=>frame==Mathf.RoundToInt(t*fps);
            void Label(string shortcut,string what,string note)=>c.Ui.CaptionKeys(shortcut,what,note);
            void Press(float t,Key key,Key modifier=Key.None){
                if(modifier!=Key.None&&Cue(t-.10f))InputSystem.QueueStateEvent(pad,new KeyboardState(modifier));
                if(Cue(t))InputSystem.QueueStateEvent(pad,modifier==Key.None?new KeyboardState(key):new KeyboardState(modifier,key));
                if(Cue(t+.19f))InputSystem.QueueStateEvent(pad,modifier==Key.None?new KeyboardState():new KeyboardState(modifier));
                if(modifier!=Key.None&&Cue(t+.31f))InputSystem.QueueStateEvent(pad,new KeyboardState());
            }
            float time=frame/(float)fps;
            var p=new Vector2(244,988);
            void Goto(float at,float duration,float x,float y){
                p=Vector2.Lerp(p,new Vector2(x,y),Mathf.SmoothStep(0,1,(time-at)/duration));
            }
            Goto(.8f,.5f,794,247);Goto(1.68f,.55f,1270,143);
            Goto(2.65f,.81f,838,507);Goto(5.7f,.64f,831,974);
            Goto(6.65f,1.18f,1217,569);Goto(11.93f,1.03f,1620,253);
            Goto(14.36f,.8f,809,594);Goto(17.64f,1.16f,1415,575);
            Goto(19.92f,.66f,1144,481);Goto(21.08f,.8f,1212,727);
            Goto(22.65f,.58f,1342,727);Goto(24.12f,.77f,1130,512);
            Goto(25.15f,1f,1392,590);Goto(28.64f,.95f,320,340);
            var pos=new Vector2(p.x/1920*Screen.width,(1-p.y/1080)*Screen.height);
            bool Click(float t)=>time>=t&&time<t+.125f;
            var state=new MouseState{position=pos}.WithButton(MouseButton.Left,
                Click(1.4f)||Click(2.37f)||Click(8.15f)||Click(13.5f)||Click(19.15f)||Click(23.81f));
            InputSystem.QueueStateEvent(mouse,state);
            Press(.48f,Key.F1);
            if(Cue(2.88f))Label("1","召回第一队","双按数字可将镜头对准编队");
            Press(3.41f,Key.Digit1);
            if(Cue(4.48f))Label("Ctrl + 4","另存第四队","Mac 也可以使用 ⌘ + 4");
            Press(5.02f,Key.Digit4,Key.LeftCtrl);
            if(Cue(6.54f))Label("Y","指定增援集结点","左击地面，为新兵和战车插旗");
            Press(6.91f,Key.Y);
            if(Cue(8.9f))Label("4  >  J","召回第四队并集合","让场上已部署的部队前往旗点");
            Press(9.17f,Key.Digit4);Press(9.99f,Key.J);
            bool standard=c.ClassicKeys;
            if(Cue(11.04f))Label(standard?"2  >  P":"2  >  L","第二队巡逻","选定终点，部队会沿途往返");
            Press(11.23f,Key.Digit2);Press(11.88f,standard?Key.P:Key.L);
            if(Cue(14.28f))Label(standard?"3  >  H":"3  >  N","第三队坚守基地","原地还击，保持阵地");
            Press(14.53f,Key.Digit3);Press(15.25f,standard?Key.H:Key.N);
            if(Cue(16.64f))Label(standard?"4  >  A":"4  >  G","第四队突击中线","左击 A 塔附近，沿途迎敌");
            Press(16.91f,Key.Digit4);Press(17.55f,standard?Key.A:Key.G);
            if(Cue(19.93f))Label("T","恢复常速","演练完成，继续争夺三塔");
            Press(20.27f,Key.T);
            if(Cue(21.17f)){
                Debug.Log($"REVIEW lesson={c.Ui.Lesson} group4={c.TeamStatus(3).count} held={c.Battle.units.FindAll(u=>u.holding).Count} patrol={c.Battle.units.FindAll(u=>u.Patrolling).Count} flag={c.Battle.rally}");
                Label("3  >  R","从指令盘出发","在目的地按 R，左击巡逻扇区");
            }
            Press(21.42f,Key.Digit3);
            Press(22.12f,Key.R);
            if(Cue(25.75f))Label(standard?"F2":"F","全选作战部队","也可按 F，矿车继续采矿");
            Press(26.06f,standard?Key.F2:Key.F);
            if(Cue(27.58f))Label("Ctrl + J","全军集合","若设置了分路旗点，各自归队");
            Press(27.97f,Key.J,Key.LeftCtrl);
            if(Cue(29.8f))Label("F1","指挥手册   /   编队演练","在主菜单按 F1，试试自己指挥");
            string icon=c.Aim switch{
                OrderAim.Patrol=>"Patrol",OrderAim.Attack=>"March",
                OrderAim.AllRally=>"Rally",_=>"Pointer"
            };
            c.Ui.Finger(pos,icon);
        }
        IEnumerator Record(){
            bool lesson=Has("-straitOrders");
            bool delta=Has("-straitEstuaryReel");
            int fps=Has("-straitDraft")?15:60;
            Application.logMessageReceived+=(text,_,type)=>{if(type==LogType.Exception)Application.Quit(2);};
            string path=Path.Combine(folder,prefix+"-Frames");
            Directory.CreateDirectory(path);
            Time.captureFramerate=fps;
            var endFrame=new WaitForEndOfFrame();
            var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var config=AudioSettings.GetConfiguration();
            int channels=config.speakerMode.ChannelCount();
            Debug.Log($"REVIEW {Screen.width}x{Screen.height} fps={fps} sound={config.sampleRate} channels={channels}");
            using(var raw=new FileStream(Path.Combine(path,"stereo.f32"),FileMode.CreateNew,FileAccess.Write)){
                AudioRenderer.Start();
                AudioListener.volume=c.Muted?0:1;
                try{
                    int duration=delta?EstuarySeconds:lesson?32:46;
#if REACH_REVIEW
                    bool tidal=Has("-straitReach");
                    if(tidal)duration=ReachSeconds;
#endif
                    for(int frame=-fps;frame<fps*duration;frame++){
#if REACH_REVIEW
                        if(tidal)Tides(frame,fps);
                        else
#endif
                        if(delta)River(frame,fps);else if(lesson)Teach(frame,fps);else Sequence(frame,fps);
                        yield return endFrame;
                        int samples=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                        using(var block=new NativeArray<float>(samples,Allocator.Temp)){
                            AudioRenderer.Render(block);
                            if(frame>=0&&samples>0){
                                var bytes=new byte[4*samples];Buffer.BlockCopy(block.ToArray(),0,bytes,0,bytes.Length);
                                raw.Write(bytes,0,bytes.Length);
                            }
                        }
                        if(frame<0)continue;
                        if(frame%fps==0)Debug.Log($"REVIEW t={frame/fps} mode={c.Plan.mode} phase={c.Battle.phase} archive={c.Gallery} tick={c.Battle.ticks} selected={c.Selected} shots={c.Battle.shots.Count}");
                        if(fps==15&&frame%5!=0)continue;
                        screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0,false);
                        File.WriteAllBytes(Path.Combine(path,frame.ToString("00000")+".jpg"),screen.EncodeToJPG(95));
                    }
                }finally{AudioListener.volume=0;AudioRenderer.Stop();Time.captureFramerate=0;Destroy(screen);}
            }
            Debug.Log("REVIEW done");Application.Quit();
        }
    }
}
#endif
