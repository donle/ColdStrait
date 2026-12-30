using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    // Eight continuous annular sectors and an open centre, drawn without an off-screen texture.
    public sealed class CommandWheel : ScopeGraphic
    {
        public const int Sections=8;
        public const float Slice=360f/Sections;
        public int hot=-1;
        public static Vector2 Angle(float degrees){
            float a=Mathf.Deg2Rad*degrees;
            return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }
        void Arc(float start,float finish,float inner,float outer,Color c,int count){
            var a=Angle(start);
            for(int j=1;j<=count;j++){
                var b=Angle(Mathf.Lerp(start,finish,(float)j/count));
                Quad(inner*a,outer*a,outer*b,inner*b,c);a=b;
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            pen=vh;vh.Clear();
            Arc(-180,180,0,157,Dark.Opacity(.66f),80);
            Arc(-180,180,0,60,Dark.Opacity(.91f),60);
            Ring(Vector2.zero,60,1.4f,Aqua.Opacity(.62f),60);
            for(int i=0;i<Sections;i++){
                bool lit=i==hot;float centre=i*Slice,inner=lit?64:66,outer=lit?159:150;
                const float half=Slice/2-1;
                var tint=lit?Gold:Ink.Opacity(.96f);
                Arc(centre-half,centre+half,inner,outer,tint,17);
                Arc(centre-half+.1f,centre+half-.1f,outer-3.4f,outer,lit?Color.white:Aqua.Opacity(.54f),17);
                Arc(centre-half+1.3f,centre+half-1.3f,inner,inner+1.5f,lit?Paper:Edge,16);
                for(int j=-3;j<=3;j++){
                    var dir=Angle(centre+5*j);
                    Stroke((outer+4)*dir,(outer+(j==0?12:7))*dir,1.45f,lit?Gold:Silver.Opacity(.45f));
                }
            }
            pen=null;
        }
    }

    public sealed partial class CommandPanel
    {
        enum Call{Advance,Travel,Mend,Form,Hold,Scan,Select,Training,Building,Base,Rally,Service,Patrol,Stop,Regroup,Branch,Local,Unload,Oil,Ships,Fleet,Charter}
        const int Slots=CommandWheel.Sections;
        RectTransform commandRing,ringRoot;
        CommandWheel wheel;
        Label shortOrder,orderHint,orderKey;
        readonly Label[] callNames=new Label[Slots];
        readonly Insignia[] callSigns=new Insignia[Slots];
        readonly Call[] calls=new Call[Slots];
        Vector2 ringTarget;
        float wheelTime;
        bool needsPoint;
        public bool WheelOpen=>ringRoot&&ringRoot.gameObject.activeSelf;
        void BuildWheel(){
            ringRoot=Layer(hud,"Context wheel");
            var outside=Shade(ringRoot,Dark.Opacity(.18f),true);
            Hook(outside,EventTriggerType.PointerClick,e=>{
                if(!WheelOpen)return;
                if(Primary(e)){HoverRing();Dispatch(wheel.hot);}
                else CloseRing();
            });
            commandRing=Box(ringRoot,"Sector controls",0,0,334,334);
            commandRing.pivot=new Vector2(.5f,.5f);
            wheel=Layer(commandRing,"Rotor").gameObject.AddComponent<CommandWheel>();
            wheel.rectTransform.pivot=new Vector2(.5f,.5f);Stretch(wheel.rectTransform);
            wheel.raycastTarget=false;
            for(int i=0;i<Slots;i++){
                Vector2 p=CommandWheel.Angle(i*CommandWheel.Slice)*108;
                var node=Box(commandRing,"Sector "+i,p.x-42,-p.y-27,84,54,.5f,.5f);
                callSigns[i]=Glyph(node,Sign.Badge,28,1,28,Aqua);
                callNames[i]=Text(node,"",0,30,84,23,15,Paper,Centred,true);
            }
            orderKey=Text(commandRing,"R",131,111,72,39,18,Gold,Centred,true);
            shortOrder=Text(commandRing,"指令",108,147,118,38,21,Paper,Centred,true);
            orderHint=Text(commandRing,"取消",108,185,118,30,13,Silver,Centred);
            Visible(ringRoot,false);
        }
        static (Sign sign,string title,string note) Icon(Call choice)=>choice switch{
            Call.Charter=>(Sign.Anchor,"建港","派登陆艇建港并卸载"),
                Call.Unload=>(Sign.Ferry,"登陆","靠岸放下部队"),
            Call.Oil=>(Sign.Oil,"开采","派舰占领油田"),
            Call.Ships=>(Sign.Anchor,"海军","建造与造船"),
            Call.Fleet=>(Sign.Ferry,"舰队","选中所有船只"),
            Call.Advance=>(Sign.March,"进攻","沿途迎敌"),
            Call.Travel=>(Sign.Forward,"移动","前往该处"),
            Call.Mend=>(Sign.Medic,"抢修","范围恢复"),
            Call.Form=>(Sign.Group,"队形","切换队形"),
            Call.Hold=>(Sign.Shield,"坚守","原地开火"),
            Call.Stop=>(Sign.Stop,"停止","取消路线"),
            Call.Patrol=>(Sign.Patrol,"巡逻","沿线往返"),
            Call.Regroup=>(Sign.Muster,"集合","前往集合点"),
            Call.Scan=>(Sign.Scan,"侦察","照亮 10 秒"),
            Call.Select=>(Sign.Squad,"陆军","选中陆战部队"),
            Call.Building=>(Sign.Plant,"基建","建造设施"),
            Call.Training=>(Sign.Rival,"部队","生产单位"),
            Call.Rally=>(Sign.Flag,"插旗","陆军集结点"),
            Call.Local=>(Sign.Plant,"独立旗","仅限本处增援"),
            Call.Branch=>(Sign.Flag,"分路","兵种集结点"),
            Call.Service=>(Sign.Medic,"维修","切换维修"),
            _=>(Sign.Home,"基地","返回基地")
        };
        string Shortcut(Call choice)=>choice switch{
            Call.Advance=>game.ClassicKeys?"A":"G",Call.Stop=>game.ClassicKeys?"S":"X",
            Call.Hold=>game.ClassicKeys?"H":"N",Call.Patrol=>game.ClassicKeys?"P":"L",
            Call.Travel=>"M",Call.Form=>"C",Call.Scan=>"V",Call.Mend=>"Z",Call.Regroup=>"J",
            Call.Rally=>"Y",Call.Branch=>"R",Call.Local=>"Alt+R",Call.Select=>"F",Call.Training=>"U",Call.Building=>"B",
            Call.Charter=>"Alt+O",Call.Unload=>"O",Call.Oil=>game.HasLandingParty?"":"O",Call.Ships=>"F8",Call.Fleet=>"F6",
            Call.Base=>"空格",_=>""
        };
        public void ToggleWheel(bool fromButton=false){
            if(WheelOpen){CloseRing();return;}
            if(!game.CanAct||MapOpen||game.Dragging)return;
            bool active=game.Focus!=null,mobile=active&&!game.Focus.building;
            if(mobile){
                calls[0]=game.Focus.weapon||game.Selected>1?Call.Advance:Call.Select;
                calls[1]=Call.Travel;calls[2]=Call.Patrol;calls[3]=Call.Hold;
                calls[4]=Call.Stop;calls[5]=Call.Form;calls[6]=Call.Regroup;calls[7]=Call.Rally;
            }else{
                calls[0]=game.ProducerSelected?Call.Branch:Call.Select;
                calls[1]=Call.Training;calls[2]=Call.Building;calls[3]=Call.Mend;
                calls[4]=active?Call.Service:Call.Base;calls[5]=game.ProducerSelected?Call.Local:Call.Scan;
                calls[6]=Call.Regroup;calls[7]=Call.Rally;
            }
            if(game.FleetSelected){
                calls[7]=Call.Oil;
                if(game.HasLandingParty)calls[3]=Call.Unload;
                if(game.HasFerry)calls[6]=Call.Charter;
                if(!game.Focus.weapon&&game.Selected==1)calls[0]=Call.Fleet;
            }else if(s.plan.Sea&&!mobile){
                if(game.Focus?.kind==Kind.Shipyard){calls[1]=Call.Ships;calls[7]=Call.Fleet;}
                else if(!game.ProducerSelected)calls[7]=Call.Ships;
            }
            for(int i=0;i<Slots;i++){
                var info=Icon(calls[i]);
                callSigns[i].symbol=info.sign;callSigns[i].SetVerticesDirty();
                callNames[i].text=info.title;
            }
            needsPoint=fromButton||!game.Aiming;
            Vector2 pixel=fromButton?new Vector2(Screen.width*.5f,Screen.height*.5f):game.Cursor;
            ringTarget=game.Battle.layout.Clamp(game.Ground(pixel));
            var point=Local(pixel);
            commandRing.anchoredPosition=new Vector2(Mathf.Clamp(point.x,178,hud.rect.width-178),Mathf.Clamp(point.y,-hud.rect.height+178,-178));
            wheelTime=FieldTime.Now;
            game.CancelPlace();game.ResetPointer();Fold();HideHint();
            Visible(ringRoot,true);wheel.hot=-2;HoverRing();
        }
        void CloseRing(){
            Visible(ringRoot,false);game.SuppressPointer();refresh=0;
        }
        void HoverRing(){
            var d=Local(game.Cursor)-commandRing.anchoredPosition;
            var angle=Mathf.Repeat(Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg+CommandWheel.Slice/2,360);
            int hot=d.sqrMagnitude<64*64||d.sqrMagnitude>177*177?-1:Mathf.Clamp((int)(angle/CommandWheel.Slice),0,Slots-1);
            float fraction=game.Video.Reduced?1:Mathf.SmoothStep(0,1,(FieldTime.Now-wheelTime)*8);
            commandRing.localScale=Vector3.one*Mathf.Lerp(.72f,1,fraction);
            if(wheel.hot==hot)return;
            wheel.hot=hot;wheel.SetVerticesDirty();
            for(int i=0;i<Slots;i++){
                callSigns[i].color=i==hot?Dark:Aqua;callNames[i].color=i==hot?Dark:Chalk;
            }
            orderKey.text=hot<0?game.ProducerSelected?"":"R":Shortcut(calls[hot]);
            shortOrder.text=hot<0?"指令":Icon(calls[hot]).title;
            orderHint.text=hot<0?"右键取消":Icon(calls[hot]).note;
        }
        void Dispatch(int n){
            CloseRing();if(n<0||!game.CanAct)return;
            game.Sound.Click();
            switch(calls[n]){
                case Call.Advance:if(needsPoint)game.AttackMode();else game.Send(ringTarget,true);break;
                case Call.Travel:if(needsPoint)game.MoveMode();else game.Send(ringTarget,false);break;
                case Call.Local:
                    game.SiteRallyMode();
                    if(!needsPoint)game.Destination(ringTarget);
                    break;
                case Call.Rally:case Call.Branch:
                    game.RallyMode(calls[n]==Call.Branch);
                    if(!needsPoint)game.Destination(ringTarget);
                    break;
                case Call.Patrol:
                    game.PatrolMode();
                    if(!needsPoint)game.Destination(ringTarget);
                    break;
                case Call.Regroup:
                    game.Regroup();
                    if(!needsPoint&&game.Aim==OrderAim.Regroup)game.Destination(ringTarget);
                    break;
                case Call.Mend:case Call.Scan:
                    game.SupportMode(calls[n]==Call.Scan?Support.Sweep:Support.Restore);
                    if(!needsPoint)game.CallSupport(ringTarget);
                    break;
                case Call.Form:game.FormationNext();break;
                case Call.Hold:game.Hold();break;
                case Call.Stop:game.Halt();break;
                case Call.Oil:case Call.Unload:case Call.Charter:
                    if(calls[n]==Call.Oil)game.OilMode();
                    else if(calls[n]==Call.Charter)game.HarbourMode();
                    else game.BeachMode();
                    if(!needsPoint)game.Destination(ringTarget);
                    break;
                case Call.Fleet:game.SelectFleet();break;
                case Call.Ships:Navy(true);break;
                case Call.Select:game.SelectAll();break;
                case Call.Training:Tab(true);break;
                case Call.Building:Tab(false);break;
                case Call.Service:
                    if(game.Focus?.hp==game.Focus?.spec.hp)s.Note("耐久完好");else game.Service();
                    break;
                case Call.Base:game.Home();break;
            }
        }
    }
}
