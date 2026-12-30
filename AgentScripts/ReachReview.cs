// Native screenshots for a disposable QA build. Requires ReleaseCheck,
// EstuaryReview, PanelChecks and HudAudit. Never include in the release.
#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Strait
{
    public sealed partial class CommandPanel
    {
        internal Vector2 PinPixel(Vector2 p)=>plotter.rectTransform.TransformPoint(plotter.Pin(p));
        internal void ReachLegend(){
            if(!keyPanel)return;
            if(Planning||s.phase==Phase.Briefing){
                keyPanel.localScale=Vector3.one*.86f;
                keyPanel.anchoredPosition=Planning?new Vector2(-1030,205):new Vector2(-504,131);
            }
        }
        internal void PreviewDrop(BattlePlan plan){PlotLanding(plan);}
        internal void ModeStep(int delta){SelectRule(delta);}
        internal void RivalFilter(int delta){Pairing(delta);}
        internal void ChangeForce(int delta){AdjustForce(delta);}
        internal void Marker(int side,int id)=>ChooseDrop(side,id);
        internal void ShowLandingLots(bool on){showDropArea=on;RefreshPlotOverlay();}
        internal void HoverLanding(Vector2 p){
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=p};
            plotter.OnPointerMove(e);
        }
    }
    public sealed partial class ReleaseCheck
    {
        // Two separate players use the real TCP handshake on 127.0.0.1.
        // No input from the host computer and no network interface is exposed.
        static BattlePlan ReachVersus(){
            var t=ReachTerrain.Shared;
            return new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7)
                .WithLanding(t.Nearest(new Vector2(98,78)),t.Nearest(new Vector2(-32,-93)),Opening.Industry);
        }
        IEnumerator ReachTrial(bool host){
            float start=Time.realtimeSinceStartup;
            var b=c.Battle;
            var expected=ReachVersus();
            int side=host?0:1;
            int deposit=host?7:11;
            var pad=ReachTerrain.Position(ReachTerrain.Shared.hints[host?2:1]);
            var mine=b.layout.ore[deposit];
            var battle=b.layout.ore[15];
            var factory=b.Closest(default,side,Kind.Foundry);
            if(b.player!=side||!b.plan.duel||b.plan.sector!=Sector.Reach||
               b.plan.landingA!=expected.landingA||b.plan.landingB!=expected.landingB||
               b.plan.opening!=Opening.Industry||b.troops[side]!=80||
               c.TeamStatus(0).count!=8||c.TeamStatus(7).count!=10||
               b.headquarters[1-side].visible||factory==null){
                Fail("Reach spawn, side, visibility or groups");yield break;
            }
            Debug.Log($"PEER connected side={side} code={LandingCode.Write(b.plan)} t={b.ticks} camera={c.Centre}");
            void Photo(string label)=>ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,prefix+"-"+label+".png"));
            c.RallyMode();c.Destination(mine);
            c.InspectStructure(factory);c.SiteRallyMode();c.Destination(pad);c.Choose(Kind.Lancer);
            c.Team(0);c.Hold();
            c.Team(1);c.PatrolMode();c.Destination(b.layout.Base(side)+new Vector2(0,12));
            c.Team(2);c.OpenMine();c.Destination(mine);
            c.Team(3);c.OpenOutpost();c.Destination(pad);
            bool orders=false,menu=false,resumed=false,contact=false,seen=false,leave=false;
            while(b.phase==Phase.Running&&Time.realtimeSinceStartup-start<128){
                if(!c.Link.Playing){Fail("Reach peer "+c.Link.Problem);yield break;}
                if(!orders&&b.ticks>=20&&b.rally.HasValue){
                    int hold=b.units.Count(u=>u.side==side&&u.holding);
                    int patrol=b.units.Count(u=>u.side==side&&u.Patrolling);
                    bool mineOrdered=b.expeditions[side,deposit]!=null;
                    bool assigned=b.outposts.Any(job=>job.side==side);
                    Debug.Log($"PEER orders side={side} t={b.ticks} hold={hold} patrol={patrol} local={factory.localFlag} mine={mineOrdered} camp={assigned}");
                    if(hold!=8||patrol!=10||factory.localFlag!=pad||!mineOrdered||!assigned){
                        Fail("Reach peer orders");yield break;
                    }
                    c.Team(4);c.Regroup();
                    for(int j=5;j<8;j++){c.Team(j);c.Send(battle,true);}
                    c.SelectAll();orders=true;
                    Photo("start");
                }
                if(!menu&&b.ticks>=120){c.Pause();menu=c.OnlineMenu;}
                if(menu&&!resumed&&b.ticks>=185){c.Pause();resumed=!c.OnlineMenu&&b.phase==Phase.Running;}
                if(!seen&&b.ticks>=750){
                    c.LookAt(battle);c.Team(7);c.SupportMode(Support.Sweep);c.CallSupport(battle);seen=true;
                }
                if(!contact&&b.ticks>=810&&b.kills+b.losses>0){
                    Photo("battle");contact=true;
                    Debug.Log($"PEER contact side={side} t={b.ticks} menu={menu}/{resumed}");
                }
                if(!leave&&!host&&b.ticks>=2400){c.Withdraw();leave=true;}
                yield return null;
            }
            var refinery=b.Refinery(deposit);
            Debug.Log($"PEER expansion side={side} t={b.ticks} ore={refinery?.pos} harvest={b.RecentCargo(deposit)} crews={b.Staffed(deposit)} relay={b.Count(Kind.Relay)} built={b.completed} K={b.kills} L={b.losses}");
            if(!orders||!menu||!resumed||!contact||b.completed!=1||b.ticks<2400||
                refinery==null||refinery.constructing||b.Workers(side,deposit)<1||
                b.Count(Kind.Relay)<1||b.outposts.Count!=0||factory.localFlag!=pad||
                b.phase!=(host?Phase.Victory:Phase.Defeat)||b.result!=EndReason.Surrender){
                Fail($"Reach result phase={b.phase} reason={b.result}");yield break;
            }
            Debug.Log($"PEER PASS tick={b.ticks} signature={DuelLink.Signature(b)} outcome={b.phase} {b.result} K={b.kills} L={b.losses}");
            yield return new WaitForSecondsRealtime(.7f);
            Photo("end");yield return new WaitForSecondsRealtime(.5f);
            Application.Quit();
        }
        const int ReachSeconds=82;
        Troop quarry,works,observed;
        Vector2 sectorTarget;
        void Tides(int frame,int fps){
            Devices();
            float t=frame/(float)fps,w=Screen.width,h=Screen.height;
            bool At(float sec)=>frame==Mathf.RoundToInt(sec*fps);
            bool Held(float begin,float end)=>t>=begin&&t<end;
            void Aim(Vector2 p,float duration=.55f){
                riverFrom=riverMouse;riverTarget=p;riverAt=t;riverDuration=duration;
            }
            void Tag(string key,string verb,string note)=>c.Ui.CaptionKeys(key,verb,note);
            void View(Vector2 centre,float zoom){c.LookAt(centre);c.MoveLens(zoom-c.Zoom);}
            var terrain=ReachTerrain.Shared;
            Vector2 Pin(int id)=>ReachTerrain.Position(terrain.hints[id-1]);
            var calm=new Vector2(w*.71f,h*.54f);
            var s=c.Battle;
            if(frame==-fps){
                riverMouse=riverFrom=riverTarget=calm;riverDuration=1;
            }
            if(At(0))Tag("F7","打开自由部署","回澜群岬    /    350 × 280 米");
            if(At(1.45f))c.Ui.FreeLanding();
            if(At(2.4f)){
                Aim(c.Ui.PinPixel(Pin(1)));
                Tag("左键","部署我方指挥部","沿岸线拖动可预览主矿和厂区");
                c.Ui.ShowLandingLots(true);
            }
            if(At(3.27f))c.Ui.Marker(0,terrain.hints[0]);
            if(At(4.1f)){
                c.Ui.ShowLandingLots(false);Aim(c.Ui.PinPixel(Pin(2)));
                Tag("右键","对手可以与我方同岸","山脊之间的公路连接两座基地");
            }
            if(At(4.98f))c.Ui.Marker(1,terrain.hints[1]);
            if(At(6.25f)){
                c.Ui.Marker(0,terrain.hints[2]);
                Tag("3","从北岭向外扩张","数字键 1 至 8 选择推荐地块");
                Aim(c.Ui.PinPixel(Pin(3)));
            }
            if(At(7.15f))c.Ui.Marker(1,terrain.hints[7]);
            if(At(7.22f))Aim(c.Ui.PinPixel(Pin(8)));
            if(At(7.85f)){
                c.Ui.ModeStep(1);c.Ui.ChangeForce(3);
                Aim(c.Ui.PinPixel(terrain.seams[12]),.36f);
                Tag("Shift + 8","对手在南湾","悬停富矿，比较两军的行军距离");
            }
            if(At(9.58f)){
                Debug.Log("REVIEW configuration "+c.Ui.ScenarioCode+
                    " race="+FindAnyObjectByType<LandingChart>().Comparison);
                Aim(calm);c.Ui.ConfirmKey(true);
            }
            if(At(10.2f))Tag("Shift + Enter","先布令，时间停在第 0 秒","数字键切队，先安排四条战线");
            if(At(11.12f))c.Team(0);
            if(At(11.8f))c.OpenOutpost();
            if(At(11.87f))Tag("Shift + O","派第一队远程设哨","不依赖矿脉，可在空地上施工");
            if(At(12.64f))Aim(c.Ui.ChartScreen(Pin(2)),.92f);
            if(At(13.84f))Tag("左击","在西岬设哨，预付 920","浅绿色边界沿同一海岸延伸");
            if(At(14.65f))c.Ui.ClickChart(Pin(2));
            if(At(15.75f)){
                c.Team(1);c.OpenMine();Aim(c.Ui.ChartScreen(s.layout.ore[14]));
                Tag("2  >  O","第二队开采 15 号富矿","熔炼厂完工后每车交回 510");
            }
            if(At(16.8f))c.Ui.ClickChart(s.layout.ore[14]);
            if(At(17.45f)){
                c.Team(2);c.OpenMine();Aim(c.Ui.ChartScreen(s.layout.ore[7]));
                Tag("3  >  O","第三队去北岸开分矿","护送小队抵达后自动施工");
            }
            if(At(18.35f))c.Ui.ClickChart(s.layout.ore[7]);
            if(At(19.17f)){
                c.Team(3);c.FormationNext();c.Send(s.layout.Point(1),true);
                Aim(c.Ui.ChartScreen(s.layout.Point(1)));
                Tag("4","第四队进攻 B 塔","驻守 5 秒，争夺三座中继塔");
            }
            if(At(20.5f)){
                if(!c.OrdersHeld||s.ticks!=0)throw new Exception("Plan advanced before launch");
                Debug.Log($"REVIEW deployed map={c.Ui.MapOpen} camps={s.outposts.Count} mines={s.expeditions[0,14]!=null}/{s.expeditions[0,7]!=null}");
                Tag("Enter","四队同时出发","青线为当前队，沿线数字标出队号");
            }
            if(At(22.32f)){
                c.Ui.ConfirmKey();
                if(c.OrdersHeld||c.Ui.MapOpen)throw new Exception("Orders still held");
                c.Team(0);c.Speed();Aim(calm);
                Tag("T","跟随设哨小队，双倍速度","沿弯道绕过高地，穿越河谷");
            }
            if(Held(22.38f,29.81f)){
                var centre=Vector2.zero;int n=0;
                foreach(var u in s.units)if(u.selected){centre+=u.pos;n++;}
                if(n>0)c.LookAt(centre/n);
                if(At(22.52f))c.MoveLens(17.5f-c.Zoom);
            }
            if(At(26.7f))Tag("西岬","前哨施工队行进中","遇敌自动还击，清场后动工");
            if(At(29.85f)){
                if(s.time<43)SkipSteps(Mathf.RoundToInt((43-s.time)*30));
                View(Pin(2),22);
                Tag("前哨","雷达向外延伸施工区","同岸 36 米内可建兵营、车厂");
            }
            Vector2 Pick(Kind kind){
                for(int range=8;range<=28;range++)
                for(int n=0;n<48;n++){
                    var v=new Vector2(Mathf.Round(Mathf.Cos(n*Mathf.PI/24)*range),Mathf.Round(Mathf.Sin(n*Mathf.PI/24)*range));
                    if(s.Invalid(kind,Pin(2)+v)==null)return Pin(2)+v;
                }
                return Pin(2);
            }
            if(At(32.35f)){
                Debug.Log($"REVIEW posts={s.Count(Kind.Relay)} mines={s.MineCount()} income={s.earned}");
                c.Ui.Tab(true);c.Choose(Kind.Dynamo);sectorTarget=Pick(Kind.Dynamo);Aim(c.Project(sectorTarget));
                Tag("B","先补充电力","前哨需要 40 电力，电站提供 120");
            }
            if(At(33.63f)){c.DemoBuild(Kind.Dynamo,sectorTarget);c.Ui.Fold();}
            if(At(35.35f)){
                quarry=s.Refinery(14);
                if(quarry!=null)c.InspectStructure(quarry);
                View(s.layout.ore[14],16.7f);Aim(calm);
                Tag("15 号","分矿已开始运转","矿车从矿脉倒车入库，自动卸货");
            }
            if(At(37.65f)){
                if(quarry!=null)c.Choose(Kind.Mule);
                Tag("U","在富矿增派一辆矿车","每座熔炼厂有两个装卸位");
            }
            if(At(39.45f)){
                c.CycleOutpost();View(Pin(2),23.5f);
                Tag("Shift + 空格","回到西岬前哨","在这里生产装甲部队");
            }
            if(At(40.83f)){
                c.Ui.Tab(true);c.Choose(Kind.Foundry);sectorTarget=Pick(Kind.Foundry);Aim(c.Project(sectorTarget));
            }
            if(At(42.17f)){
                c.DemoBuild(Kind.Foundry,sectorTarget);c.Ui.Fold();
                works=s.units.Find(u=>u.kind==Kind.Foundry&&u.side==0&&u.alive&&(u.pos-sectorTarget).sqrMagnitude<.1f);
                Tag("战车厂","前线增援就地出发","主基地的生产队列仍可工作");
            }
            if(At(44.2f)){
                c.Ui.ToggleMap();Aim(c.Ui.ChartScreen(Pin(2)));
                Tag("Tab","核对两处分矿和前哨","青色标记显示我方占领的矿区");
            }
            if(At(47.3f)){
                if(c.Ui.MapOpen)c.Ui.ToggleMap();
                if(works!=null)c.InspectStructure(works);
                View(Pin(2),24);Aim(calm);
                Debug.Log($"REVIEW factory={works?.pos} complete={works?.ready} ore={s.RecentCargo(14)}");
            }
            if(At(48.25f)){
                sectorTarget=Pin(2)+new Vector2(14,11);
                Tag("Alt + R","只在这座车厂设独立旗","后方车厂保留原有路线");
                Aim(c.Project(sectorTarget));c.SiteRallyMode();
            }
            if(At(49.56f))c.Destination(sectorTarget);
            if(At(50.35f)){
                c.Ui.Tab(true);c.Choose(Kind.Kite);c.Choose(Kind.Lancer);
                Tag("U","侦察车与坦克依次出厂","只从选中的前线车厂部署");
            }
            if(At(52.35f)){c.Ui.Fold();Aim(calm);View(Pin(2)+Vector2.right*5,17.5f);}
            if(At(54.5f)){
                Tag("独立旗","侦察车前往指定位置","按 Alt + Shift + R 恢复兵种旗");
                Debug.Log($"REVIEW queue={s.queue.Count} flag={works?.localFlag} completed={s.completed}");
            }
            if(At(57)){
                c.Title();c.Begin(new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,false,7)
                    .WithLanding(terrain.hints[0],terrain.hints[5]));
                Tag("第二局","装甲纵深    /    80 对 80","西北角出发，目标在东南岸");
                Aim(calm);
            }
            if(At(59.12f)){c.SelectAll();c.Overview();}
            if(At(60)){
                c.Send(Pin(6),true);
                Tag("进攻","八队同步向东南推进","过桥前收拢，出口处重新展开");
            }
            if(At(61.34f)){c.Ui.ToggleMap();Aim(c.Ui.ChartScreen(Pin(6)),.72f);}
            if(At(63.92f)){
                if(c.Ui.MapOpen)c.Ui.ToggleMap();
                SkipSteps(610);
                observed=s.units.FirstOrDefault(u=>u.selected&&u.directed&&u.kind==Kind.Lancer);
                View(observed?.pos??s.layout.Passage(3),25);Aim(calm);
                Tag("楔形","通过山口和河道","分队按渡口宽度与通行量择路");
            }
            if(Held(64.2f,68.7f)&&observed!=null)c.LookAt(observed.pos);
            if(At(66.12f))c.MoveLens(16.4f-c.Zoom);
            if(At(68.8f)){
                for(int i=0;i<42&&s.phase==Phase.Running&&s.shots.Count<5;i++)SkipSteps(55);
                var clash=s.shots.Count>0?s.shots[0].end:s.layout.Passage(4);
                sectorTarget=clash;
                View(clash,25);
                Tag("接敌","主力交火","选中敌方目标，右击集中火力");
                Debug.Log($"REVIEW contact at {clash} time={s.time} shots={s.shots.Count}");
            }
            if(At(71.3f)){
                c.SupportMode(Support.Sweep);c.CallSupport(sectorTarget);
                Tag("V","侦察交火区","揭开战场迷雾，持续 10 秒");
            }
            if(At(72.85f)){
                c.Speed();c.Speed();View(sectorTarget,16.8f);
            }
            if(At(75.25f)){
                var injured=s.units.Where(u=>u.side==0&&u.alive&&u.hp<u.spec.hp&&!u.building)
                    .OrderBy(u=>(u.pos-sectorTarget).sqrMagnitude).FirstOrDefault();
                Tag("Z","抢修受损的前排部队","区域内友军恢复 35% 耐久");
                if(injured!=null){c.SupportMode(Support.Restore);c.CallSupport(injured.pos);}
                else Debug.Log("REVIEW no injured target");
            }
            if(At(78.2f)){
                View(sectorTarget,29.5f);
                Tag("F7","回澜群岬    /    自由部署","选择你的基地与开局编成");
            }
            riverMouse=Vector2.Lerp(riverFrom,riverTarget,Mathf.SmoothStep(0,1,(t-riverAt)/Mathf.Max(.02f,riverDuration)));
            SendPointer(riverMouse);
            if(frame>=Mathf.RoundToInt(2.4f*fps)&&frame<Mathf.RoundToInt(9.58f*fps))c.Ui.HoverLanding(riverMouse);
            c.Ui.Finger(riverMouse,c.PlacingFlag?"Rally":c.Aim==OrderAim.Expansion||c.Aim==OrderAim.Outpost?"Move":"Pointer");
            c.Ui.ReelScale();
            c.Ui.ReachLegend();
        }
        IEnumerator ReachAtlas(){
            Time.captureFramerate=60;
            Devices();
            Application.logMessageReceived+=(message,_,type)=>{if(type==LogType.Exception)Application.Quit(2);};
            var uv=new Vector2(Screen.width*.72f,Screen.height*.58f);
            SendPointer(uv);
            var m=ReachTerrain.Shared;
            var field=BattlePlan.OpenField.WithLanding(m.hints[2],m.hints[7]);
            Vector2 Pin(int n)=>ReachTerrain.Position(m.hints[n-1]);
            yield return Take("Home",60);
            Press(Key.F7);yield return null;Press();
            yield return Take("Landing");
            if(!c.Ui.Planning){Fail("F7");yield break;}
            var sheet=FindAnyObjectByType<LandingChart>();
            Vector2 Area(Vector2 w)=>sheet.rectTransform.TransformPoint(sheet.Pin(w));
            SendPointer(Area(Pin(2)));Press(Key.LeftAlt);
            yield return Take("Pads",16);Press();
            if(!c.Ui.ImportLanding("R41/-122,76/-109,-5/12832")){Fail("opening code");yield break;}
            SendPointer(uv);yield return Take("Mirror",150);
            c.Ui.RivalFilter(1);
            yield return Take("Rivals",16);
            if(!sheet.ShowingCandidates||sheet.Candidates==0||
               c.Ui.ScenarioCode!="R41/-122,76/-109,-5/12832"){Fail("fixed home");yield break;}
            c.Ui.ImportLanding(LandingCode.Write(field));
            c.Ui.ModeStep(2);yield return Take("Frontier",145);
            c.Ui.ModeStep(1);yield return Take("Siege");
            c.Ui.ModeStep(1);c.Ui.ChangeForce(3);
            c.Ui.Marker(0,m.hints[7]);yield return Take("Close",14);
            c.Ui.Marker(0,m.hints[2]);c.Ui.Marker(1,m.hints[7]);
            c.Ui.ModeStep(1);
            SendPointer(new Vector2(Screen.width*.80f,Screen.height*.35f));
            yield return Take("Towers",135);
            SendPointer(Area(m.seams[12]));
            yield return Take("Race",22);
            if(sheet.Comparison==null){Fail("preview route");yield break;}
            SendPointer(Area(m.towers[1]));
            yield return Take("Contest",25);
            SendPointer(new Vector2(Screen.width*.80f,Screen.height*.35f));
            if(Has("-straitPinsOnly")){
                Debug.Log("ATLAS complete · pins");
                Application.Quit();
                yield break;
            }
            Press(Key.LeftShift,Key.Enter);yield return null;Press();
            yield return Take("Plan",36);
            if(!c.OrdersHeld||!c.Ui.MapOpen||c.Selected!=8||c.Battle.ticks!=0){Fail("start held");yield break;}
            c.Team(0);c.OpenOutpost();c.Ui.ClickChart(Pin(2));
            OrderMine(1,14);OrderMine(2,7);
            c.Team(3);c.Send(c.Battle.layout.Point(1),true);SendPointer(uv);
            yield return Take("Ready",24);
            if(c.Battle.outposts.Count!=1||c.Battle.expeditions[0,14]==null||
               c.Battle.expeditions[0,7]==null||c.Battle.ticks!=0){Fail("opening orders");yield break;}
            c.Ui.ToggleMap();
            yield return Take("Hold",21,true);
            Press(Key.Enter);yield return null;Press();yield return null;
            if(c.OrdersHeld){Fail("enter");yield break;}
            c.Begin(c.Plan);
            yield return Take("Start",46,true);
            if(!c.Battle.plan.FreeStart||c.TeamStatus(0).count!=8||c.TeamStatus(1).count!=10){
                Fail("industrial group "+c.Battle.plan.sector+" "+c.TeamStatus(0).count+"/"+c.TeamStatus(1).count);yield break;
            }
            c.SelectAll();yield return Take("Selected",18,true);
            c.Ui.ToggleWheel(true);yield return Take("Radial");c.Ui.ToggleWheel();
            c.Overview();yield return Take("Overview",58,true);
            c.Team(0);c.OpenOutpost();SendPointer(c.Project(Pin(2)));
            yield return Take("Outpost",21,true);
            if(c.Battle.CampError(c.Landing)!=null||Vector2.Distance(c.Landing,Pin(2))>2){Fail("outpost projection "+c.Landing);yield break;}
            c.Ui.ToggleMap();SendPointer(c.Ui.ChartScreen(Pin(2)));
            yield return Take("Chart");
            c.Ui.DemoRelief();SendPointer(c.Ui.ChartScreen(Pin(2)));
            yield return Take("Relief");
            c.Ui.ClickChart(Pin(2));OrderMine(1,14);OrderMine(2,7);
            c.Team(3);c.FormationNext();
            c.Send(c.Battle.layout.Point(1),true);
            c.SelectAll();c.Ui.ToggleMap();SendPointer(c.Ui.ChartScreen(Pin(2)));
            yield return Take("Routes");
            c.Ui.ToggleMap();SendPointer(uv);c.Home();c.Team(0);
            SkipSteps(415);
            var s=c.Battle;
            var centre=s.units.Where(u=>u.selected).Aggregate(Vector2.zero,(sum,t)=>sum+t.pos)/c.Selected;
            c.LookAt(centre);for(int i=0;i<33;i++)yield return null;c.MoveLens(18-c.Zoom);
            yield return Take("Vanguard",48,true);
            c.MoveLens(26-c.Zoom);
            for(int j=0;j<11&&s.Count(Kind.Relay)==0;j++)SkipSteps(130);
            c.LookAt(Pin(2));c.Team(0);
            yield return Take("Forward",56,true);
            Debug.Log($"ATLAS relay {s.Count(Kind.Relay)} ore {s.MineCount()} crew {s.troops[0]}");
            c.Ui.Tab(true);c.Choose(Kind.Dynamo);
            var place=Pin(2)+new Vector2(10,-9);
            for(int i=0;i<180;i++){
                var p=Pin(2)+new Vector2(i%12-19,i/12-10);
                if(s.Invalid(Kind.Dynamo,p)==null){place=p;break;}
            }
            SendPointer(c.Project(place));
            yield return Take("Build",22,true);
            c.CancelPlace();c.DemoBuild(Kind.Dynamo,place);c.Ui.Tab(false);
            SkipSteps(230);yield return Take("Siting",16,true);
            c.LookAt(s.layout.ore[14]);c.Team(1);
            yield return Take("Mine",55,true);
            if(c.Ui.SuppliesOpen)c.Ui.Fold();
            Troop factory=null;
            for(int i=0;i<900&&factory==null;i++){
                var q=Pin(2)+new Vector2(i%30-15,i/30-15);
                if(s.Invalid(Kind.Foundry,q)!=null)continue;
                c.DemoBuild(Kind.Foundry,q);
                factory=s.units.Find(u=>u.kind==Kind.Foundry&&u.side==0&&u.alive&&(u.pos-q).sqrMagnitude<.1f);
            }
            if(factory==null){Fail("forward factory");yield break;}
            SkipSteps(305);c.InspectStructure(factory);
            var banner=Pin(2)+new Vector2(13,9);
            c.LookAt(Pin(2));c.SiteRallyMode();c.Destination(banner);
            c.MoveLens(24-c.Zoom);SendPointer(uv);
            yield return Take("Local",59,true);
            if(!factory.localFlag.HasValue){Fail("missing local flag");yield break;}
            c.Ui.ToggleWheel(true);yield return Take("LocalWheel");c.Ui.ToggleWheel();
            c.Title();yield return null;
            if(Has("-reachShort")){Debug.Log("ATLAS reach complete");Application.Quit();yield break;}
            c.Ui.DemoPanel(1);yield return Take("Rules");
            c.Ui.Main();c.Ui.DemoPanel(2);yield return Take("Link");
            c.Ui.PreviewDrop(new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7));
            yield return Take("Host");
            c.Ui.Main();c.Ui.DemoPanel(3);yield return Take("Story");
            c.Ui.Main();c.Ui.ToggleGuide();c.Ui.DemoGuide(2);yield return Take("Manual");
            c.Ui.ToggleGuide();c.Ui.Main();yield return null;
            var start=field.WithLanding(m.hints[0],m.hints[5]);
            start.extraGroups=7;
            c.Begin(start);SendPointer(uv);
            yield return Take("Army",42,true);
            c.SelectAll();c.Send(Pin(6),true);
            SkipSteps(410);var march=c.Battle.units.FirstOrDefault(u=>u.selected&&u.directed);
            if(march!=null)c.LookAt(march.pos);
            yield return Take("March",36,true);
            for(int i=0;i<40&&c.Battle.phase==Phase.Running&&c.Battle.shots.Count<4;i++)SkipSteps(60);
            var seen=c.Battle.units.Where(u=>u.visible&&u.engaged).ToArray();
            if(seen.Length>0){
                centre=seen.Aggregate(Vector2.zero,(sum,t)=>sum+t.pos)/seen.Length;
                c.LookAt(centre);
                c.MoveLens(26-c.Zoom);
                yield return Take("Battle",44,true);
                c.MoveLens(17-c.Zoom);yield return Take("Contact",31,true);
            }
            c.Title();yield return null;
            c.Begin(new BattlePlan(Operation.Frontier,Sector.Reach,Challenge.Regular).WithLanding(m.hints[1],m.hints[0]));
            yield return Take("Pioneer",48,true);
            c.Ui.Tab(true);yield return Take("Fabrication",32,true);
            c.Title();
            Debug.Log("ATLAS reach complete");Application.Quit();
        }
    }
}
#endif
