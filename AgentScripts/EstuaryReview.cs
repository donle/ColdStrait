// Disposable standalone capture and UI review. Stage with ReleaseCheck,
// PanelChecks and HudAudit. These four files stay outside the release player.
#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Strait
{
    public sealed partial class BattleCommand
    {
        internal void DemoFront(Vector2 p,ushort direction)=>Route(p,Directive.Move,null,direction);
        internal void Isolate(Troop soldier){
            SelectNone();soldier.selected=true;Recount();
        }
        internal void DemoBuild(Kind k,Vector2 p){
            CancelPlace();
            if(!Issue(new FieldOrder{action=Directive.Build,kind=k,point=p}))
                Debug.LogWarning("REVIEW build "+Battle.Invalid(k,p));
        }
    }
    public sealed partial class CommandPanel
    {
        internal void DemoPanel(int n)=>Launch(n);
        internal void DemoGuide(int n)=>Reference(n==1,n==2);
        internal void DemoRelief()=>reliefSwitch.onClick.Invoke();
        internal Vector2 ChartScreen(Vector2 point)=>largeMap.rectTransform.TransformPoint(largeMap.At(point));
        internal void ClickChart(Vector2 point){
            largeMap.OnPointerDown(new PointerEventData(EventSystem.current){
                button=PointerEventData.InputButton.Left,position=ChartScreen(point)});
        }
        internal void DemoPractice()=>EstuaryDrill();
        internal void DemoHint()=>Direct();
        internal Vector2? DemoCamp(Vector2 origin)=>CampPad(origin);
        internal void ReelScale(){
            if(!keyPanel)return;
            bool inset=MapOpen;
            keyPanel.localScale=inset?Vector3.one*.73f:Vector3.one;
            if(inset)keyPanel.anchoredPosition=new Vector2(-332,209);
            else if(SuppliesOpen)keyPanel.anchoredPosition=new Vector2(-465,399);
            keyPanel.SetAsLastSibling();
            finger.rectTransform.SetAsLastSibling();
        }
    }
    public sealed partial class ReleaseCheck
    {
        void SkipSteps(int n){
            var s=c.Battle;var old=s.fx;
            s.fx=null;
            try{
                for(int i=0;i<n&&s.phase==Phase.Running;i++)s.Tick(Skirmish.Step);
            }finally{s.fx=old;}
        }
        void Devices(){
            if(pad==null)pad=InputSystem.AddDevice<Keyboard>();
            if(mouse==null)mouse=InputSystem.AddDevice<Mouse>();
        }
        void SendPointer(Vector2 p,bool down=false,bool right=false){
            var ev=new MouseState{position=p};
            if(down)ev=ev.WithButton(right?MouseButton.Right:MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,ev);
        }
        void Press(params Key[] keys)=>InputSystem.QueueStateEvent(pad,new KeyboardState(keys));
        void OrderMine(int group,int field){
            c.Team(group);c.OpenMine();c.Destination(c.Battle.layout.ore[field]);
        }
        IEnumerator Take(string name,int delay=24,bool size=false){
            for(int j=0;j<delay;j++)yield return null;
            yield return new WaitForEndOfFrame();
            string file=Path.Combine(folder,prefix+"-"+name+".jpg");
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(file,frame.EncodeToJPG(96));Destroy(frame);
            string audit;
            try{audit=size?HudAudit.Run():PanelChecks.Run();}
            catch(Exception ex){audit="audit failed "+ex.Message;}
            Debug.Log($"ATLAS {name} time={c.Battle.time:F1} {audit}");
        }
        IEnumerator Atlas(){
            Time.captureFramerate=60;
            Devices();
            Application.logMessageReceived+=(message,_,type)=>{if(type==LogType.Exception)Application.Quit(2);};
            float w=Screen.width,h=Screen.height;
            SendPointer(new Vector2(w*.72f,h*.58f));
            yield return Take("Home",60);
            Press(Key.F6);yield return null;Press();
            int wait=0;
            while(!c.Loading&&++wait<8)yield return null;
            if(!c.Loading||!c.TakingOver){Fail("handover key");yield break;}
            while(c.Loading&&c.LoadProgress<.38&&++wait<600)yield return null;
            if(c.Loading)yield return Take("Restoring",0);
            while(c.Loading&&++wait<600)yield return null;
            if(!c.CanAct||c.Battle.ticks<3600||c.Rate!=.5f||c.Selected!=25||c.Battle.MineCount()!=6){
                Fail("handover start "+c.Battle.phase+" "+c.Battle.ticks+" "+c.Selected);yield break;
            }
            Debug.Log("ATLAS handover "+c.Battle.ticks+" troops "+c.Battle.troops.Sum()+" selected "+c.Selected+" frames "+wait);
            yield return Take("Takeover",24,true);
            c.Ui.ToggleMap();yield return Take("ReserveMap",19);c.Ui.ToggleMap();
            c.Team(0);c.Send(new Vector2(-34,1),true);
            c.Team(1);c.Send(new Vector2(7,49),true);
            c.Team(2);c.Send(new Vector2(5,-49),true);
            c.Speed();c.Team(0);
            SkipSteps(163);
            c.LookAt(new Vector2(-50,2));c.MoveLens(31-c.Zoom);
            yield return Take("Crossfire",35,true);
            c.Title();yield return null;
            if(Has("-straitWestOnly")){Debug.Log("ATLAS complete");Application.Quit();yield break;}
            c.Ui.DemoPanel(1);
            yield return Take("Rules");
            c.Ui.Navigate(2);
            yield return Take("Economy");
            c.Ui.Main();c.Ui.DemoPanel(2);
            yield return Take("Link");
            c.Ui.Main();c.Ui.DemoPanel(3);
            yield return Take("Story");
            c.Ui.Main();c.Ui.ToggleGuide();c.Ui.DemoGuide(2);
            yield return Take("Manual");
            c.Ui.DemoPractice();
            yield return Take("Lesson",42,true);
            c.Ui.DemoHint();c.Ui.DemoHint();
            yield return Take("Target",41,true);
            c.Title();c.Begin(BattlePlan.Quick);
            yield return Take("Start",38,true);
            c.SelectAll();
            yield return Take("Selected",22,true);
            c.Ui.ToggleWheel(true);
            yield return Take("Radial");
            c.Ui.ToggleWheel();
            c.Team(0);c.OpenMine();c.Ui.ToggleMap();
            SendPointer(c.Ui.ChartScreen(c.Battle.layout.ore[6]));
            yield return Take("Chart");
            c.Ui.DemoRelief();
            SendPointer(c.Ui.ChartScreen(new Vector2(-67,48)));
            yield return Take("Relief");
            c.Ui.ClickChart(c.Battle.layout.ore[6]);
            OrderMine(1,4);OrderMine(2,2);
            c.Team(3);c.FormationNext();
            var start=new Vector2(-50,-4);
            SendPointer(c.Project(start),true,true);
            for(int j=0;j<4;j++)yield return null;
            SendPointer(c.Project(start+new Vector2(9,3)),true,true);
            yield return Take("Heading",17,true);
            SendPointer(c.Project(start+new Vector2(9,3)));
            for(int j=0;j<8;j++)yield return null;
            c.SelectAll();c.Ui.ToggleMap();SendPointer(c.Ui.ChartScreen(c.Battle.layout.ore[6]));
            yield return Take("Routes");
            c.Ui.ToggleMap();
            SkipSteps(1050);
            var s=c.Battle;
            var site=s.Refinery(6);
            Debug.Log($"ATLAS 07 {site?.pos} stores {s.MineStatus(6)}");
            c.LookAt(s.layout.ore[6]);c.MoveLens(-10.6f);
            if(site!=null)c.InspectStructure(site);
            yield return Take("Outpost",46,true);
            if(site!=null)c.Choose(Kind.Mule);
            c.Choose(Kind.Barracks);
            SendPointer(c.Project(new Vector2(-46,14)));
            yield return Take("Foundations");
            c.CancelPlace();SkipSteps(290);
            yield return Take("Cargo",35,true);
            c.Ui.ToggleMap();
            SendPointer(c.Ui.ChartScreen(s.layout.ore[6]));
            yield return Take("Claims");
            c.Ui.ToggleMap();c.Home();c.Ui.Tab(true);
            c.Choose(Kind.Lancer);c.Choose(Kind.Rifle);c.Choose(Kind.Kite);
            yield return Take("Training",45);
            c.Ui.Fold();c.Pause();yield return Take("Pause");
            c.Pause();c.Title();
            c.Begin(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7));
            yield return Take("Deployment",44,true);
            c.SelectAll();yield return Take("Company",18,true);
            c.Overview();yield return Take("Overview",51,true);
            for(int i=0;i<8;i++){
                c.Team(i);c.Send(c.Battle.points[i%3].pos,true);
            }
            c.SelectAll();c.Ui.ToggleMap();
            SendPointer(c.Ui.ChartScreen(new Vector2(-8,-22)));
            yield return Take("Lines");
            c.Ui.ToggleMap();c.Home();c.LookAt(new Vector2(-30,1));
            SkipSteps(220);yield return Take("Bridge",32,true);
            c.LookAt(Vector2.zero);c.SupportMode(Support.Sweep);c.CallSupport(default);
            SkipSteps(108);yield return Take("Mid",38,true);
            c.MoveLens(-13.4f);
            yield return Take("Assault",44,true);
            SkipSteps(163);yield return Take("Skirmish",50,true);
            c.Team(1);c.LookAt(c.Battle.points[1].pos);c.MoveLens(6);
            SkipSteps(115);yield return Take("Highland",63,true);
            c.Team(2);c.LookAt(c.Battle.points[2].pos);
            yield return Take("Southern",61,true);
            c.SelectAll();c.Overview();yield return Take("Three",58,true);
            c.Ui.ToggleMap();yield return Take("Relays",26);
            c.Title();c.Begin(new BattlePlan(Operation.Frontier,Sector.Delta,Challenge.Regular));
            yield return Take("Frontier",39,true);
            c.Title();c.Begin(BattlePlan.Quick);
            c.Team(0);c.Send(new Vector2(-65,57),false);
            SkipSteps(545);
            c.LookAt(new Vector2(-65,56));c.MoveLens(-17.6f);
            for(int j=0;j<54;j++)yield return null;
            var g=c.Battle.grid;
            var guard=c.Battle.units.Where(u=>u.kind.Infantry()&&u.side==0&&g.Material(u.pos)==Surface.Marsh)
                .OrderBy(u=>g.High(u.pos)?0:1).FirstOrDefault();
            if(guard!=null){
                c.Isolate(guard);c.LookAt(guard.pos);Press(Key.LeftAlt);
                SendPointer(new Vector2(w*.72f,h*.44f));
                yield return Take("Cover",52,true);
                Debug.Log("ATLAS inspect "+c.Inspected?.kind+" "+guard.pos+" high="+g.High(guard.pos));
                Press();
            }
            c.Title();
            Debug.Log("ATLAS complete");
            Time.captureFramerate=0;Application.Quit();
        }
        const int EstuarySeconds=64;
        Vector2 riverMouse,riverFrom,riverTarget,forwardPosition;
        float riverAt,riverDuration;
        Troop outpost,camp;
        void River(int frame,int fps){
            Devices();
            float t=frame/(float)fps,w=Screen.width,h=Screen.height;
            bool At(float sec)=>frame==Mathf.RoundToInt(sec*fps);
            bool Down(float sec,float duration=.15f)=>t>=sec&&t<sec+duration;
            void Aim(Vector2 screen,float seconds=.5f){
                riverFrom=riverMouse;riverTarget=screen;riverAt=t;riverDuration=seconds;
            }
            void Tag(string key,string verb,string detail)=>c.Ui.CaptionKeys(key,verb,detail);
            void KeyTap(float sec,Key code){
                if(At(sec))Press(code);
                if(At(sec+.18f))Press();
            }
            void Behold(Vector2 center,float size){
                c.LookAt(center);c.MoveLens(size-c.Zoom);
            }
            if(frame==-fps){
                c.Begin(BattlePlan.Quick);
                riverMouse=riverFrom=riverTarget=new Vector2(w*.68f,h*.41f);
                riverDuration=1;
            }
            var s=c.Battle;
            if(At(0))Tag("双汊湾","四支小队，从西岸出发","夺取桥头矿区，在前线增兵");
            KeyTap(.95f,Key.Digit3);
            if(At(1.74f))Tag("C","第三队展开横队","再按一次切为纵队");
            KeyTap(1.91f,Key.C);
            var anchor=new Vector2(-51,-5);
            if(At(2.08f))Aim(c.Project(anchor),.66f);
            if(At(2.92f))Tag("右键拖动","指定车头朝向","双箭头为战车，圆点为步兵");
            if(At(3.37f))Aim(c.Project(anchor+new Vector2(9,3)),.69f);
            if(At(5.21f))Debug.Log("REVIEW opening "+s.units.Count(u=>u.selected&&u.directed)+" heading "+s.units.Find(u=>u.selected)?.march?.facing);
            if(At(5.32f))Tag("1  >  O","第一队护送开矿","按 Tab 指定远处的矿脉");
            KeyTap(5.45f,Key.Digit1);KeyTap(5.94f,Key.O);KeyTap(6.38f,Key.Tab);
            if(At(6.67f)){
                Aim(c.Ui.ChartScreen(s.layout.ore[6]),.75f);Press(Key.LeftAlt);
                Tag("Alt","辨认高地、浅滩和岩脊","西岸 07 号矿靠近北侧浅滩");
            }
            if(At(8.33f))Press();
            if(At(8.55f)){
                Press(Key.LeftCtrl);
                Tag("Ctrl + 左击","在 07 号矿预付 920","保持战术地图打开，继续调兵");
            }
            if(At(9.56f))Press();
            KeyTap(10.06f,Key.Digit2);KeyTap(10.49f,Key.O);
            if(At(10.48f)){
                Tag("2  >  O","第二队前往南方矿区","同一时间开设两处分矿");
                Aim(c.Ui.ChartScreen(s.layout.ore[4]),.64f);
            }
            if(At(11.98f)){
                Debug.Log($"REVIEW opening 07={s.expeditions[0,6]!=null} 05={s.expeditions[0,4]!=null} chart={c.Ui.MapOpen}");
                if(c.Ui.MapOpen)c.Ui.ToggleMap();
                c.CancelPlace();c.Team(0);c.Speed();
                Behold(new Vector2(-48,23),17.2f);
                Aim(new Vector2(w*.7f,h*.58f));
            }
            if(At(12.38f))Tag("T","加速观察第一队","抵达矿脉，守住周围的空地");
            if(At(14.42f))Behold(new Vector2(-48,30),15.5f);
            if(At(15.11f))Tag("07","护送队抵达后自动施工","新矿站完工会派出一辆矿车");
            if(At(17.83f))Behold(new Vector2(-50,29),11.8f);
            if(At(19.72f)){
                outpost=s.Refinery(6);
                Debug.Log($"REVIEW outpost {s.time:F1} {outpost?.pos} {s.MineStatus(6)}");
                if(outpost!=null)c.InspectStructure(outpost);
                Tag("U","增派一辆采矿车","每处矿站同时服务两辆车");
                c.Ui.Tab(true);
            }
            if(At(20.48f))c.Choose(Kind.Mule);
            if(At(21.44f)){
                c.Ui.Fold();Behold(new Vector2(-49,24),17);
                Tag("B","在分矿附近建兵营","用前线阵地缩短增援路程");
            }
            if(At(22.17f)){
                c.Choose(Kind.Barracks);
                forwardPosition=new Vector2(-46,14);
                if(s.Invalid(Kind.Barracks,forwardPosition,0,true)!=null&&outpost!=null)
                    forwardPosition=c.Ui.DemoCamp(outpost.pos)??forwardPosition;
                Aim(c.Project(forwardPosition),.56f);
            }
            if(At(24.54f)){
                c.CancelPlace();
                camp=s.units.Find(u=>u.kind==Kind.Barracks&&u.side==0&&(u.pos-forwardPosition).sqrMagnitude<16);
                Debug.Log($"REVIEW outpost 07 crews={s.Staffed(6)} camp={camp?.pos} 05={s.Refinery(4)?.pos} sites={s.MineCount()}");
                Tag("Tab","查看分矿收入","青色短条代表正在作业的矿车");
                c.Ui.ToggleMap();Aim(c.Ui.ChartScreen(s.layout.ore[6]),.45f);
            }
            if(At(27.07f)){
                c.Ui.ToggleMap();
                if(camp!=null)c.InspectStructure(camp);
                Tag("Shift","在选中的兵营连训五人","按住 Shift 点击部队图标");
                Behold(forwardPosition,12.4f);Aim(new Vector2(w*.66f,h*.6f));
                c.Ui.Tab(true);Press(Key.LeftShift);
            }
            if(At(27.78f))c.Choose(Kind.Rifle);
            if(At(28.18f)){
                int pinned=0;
                for(int i=0;i<s.queue.Count;i++)if(camp!=null&&s.queue[i].preference==camp.id)pinned++;
                Press();Debug.Log($"REVIEW outpost camp={camp?.ready} pinned={pinned} paid={s.funds[0]} mines={s.MineCount()}");
            }
            if(At(29.32f)){
                c.Ui.Fold();
                Tag("R","让新兵在桥头集合","选中兵营，右击地面设置分路");
                if(camp!=null)c.InspectStructure(camp);
                Aim(c.Project(new Vector2(-46,6)),.54f);
            }
            if(At(31.64f)){
                Debug.Log($"REVIEW outpost deployed={s.completed} rally={s.infantryFlag[0]} {s.MineStatus(6)}");
                c.Title();c.Begin(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7));
                Tag("三塔争夺","另开一局，双方各八队","每座塔每秒 1 分，先得 360 分");
                Aim(new Vector2(w*.5f,h*.53f));
            }
            if(At(32.4f))c.SelectAll();
            if(At(33.7f))c.Overview();
            if(At(34.69f)){
                Tag("Tab","三座桥分兵进攻","每条河还有两处可通行的浅滩");
                c.Ui.ToggleMap();Press(Key.LeftCtrl);
            }
            bool chartAttack=false;
            for(int i=0;i<8;i++){
                float when=35.18f+i*.61f;
                if(At(when)){
                    Press(Key.LeftCtrl,(Key)((int)Key.Digit1+i));
                    Aim(c.Ui.ChartScreen(s.points[i%3].pos),.34f);
                }
                if(At(when+.22f))Press(Key.LeftCtrl);
                if(Down(when+.43f,.11f))chartAttack=true;
            }
            if(At(37.02f))Tag("Ctrl + 右击","在图上接连下令","用数字键换队，沿途遇敌开火");
            if(At(40.15f)){
                Press();c.SelectAll();Aim(new Vector2(w*.67f,h*.57f));
                Tag("F","查看全军过河路线","几支队伍可以分用中央桥面");
                Debug.Log($"REVIEW wings {s.units.Count(u=>u.side==0&&u.directed)} orders and {c.Selected} forces");
            }
            if(At(42.02f)){
                c.Ui.ToggleMap();c.Home();c.LookAt(new Vector2(-31,0));c.MoveLens(-5);c.Speed();
            }
            if(At(43.24f))Tag("A 塔","中路装甲部队接敌","选中目标，右击可集中火力");
            if(At(44.68f))Behold(new Vector2(-8,0),23.3f);
            if(At(46.09f)){
                c.SupportMode(Support.Sweep);c.CallSupport(new Vector2(6,1));
                Tag("V","空中侦察","揭开中央阵地，持续 10 秒");
            }
            if(At(47.42f)){
                c.Speed();c.Speed();
                Behold(new Vector2(1,0),15.5f);
            }
            if(At(49.75f)){
                Tag("Z","抢修前线装甲","恢复区域内友军 35% 耐久");
                c.SupportMode(Support.Restore);Aim(c.Project(new Vector2(-6,1)));
            }
            if(At(50.76f)){
                var injured=s.units.Where(u=>u.side==0&&u.alive&&u.hp<u.spec.hp)
                    .OrderBy(u=>(u.pos-new Vector2(-6,1)).sqrMagnitude).FirstOrDefault();
                c.CallSupport(injured?.pos??new Vector2(-6,1));
                Debug.Log($"REVIEW wings repair={s.repairReady[0]-s.time} at {injured?.pos} kills={s.kills} shots={s.shots.Count}");
            }
            if(At(52.27f)){
                c.CancelPlace();c.Team(1);Behold(new Vector2(-7,46),22);
                Tag("B 塔","北方高地","登上高地可增加 4 米视野");
                Aim(new Vector2(w*.73f,h*.53f));
            }
            if(At(54.19f))Behold(new Vector2(-2,49),15);
            if(At(56.73f)){
                c.Team(2);Behold(new Vector2(-4,-48),20);
                Tag("C 塔","南路部队侧击","火箭车能越过岩脊轰击目标");
            }
            if(At(58.72f))Behold(new Vector2(3,-48),15.7f);
            if(At(60.39f)){
                c.SelectAll();c.Overview();
                Tag("Home","俯瞰全图，掌握三条战线","滚轮拉近，中键拖动镜头");
            }
            if(At(62.06f)){
                Tag("F1","指挥手册   /   开矿演练","在主菜单开启半速实战教学");
                Debug.Log($"REVIEW wings result={s.kills}/{s.losses} towers={string.Join("/",s.points.Select(p=>p.owner))}");
            }
            riverMouse=Vector2.Lerp(riverFrom,riverTarget,Mathf.SmoothStep(0,1,(t-riverAt)/riverDuration));
            bool right=chartAttack||Down(3.12f,1.81f)||Down(30.18f);
            SendPointer(riverMouse,right||Down(9.12f)||Down(11.42f)||Down(23.77f),right);
            c.Ui.Finger(riverMouse,"Pointer");
            c.Ui.ReelScale();
        }
    }
}
#endif
