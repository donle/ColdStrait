using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class BattleCommand
    {
        // Number a destination only if all surviving group members have
        // orders leading there. A split group keeps its individual routes.
        internal bool TeamDestination(int index,out Vector2 point){
            point=default;
            bool found=false;
            foreach(var unit in teams[index]){
                if(!unit.alive)continue;
                if(!unit.directed||!unit.weapon&&unit.kind!=Kind.Ferry||unit.side!=Battle.player)return false;
                var goal=unit.escort!=null?(unit.escort.deposit<0?unit.escort.pad:Battle.layout.ore[unit.escort.deposit]):
                    unit.march?.anchor??unit.goal;
                foreach(var leg in unit.waypoints)goal=leg.formation?.anchor??leg.point;
                if(found&&(point-goal).sqrMagnitude>4)return false;
                point=goal;found=true;
            }
            return found;
        }
        // Group membership is local, like the camera. Clean casualties once on recall,
        // but omit them from the preview immediately.
        public (int count,Kind kind,bool active,float health) TeamStatus(int index){
            int size=0,primary=0,current=0,max=0;
            bool same=true;
            Kind icon=Kind.Rifle;
            foreach(var u in teams[index]){
                if(u.hp<=0)continue;
                if(!(u.aboard??u).selected)same=false;
                if(u.spec.hp>primary){icon=u.aboard?.kind??u.kind;primary=u.spec.hp;}
                current+=u.hp;max+=u.spec.hp;
                size++;
            }
            return (size,icon,same&&size>0&&size==Selected,max==0?0:(float)current/max);
        }
    }

    public sealed partial class CommandPanel
    {
        RectTransform transport,transportProgress,groupBar;
        Label shipState;
        Insignia hull;
        readonly DeckSurface[] shortcuts=new DeckSurface[BattleCommand.GroupCount];
        readonly RawImage[] leaders=new RawImage[BattleCommand.GroupCount];
        readonly Label[] strength=new Label[BattleCommand.GroupCount];
        readonly Image[] readiness=new Image[BattleCommand.GroupCount];
        int previousTransport;
        static readonly Color assigned=Hex("265568");
        void BuildStrips(RectTransform centre){
            // A single narrow status strip shares the same space as the three station keys.
            transport=Box(centre,"White Gull",24,51,228,35);
            var rail=Film(transport,Dark.Opacity(.975f),true,12);
            Hook(rail,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.Sound.Click();game.LocateShip();}});
            Explain(rail,"跟随白鸥号，再点返回战场");
            hull=Glyph(transport,Sign.Ferry,12,4,22,Aqua);
            shipState=Text(transport,"",39,0,179,27,14,Paper,Centred,true);
            Plate(transport,42,26,169,3,Rib);
            transportProgress=Plate(transport,42,26,0,3,Aqua).rectTransform;

            // Only show empty sockets during group assignment. The normal
            // command strip fits its contents, including on a narrow display.
            groupBar=Box(controls,"Assigned groups",0,-109,64,31,.5f,0);
            for(int i=0;i<shortcuts.Length;i++){
                int n=i;
                var tile=shortcuts[i]=PanelFace(groupBar,0,0,74,31,Dark,true,"Team "+(n+1));
                tile.cut=7;tile.rim=.8f;
                Hook(tile,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.Team(n);refresh=0;}});
                Explain(tile,"编队 "+BattleCommand.GroupKey(n)+"   /   双击定位    Shift 增编    Alt 独立编组");
                Text(tile.transform,BattleCommand.GroupKey(n),3,1,16,27,14,Gold,Centred,true);
                leaders[i]=Photo(tile.transform,18,2,32,22,null);
                strength[i]=Text(tile.transform,"",46,0,25,27,13,Paper,Centred,true);
                readiness[i]=Plate(tile.transform,16,25,48,2.2f,Mint);
            }
        }
        void DrawStrips(){
            if(s.plan.mode==Operation.Lifeline){
                float t=Mathf.Clamp01((s.time-44)/166f);
                bool moving=s.time>=44;
                shipState.text=game.TrackingShip?"返回作战视角":moving?"白鸥号   航程 "+Mathf.FloorToInt(t*100)+"%":"白鸥号    正在登船";
                Resize(transportProgress,169*(moving?t:s.time/44f),3);
                hull.color=game.TrackingShip?Gold:Aqua;
                int cue=t>.85f?3:t>.46f?2:moving?1:0;
                if(s.time<1)previousTransport=0;
                if(cue>previousTransport){
                    previousTransport=cue;
                    if(s.messageUntil<=s.time)s.Note(cue switch{
                        1=>"林岚  /  所有人已登船。白鸥号离港。",
                        2=>"林岚  /  驶过中段浮标，岸边还有炮火。",
                        _=>"林岚  /  看见出口的灯了，再撑一会儿。"
                    },4.5f);
                }
            }
            int used=0;
            if(!game.Replaying){
                for(int i=0;i<shortcuts.Length;i++){
                    var info=game.TeamStatus(i);
                    var tile=shortcuts[i];
                    bool empty=info.count==0;
                    Visible(tile,!empty||game.ShowSlots);if(empty&&!game.ShowSlots)continue;
                    tile.rectTransform.anchoredPosition=new Vector2(used++*76,0);
                    tile.color=empty?Dark.Opacity(.82f):info.active?assigned:Carbon;
                    Visible(leaders[i],!empty);
                    if(!empty)leaders[i].texture=art[info.kind];
                    strength[i].text=empty?"+":info.count.ToString();
                    strength[i].color=empty?Aqua:Paper;
                    Visible(readiness[i],!empty);
                    readiness[i].color=info.health<.3f?Fire:info.health<.6f?Gold:Mint;
                    Resize(readiness[i].rectTransform,47*info.health,2.2f);
                }
            }
            Visible(groupBar,used>0);
            if(used==0)return;
            Resize(groupBar,76*used-2,31);
            groupBar.anchoredPosition=new Vector2(1-used*38,game.Selected>0?111:44);
        }
    }
}
