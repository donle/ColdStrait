using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        Operation mode=Operation.Assault;
        Sector sector=Sector.Tide;
        Challenge level=Challenge.Regular;
        int chapter;
        int openingSize=3,hostStrength=3;
        RectTransform sizeChoice,hostSize;
        Label unitCount,hostCount;
        bool Story=>page==Page.Story;
        BattlePlan Draft=>ApplyDrop(new BattlePlan(Story?(Operation)((int)Operation.Signal+chapter):mode,sector,level,extraGroups:openingSize));
        Label setupTitle,sectorName,sectorSky,briefGoal,briefMessage,difficultyNote,chapterText;
        RectTransform sectorKeys,illustrated,chartLegend,chartOil;
        RawImage still;
        Label callSign;
        Button surveyKey,startSetup;
        bool surveyView;
        readonly Image[] ruleHits=new Image[5],ruleSelection=new Image[5];
        readonly RectTransform[] ruleEdges=new RectTransform[5];
        readonly Label[] ruleTitles=new Label[5],ruleSummaries=new Label[5],ruleNumbers=new Label[5];
        readonly Insignia[] ruleIcons=new Insignia[5];
        readonly Button[] ratings=new Button[3];
        readonly Label[] mapNames=new Label[3];
        RadarChart preview;
        static string Code(int i)=>i==0?"A":i==1?"B":"C";
        static Sign RuleSign(Operation op)=>op switch{
            Operation.OilRush=>Sign.Oil,Operation.Assault=>Sign.Target,Operation.Control=>Sign.Tower,Operation.Frontier=>Sign.Plant,
            Operation.Siege=>Sign.Shield,Operation.Signal=>Sign.Scan,Operation.Lifeline=>Sign.Flag,_=>Sign.Rival
        };
        RectTransform BriefFrame(RectTransform root,string heading,string code){
            Shade(root,Hex("071622").Opacity(.83f),true);
            var frame=Box(root,"Plan",-602,-396,1204,792,.5f,.5f);
            LinkKey(frame,Sign.Back,"返回主菜单",0,0,164,Main);
            var subtitle=Text(frame,code,883,1,317,40,15,Aqua,Right,true);
            Tracking(subtitle,3);
            Plate(frame,0,53,1204,1,Edge.Opacity(.72f));
            Plate(frame,0,52,92,3,Gold);
            var headingLabel=Text(frame,heading,0,70,550,65,43,Chalk,TextAlignmentOptions.MidlineLeft,true);
            if(root==custom)setupTitle=headingLabel;
            return frame;
        }
        // A compact selector stays beside the mission title. Fixed-force
        // missions have no inactive controls or choices that cannot be honoured.
        RectTransform SizeSelector(Transform p,float x,float y,bool online,out Label value){
            var dial=Box(p,"Starting force",x,y,296,50);
            var trim=Film(dial,Carbon.Opacity(.9f),true,10);trim.rim=.9f;
            Glyph(dial,Sign.Squad,13,13,24,Silver);
            Text(dial,"开局部队",47,3,86,43,16,Paper);
            void Change(int amount){
                if(online){hostStrength=NextSizeFor(linkSector,hostStrength,amount);RefreshLink();}
                else{openingSize=NextSizeFor(sector,openingSize,amount);RefreshSetup();}
            }
            Rotary(dial,Sign.Minus,133,5,40,"","",()=>Change(-1),Aqua).name="减少初始部队";
            value=Text(dial,"",176,3,69,44,18,Gold,Centred,true);
            Rotary(dial,Sign.Plus,248,5,40,"","",()=>Change(1),Aqua).name="增加初始部队";
            return dial;
        }
        static readonly int[] sizes={0,1,2,3,5,7};
        static int NextSizeFor(Sector field,int start,int delta){
            if(field>=Sector.Reach)return (start+8+delta)%8;
            int count=field>=Sector.Delta?sizes.Length:3;
            int index=Mathf.Clamp(System.Array.IndexOf(sizes,start),0,count-1);
            return sizes[(index+count+delta)%count];
        }
        static string InitialCount(BattlePlan plan)=>((plan.extraGroups+1)*10)+(plan.Sea?" 陆军":" 单位");
        void BuildSetup(){
            custom=Layer(scenery,"Mission briefing");
            var frame=BriefFrame(custom,"自定义对战","COLD STRAIT   /   01");
            chapterText=Text(frame,"",296,89,255,43,16,Gold,Right,true);
            sizeChoice=SizeSelector(frame,239,82,false,out unitCount);
            for(int i=0;i<ruleHits.Length;i++){
                int n=i;float y=166+i*100;
                var hit=ruleHits[i]=Plate(frame,0,y,535,94,Color.clear,true,"Operation "+i);
                var panel=hit.transform;
                ruleSelection[i]=Gradient(panel,0,0,552,92,Team.Opacity(.67f));
                Plate(ruleSelection[i].transform,0,0,4,92,Aqua);
                ruleNumbers[i]=Text(panel,"0"+(i+1),13,13,41,25,13,Cool,Centred,true);
                ruleIcons[i]=Glyph(panel,RuleSign(BattlePlan.Rule(i)),18,41,32,Silver);
                ruleTitles[i]=Text(panel,"",79,9,400,39,24,Chalk,TextAlignmentOptions.MidlineLeft,true);
                ruleSummaries[i]=Text(panel,"",79,49,449,34,17,Silver);
                ruleEdges[i]=Plate(panel,0,94,533,1,Edge.Opacity(.51f)).rectTransform;
                Hook(hit,EventTriggerType.PointerEnter,_=>hit.color=Silver.Opacity(.07f));
                Hook(hit,EventTriggerType.PointerExit,_=>hit.color=Color.clear);
                Hook(hit,EventTriggerType.PointerClick,e=>{
                    if(!Primary(e))return;
                    if(Story&&n>FieldRecord.Cleared){ShowError("完成上一章后解锁");return;}
                    if(Story){chapter=n;surveyView=false;}else mode=BattlePlan.Rule(n);
                    game.Sound.Click();RefreshSetup();
                });
            }
            Text(frame,"对手难度",0,593,183,33,17,Silver);
            for(int i=0;i<3;i++){
                int n=i;ratings[i]=Key(frame,new BattlePlan(default,default,(Challenge)i).Difficulty,i*178,638,168,54,()=>{
                    level=(Challenge)n;RefreshSetup();
                });
            }
            difficultyNote=Text(frame,"",1,704,557,39,16,Cool);
            var right=Box(frame,"Intelligence",593,73,611,716);
            Film(right,Glass);
            sectorName=Text(right,"",27,13,418,46,27,Paper,TextAlignmentOptions.MidlineLeft,true);
            sectorSky=Text(right,"",28,57,450,25,15,Silver);
            sectorKeys=Box(right,"Sector",475,23,110,46);
            SymbolKey(sectorKeys,Sign.Back,0,0,46,()=>NextSector(-1),"上一张地图");
            SymbolKey(sectorKeys,Sign.Forward,57,0,46,()=>NextSector(1),"下一张地图");
            preview=Chart(right,27,95,556,359,true,true);
            surveyKey=ActionKey(right,Sign.Map,"战术图",451,23,132,45,()=>{
                surveyView=!surveyView;RefreshSetup();
            },false,16);
            illustrated=Box(right,"Mission plate",26,95,558,391);
            still=Photo(illustrated,0,0,558,278,Resources.Load<Texture2D>("Front/Crossing"));
            Frame(still.rectTransform,Silver.Opacity(.5f),1.5f);
            var callout=Gradient(illustrated,0,290,540,89,Team.Opacity(.36f));
            callout.slope=.48f;callout.cut=9;
            Glyph(illustrated,Sign.Ferry,15,310,44,Aqua);
            callSign=Text(illustrated,"",79,297,454,41,24,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Text(illustrated,"白鸥号   /   领航员   林岚",80,338,461,32,16,Silver);
            Stripes(illustrated,453,324,7,11,Edge);
            for(int i=0;i<3;i++){
                mapNames[i]=Text(preview.transform,Code(i),0,0,25,23,16,Chalk,Centred,true);ShadowText(mapNames[i]);
            }
            chartLegend=Box(right,"Map symbols",31,461,548,32);
            chartOil=Legend(chartLegend,0,0);
            briefGoal=Text(right,"",27,499,557,41,21,Gold,TextAlignmentOptions.MidlineLeft,true);
            briefMessage=Text(right,"",27,537,551,89,17,Paper,TextAlignmentOptions.TopLeft);
            Wrap(briefMessage);Limit(briefMessage,15);
            var launch=startSetup=ActionKey(right,Sign.Play,"开始行动",27,631,557,61,Deploy,true,22);
            Text(launch.transform,"ENTER",429,1,105,60,13,Dark,Right,true);
        }
        RectTransform Legend(Transform p,float x,float y){
            for(int i=0;i<4;i++){
                string title=i switch{0=>"我方基地",1=>"敌方基地",2=>"金矿",_=>"中继塔"};
                var tint=i switch{0=>Aqua,1=>Enemy,2=>Gold,_=>Paper};
                float left=x+i*112;
                var symbol=Plate(p,left,y+15,8,8,tint).rectTransform;
                symbol.localRotation=Quaternion.Euler(0,0,45);
                Text(p,title,left+16,y,94,31,15,Silver);
            }
            var key=Box(p,"Offshore key",x+439,y,80,32);
            Glyph(key,Sign.Oil,1,7,18,Gold);
            Text(key,"油田",24,0,52,31,15,Gold);
            return key;
        }
        void RefreshSetup(){
            var plan=Draft;var map=FieldLayout.For(plan);
            Caption(startSetup).text=plan.FreeStart?"选择基地位置":"开始行动";
            setupTitle.text=Story?"白鸥号行动":"自定义对战";
            chapterText.text=Story?"战役进度      "+FieldRecord.Cleared+" / 3":"人机对战      1 v 1";
            Visible(sizeChoice,plan.Sized);
            Visible(chapterText,!plan.Sized);
            unitCount.text=InitialCount(plan);
            Visible(sectorKeys,!Story);
            bool artwork=Story&&!surveyView;
            Visible(surveyKey,Story);Visible(illustrated,artwork);
            Visible(preview.transform.parent.parent,!artwork);
            Visible(chartLegend,!artwork);Visible(chartOil,plan.Sea);
            if(Story){
                Caption(surveyKey).text=artwork?"战术图":"任务画面";
                callSign.text="0"+(chapter+1)+"    /    "+plan.Title;
                still.uvRect=new Rect(.008f,(2-chapter)/3f+.0042f,.984f,1/3f-.0084f);
            }
            int count=Story?3:BattlePlan.RuleCount(sector);
            for(int i=0;i<ruleHits.Length;i++){
                Visible(ruleHits[i],i<count);if(i>=count)continue;
                bool packed=count==5;
                var slot=ruleHits[i].rectTransform;
                slot.anchoredPosition=new Vector2(0,-(packed?154+i*84:166+i*100));
                slot.sizeDelta=new Vector2(535,packed?79:94);
                ruleSelection[i].rectTransform.localScale=new Vector3(1,packed?.84f:1,1);
                ruleEdges[i].anchoredPosition=new Vector2(0,packed?-79:-94);
                ruleNumbers[i].rectTransform.anchoredPosition=new Vector2(13,packed?-6:-13);
                ((RectTransform)ruleIcons[i].transform).anchoredPosition=new Vector2(18,packed?-34:-41);
                ruleTitles[i].rectTransform.anchoredPosition=new Vector2(79,packed?-3:-9);
                ruleSummaries[i].rectTransform.anchoredPosition=new Vector2(79,packed?-39:-49);
                var alternative=new BattlePlan(Story?(Operation)((int)Operation.Signal+i):BattlePlan.Rule(i),sector,level);
                var current=alternative.mode==plan.mode;
                bool locked=Story&&i>FieldRecord.Cleared;
                bool done=Story&&i<FieldRecord.Cleared;
                ruleIcons[i].symbol=locked?Sign.Lock:done?Sign.Star:RuleSign(alternative.mode);ruleIcons[i].SetVerticesDirty();
                ruleIcons[i].color=ruleNumbers[i].color=current?Aqua:locked?Edge:done?Gold:Silver;
                ruleTitles[i].text=alternative.Title;
                ruleTitles[i].color=current?Chalk:locked?Cool:Paper;
                ruleSummaries[i].color=current?Paper:locked?Edge:Silver;
                ruleSummaries[i].text=locked?"等待上章完成":Story?FieldLayout.For(alternative.sector).title+"   /   "+alternative.Task:
                    i==0?"发展基地，击破敌军指挥部":i==1?$"争夺中继塔，率先夺得 {alternative.Target} 分":i==2?"从一辆矿车起步，自由选择发展路线":i==3?"击退八波进攻，坚守五分钟":$"争夺十处油田，率先采收 {BattlePlan.OilQuota} 批原油";
                Limit(ruleSummaries[i],14);
                Visible(ruleSelection[i],current);
            }
            sectorName.text=map.code+"    /    "+map.title;sectorSky.text=map.note;
            preview.Bind(plan,charts);
            for(int i=0;i<3;i++){
                var t=mapNames[i];Visible(t,plan.Capture||i==0);
                t.rectTransform.anchoredPosition=preview.At(map.Point(i))+new Vector2(13,22);
            }
            briefGoal.text=plan.Task;briefMessage.text=plan.Intro;
            if(plan.Sea&&!plan.Build)briefMessage.text+="\n按 9 选舰队，按 F8 造船。数字键召回陆军编队。";
            else if(plan.extraGroups>0)briefMessage.text+="\n开局已编为 "+(plan.extraGroups+1)+" 队，按数字键召回，连按两次聚焦。";
            for(int i=0;i<3;i++)ActiveKey(ratings[i],(int)level==i);
            string advice=level switch{Challenge.Recruit=>"额外 1,800 资金，敌军出击更晚",Challenge.Regular=>"标准兵力与进攻节奏",_=>"敌军资金充足，擅长侧翼突击"};
            difficultyNote.text="开局 "+plan.StartingCash(game.startingFunds).ToString("N0")+"    /    "+advice;
        }
        void NextSector(int delta){
            sector=(Sector)(((int)sector+6+delta)%6);
            if(sector!=Sector.Tide&&mode==Operation.OilRush)mode=Operation.Assault;
            if(sector<Sector.Delta)openingSize=Mathf.Min(openingSize,2);
            RefreshSetup();
        }
        void Deploy(){
            var setup=Draft;
            if(setup.FreeStart)PlotLanding(setup);
            else if(!Story||chapter<=FieldRecord.Cleared)game.Begin(setup);
        }
    }
}
