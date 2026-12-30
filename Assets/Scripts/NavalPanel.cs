using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        RectTransform shipping;
        Label offshore,portTitle,oilOrder;
        readonly Label[] concessions=new Label[10];
        void BuildNavalStrip(RectTransform finance){
            // While ships are selected, the economy strip switches from land
            // expansion to sea operations. Both share one small HUD footprint.
            shipping=Box(finance,"Offshore network",-1,47,367,32);
            var frame=Film(shipping,Carbon,true,7);frame.edge=Bezel;frame.rim=1;
            var ports=Plate(shipping,1,1,145,30,Color.clear,true,"Locate sea works");
            Glyph(ports.transform,Sign.Anchor,8,5,19,Aqua);
            portTitle=Text(ports.transform,"",29,0,113,30,14,Aqua,Centred,true);
            Explain(ports,"F7  轮巡船坞    /    选中登陆艇时点击这里建港");
            Hook(ports,EventTriggerType.PointerClick,e=>{if(Primary(e)){if(game.HasFerry&&game.FleetSelected)game.HarbourMode();else game.Port();game.SuppressPointer();}});
            Seam(shipping,148,7,18);
            var oil=Plate(shipping,151,1,115,30,Color.clear,true,"Secure an oilfield");
            Glyph(oil.transform,Sign.Oil,7,6,17,Gold);
            oilOrder=Text(oil.transform,"开采   650",25,0,87,30,14,Gold,Centred,true);
            Explain(oil,"派舰艇前往金色油田，抵达后自动施工");
            Hook(oil,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.OilMode();game.SuppressPointer();}});
            Seam(shipping,268,7,18);
            var chart=Plate(shipping,270,1,95,30,Color.clear,true,"Oil supply");
            offshore=Text(chart.transform,"",0,0,93,30,13,Aqua,Centred,true);
            Explain(chart,"查看海图   /   每座采油台供电时每 5 秒收入 90");
            Hook(chart,EventTriggerType.PointerClick,e=>{if(Primary(e))ToggleMap();});
            Visible(shipping,false);
        }
        void DrawNavalStrip(){
            bool fleet=s.plan.Sea&&!game.Replaying&&(game.FleetSelected||game.Focus?.kind.Marine()==true||
                game.Blueprint is Kind k&&k.Offshore()||game.Aim==OrderAim.Prospect);
            Visible(shipping,fleet);Visible(resourceBar,s.plan.Wide&&!game.Replaying&&!fleet);
            if(!fleet)return;
            int yards=s.Count(Kind.Shipyard,s.player,true);
            portTitle.color=game.Aim==OrderAim.Charter?Gold:Aqua;
            portTitle.text=game.HasFerry&&game.FleetSelected?"Alt+O  建港":yards>0?"F7  船坞   ×"+yards:"F7  建船坞";
            offshore.text="油田   "+s.Count(Kind.Derrick)+" / "+s.Sea.fields.Length;
            offshore.color=s.Low()?Enemy:Aqua;
            oilOrder.color=game.Aim==OrderAim.Prospect?Aqua:s.funds[s.player]<650?Silver:Gold;
        }
        void BindFields(){
            for(int i=0;i<concessions.Length;i++){
                var tag=concessions[i];
                bool show=s.plan.Sea&&i<s.Sea.fields.Length;
                Visible(tag,show);if(!show)continue;
                var coord=largeMap.At(s.Sea.fields[i]);
                tag.rectTransform.anchoredPosition=coord+new Vector2(-27,-9);
                tag.color=Gold;
            }
        }
        string FieldName(int index){
            var rig=s.Platform(index,s.player);
            string state;
            if(rig!=null)state=rig.side!=s.player?"敌方采油台":
                rig.constructing?"施工 "+Mathf.FloorToInt(rig.ready*100)+"%":s.Low()?"缺电停产":"每 5 秒  +"+Skirmish.OilYield;
            else if(game.Replaying)state="海上油田";
            else if(game.Aim==OrderAim.Prospect)state="左击派舰开采   650";
            else if(game.Blueprint==Kind.Derrick)state="左击建台   650";
            else if(!game.FleetSelected)state="选舰艇右击开采   650";
            else state=game.Appending?"松开 Shift 后右击开采":"右击开采   650";
            return $"{index+1:00} 号油田    /    "+state;
        }
        void NavalReadout(){
            for(int i=0;i<s.Sea.fields.Length&&i<concessions.Length;i++){
                var rig=s.Platform(i,s.player);
                concessions[i].color=rig==null?Gold:rig.side==s.player?Aqua:Enemy;
            }
            bool over=largeMap.GroundUnder(game.Cursor,out var where);
            int oil=over?s.Sea.Oil(where,game.Aim==OrderAim.Prospect?9:5.4f):-1;
            int hq=-1;
            if(over&&!game.Pointing&&oil<0)for(int i=0;i<2;i++){
                if((where-s.layout.Base(i)).sqrMagnitude<=49){hq=i;break;}
            }
            var gunnery=largeMap.SurveyGuns(hq);
            if(gunnery!=null)mapOrder.text=gunnery+"    /    仅计可见设施";
            else if(game.Aim==OrderAim.Charter)mapOrder.text=over&&s.ExpeditionPort(where).Valid?
                "左击派登陆艇建港   760    /    绿色区域可扩建    /    载兵时自动登陆":"请将光标移到目标海岸    /    右击取消";
            else if(oil>=0&&(!game.Pointing||game.Aim==OrderAim.Prospect))mapOrder.text=FieldName(oil);
            else if(game.Aim==OrderAim.Landing||game.Aim==OrderAim.Prospect)mapOrder.text=game.Instruction;
            else if((!over||s.NearestMine(where)<0)&&!game.Pointing&&!ReliefShown&&!game.Replaying){
                if(game.FleetSelected)mapOrder.text=game.HasLandingParty?
                    "右击油田开采    /    右击陆地登陆    /    Alt+O 建港    /    Shift 追加航线":
                    "右击油田开采    /    右击航行    /    Shift 追加航线    /    F6 选舰队";
                else mapOrder.text="金环为油田    /    菱形为矿区    /    F6 选舰队    /    数字切队    /    Alt 查看地形";
            }
        }
    }
}
