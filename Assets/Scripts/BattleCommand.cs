using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Unity.Cinemachine;
using System;
using System.Collections.Generic;
using static Strait.Palette;

namespace Strait
{
    [DefaultExecutionOrder(20)]
    public sealed class BattleCommand : MonoBehaviour
    {
        [Header("Local skirmish")]
        [Range(900,9500)] public int startingFunds=2950;
        [Range(35,240)] public float secondsToFirstWave=85;
        [Range(.5f,2)] public float simulationSpeed=1;
        [Range(9,24)] public float cameraHeight=14;
        [Range(10,65)] public float panSpeed=27;
        public Skirmish Battle {get;private set;}
        public FieldAudio Sound {get;private set;}
        public CommandPanel Ui {get;private set;}
        public Camera Lens {get;private set;}
        public Troop Focus {get;private set;}
        public Troop Hover {get;private set;}
        public Kind? Blueprint {get;private set;}
        public bool March {get;private set;}
        public Vector2 Cursor {get;private set;}
        public Vector2 Centre {get;private set;}
        public Vector2 Landing {get;private set;}
        public bool Dragging {get;private set;}
        public Vector2 Anchor {get;private set;}
        public int Selected {get;private set;}
        public float Zoom {get;private set;}
        public static readonly Vector2 Turntable=new Vector2(-10,-6.4f);
        public Kind Exhibit {get;private set;}=Kind.Lancer;
        static readonly Kind[] Showcase={Kind.Lancer,Kind.Rifle,Kind.Grenadier,Kind.Kite,Kind.Volley,Kind.Mule,
            Kind.Barracks,Kind.Foundry,Kind.Smelter,Kind.Dynamo,Kind.Sentry,Kind.Relay,Kind.Bastion};
        public void Cycle(int delta){
            int count=Showcase.Length;
            Exhibit=Showcase[(Array.IndexOf(Showcase,Exhibit)+count+delta)%count];
            ResetRound(Phase.Briefing);Sound.Click();
        }
        public float Bearing {get;private set;}=-32;
        public bool TouchControls;
        public bool Training {get;private set;}
        public bool Muted {get;private set;}

        FrontView board;
        CinemachineCamera rig;
        InputActionMap controls;
        Vector2 pan,wanted;
        float wheel,height,spin,lastPress;
        bool leftDown,leftUp,rightDown,middleDown,middleUp,panning,armed,shift,control;
        Vector2 lastPointer;
        Troop clicked;
        readonly List<Action> buttons=new();
        readonly List<Troop>[] teams={new(),new(),new(),new(),new()};
        readonly List<RaycastResult> hits=new();
        readonly List<Troop> group=new();
        Transform basin;
        readonly List<(InputAction action,Action<InputAction.CallbackContext> act)> callbacks=new();

