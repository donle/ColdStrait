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
    public sealed partial class BattleCommand : MonoBehaviour
    {
        [Header("Local skirmish")]
        [Range(900,9500)] public int startingFunds=2950;
        [Range(35,240)] public float secondsToFirstWave=85;
        [Range(.5f,2)] public float simulationSpeed=1;
        [Range(12,35)] public float cameraHeight=22;
        public const float MaxLens=196,MinLens=2.45f;
        public float LensLimit=>Plan.FreeStart?MaxLens:Plan.Wide?113:44;
        float orientation;
        public bool TrackingShip {get;private set;}
        Vector2 beforeShip;
        float previousHeading,previousHeight;
        [Range(10,65)] public float panSpeed=27;
        public Skirmish Battle {get;private set;}
        public FieldAudio Sound {get;private set;}
        public CommandPanel Ui {get;private set;}
        public Camera Lens {get;private set;}
        public Troop Focus {get;private set;}
        public Troop Hover {get;private set;}
        public Kind? Blueprint {get;private set;}
        bool checking;
        public Troop Inspected {
            get {
                if(!checking||Ui.Blocked||Pointing||Dragging||!Aiming||Battle.phase!=Phase.Running)return null;
                var u=Hover??(Selected==1?Focus:null);
                return u!=null&&u.alive&&u.visible?u:null;
            }
        }
        public void JumpToRaid(){
            if(Battle.phase!=Phase.Running||Ui.Blocked||Loading)return;
            var hit=Battle.Distress;
            if(hit==null){Home();return;}
            LookAt(hit.pos);height=Mathf.Clamp(height,14,21);
            spin=0;
        }
        public Vector2 Cursor {get;private set;}
        public Vector2 Centre {get;private set;}
        public Vector2 Landing {get;private set;}
        public bool Dragging {get;private set;}
        public Vector2 Anchor {get;private set;}
        public int Selected {get;private set;}
        public float Zoom {get;private set;}
        public static readonly Vector2 Turntable=new Vector2(-10,-6.4f);
        public Kind Exhibit {get;private set;}=Kind.Lancer;
        public RiflePreview Pose=>board.PreviewMode;
        public bool CloseUp {get;private set;}
        public bool ShowConcept {get;private set;}
        public bool Workshop=>board.Workshop;
        public void Floor(){if(Battle.phase==Phase.Briefing&&!ShowConcept)board.Floor(Exhibit);}
        public bool Comparing=>Pose==RiflePreview.Original;
        public bool HasOriginal=>board.HasOriginal(Exhibit);
        public bool HasMotion=>Exhibit.Info().speed>0||Exhibit==Kind.Sentry||Exhibit==Kind.Battery;
        public int ExhibitNumber=>Array.IndexOf(Showcase,Exhibit)+1;
        public void Inspect(){
            if(Battle.phase!=Phase.Briefing)return;
            if(ShowConcept){Art(false);return;}
            CloseUp=!CloseUp;
        }
        float aimView, orbit, elevation, drift;
        bool turning, manualAngle;
        public void Orbit(float angle,float tiltDelta=0){
            manualAngle=true;orbit=angle;elevation=Mathf.Clamp(tiltDelta,-14,31);
        }
        public void RestoreView(){
            turning=manualAngle=false;
            orbit=elevation=aimView=drift=0;
            CloseUp=false;
        }
        public void Art(bool show){
            if(Battle.phase!=Phase.Briefing)return;
            if(show&&Exhibit.Marine()){Orbit(122);return;}
            ShowConcept=show;
            turning=false;
        }
        public void TryPose(RiflePreview state){
            if(Battle.phase!=Phase.Briefing)return;
            if(state==RiflePreview.Original&&!HasOriginal){ShowConcept=false;Orbit(33,30);return;}
            bool swap=Comparing!=(state==RiflePreview.Original);
            if(state==RiflePreview.Original)board.RivalExhibit=false;
            ShowConcept=false;
            if(!swap&&Pose==state)return;
            board.PreviewMode=state;
            if(swap){aimView=0;ResetRound(Phase.Briefing);}
        }
        public static readonly Kind[] Showcase={Kind.Lancer,Kind.Kite,Kind.Volley,Kind.Mule,
            Kind.Rifle,Kind.Grenadier,Kind.Bastion,Kind.Barracks,Kind.Sentry,Kind.Relay,
            Kind.Dynamo,Kind.Smelter,Kind.Foundry,Kind.Beacon,
            Kind.Cutter,Kind.Torpedo,Kind.Monitor,Kind.Ferry,Kind.Shipyard,Kind.Derrick,Kind.Battery};
        public void Review(Kind kind){
            if(Battle.phase!=Phase.Briefing)return;
            RestoreView();
            if(kind.Marine())ShowConcept=false;
            if(!Comparing||!board.HasOriginal(kind))board.PreviewMode=RiflePreview.Ready;
            board.RivalExhibit=false;Exhibit=kind;
            ResetRound(Phase.Briefing);
        }
        public void Cycle(int delta){
            int count=Showcase.Length;
            Review(Showcase[((Array.IndexOf(Showcase,Exhibit)+delta)%count+count)%count]);
        }
        public float Bearing {get;private set;}=-32;
        public bool TouchControls;
        public bool Muted {get;private set;}

        FrontView board;
        internal (int born,int reused) ModelCounts=>(board.Created,board.Reused);
        OrderCursor pointer;
        CinemachineCamera rig;
        InputActionMap controls;
        Vector2 pan,wanted;
        float wheel,height,spin,lastPress;
        bool leftDown,leftUp,rightDown,rightUp,middleDown,middleUp,panning,armed,shift,control;
        Vector2 lastPointer;
        Troop clicked;
        // Input System can deliver down and up in one update. Read modifiers at
        // the trigger edge, before a later event in that update changes them.
        readonly struct Modifiers
        {
            public readonly bool ctrl,shift,alt;
            public Modifiers(bool ctrl,bool shift,bool alt){
                this.ctrl=ctrl;this.shift=shift;this.alt=alt;
            }
        }
        Modifiers Snapshot(Keyboard keys){
            if(keys==null)return new Modifiers(control,shift,checking);
            return new Modifiers(keys.ctrlKey.isPressed||keys.leftMetaKey.isPressed||keys.rightMetaKey.isPressed,
                keys.shiftKey.isPressed,keys.altKey.isPressed);
        }
        readonly List<(Action<Modifiers> fire,Modifiers keys)> buttons=new(12);
        Modifiers leftKeys;
        bool rightShift,rightAlt,liningUp;
        Troop lineLeader;
        Vector2 lineAnchor;
        public Vector2 FormationAnchor {get;private set;}
        public bool SettingFront=>liningUp&&(Cursor-lineAnchor).sqrMagnitude>=100;
        public ushort FrontCode {
            get{
                if(!SettingFront)return 0;
                var direction=Ground(Cursor)-FormationAnchor;
                if(direction.sqrMagnitude<.0025f)return 0;
                int a=Mathf.RoundToInt(Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg);
                return (ushort)((a+360)%360+1);
            }
        }
        Modifiers ClickKeys=>leftUp?leftKeys:new Modifiers(control,shift,checking);
        void BindChord(string path,Action<Modifiers> press){
            var act=controls.AddAction(path,InputActionType.Button,"<Keyboard>/"+path);
            act.performed+=ctx=>buttons.Add((press,Snapshot(ctx.control.device as Keyboard)));
        }
        int lastGroup=-1;
        float recalled,lastArmy=-1;
        readonly List<RaycastResult> hits=new();
        PointerEventData pointerEvent;
        Transform basin;
        readonly List<(InputAction action,Action<InputAction.CallbackContext> act)> callbacks=new();

        void Awake(){
            TouchControls=Application.isMobilePlatform;
            ClassicKeys=PlayerPrefs.GetInt("strait.keys",0)==0;
            Video=new FrameBudget();Link=new DuelLink();
            Lens=Camera.main;
            basin=GameObject.Find("Basin 09")?.transform;
            if(!Lens.GetComponent<CinemachineBrain>())Lens.gameObject.AddComponent<CinemachineBrain>();
            rig=new GameObject("Strategic camera").AddComponent<CinemachineCamera>();
            rig.Lens.ModeOverride=LensSettings.OverrideModes.Orthographic;
            rig.Lens.NearClipPlane=.3f;rig.Lens.FarClipPlane=565;
            if(!EventSystem.current)new GameObject("Command inputs",typeof(EventSystem),typeof(InputSystemUIInputModule));
            Sound=new FieldAudio(gameObject);
            Muted=PlayerPrefs.GetInt("strait.muted")==1;AudioListener.volume=Muted?0:1;
            var p=new GameObject("Battalions").transform;p.SetParent(transform);
            board=new FrontView(p){PreviewShot=Sound.PreviewShot};board.InstallPost(basin);
            Ui=new CommandPanel(this);
            if(!TouchControls)pointer=new OrderCursor();
            ResetRound(Phase.Briefing);
#if ENABLE_MONO
            Battle.PrepareNavigation();
#endif
        }
        void OnEnable(){
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=BeforeCamera;
            void Listen(string name,Action<InputAction.CallbackContext> callback){
                var a=InputSystem.actions.FindAction(name,true);a.Enable();a.performed+=callback;a.canceled+=callback;callbacks.Add((a,callback));
            }
            Listen("UI/Point",c=>{if(c.performed)Cursor=c.ReadValue<Vector2>();});
            Listen("UI/Click",c=>{
                if(c.ReadValueAsButton())leftDown=true;
                else {leftUp=true;leftKeys=Snapshot(Keyboard.current);}
            });
            Listen("UI/RightClick",c=>{
                if(c.ReadValueAsButton()){rightDown=true;var keys=Snapshot(Keyboard.current);rightShift=keys.shift;rightAlt=keys.alt;}
                else rightUp=true;
            });
            Listen("UI/MiddleClick",c=>{if(c.ReadValueAsButton())middleDown=true;else middleUp=true;});
            Listen("UI/ScrollWheel",c=>{if(c.performed)wheel+=c.ReadValue<Vector2>().y;});
            Listen("Player/Move",c=>pan=c.ReadValue<Vector2>());
            controls=new InputActionMap("Command hotkeys");
            void Bind(string path,Action press)=>BindChord(path,_=>press());
            Bind("escape",Escape);
            BindChord("space",keys=>{
                if(keys.shift&&CanAct&&Plan.FreeStart)CycleOutpost();
                else if(CanAct||Replaying)Home();
            });
            BindOrders(Bind);
            BindChord("enter",keys=>Ui.ConfirmKey(keys.shift));
            Bind("upArrow",()=>Ui.Navigate(-1));Bind("downArrow",()=>Ui.Navigate(1));
            Bind("leftArrow",()=>Ui.Adjust(-1));Bind("rightArrow",()=>Ui.Adjust(1));
            Bind("q",()=>{if(Gallery)Cycle(-1);else if(Battle.phase==Phase.Running)spin=-1;});
            Bind("e",()=>{if(Gallery)Cycle(1);else if(Battle.phase==Phase.Running)spin=1;});
            BindChord("b",keys=>{if(Gallery)Floor();else if(CanAct){if(Plan.Sea&&keys.alt)Port();else Ui.Tab(false);}});
            BindChord("u",keys=>{if(CanAct){if(Plan.Sea&&(keys.alt||Focus?.kind==Kind.Shipyard))Ui.Navy();else Ui.Tab(true);}});
            BindChord("c",keys=>{if(Ui.Planning&&keys.ctrl)Ui.CopyDrop();else if(Gallery)Art(!ShowConcept);else if(CanAct)FormationNext();});
            BindChord("v",keys=>{if(Ui.Planning&&keys.ctrl)Ui.PasteDrop();else if(Gallery)TryPose(Comparing?RiflePreview.Ready:RiflePreview.Original);else SupportMode(Support.Sweep);});
            Bind("z",()=>SupportMode(Support.Restore));
            Bind("tab",()=>Ui.ToggleMap());
            BindChord("o",m=>{if(m.alt&&Plan.Sea)HarbourMode();else if(m.shift&&Plan.FreeStart)OpenOutpost();else if(FleetSelected)FleetAction();else OpenMine();});
            Bind("f5",CycleMine);
            Bind("f6",()=>{if(CanAct&&Plan.Sea)SelectFleet();else Ui.WestBank();});
            Bind("f7",()=>{if(CanAct&&Plan.Sea)Port();else Ui.FreeLanding();});
            Bind("f8",()=>{if(CanAct&&Plan.Sea)Ui.Navy();else Ui.SeaLanding();});
            BindChord("t",keys=>{
                if(keys.shift||OrdersHeld)ToggleOrderPause();
                else if(!Ui.Guide&&!Ui.MapOpen)Speed();
            });
            Bind("f1",()=>{if(!Ui.MapOpen)Ui.ToggleGuide();});
            Bind("f3",()=>Video.ToggleMeter());
            var s=controls.AddAction("add",InputActionType.Button,"<Keyboard>/shift");
            s.performed+=_=>shift=true;s.canceled+=_=>{
                shift=false;
                // A final queued click can precede the release in this frame.
                if(chain&&!leftUp){Aim=OrderAim.None;chain=false;}
            };
            var b=controls.AddAction("bind",InputActionType.Button,"<Keyboard>/ctrl");b.AddBinding("<Keyboard>/leftMeta");b.AddBinding("<Keyboard>/rightMeta");
            b.performed+=_=>control=true;b.canceled+=_=>control=false;
            var inspect=controls.AddAction("inspect",InputActionType.Button,"<Keyboard>/leftAlt");
            inspect.AddBinding("<Keyboard>/rightAlt");
            inspect.performed+=_=>checking=true;inspect.canceled+=_=>checking=false;
            controls.Enable();
        }
        void OnDisable(){
            pointer?.Reset();
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            foreach(var p in callbacks){p.action.performed-=p.act;p.action.canceled-=p.act;}
            callbacks.Clear();controls?.Disable();controls?.Dispose();Time.timeScale=1;
        }
        void OnDestroy(){
            board?.Dispose();Sound?.Dispose();Ui?.Dispose();Video?.Dispose();Link?.Dispose();AudioListener.volume=1;
        }
        void OnApplicationFocus(bool focus){
            if(focus||Battle==null)return;
            buttons.Clear();
            if(chain){Aim=OrderAim.None;chain=false;}
            liningUp=armed=Dragging=panning=leftDown=leftUp=rightDown=middleDown=middleUp=shift=control=checking=false;pan=default;
        }
        void ResetRound(Phase phase){
            board.Clear();board.Stage(phase==Phase.Briefing,Exhibit);Focus=Hover=clicked=null;Selected=0;Blueprint=null;Aim=OrderAim.None;chain=false;FlagUntil=0;liningUp=armed=panning=Dragging=false;
            foreach(var list in teams)list.Clear();
            lastGroup=-1;lastArmy=lastFleet=-1;lastPort=0;nextOutpost=0;lastDeposit=-1;
            Aiming=false;Request=Support.None;switchedAt=Time.frameCount;OnlineMenu=leaving=false;
            accumulator=0;Rate=1;OrdersHeld=false;Shape=Formation.Wedge;spin=0;
            int local=Plan.duel&&!Link.Host?1:0;
            Battle=new Skirmish(Plan,basin,local,Plan.duel?2950:record?.initialFunds??startingFunds,Plan.duel?85:record?.firstWave??secondsToFirstWave);
            if(!Loading){Battle.fx=Effects;Battle.supportFx=SupportEffects;}
            if(phase==Phase.Running&&!Loading&&!Replaying&&(Plan.extraGroups>0||Plan.FreeStart&&!Plan.Build)){
                // The industrial opening trades the first wing's two vehicles
                // for an extra miner. Keep subsequent wings intact.
                int rank=Plan.FreeStart&&Plan.opening==Opening.Industry?2:0;
                foreach(var unit in Battle.units)if(unit.side==local&&unit.alive&&!unit.building){
                    if(unit.kind.Vessel())teams[8].Add(unit);
                    else if(unit.weapon)teams[rank++/10].Add(unit);
                }
            }
            Home();Zoom=height;Centre=wanted;Bearing=orientation;
            Time.timeScale=1;Battle.phase=phase;Video.Reset();Sound.SetGain(false);board.Configure(Battle);
            if(phase==Phase.Briefing){
                foreach(var u in Battle.units)u.visible=false;
                var model=Battle.Spawn(Exhibit,0,Turntable);
                model.heading=Exhibit.Infantry()?126:model.building&&Exhibit!=Kind.Sentry&&Exhibit!=Kind.Shipyard&&Exhibit!=Kind.Battery?0:180;
                model.aim=model.heading;
                if(Exhibit==Kind.Mule)model.ore=340;
            }
            if(phase==Phase.Running)Battle.Note(Replaying?"战术回放   /   可自由移动镜头":Plan.BriefOrder(ClassicKeys?"A":"G"),6);
            UpdateCamera(0);board.Detail(Zoom,Lens);board.Sync(Battle,null,0);Ui.Transition();
        }
        void Effects(ActionFx what,Vector2 pos,Kind k){
            board.Hit(what,pos,k);Sound.Play(what,pos,k);
            if(what==ActionFx.Income)Ui.Credit(pos,k==Kind.Derrick?Skirmish.OilYield:Battle.lastIncome);
        }
        public void Escape(){
            if(Loading)return;
            if(Ui.Back())return;
            if(Battle.phase==Phase.Briefing){
                if(ShowConcept)Art(false);
                else if(Comparing)TryPose(RiflePreview.Ready);
                else Ui.Main();
                return;
            }
            if(Pointing){CancelPlace();return;}
            if(Battle.phase==Phase.Victory||Battle.phase==Phase.Defeat){Title();return;}
            Pause();
        }
        // Frame the home base and the centre line on both sides of the strait.
        // Include the actual wings and launch slip in the first view, then
        // keep that local framing when Space is pressed after troops move.
        Skirmish framedCoast;
        Vector2 openingCentre;
        float openingSize,openingYaw;
        void FitCoast(){
            if(framedCoast!=Battle){
                framedCoast=Battle;
                float best=float.MaxValue;
                for(int view=0;view<5;view++){
                    float yaw=view switch{0=>-14,1=>0,2=>14,3=>-27,_=>27};
                    var basis=Quaternion.Euler(0,yaw,0);
                    Vector2 right=(basis*Vector3.right).XZ(),forward=(basis*Vector3.forward).XZ();
                    float left=999,east=-999,top=-999,bottom=999;
                    foreach(var u in Battle.units){
                        if(!u.alive||u.side!=Battle.player)continue;
                        float x=Vector2.Dot(u.pos,right),y=Vector2.Dot(u.pos,forward);
                        float rise=u.kind.Marine()?FieldLayout.Waterline:Battle.layout.Elevation(u.pos);
                        float margin=u.spec.radius+(u.kind.Vessel()?1.42f:.95f);
                        left=Mathf.Min(left,x-margin);east=Mathf.Max(east,x+margin);
                        top=Mathf.Max(top,y+margin+(rise+(u.building?4f:1.85f))*.75f);
                        bottom=Mathf.Min(bottom,y-margin+rise*.67f);
                    }
                    float size=Mathf.Max(height,Mathf.Max((east-left)/(1.74f*Lens.aspect),(top-bottom)*.593f));
                    float cost=size+.45f*view;
                    if(cost>=best)continue;
                    best=cost;openingCentre=right*((left+east)*.5f)+forward*((top+bottom)*.5f-.075f*size);
                    openingYaw=yaw;openingSize=Mathf.Min(size,LensLimit);
                }
            }
            wanted=openingCentre;orientation=openingYaw;height=openingSize;
        }
        public void Home(){
            TrackingShip=false;
            int side=Battle.player==0?1:-1;
            if(Plan.FreeStart){
                var home=Battle.layout.Base(Battle.player);
                var vanguard=(Battle.layout.Base(Battle.Opponent)-home).normalized;
                orientation=-14;
                height=(Plan.Build?24:Plan.extraGroups>=5?34:31)*Mathf.Clamp(1.63f/Lens.aspect,1f,1.24f);
                wanted=home+vanguard*(Plan.Build?4:8)+Vector2.down*2;
                if(Plan.Sea&&!Plan.Build)FitCoast();
                spin=0;return;
            }
            if(Plan.Wide){
                orientation=side==1?-19:161;
                height=(Plan.Build?23:27.6f)*Mathf.Clamp(1.63f/Lens.aspect,1f,1.22f);
                wanted=(Plan.Build?new Vector2(-80,-1):new Vector2(-67,-1))*side;
                return;
            }
            orientation=side==1?-32:148;
            height=Mathf.Min(LensLimit,cameraHeight*Mathf.Clamp(1.56f/Lens.aspect,1f,1.23f));
            wanted=new Vector2(-16.7f,-8.25f)*side;
        }
        public void Overview(){
            if(Battle.phase!=Phase.Running||Ui.Blocked||Loading)return;
            // A diagonal camera crops two opposing corners. Use the tactical chart's axes
            // and reserve a margin for the command instruments on a narrow display.
            TrackingShip=false;
            bool dock=Plan.sector==Sector.Harbour;
            wanted=dock?new Vector2(0,2.9f):Vector2.zero;
            height=Plan.FreeStart?Mathf.Clamp(192/Mathf.Max(1,Lens.aspect),144,LensLimit):
                Plan.Wide?Mathf.Clamp(124/Mathf.Max(1,Lens.aspect),78,LensLimit):Mathf.Clamp(56.8f/Mathf.Max(1,Lens.aspect),dock?42:36,LensLimit);
            orientation=Plan.FreeStart||Battle.player==0?0:180;
            spin=0;
        }
        public void LookAt(Vector2 p){TrackingShip=false;wanted=Battle.layout.Clamp(p);}
        public void LocateShip(){
            if(Plan.mode!=Operation.Lifeline||Battle.phase!=Phase.Running||Ui.Blocked)return;
            TrackingShip=!TrackingShip;
            if(TrackingShip){
                beforeShip=wanted;previousHeight=height;previousHeading=orientation;
                orientation=-12;height=13.45f;
            }else{
                wanted=beforeShip;height=previousHeight;orientation=previousHeading;
            }
            spin=0;
        }
        static float Elevation(float distance)=>Mathf.Lerp(41,53,Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,31,distance)))+8*Mathf.SmoothStep(0,1,Mathf.InverseLerp(44,88,distance));
        public void MoveLens(float delta,bool atCursor=false){
            float next=Mathf.Clamp(height+delta,MinLens,LensLimit);
            if(TrackingShip){height=Mathf.Clamp(next,4.6f,25);return;}
            if(atCursor&&next!=height){
                // Preserve the ground point under the wheel, including the change in pitch.
                float u=(Cursor.x*2/Screen.width-1)*Lens.aspect,v=Cursor.y*2/Screen.height-1;
                float extent(float z)=>z/Mathf.Sin(Elevation(z)*Mathf.Deg2Rad);
                var shift=new Vector3((height-next)*u,0,(extent(height)-extent(next))*v);
                wanted+=(Quaternion.Euler(0,Bearing,0)*shift).XZ();
            }
            height=next;
        }
        Vector2 Constrain(Vector2 aim){
            float inset=Mathf.Max(0,height-11);
            float x=Battle.layout.X-Mathf.Min(Battle.layout.X-4,inset*Mathf.Min(Lens.aspect,1.9f)*.7f);
            float z=Mathf.Max(3,Battle.layout.Z-inset*.91f);
            return new Vector2(Mathf.Clamp(aim.x,-x,x),Mathf.Clamp(aim.y,-z,z));
        }
        public void Mute(){Muted=!Muted;AudioListener.volume=Muted?0:1;PlayerPrefs.SetInt("strait.muted",Muted?1:0);}
        void SelectNone(){
            foreach(var u in Battle.units)u.selected=false;
            Focus=null;Selected=0;
        }
        void Recount(){
            Selected=0;Focus=null;
            foreach(var u in Battle.units)if(u.selected && u.alive){Focus??=u;Selected++;}
            if(Selected==0&&(Ordering||PlacingProducerFlag||Aim==OrderAim.Landing||Aim==OrderAim.Prospect||Aim==OrderAim.Charter)){Aim=OrderAim.None;chain=false;}
        }
        public void SelectAll(){
            if(!CanAct)return;
            CancelPlace();SelectNone();
            foreach(var u in Battle.units)if(u.alive&&u.side==Battle.player&&u.weapon&&!u.building&&!u.kind.Vessel())u.selected=true;
            Recount();Sound.Click();
            if(FieldTime.Now-lastArmy<.37f)FrameSelection();
            lastArmy=FieldTime.Now;
        }
        // Fit the selected formation to the current yaw. Leave extra room for
        // the minimap and order strip, and clamp the camera before testing.
        public void FrameSelection(){
            if(!CanAct||Selected==0)return;
            var basis=Quaternion.Euler(0,orientation,0);
            Vector2 side=(basis*Vector3.right).XZ(),forward=(basis*Vector3.forward).XZ();
            Vector2 low=Vector2.positiveInfinity,high=Vector2.negativeInfinity;
            foreach(var u in Battle.units)if(u.selected&&u.alive){
                var centre=new Vector2(Vector2.Dot(u.pos,side),Vector2.Dot(u.pos,forward));
                var pad=Vector2.one*(u.spec.radius+.9f);
                low=Vector2.Min(low,centre-pad);high=Vector2.Max(high,centre+pad);
            }
            if(!float.IsFinite(low.x))return;
            Ui.Fold();TrackingShip=false;spin=0;
            var mid=(low+high)*.5f;
            for(float z=Focus.building?13:Selected>12?18:Selected>1?14:10;z<=LensLimit;z+=.5f){
                height=z;
                float pitch=Mathf.Sin(Elevation(z)*Mathf.Deg2Rad);
                var anchor=Constrain(side*mid.x+forward*(mid.y-.07f*z/pitch));
                float x=Vector2.Dot(anchor,side),y=Vector2.Dot(anchor,forward);
                if(Mathf.Max(high.x-x,x-low.x)>z*Lens.aspect*.9f||
                    (high.y-y)*pitch+1.4f>z*.78f||(y-low.y)*pitch>z*.58f)continue;
                wanted=anchor;
                return;
            }
            Overview();
        }
        public Vector2 Ground(Vector2 point){
            Ray ray=Lens.ScreenPointToRay(point);
            var plane=ray.origin-ray.direction*(ray.origin.y/ray.direction.y);
            Vector2 pointOnMap=plane.XZ();
            if(Plan.FreeStart){
                // Fixed-point iteration overshoots on a steep coastal bluff.
                // Bracket the intersection in the field's known height range.
                var rayStep=ray.direction.XZ()/ray.direction.y;
                if(Plan.Sea){
                    // Open water sits below the zero plane. Keep bridge decks
                    // pickable from above and resolve the hull's real waterline
                    // everywhere else, including at close inspection zoom.
                    var surface=pointOnMap+rayStep*FieldLayout.Waterline;
                    if(Battle.Sea.Water(surface)&&Battle.grid.Crossing(surface)==0&&
                        Battle.layout.Elevation(pointOnMap)<=0)return surface;
                }
                if(Battle.layout.Elevation(pointOnMap)>0){
                    float lo=0,hi=5.1f;
                    for(int i=0;i<12;i++){
                        float h=(lo+hi)*.5f;
                        if(Battle.layout.Elevation(pointOnMap+rayStep*h)>h)lo=h;
                        else hi=h;
                    }
                    pointOnMap+=rayStep*((lo+hi)*.5f);
                }
            }else if(Plan.Wide&&Mathf.Abs(pointOnMap.y)>25){
                for(int i=0;i<5;i++){
                    float h=Battle.layout.Elevation(pointOnMap);
                    pointOnMap=(plane+ray.direction*(h/ray.direction.y)).XZ();
                    if(h<.001f)break;
                }
            }
            return pointOnMap;
        }
        public Vector2 Project(Vector2 point,float elevation=0)=>(Vector2)Lens.WorldToScreenPoint(Battle.layout.World(point,elevation));
        public Vector2 ProjectSea(Vector2 p,float h=0)=>(Vector2)Lens.WorldToScreenPoint(p.Ground(FieldLayout.Waterline+h));
        public Vector2 ProjectUnit(Troop u,float elevation=0)=>(Vector2)Lens.WorldToScreenPoint(Battle.layout.OnSurface(u.kind,u.pos,elevation));
        Troop Pick(Vector2 screen){
            Troop best=null;float score=1.2f;
            foreach(var u in Battle.units){
                if(!u.alive||!u.visible)continue;
                float r=Mathf.Max(13,Screen.height*u.spec.radius*.59f/Zoom);
                Vector2 basePoint=ProjectUnit(u),top=ProjectUnit(u,u.building?3.6f:1.53f);
                float x=(screen.x-basePoint.x)/r,y=(screen.y-Mathf.Clamp(screen.y,basePoint.y,top.y))/r;
                float d=x*x+y*y;
                if(d<score){best=u;score=d;}
            }
            return best;
        }
        void Select(Vector2 a,Vector2 b,bool drag){
            var keys=ClickKeys;
            if(!keys.shift)SelectNone();
            if(drag){
                if(Focus!=null&&Focus.building)SelectNone();
                Rect bounds=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
                foreach(var u in Battle.units)if(u.alive&&u.side==Battle.player&&!u.building&&bounds.Contains(ProjectUnit(u,.87f)))u.selected=true;
            }else if(Hover!=null && Hover.side==Battle.player){
                if(Hover.building||Focus?.building==true)SelectNone();
                bool sameKind=!Hover.building&&(keys.ctrl||clicked==Hover&&FieldTime.Now-lastPress<.31f);
                if(sameKind){
                    bool keep=!(keys.shift&&Hover.selected);
                    foreach(var u in Battle.units)if(u.alive&&u.side==Battle.player&&u.kind==Hover.kind){
                        Vector2 p=ProjectUnit(u,.85f);
                        if(p.x>=0&&p.x<Screen.width&&p.y>=0&&p.y<Screen.height)u.selected=keep;
                    }
                }else Hover.selected=!(keys.shift&&Hover.selected);
                clicked=Hover;lastPress=FieldTime.Now;
            }
            Recount();if(Selected>0)Sound.Click();
        }
        internal void InspectStructure(Troop site){
            if(site!=null&&site.building)InspectFriendly(site);
        }
        internal void InspectFriendly(Troop site){
            if(!CanAct||site==null||!site.alive||site.side!=Battle.player)return;
            CancelPlace();SelectNone();site.selected=true;Recount();LookAt(site.pos);
        }
        public void SelectKind(Kind kind){
            if(!CanAct)return;
            bool remove=ClickKeys.shift,filtering=Selected>1||remove;
            foreach(var u in Battle.units)
                u.selected=(!filtering||u.selected)&&u.side==Battle.player&&u.alive&&!u.building&&(remove?u.kind!=kind:u.kind==kind);
            Recount();
        }
        bool OnUI(){
            var es=EventSystem.current;if(!es)return false;
            pointerEvent??=new PointerEventData(es);pointerEvent.Reset();pointerEvent.position=Cursor;
            hits.Clear();es.RaycastAll(pointerEvent,hits);
            return hits.Count>0;
        }
        public bool Aiming {get;private set;}
        public void SuppressPointer(){switchedAt=Time.frameCount;ResetPointer();}
        public void ResetPointer(){
            liningUp=armed=Dragging=panning=Aiming=false;Hover=null;
            board.Preview(null,default,false);board.Target(Support.None,default);
        }
        void Pointer(float dt){
            var s=Battle;var over=OnUI();Aiming=!over;
            if(!over&&wheel!=0)MoveLens(-Mathf.Sign(wheel)*Mathf.Clamp(Mathf.Abs(wheel)*.059f,.46f,Mathf.Max(1f,height*.135f)),true);
            if(middleDown && !over){panning=true;lastPointer=Cursor;}
            if(middleUp)panning=false;
            if(panning){LookAt(wanted+Ground(lastPointer)-Ground(Cursor));lastPointer=Cursor;}
            Hover=over?null:Pick(Cursor);
            if(Replaying)return;
            if((leftDown||rightDown)&&!over&&Ui.SuppliesOpen)Ui.Fold();
            var pos=Ground(Cursor);
            Landing=new Vector2(Mathf.Round(pos.x),Mathf.Round(pos.y));
            if(!over&&Blueprint is Kind building&&building.Offshore())Landing=s.SnapHarbour(building,Landing);
            HarbourPreview=!over&&Aim==OrderAim.Charter?s.ExpeditionPort(pos):default;
            if(HarbourPreview.Valid)Landing=HarbourPreview.sea;
            if(rightDown&&!over){
                if(Pointing)CancelPlace();
                else if(s.plan.Sea&&NavalContext(pos,Hover))liningUp=false;
                else if(CanAct&&Focus!=null&&!Focus.building&&(Focus.weapon||Focus.kind==Kind.Ferry)&&Hover?.side!=Battle.Opponent){
                    lineLeader=Focus;lineAnchor=Cursor;liningUp=true;
                    FormationAnchor=s.layout.Clamp(pos);
                }else Send(pos,false,Hover?.side==Battle.Opponent?Hover:null);
            }
            if(liningUp){
                if(leftDown||middleDown||Focus!=lineLeader||!CanAct)liningUp=false;
                else if(rightUp){
                    if(!over)Route(FormationAnchor,Directive.Move,null,FrontCode);
                    liningUp=false;
                }
            }
            if(leftDown&&!over){
                armed=true;Anchor=Cursor;
            }
            Dragging=armed&&(Anchor-Cursor).sqrMagnitude>49;
            if(leftUp){
                if(armed&&!over){
                    if(Request!=Support.None)CallSupport(pos);
                    else if(Blueprint.HasValue){
                        if(s.Invalid(Blueprint.Value,Landing,preview:true) is string reason)s.Note(reason);
                        else if(Issue(new FieldOrder{action=Directive.Build,kind=Blueprint.Value,point=Landing})&&!ClickKeys.shift)CancelPlace();
                    }
                    else if(Aim!=OrderAim.None)Destination(pos,Hover?.side==Battle.Opponent?Hover:null);
                    else if(TouchControls&&Selected>0&&!Dragging&&NavalContext(pos,Hover))armed=false;
                    else if((Hover?.side==Battle.Opponent&&Selected>0&&!Dragging)||(TouchControls&&Selected>0&&!Dragging&&Hover==null))
                        Send(pos,false,Hover?.side==Battle.Opponent?Hover:null);
                    else Select(Anchor,Cursor,Dragging);
                }
                armed=false;Dragging=false;
            }
            board.Target(over?Support.None:Request,s.layout.Clamp(pos));
            if(!over&&Aim==OrderAim.Charter)
                board.Preview(Kind.Shipyard,Landing,HarbourPreview.Valid,true);
            else if(!over&&Aim==OrderAim.Outpost)
                board.Preview(Kind.Relay,Landing,s.CampError(Landing)==null,true);
            else board.Preview(over?null:Blueprint,Landing,Blueprint.HasValue&&s.Invalid(Blueprint.Value,Landing,preview:true)==null);
        }
        void ReviewInput(){
            if(!Gallery||Ui.Guide||Ui.IndexOpen||ShowConcept){turning=false;return;}
            if(leftDown&&!OnUI()){turning=true;lastPointer=Cursor;}
            if(leftUp)turning=false;
            if(turning){
                var delta=Cursor-lastPointer;
                if(delta.sqrMagnitude>.1f){
                    if(!manualAngle)orbit=Drift();
                    Orbit(orbit-delta.x*.32f,elevation+delta.y*.17f);
                }
                lastPointer=Cursor;
            }
            if(rightDown&&!OnUI())RestoreView();
            if(Mathf.Abs(wheel)>.1f&&!OnUI())CloseUp=wheel>0;
        }
        float Drift()=>Mathf.Sin(drift*.236f)*(Exhibit.Infantry()?11:10);
        // Initial elevation and distance were fitted to each silhouette's projected extent.
        static (float centre,float size) Framing(Kind kind,bool original){
            // The historical models have different heights and silhouettes.
            // Frame them independently so the top row of controls stays clear.
            if(original){
                switch(kind){
                    case Kind.Relay: return (2.81f,5.26f);
                    case Kind.Smelter: return (2.485f,5.595f);
                    case Kind.Barracks: return (1.60f,4.14f);
                }
            }
            return kind switch{
                Kind.Kite=>(1.177f,2.332f), Kind.Lancer=>(1.103f,2.698f), Kind.Mule=>(1.334f,3.451f),
                Kind.Volley=>(1.373f,3.044f),Kind.Dynamo=>(1.821f,4.286f),Kind.Barracks=>(1.39f,3.938f),
                Kind.Bastion=>(2.313f,5.49f),Kind.Beacon=>(2.431f,4.578f),Kind.Sentry=>(1.044f,2.578f),
                Kind.Relay=>(1.721f,4.151f),Kind.Smelter=>(1.757f,4.922f),Kind.Foundry=>(2.093f,5.586f),
                Kind.Cutter=>(.97f,2.75f),Kind.Torpedo=>(.77f,2.69f),Kind.Monitor=>(1.15f,3.52f),
                Kind.Ferry=>(.88f,3.12f),Kind.Battery=>(1.14f,3.14f),Kind.Derrick=>(2.19f,4.85f),
                Kind.Shipyard=>(1.75f,5.5f),_=>(.921f,1.287f)};
        }
        void UpdateCamera(float dt){
            Vector3 focus;float yaw,tilt;
            if(Battle.phase==Phase.Briefing){
                bool foot=Exhibit.Infantry();
                if(!manualAngle&&!ShowConcept&&!Video.Reduced)drift+=dt;
                var (offset,size)=Framing(Exhibit,Comparing);
                aimView=Mathf.MoveTowards(aimView,Pose==RiflePreview.Fire?1:0,dt*2.3f);
                yaw=(foot?(Exhibit==Kind.Grenadier?-82-aimView*12:-23+aimView*16):-33)+(manualAngle?orbit:Drift());
                tilt=foot?(CloseUp?4.4f:7):Exhibit.Info().speed==0&&Exhibit!=Kind.Sentry?31:26;
                tilt=Mathf.Clamp(tilt+elevation,2,68);
                if(CloseUp){
                    if(foot){size=.687f;offset=1.358f;}
                    else {size*=.674f;offset+=.175f;}
                }
                if(Comparing&&!foot)size*=1.065f;
                if(!CloseUp)size*=foot?1.034f:1.052f;
                float aspect=Lens.aspect;
                float cover=CommandPanel.DossierWidth/Mathf.Max(900f,1344f/aspect);
                float room=Mathf.Max(.28f,aspect-cover);
                Zoom=size*Mathf.Clamp((foot?.743f:1.031f)/room,1,2.66f);
                if(manualAngle&&!CloseUp){
                    if(foot)Zoom*=1+.107f*Mathf.Clamp01(elevation/31);
                    else Zoom=Mathf.Max(Zoom,board.InspectionSize(yaw,tilt,offset,room));
                }
                float framing=cover/aspect;
                if(foot&&CloseUp)framing+=(Exhibit==Kind.Grenadier?.08f:-.058f)*aimView;
                focus=Turntable.Ground(offset-.038f*Zoom)-Quaternion.Euler(0,yaw,0)*Vector3.right*Zoom*aspect*framing;
            } else {
                orientation+=spin*15;spin=0;
                float delta=Mathf.DeltaAngle(Bearing,orientation);
                Bearing=Video.Reduced||Mathf.Abs(delta)<.04f?orientation:Bearing+delta*(1-Mathf.Exp(-dt*13));
                yaw=Bearing;
                var basis=Quaternion.Euler(0,yaw,0);
                Vector2 move=PanInput;
                if(move.sqrMagnitude>.02f)TrackingShip=false;
                if(TrackingShip)wanted=Ship+(basis*Vector3.forward).XZ()*height*.4f;
                else wanted=Constrain(wanted+(basis*move.Ground()).XZ()*dt*panSpeed*Mathf.Sqrt(height/14));
                float ease=Video.Reduced?1:1-Mathf.Exp(-dt*14);
                Centre=Vector2.Lerp(Centre,wanted,ease);
                Zoom=Mathf.Lerp(Zoom,height,ease);
                tilt=Elevation(Zoom);focus=Centre.Ground();
            }
            Quaternion rot=Quaternion.Euler(tilt,yaw,0);
            rig.Lens.OrthographicSize=Zoom;
            rig.transform.SetPositionAndRotation(focus-rot*Vector3.forward*Mathf.Max(64,Zoom*1.38f),rot);
        }
        void Update(){
            float dt=Mathf.Min(.10f,FieldTime.Delta);
            foreach(var command in buttons)command.fire(command.keys);
            buttons.Clear();Connection();
            bool running=Battle.phase==Phase.Running, gallery=Gallery;
            Sound.Tick(this,dt);
            if(Loading){
                RestoreCheckpoint();
            }else if(running&&Time.frameCount!=switchedAt){
                if(!Ui.Blocked)Pointer(dt);else liningUp=false;
                if(!OrdersHeld&&(!Plan.duel||Link.Host)){
                    accumulator+=dt*(Plan.duel?1:Rate*simulationSpeed);
                    while(accumulator>=Skirmish.Step&&Battle.phase==Phase.Running){
                        if(Plan.duel){
                            Link.Tick(Battle);
                            if(!Link.Playing){string issue=Link.Problem;Title();Ui.ShowError(issue);break;}
                        }else{
                            if(Replaying)record.Feed(Battle);
                            Battle.Tick(Skirmish.Step);
                            if(Replaying&&(Battle.ticks>=record.until||Battle.phase!=Phase.Running)&&
                               (Battle.ticks!=record.until||record.signature!=DuelLink.Signature(Battle)||Battle.phase==Phase.Running)){
                                Title();Ui.ShowError("回放与当前战局数据不符，已停止");break;
                            }
                        }
                        accumulator-=Skirmish.Step;
                    }
                }
                Recount();
                if(Battle.phase==Phase.Victory||Battle.phase==Phase.Defeat)EndRound();
            }
            if(gallery&&Time.frameCount!=switchedAt)ReviewInput();
            if(chain&&!shift){Aim=OrderAim.None;chain=false;}
            if(rightUp||!running)liningUp=false;
            leftDown=leftUp=rightDown=rightUp=middleUp=middleDown=false;wheel=0;
            bool hold=Battle.phase!=Phase.Running&&Battle.phase!=Phase.Briefing;
            bool visible=Battle.phase!=Phase.Briefing||Gallery;
            if(Lens.enabled!=visible)Lens.enabled=visible;
            if(!visible||Loading||hold)return;
            if(!Ui.Blocked)UpdateCamera(dt);
            if(Battle.phase==Phase.Running)board.Detail(Zoom,Lens);
            if(Plan.duel&&!Link.Host)accumulator=Mathf.Min(Skirmish.Step,accumulator+dt);
            long measured=FieldBenchmark.Stamp();
            board.Sync(Battle,Hover,OrdersHeld?0:dt*Rate,accumulator/Skirmish.Step);
            board.Range(Inspected,Aiming&&Blueprint==Kind.Sentry&&!Ui.Blocked,Landing);
            FieldBenchmark.Scene(measured);
        }
        void BeforeCamera(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera){
            if(camera==Lens&&Battle!=null&&!Loading&&Battle.phase!=Phase.Briefing)board.DrawScenery(camera,Zoom);
        }
        void LateUpdate(){
            Video.Update(Battle.phase==Phase.Running&&!Loading);
            long measured=FieldBenchmark.Stamp();
            Ui.Draw();pointer?.Step(this);
            FieldBenchmark.Interface(measured);
        }
    }
    // UI, controls and presentation continue through pause. In fixed-rate captures
    // Unity's unscaled clock still measures encoding time instead of frame time.
    static class FieldTime
    {
        public static float Delta=>Time.captureDeltaTime>0?Time.captureDeltaTime:Time.unscaledDeltaTime;
        public static float Now=>Time.captureDeltaTime>0?Time.frameCount*Time.captureDeltaTime:Time.unscaledTime;
    }
    static class Axis
    {
        public static Vector2 XZ(this Vector3 p)=>new Vector2(p.x,p.z);
    }
}
