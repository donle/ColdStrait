using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        RectTransform display, paper, indexPanel, indexGrid, actions, tabs;
        Label number,modelName,modelTip,inspect,legend,contextSwitch;
        ConceptView plate;
        bool fullSheet;
        Button landList,navalList;
        RectTransform landCards,shipCards;
        void IndexPage(bool navy){
            Visible(indexPanel,true);Visible(landCards,!navy);Visible(shipCards,navy);
            ActiveKey(landList,!navy);ActiveKey(navalList,navy);
        }
        readonly Button[] views=new Button[3],animationKeys=new Button[3];
        readonly Label[] poseLabels=new Label[3];
        readonly Texture2D[] drawings=new Texture2D[4];
        public bool IndexOpen=>indexPanel&&indexPanel.gameObject.activeSelf;
        public bool CloseIndex(){
            if(!IndexOpen)return false;
            indexPanel.gameObject.SetActive(false);
            return true;
        }
        void Dossier(){
            display=Layer(brief,"Field archive");
            display.offsetMin=new Vector2(DossierWidth,0);
            string[] pages={"01-Armour","02-Garrison","03-Industry","04-Infantry"};
            for(int i=0;i<4;i++)drawings[i]=Resources.Load<Texture2D>("Concepts/"+pages[i]);
            paper=Layer(display,"Artwork");
            Shade(paper,Hex("19262D"));
            plate=Box(paper,"Study",0,0,621,621).gameObject.AddComponent<ConceptView>();
            plate.raycastTarget=false;
            plate.rectTransform.pivot=plate.rectTransform.anchorMax=plate.rectTransform.anchorMin=new Vector2(.5f,.5f);
            plate.rectTransform.anchoredPosition=new Vector2(0,10);
            Frame(plate.rectTransform,Gold.Opacity(.72f),2);
            var slot=Box(display,"Index",24,24,207,56);
            Film(slot,Carbon.Opacity(.9f),true,9);
            number=Caption(Key(slot,"装备图鉴",6,6,195,44,()=>IndexPage(game.Exhibit.Marine()),false,16));
            contextSwitch=Caption(Key(slot,"实景",215,6,91,44,game.Floor,false,16));
            tabs=Box(display,"Comparison",-441,24,417,56,1,1);
            Film(tabs,Carbon.Opacity(.9f),true,9);
            views[0]=Key(tabs,"实机模型",6,6,98,44,()=>{if(game.Exhibit.Marine())game.RestoreView();else game.TryPose(game.Comparing?RiflePreview.Ready:game.Pose);});
            views[1]=Key(tabs,"原画",108,6,98,44,()=>{fullSheet=false;game.Art(true);});
            views[2]=Key(tabs,"旧模型",210,6,98,44,()=>game.TryPose(RiflePreview.Original));
            inspect=Caption(Key(tabs,"近景",312,6,99,44,()=>{if(game.ShowConcept&&game.Exhibit.Infantry())game.Art(false);else if(game.ShowConcept)fullSheet=!fullSheet;else game.Inspect();}));
            var bar=Box(display,"Model",24,-110,0,86,0,0);
            bar.anchorMax=new Vector2(1,0);bar.sizeDelta=new Vector2(-48,86);
            var casework=Film(bar,Carbon.Opacity(.94f),true,14);casework.rim=1.4f;
            Pins(bar,78,7,257);
            Stripes(bar,293,67,6,9,Bezel);
            Rotary(bar,Sign.Back,12,16,54,"","",()=>game.Cycle(-1),Aqua,true).name="上一件装备";
            var nav=Box(bar,"Next",-66,16,54,54,1,1);
            Rotary(nav,Sign.Forward,0,0,54,"","",()=>game.Cycle(1),Aqua,true).name="下一件装备";
            modelName=Text(bar,"",84,10,326,36,23,Paper,TextAlignmentOptions.MidlineLeft,true);
            modelTip=Text(bar,"",84,48,360,26,15,Silver);
            actions=Box(bar,"Demonstration",-375,19,292,47,1,1);
            for(int i=0;i<3;i++){
                var action=(RiflePreview)i;
                animationKeys[i]=Key(actions,"待机",i*99,0,94,47,()=>game.TryPose(action),false,16);
                poseLabels[i]=Caption(animationKeys[i]);
            }
            var advice=Box(bar,"Controls",-412,19,330,47,1,1);
            legend=Text(advice,"",0,0,330,47,15,Silver,TextAlignmentOptions.MidlineRight);
            indexPanel=Layer(display,"Field index");
            Film(indexPanel,Dark,true,16);
            indexGrid=Box(indexPanel,"Grid",0,0,868,758,.5f,.5f);
            indexGrid.pivot=new Vector2(.5f,.5f);
            Text(indexGrid,"装备图鉴   /   北岬联盟",6,0,521,43,27,Paper);
            Text(indexGrid,"选择装备查看细节      Q / E   切换",6,42,608,33,16,Silver);
            Key(indexGrid,"返回",747,1,116,51,()=>CloseIndex());
            landList=ActionKey(indexGrid,Sign.Squad,"陆战",436,1,136,51,()=>IndexPage(false));
            navalList=ActionKey(indexGrid,Sign.Anchor,"海军",579,1,136,51,()=>IndexPage(true));
            landCards=Layer(indexGrid,"Ground equipment");shipCards=Layer(indexGrid,"Naval equipment");
            int numberInList=0,waterIndex=0,groundIndex=0;
            foreach(var k in BattleCommand.Showcase){
                int order=numberInList++;
                bool ship=k.Marine();
                int index=ship?waterIndex++:groundIndex++;
                var b=Key(ship?shipCards:landCards,"",5+216*(index%4)+(ship&&index>=4?108:0),
                    (ship?222:83)+168*(index/4),206,158,()=>{
                    CloseIndex();game.Review(k);
                });
                var p=b.transform;
                Plate(p,1,1,204,116,Ink.Opacity(.83f));
                Photo(p,23,7,160,107,art[k]);
                Text(p,(order+1).ToString("00"),10,8,33,25,13,Aqua);
                Text(p,k.Info().name,0,118,206,36,17,Paper,TextAlignmentOptions.Center);
            }
            indexPanel.gameObject.SetActive(false);
        }

        static (int sheet,int quadrant) ArtLocation(Kind k)=>k switch{
            Kind.Lancer=>(0,0),Kind.Kite=>(0,1),Kind.Volley=>(0,2),Kind.Mule=>(0,3),
            Kind.Bastion=>(1,0),Kind.Barracks=>(1,1),Kind.Sentry=>(1,2),Kind.Relay=>(1,3),
            Kind.Dynamo=>(2,0),Kind.Smelter=>(2,1),Kind.Foundry=>(2,2),Kind.Beacon=>(2,3),
            Kind.Rifle=>(3,0),_=>(3,1)};
        static string Notes(Kind k)=>k switch{
            Kind.Lancer=>"分层炮塔   /   双侧履带",Kind.Kite=>"六轮底盘   /   双联机炮",
            Kind.Volley=>"两组发射箱   /   每组六管",Kind.Mule=>"双切削滚筒   /   外扩矿斗",
            Kind.Bastion=>"环形堡垒   /   悬挑舰桥",Kind.Barracks=>"双拱营房   /   野战补给区",
            Kind.Sentry=>"双联炮身   /   装甲转座",Kind.Relay=>"抛物面天线   /   通信塔",
            Kind.Dynamo=>"双冷却塔   /   铜管涡轮",Kind.Smelter=>"斜输送带   /   熔炼炉",
            Kind.Foundry=>"桁架吊机   /   装甲卷帘门",Kind.Beacon=>"三角桁架   /   导航灯",
            Kind.Cutter=>"艏部双联机炮   /   轻型桅杆",Kind.Torpedo=>"侧舷鱼雷发射管   /   低矮舰桥",
            Kind.Ferry=>"跳板艏门   /   开放式货舱",Kind.Monitor=>"重型主炮   /   装甲舰桥",
            Kind.Battery=>"浮动基座   /   反舰炮塔",Kind.Derrick=>"井架   /   旋转钻杆",
            Kind.Shipyard=>"露天船台   /   吊机",Kind.Rifle=>"海岸警戒   /   突击步枪",_=>"重型护甲   /   肩扛发射筒"};
        static void ActiveKey(Button button,bool active){
            button.targetGraphic.color=active?Gold:Rib;
            Caption(button).color=active?Dark:Paper;
        }
        (Kind kind, RiflePreview pose, bool concept, bool close, bool workshop, bool whole, bool rival, Vector2 size)? lastView;
        void DrawDossier(){
            var next=(game.Exhibit,game.Pose,game.ShowConcept,game.CloseUp,game.Workshop,fullSheet,game.Rival,display.rect.size);
            if(lastView.HasValue && lastView.Value==next)return;
            lastView=next;
            var kind=game.Exhibit;
            bool concept=game.ShowConcept, original=game.Comparing;
            bool animate=game.HasMotion&&!original&&!concept;
            float space=display.rect.width;
            indexGrid.localScale=Vector3.one*Mathf.Clamp((space-44)/868f,.45f,1.04f);
            contextSwitch.transform.parent.gameObject.SetActive(!concept&&space>795);
            contextSwitch.text=game.Workshop?"看实景":"回展台";
            tabs.localScale=Vector3.one;
            if(space<682){tabs.pivot=Vector2.right+Vector2.up;tabs.anchoredPosition=new Vector2(-24,-24);tabs.localScale=Vector3.one*Mathf.Max(.55f,(space-272)/417f);}
            else {tabs.pivot=Vector2.up;tabs.anchoredPosition=new Vector2(-441,-24);}
            paper.gameObject.SetActive(concept);
            if(concept){
                var (page,q)=ArtLocation(kind);
                plate.Show(drawings[page],page,q,fullSheet);
                float extent=Mathf.Min(display.rect.height-238,space-84);
                if(page==3){
                    float width=Mathf.Min(1.5f*extent,space-67);
                    plate.rectTransform.sizeDelta=new Vector2(width,width/1.5f);
                }else{
                    plate.rectTransform.sizeDelta=new Vector2(extent,extent);
                }
            }
            number.text="装备图鉴     "+game.ExhibitNumber.ToString("00")+" / "+BattleCommand.Showcase.Length;
            Caption(views[0]).text=kind.Marine()?"复位":"实机模型";
            Caption(views[1]).text=kind.Marine()?"侧舷":"原画";
            Caption(views[2]).text=game.HasOriginal?"旧模型":"俯视";
            for(int i=0;i<3;i++)ActiveKey(views[i],i==(concept?1:original?2:0));
            inspect.text=concept?(kind.Infantry()?"返回":fullSheet?"单件":"整页"):game.CloseUp?"全景":"近景";
            modelName.text=(kind.Vessel()?"舰艇     /     ":kind.Offshore()?"海防     /     ":kind==Kind.Lancer?"LC – 7     /     ":kind.Infantry()?"步兵     /     ":kind.Info().speed==0?"设施     /     ":"车辆     /     ")+kind.Info().name;
            if(game.Rival&&!concept)modelName.text="敌军     /     北极星主战坦克";
            UpdateArchive();
            modelTip.text=original&&!concept?"旧版模型   /   对照视图":concept&&kind.Infantry()?"步兵设定   /   左侧步枪手，右侧反装甲兵":Notes(kind);
            actions.gameObject.SetActive(animate);
            actions.pivot=new Vector2(1,.5f);actions.anchoredPosition=new Vector2(-84,-43);
            actions.localScale=Vector3.one*Mathf.Clamp((space-511)/292f,.56f,1);
            legend.gameObject.SetActive(!animate&&space>737);
            legend.text=concept?"C  返回模型     /     Q、E  切换":"拖动旋转     /     滚轮缩放     /     R  复位";
            if(animate){
                bool sentry=kind==Kind.Sentry||kind==Kind.Battery;
                poseLabels[0].text=kind==Kind.Grenadier?"持筒":kind==Kind.Rifle?"持枪":"待机";
                poseLabels[1].text=kind.Vessel()?"航行":kind.Infantry()?"行走":"行驶";
                poseLabels[2].text=kind==Kind.Ferry?"开舱":kind==Kind.Mule?"采矿":"射击";
                animationKeys[1].gameObject.SetActive(!sentry);
                ((RectTransform)animationKeys[0].transform).anchoredPosition=new Vector2(sentry?99:0,0);
                for(int i=0;i<3;i++)ActiveKey(animationKeys[i],i==(int)game.Pose);
            }
        }
    }
}