        void Awake(){
            TouchControls=Application.isMobilePlatform;
            Application.targetFrameRate=60;
            Lens=Camera.main;
            basin=GameObject.Find("Basin 09")?.transform;
            if(!Lens.GetComponent<CinemachineBrain>())Lens.gameObject.AddComponent<CinemachineBrain>();
            rig=new GameObject("Strategic camera").AddComponent<CinemachineCamera>();
            rig.Lens.ModeOverride=LensSettings.OverrideModes.Orthographic;
            rig.Lens.NearClipPlane=.3f;rig.Lens.FarClipPlane=180;
            if(!EventSystem.current)new GameObject("Command inputs",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Sound=new FieldAudio(gameObject);
            var p=new GameObject("Battalions").transform;p.SetParent(transform);
            board=new FrontView(p);
            Ui=new CommandPanel(this);
            ResetRound(Phase.Briefing);
        }
        void OnEnable(){
            void Listen(string name,Action<InputAction.CallbackContext> callback){
                var a=InputSystem.actions.FindAction(name,true);a.Enable();a.performed+=callback;a.canceled+=callback;callbacks.Add((a,callback));
            }
            Listen("UI/Point",c=>{if(c.performed)Cursor=c.ReadValue<Vector2>();});
            Listen("UI/Click",c=>{if(c.ReadValueAsButton())leftDown=true;else leftUp=true;});
            Listen("UI/RightClick",c=>{if(c.ReadValueAsButton())rightDown=true;});
            Listen("UI/MiddleClick",c=>{if(c.ReadValueAsButton())middleDown=true;else middleUp=true;});
            Listen("UI/ScrollWheel",c=>{if(c.performed)wheel+=c.ReadValue<Vector2>().y;});
            Listen("Player/Move",c=>pan=c.ReadValue<Vector2>());
            controls=new InputActionMap("Command hotkeys");
            void Bind(string path,Action press){
                var act=controls.AddAction(path,InputActionType.Button,"<Keyboard>/"+path);
                act.performed+=_=>buttons.Add(press);
            }
            Bind("escape",Escape);Bind("space",Home);Bind("f",SelectAll);
            Bind("g",()=>{if(Selected>0)AttackMode();});
            Bind("x",Halt);Bind("enter",()=>{if(Battle.phase==Phase.Briefing)StartRound();});
            Bind("q",()=>{if(Battle.phase==Phase.Briefing)Cycle(-1);else spin=-1;});
            Bind("e",()=>{if(Battle.phase==Phase.Briefing)Cycle(1);else spin=1;});
            Bind("r",()=>{if(Battle.phase==Phase.Defeat || Battle.phase==Phase.Victory)StartRound();});
            for(int i=0;i<5;i++){int n=i; Bind((i+1).ToString(),()=>Team(n));}
            var s=controls.AddAction("add",InputActionType.Button,"<Keyboard>/shift");
            s.performed+=_=>shift=true;s.canceled+=_=>shift=false;
            var b=controls.AddAction("bind",InputActionType.Button,"<Keyboard>/ctrl");b.AddBinding("<Keyboard>/leftMeta");
            b.performed+=_=>control=true;b.canceled+=_=>control=false;
            controls.Enable();
        }
        void OnDisable(){
            foreach(var p in callbacks){p.action.performed-=p.act;p.action.canceled-=p.act;}
            callbacks.Clear();controls?.Disable();controls?.Dispose();Time.timeScale=1;
        }
        void OnDestroy(){board?.Dispose();Sound?.Dispose();Ui?.Dispose();}
        void ResetRound(Phase phase){
            board.Clear();Focus=Hover=clicked=null;Selected=0;Blueprint=null;March=false;armed=panning=Dragging=false;
            foreach(var list in teams)list.Clear();
            // Keep the preview clear at low angles, whatever the current orbit.
            if(basin){
                bool showMap=phase!=Phase.Briefing;
                foreach(Transform prop in basin)
                    if(prop.name!="Coast" && prop.gameObject.activeSelf!=showMap)prop.gameObject.SetActive(showMap);
            }
            Battle=new Skirmish(basin);Battle.funds[0]=startingFunds+(Training?1800:0);
            Battle.waveTime=secondsToFirstWave*(Training?2:1);Battle.fx=Effects;
            Zoom=height=cameraHeight;Bearing=-32;wanted=Centre=new Vector2(-28,-15);
            Time.timeScale=1;Battle.phase=phase;Sound.SetGain(false);
            if(phase==Phase.Briefing){
                foreach(var u in Battle.units)u.visible=false;
                var model=Battle.Spawn(Exhibit,0,Turntable);
                model.heading=model.building?-18:Exhibit.Infantry()?126:112;
                model.aim=model.building?-18:Exhibit.Infantry()?119:104;
            }
            if(phase==Phase.Running)Battle.Note("先建涡轮电站，再建战车厂。矿车会自动交矿。",7);
            board.Sync(Battle,null,0);UpdateCamera(0);Ui.Transition();
        }
        void Effects(ActionFx what,Vector2 pos,Kind k){
            board.Hit(what,pos,k);Sound.Play(what,pos);
            if(what==ActionFx.Income)Ui.Credit(pos);
        }
        public void Difficulty(){Training=!Training;Sound.Click();}
        public void StartRound()=>ResetRound(Phase.Running);
        public void Title()=>ResetRound(Phase.Briefing);
        public void Pause(){
            if(Battle.phase!=Phase.Paused && Battle.phase!=Phase.Running)return;
            bool stop=Battle.phase==Phase.Running;
            Battle.phase=stop?Phase.Paused:Phase.Running;
            armed=Dragging=panning=false;
            Time.timeScale=stop?0:1;Sound.SetGain(stop);Ui.Transition();
        }
        public void Escape(){
            if(Ui.Guide){Ui.ToggleGuide();return;}
            if(Blueprint.HasValue||March){CancelPlace();return;}
            Pause();
        }
        public void Home(){LookAt(Battle.headquarters[0].pos+new Vector2(4,1));}
        public void LookAt(Vector2 p){wanted=Grid.Clamp(p);}
        public void MoveLens(float delta){height=Mathf.Clamp(height+delta,2.45f,27);}
        public void Mute(){Muted=!Muted;AudioListener.volume=Muted?0:1;}
        public void Choose(Kind k){
            var s=Battle;var need=s.Need(k);
            if(need!=null){s.Note(need);return;}
            if(k.Info().speed>0){s.Order(k);return;}
            if(k.Info().price>s.funds[0]){s.Note("资金不足，等待矿车回厂");return;}
            Blueprint=k;March=false;
            s.Note("左键确认位置   /   右键取消");
        }
        public void CancelPlace(){Blueprint=null;March=false;board.Preview(null,default,false);}
        public void AttackMode(){
            if(Selected==0)return;
            CancelPlace();March=true;Battle.Note("点击目的地，部队将沿途迎敌");
        }
        public void Halt(){
            foreach(var u in Battle.units)if(u.selected)u.Stop();
            CancelPlace();Battle.Note("已停止前进");
        }
        void SelectNone(){
            foreach(var u in Battle.units)u.selected=false;
            Focus=null;Selected=0;
        }
        void Recount(){
            Selected=0;Focus=null;
            foreach(var u in Battle.units)if(u.selected && u.alive){Focus??=u;Selected++;}
            if(Selected==0)March=false;
        }
        public void SelectAll(){
            if(Battle.phase!=Phase.Running)return;
            CancelPlace();SelectNone();
            foreach(var u in Battle.units)if(u.alive&&u.side==0 && u.weapon&&!u.building)u.selected=true;
            Recount();Sound.Click();
        }
        void Team(int n){
            if(Battle.phase!=Phase.Running)return;
            var g=teams[n];g.RemoveAll(u=>!u.alive);
            if(control){
                g.Clear();foreach(var u in Battle.units)if(u.selected&&!u.building)g.Add(u);
                Battle.Note("编队 "+(n+1)+"   /   "+g.Count+" 个单位");return;
            }
            if(g.Count==0)return;
            SelectNone();foreach(var u in g)u.selected=true;
            Recount();
        }
        public Vector2 Ground(Vector2 point){
            Ray ray=Lens.ScreenPointToRay(point);
            return (ray.origin-ray.direction*(ray.origin.y/ray.direction.y)).XZ();
        }
        public Vector2 Project(Vector2 point,float elevation=0)=>(Vector2)Lens.WorldToScreenPoint(point.Ground(elevation));
        Troop Pick(Vector2 screen){
            Troop best=null;float score=1.2f;
            foreach(var u in Battle.units){
                if(!u.alive||!u.visible)continue;
                float r=Mathf.Max(13,Screen.height*u.spec.radius*.59f/Zoom);
                Vector2 basePoint=Project(u.pos),top=Project(u.pos,u.building?3.6f:1.53f);
                float x=(screen.x-basePoint.x)/r,y=(screen.y-Mathf.Clamp(screen.y,basePoint.y,top.y))/r;
                float d=x*x+y*y;
                if(d<score){best=u;score=d;}
            }
            return best;
        }
        void Select(Vector2 a,Vector2 b,bool drag){
            if(!shift)SelectNone();
            if(drag){
                if(Focus!=null&&Focus.building)SelectNone();
                Rect bounds=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
                foreach(var u in Battle.units)if(u.side==0&&!u.building && bounds.Contains(Project(u.pos,.87f)))u.selected=true;
            }else if(Hover!=null && Hover.side==0){
                if(Hover.building||Focus?.building==true)SelectNone();
                Hover.selected=!(shift&&Hover.selected);
                if(!Hover.building&&clicked==Hover&&Time.unscaledTime-lastPress<.31f)
                    foreach(var u in Battle.units)if(u.side==0 && u.kind==Hover.kind)u.selected=true;
                clicked=Hover;lastPress=Time.unscaledTime;
            }
            Recount();if(Selected>0)Sound.Click();
        }
        public void Send(Vector2 where,bool attack,Troop target=null){
            if(Focus==null)return;
            if(Focus.building){
                if(Focus.kind==Kind.Foundry||Focus.kind==Kind.Barracks){Battle.rally=Grid.Clamp(where);Battle.Note("已设集结点");board.Mark(where,Gold);}
                return;
            }
            group.Clear();
            foreach(var u in Battle.units)if(u.selected&&!u.building&&u.alive)group.Add(u);
            int cols=Mathf.CeilToInt(Mathf.Sqrt(group.Count));
            Vector2 center=Vector2.zero;
            foreach(var u in group)center+=u.pos;
            Vector2 axis=(where-center/Mathf.Max(1,group.Count)).normalized;
            if(axis.sqrMagnitude<.1f)axis=Vector2.up;
            var cross=new Vector2(axis.y,-axis.x);
            var dests=new List<Vector2>();
            for(int i=0;i<group.Count;i++){
                float lateral=(i%cols-(Mathf.Min(cols,group.Count-i/cols*cols)-1)*.5f)*2.94f;
                dests.Add(Grid.Clamp(where+cross*lateral-axis*(i/cols*2.97f)));
            }
            foreach(var u in group){
                int nearest=0;float distance=float.MaxValue;
                for(int j=0;j<dests.Count;j++){float d=(dests[j]-u.pos).sqrMagnitude;if(d<distance){distance=d;nearest=j;}}
                u.Go(dests[nearest],attack,u.weapon?target:null);dests.RemoveAt(nearest);
            }
            board.Mark(where,target!=null?Enemy:attack?Gold:Aqua);
            Sound.Play(ActionFx.Move,where);March=false;
        }
        bool OnUI(){
            var es=EventSystem.current;if(!es)return false;
            hits.Clear();es.RaycastAll(new PointerEventData(es){position=Cursor},hits);
            return hits.Count>0;
        }
        void Pointer(float dt){
            var s=Battle;var over=OnUI();
            if(!over&&wheel!=0)MoveLens(-Mathf.Sign(wheel)*Mathf.Min(2.9f,Mathf.Max(.47f,Mathf.Abs(wheel)*.067f)));
            if(middleDown && !over){panning=true;lastPointer=Cursor;}
            if(middleUp)panning=false;
            if(panning){LookAt(wanted+Ground(lastPointer)-Ground(Cursor));lastPointer=Cursor;}
            Hover=over?null:Pick(Cursor);
            var pos=Ground(Cursor);
            Landing=new Vector2(Mathf.Round(pos.x),Mathf.Round(pos.y));
            if(rightDown&&!over){
                if(Blueprint.HasValue||March)CancelPlace();
                else Send(pos,false,Hover?.side==1?Hover:null);
            }
            if(leftDown&&!over){
                armed=true;Anchor=Cursor;
            }
            Dragging=armed&&(Anchor-Cursor).sqrMagnitude>49;
            if(leftUp){
                if(armed&&!over){
                    if(Blueprint.HasValue){if(s.Place(Blueprint.Value,Landing))CancelPlace();}
                    else if(March || (Hover?.side==1&&Selected>0)|| (TouchControls&&Selected>0&&!Dragging&&Hover==null))
                        Send(pos,March,Hover?.side==1?Hover:null);
                    else Select(Anchor,Cursor,Dragging);
                }
                armed=false;Dragging=false;
            }
            board.Preview(over?null:Blueprint,Landing,Blueprint.HasValue&&s.Invalid(Blueprint.Value,Landing)==null);
        }
        void UpdateCamera(float dt){
            Vector3 focus;float yaw,tilt;
            if(Battle.phase==Phase.Briefing){
                bool foot=Exhibit.Infantry(),baseModel=Exhibit.Info().speed==0;
                yaw=-30+Mathf.Sin(Time.unscaledTime*.206f)*(foot?22:17);tilt=foot?11:baseModel?33:26;
                float size=foot?1.26f:baseModel?5.56f:Exhibit==Kind.Kite?2.57f:3.04f;
                Zoom=size*Mathf.Clamp(1.77f/Lens.aspect,.96f,2.23f);
                float offset=foot?.898f:baseModel?2.65f:Exhibit==Kind.Volley||Exhibit==Kind.Mule?1.48f:1.26f;
                focus=Turntable.Ground(offset)-Quaternion.Euler(0,yaw,0)*Vector3.right*Zoom*Lens.aspect*.337f;
            } else {
                Bearing+=spin*15; spin=0;
                yaw=Bearing;tilt=43;
                var basis=Quaternion.Euler(0,yaw,0);
                wanted=Grid.Clamp(wanted+(basis*pan.Ground()).XZ()*dt*panSpeed*Mathf.Sqrt(height/14));
                Centre=Vector2.Lerp(Centre,wanted,1-Mathf.Exp(-dt*14));
                Zoom=Mathf.Lerp(Zoom,height,1-Mathf.Exp(-dt*13));
                focus=Centre.Ground()+basis*Vector3.right*Zoom*.293f;
            }
            Quaternion rot=Quaternion.Euler(tilt,yaw,0);
            rig.Lens.OrthographicSize=Zoom;
            rig.transform.SetPositionAndRotation(focus-rot*Vector3.forward*64,rot);
        }
        void Update(){
            float dt=Mathf.Min(.082f,Time.unscaledDeltaTime);
            foreach(var command in buttons)command();
            buttons.Clear();
            if(Battle.phase==Phase.Running){
                Pointer(dt);Recount();
                float remaining=dt*simulationSpeed;
                while(remaining>0){float step=Mathf.Min(.03333f,remaining);Battle.Tick(step);remaining-=step;}
                if(Battle.phase!=Phase.Running){Time.timeScale=0;CancelPlace();Ui.Transition();Sound.Play(Battle.phase==Phase.Victory?ActionFx.Capture:ActionFx.Alert,default);}
            }
            leftDown=leftUp=rightDown=middleUp=middleDown=false;wheel=0;
            bool hold=Battle.phase==Phase.Paused||Battle.phase==Phase.Defeat||Battle.phase==Phase.Victory;
            if(!hold)UpdateCamera(dt);
            board.Sync(Battle,Hover,hold?0:dt);
        }
        void LateUpdate(){Ui.Draw();}
    }
    static class Axis
    {
        public static Vector2 XZ(this Vector3 p)=>new Vector2(p.x,p.z);
    }
}
