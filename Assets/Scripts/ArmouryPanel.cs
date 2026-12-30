using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        public const float DossierWidth=434;
        Label modelShortcut,assetId,assetName,assetDetail,assetData,switchCaption;
        readonly Label[] specName=new Label[4],specValue=new Label[4];
        readonly CalibratedScale[] specBar=new CalibratedScale[4];
        readonly Insignia[] specIcon=new Insignia[4];
        Insignia allegiance;
        Image assetStrip;
        Button rival;
        void BuildArchive(){
            archiveSide=Box(brief,"Archive data",0,0,DossierWidth,0);
            archiveSide.anchorMin=Vector2.zero;archiveSide.anchorMax=Vector2.up;
            archiveSide.offsetMin=Vector2.zero;archiveSide.offsetMax=new Vector2(DossierWidth,0);
            Shade(archiveSide,Color.clear,true);
            var veil=Gradient(archiveSide,0,0,0,0,Hex("071421").Opacity(.98f));veil.slope=-.64f;
            Stretch(veil.rectTransform);veil.rectTransform.offsetMax=new Vector2(122,0);
            var panel=Box(archiveSide,"Specifications",36,-421,366,842,0,.5f);
            LinkKey(panel,Sign.Back,"返回主菜单",0,0,172,Main);
            Text(panel,"军 械 库",202,1,156,43,18,Silver,Right,true);
            Plate(panel,0,62,365,1,Edge);
            assetStrip=Plate(panel,0,61,86,3,Aqua);
            allegiance=Glyph(panel,Sign.Badge,0,94,42,Aqua);
            assetId=Text(panel,"",56,98,293,32,17,Aqua,TextAlignmentOptions.MidlineLeft,true);
            assetName=Text(panel,"",0,137,371,68,40,Paper,TextAlignmentOptions.MidlineLeft,true);
            Limit(assetName,29);
            assetDetail=Text(panel,"",1,214,363,83,18,Silver,TextAlignmentOptions.TopLeft);
            Wrap(assetDetail);Limit(assetDetail,16);

            var dial=Box(panel,"Dynamometer",-9,298,380,278);
            var deck=Film(dial,Carbon.Opacity(.81f),false,12);deck.rim=.9f;
            Pins(dial,10,9,356);Pins(dial,10,265,356);
            var stamps=new[]{Sign.Shield,Sign.Speed,Sign.Target,Sign.Scan};
            for(int i=0;i<4;i++){
                float y=15+62*i;
                specIcon[i]=Glyph(dial,stamps[i],22,y+5,24,Silver);
                specName[i]=Text(dial,"",54,y,160,35,17,Silver);
                specValue[i]=Text(dial,"",212,y,144,35,19,Paper,Right,true);
                var meter=Box(dial,"Readout scale",24,y+36,335,12);
                specBar[i]=meter.gameObject.AddComponent<CalibratedScale>();specBar[i].raycastTarget=false;
            }
            Glyph(panel,Sign.Cash,1,598,25,Gold);
            assetData=Text(panel,"",38,591,326,38,17,Gold);
            rival=ActionKey(panel,Sign.Rival,"",0,648,360,53,game.CompareRival);
            switchCaption=Caption(rival);
            Plate(panel,0,741,365,1,Edge.Opacity(.63f));
            Text(panel,"拖动旋转   /   滚轮缩放   /   R  重置视角",0,764,374,30,16,Silver);
            modelShortcut=Text(panel,"Q、E  切换装备   /   C  原画   /   V  旧模型",0,802,382,30,16,Silver);
        }
        void UpdateArchive(){
            var type=game.Exhibit;var spec=type.Info();
            modelShortcut.text=type.Marine()?"Q、E  切换装备   /   C  侧舷   /   V  俯视":"Q、E  切换装备   /   C  原画   /   V  旧模型";
            bool foe=game.Rival&&!game.ShowConcept;
            Color tone=foe?Enemy:Aqua;
            assetStrip.color=assetId.color=allegiance.color=tone;
            allegiance.symbol=foe?Sign.Rival:Sign.Badge;allegiance.SetVerticesDirty();
            assetId.text=(foe?"极地联军":"北岬联盟")+"      /      "+game.ExhibitNumber.ToString("00")+"   —   "+BattleCommand.Showcase.Length;
            assetName.text=foe?"北极星主战坦克":spec.name;
            assetDetail.text=foe?"敌方重装主力。车身与炮塔可独立转动，战斗参数与枪骑相同。":spec.tip;
            assetData.text=type==Kind.Beacon?"区域目标    /    驻守夺取":type==Kind.Bastion?"核心设施    /    不可回收":"造价   "+spec.price+"     /     "+(spec.speed==0?"施工   ":"生产   ")+spec.seconds+" 秒";
            Visible(rival,type==Kind.Lancer&&!game.ShowConcept);
            switchCaption.text=foe?"查看我方枪骑主战坦克":"对照敌方北极星主战坦克";
            specIcon[1].symbol=spec.speed==0?Sign.Power:Sign.Speed;specIcon[1].SetVerticesDirty();
            void Value(int n,string title,float value,float max){
                specName[n].text=title;
                specValue[n].text=value==0?"—":value.ToString("0.##");
                specBar[n].Set(Mathf.Abs(value)/max,value<0?Gold:tone);
            }
            Value(0,"耐久",spec.hp,1200);
            Value(1,spec.speed==0?"电力收支":"移动速度",spec.speed==0?spec.power:spec.speed,spec.speed==0?120:10);
            if(type==Kind.Ferry){Value(2,"最大舱位",Troop.Berths,8);Value(3,"战车占位",3,8);}
            else if(type==Kind.Derrick){Value(2,"每次产出",Skirmish.OilYield,100);Value(3,"产油周期（秒）",5,10);}
            else if(type==Kind.Shipyard){Value(2,"延伸建设（米）",Skirmish.SupplyRange(type),36);Value(3,"舰艇类型",4,4);}
            else {Value(2,"基础伤害",spec.damage,155);Value(3,"武器射程",spec.reach,23);}
        }
    }
}
