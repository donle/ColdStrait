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
        enum Page{Home,Operation,Story,Link,Armoury,Landing}
        Page page;
        RectTransform scenery,home,custom,archiveSide,connection,contactBand,quitPrompt,frontInfo;
        Label contextText,statusFront;
        SnowVeil flurry;
        RawImage homeArt;
        readonly RectTransform[] menuLine=new RectTransform[6];
        readonly Insignia[] menuArt=new Insignia[6];
        readonly Label[] menuName=new Label[6];
        RectTransform menuCursor;
        int pointer;
        float highlightTime,errorUntil;
        float menuSlide;
        Button checkpoint,reviewLast;
        RectTransform incident;

        void BuildFront(){
            scenery=Layer(brief,"Winter approaches");
            homeArt=Photo(scenery,0,0,1,1,Resources.Load<Texture2D>("Front/Strait"));
            Stretch(homeArt.rectTransform);
            var grad=Gradient(scenery,0,0,700,0,Dark.Opacity(.52f)).rectTransform;
            grad.anchorMax=Vector2.up;grad.anchorMin=Vector2.zero;grad.offsetMin=Vector2.zero;grad.offsetMax=new Vector2(700,0);
            flurry=Layer(scenery,"Spindrift").gameObject.AddComponent<SnowVeil>();flurry.raycastTarget=false;
            home=Layer(scenery,"Headquarters");
            var mast=Box(home,"Call sign",79,-366,548,733,0,.5f);
            Logo(mast,4,0,.52f);
            var unit=Text(mast,"北 岬 联 盟    /    第 0 9 装 甲 旅",54,-7,418,41,15,Silver);
            Tracking(unit,2);
            var title=Text(mast,"寒峡行动",-3,28,556,139,94,Chalk,TextAlignmentOptions.MidlineLeft,true);
            title.font=displayFace;
            title.enableVertexGradient=true;
            title.colorGradient=new VertexGradient(Color.white,Color.white,Hex("B0C6CF"),Hex("D3DFDE"));
            Tracking(title,4.6f);
            var latin=Text(mast,"COLD  STRAIT",8,151,475,43,25,Gold,TextAlignmentOptions.MidlineLeft,true);
            Tracking(latin,18f);
            Plate(mast,8,211,73,3,Gold);Gradient(mast,81,212,385,1.3f,Cool.Opacity(.75f));
            var list=Box(mast,"Orders",0,254,486,363);
            menuCursor=Box(list,"Cursor",-4,0,420,55);
            var active=Gradient(menuCursor,0,0,412,55,Gold.Opacity(.99f));
            active.cut=9;active.slope=.10f;
            Plate(menuCursor,0,8,4,47,Chalk);
            Glyph(menuCursor,Sign.Forward,250,17,22,Gold);
            string[] names={"快速开战","自定义对战","双人对战","剧情战役","军械库","设置"};
            Sign[] icons={Sign.Target,Sign.Map,Sign.Rival,Sign.Book,Sign.Shield,Sign.Adjust};
            for(int i=0;i<menuLine.Length;i++){
                int n=i;
                var area=Plate(list,-6,61*i,377,56,Color.clear,true,names[i]);
                var line=menuLine[i]=Box(area.transform,"Title",0,0,289,55);
                menuArt[i]=Glyph(line,icons[i],15,14,27,Silver);
                menuName[i]=Text(line,names[i],64,-2,230,56,24,Paper,TextAlignmentOptions.MidlineLeft,true);
                Tracking(menuName[i],3f);
                Hook(area,EventTriggerType.PointerEnter,_=>FocusItem(n));
                Hook(area,EventTriggerType.PointerClick,e=>{
                    if(Primary(e)){FocusItem(n);game.Sound.Click();Launch(n);}
                });
            }
            frontInfo=Box(mast,"Hint",6,641,520,78);
            Plate(frontInfo,0,6,3,22,Aqua);
            contextText=Text(frontInfo,"",16,0,510,33,17,Chalk);
            var foot=Box(home,"Shortcuts",82,-76,534,48,0,0);
            LinkKey(foot,Sign.Book,"操作指南   F1",0,0,151,ToggleGuide);
            LinkKey(foot,Sign.Exit,"退出游戏",175,0,127,()=>Visible(quitPrompt,true));
            LinkKey(foot,Sign.Target,"新手演练",324,0,151,Practice);
            contactBand=Box(home,"Field records",-386,-88,346,51,1,0);
            checkpoint=ActionKey(contactBand,Sign.Save,"继续游戏",0,0,164,48,()=>Resume(false));
            reviewLast=ActionKey(contactBand,Sign.Return,"上局回放",176,0,164,48,()=>Resume(true));
            incident=Box(home,"West bank",-406,-126,360,86,1,0);
            var transfer=Key(incident,"",0,0,360,86,WestBank);
            transfer.name="会战接管";
            var casing=(DeckSurface)transfer.targetGraphic;
            casing.color=Hex("102431").Opacity(.94f);
            casing.edge=Aqua.Opacity(.68f);
            Gradient(incident,3,4,183,78,Team.Opacity(.46f));
            Plate(incident,0,14,4,57,Gold);
            Glyph(incident,Sign.Squad,19,20,45,Gold);
            Text(incident,"会战接管",79,8,175,40,24,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Text(incident,"双汊湾   /   02:00   ·   6 座矿站",79,46,250,28,16,Silver);
            Text(incident,"F6",269,10,43,36,17,Gold,Centred,true);
            Glyph(incident,Sign.Forward,312,16,24,Gold);
            BuildSetup();BuildLink();BuildArchive();BuildLanding();
            var footer=Box(brief,"Signal readout",-300,-87,600,46,.5f,0);
            statusFront=Text(footer,"",0,0,600,46,18,Gold,Centred,true);
            statusFront.transform.SetAsLastSibling();
            ShadowText(statusFront);
            quitPrompt=Layer(brief,"Quit");
            Shade(quitPrompt,Dark.Opacity(.71f),true);
            var q=Box(quitPrompt,"Confirm exit",-242,-100,484,200,.5f,.5f);
            Film(q,Glass);Text(q,"退出寒峡行动？",30,22,440,50,28,Paper);
            Text(q,"存档和战役进度会保留在本机。",32,72,431,29,16,Silver);
            Key(q,"取消",30,120,201,51,()=>Visible(quitPrompt,false));
            Key(q,"退出游戏",244,120,210,51,()=>Application.Quit(),true);
            Visible(quitPrompt,false);
        }
        static bool Primary(BaseEventData data)=>data is PointerEventData e&&e.button==PointerEventData.InputButton.Left;
        void LinkKey(Transform p,Sign sign,string text,float x,float y,float width,System.Action act){
            var area=Plate(p,x,y,width,43,Color.clear,true,text);
            var ico=Glyph(area.transform,sign,0,10,23,Silver);
            var label=Text(area.transform,text,33,0,width-30,43,16,Paper);
            Hook(area,EventTriggerType.PointerEnter,_=>{ico.color=label.color=Gold;});
            Hook(area,EventTriggerType.PointerExit,_=>{ico.color=Silver;label.color=Paper;});
            Hook(area,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.Sound.Click();act();}});
        }
        void FocusItem(int n,bool jump=false){
            if(n==pointer&&!jump)return;
            pointer=n;highlightTime=FieldTime.Now;
            if(jump)menuSlide=n*61;
            for(int i=0;i<menuLine.Length;i++){
                menuArt[i].color=i==pointer?Dark:Silver;menuName[i].color=i==pointer?Dark:Chalk;
            }
            contextText.text=n switch{
                0=>"潮门三角洲   /   随机基地   /   海陆联战",
                1=>"选择战场、交战规则、兵力和对手难度",
                2=>"在同一局域网内邀请一位对手",
                3=>"白鸥号行动   /   已完成 "+FieldRecord.Cleared+" / 3 章",
                4=>"查看装备、原画和实战动作",
                _=>"画面、声音和操作指南"
            };
        }
        void Launch(int entry){
            if(page!=Page.Home||Guide||quitPrompt.gameObject.activeSelf)return;
            switch(entry){
                case 0: game.Begin(ReachTerrain.Tide.Roll(BattlePlan.Seaway,Approach.Any,draws));break;
                case 1:Open(Page.Operation);break;
                case 2:Open(Page.Link);break;
                case 3:Open(Page.Story);break;
                case 4:Open(Page.Armoury);break;
                default:ToggleGuide();break;
            }
        }
        public void WestBank(){
            if(InputBlocked||page!=Page.Home||s.phase!=Phase.Briefing)return;
            game.TakeOver();
        }
        void Resume(bool replay){
            if(game.LoadGame(replay))return;
            const string issue="无法打开记录，请检查存档版本和完整性";
            if(modal.gameObject.activeSelf)conclusion.text=issue;
            else ShowError(issue);
        }
        void Open(Page next){
            if(page==Page.Link&&next!=page)game.Link.Close();
            page=next;errorUntil=0;
            if(next==Page.Story){chapter=Mathf.Min(2,FieldRecord.Cleared);surveyView=false;}
            if(next==Page.Link){join=false;linkState=(DuelLink.Mode)99;RefreshLink();}
            if(next==Page.Armoury){
                game.Review(game.Exhibit);return;
            }
            UiChange();
        }
        void UiChange(){
            fading=.135f;DisplayPage();lastView=null;
        }
        public void Main()=>Open(Page.Home);
        void DisplayPage(){
            Visible(scenery,!Archive);Visible(home,page==Page.Home);Visible(landing,Planning);
            Visible(custom,page==Page.Operation||page==Page.Story);Visible(connection,page==Page.Link);
            Visible(archiveSide,Archive);Visible(display,Archive);
            Visible(quitPrompt,false);
            if(page==Page.Home){
                FocusItem(pointer,true);
                bool saved=FieldRecord.Exists(),replay=FieldRecord.Exists(true);
                Visible(checkpoint,saved);Visible(reviewLast,replay);
                incident.anchoredPosition=new Vector2(-406,saved||replay?188:126);
                landingLink.anchoredPosition=incident.anchoredPosition+Vector2.up*94;
            }else if(Archive){lastView=null;UpdateArchive();}
            else if(Planning)UpdateLanding();
            else if(page!=Page.Link)RefreshSetup();
        }
        public void ShowError(string message){
            statusFront.text=message;errorUntil=FieldTime.Now+4.8f;
            Visible(statusFront,true);
        }
        void DrawFront(){
            var time=FieldTime.Now;
            Visible(statusFront,time<errorUntil);
            if(page==Page.Link&&game.Link.State!=linkState)RefreshLink();
            if(!game.Video.Reduced)flurry.Advance(time);
            var artRect=homeArt.rectTransform.rect;
            var tex=homeArt.texture;
            if(tex&&artRect.height>0){
                float ratio=(artRect.width/artRect.height)*tex.height/tex.width;
                float crop=Mathf.Min(1,ratio);float tall=Mathf.Min(1,1/ratio);
                var uv=new Rect((1-crop)*.82f,(1-tall)*.38f,crop,tall);
                if(homeArt.uvRect!=uv)homeArt.uvRect=uv;
            }
            if(Planning)RefreshPlotOverlay();
            if(page!=Page.Home)return;
            float goal=pointer*61;
            if(Mathf.Abs(menuSlide-goal)<.13f||game.Video.Reduced)menuSlide=goal;
            else menuSlide=Mathf.Lerp(menuSlide,goal,1-Mathf.Exp(-FieldTime.Delta*32));
            menuCursor.anchoredPosition=new Vector2(-4,-menuSlide);
            float pct=game.Video.Reduced?1:Mathf.SmoothStep(0,1,(time-highlightTime)*7);
            for(int i=0;i<menuLine.Length;i++){
                menuLine[i].anchoredPosition=new Vector2(i==pointer?11*pct:0,0);
                bool bright=Mathf.Abs(menuSlide-i*61)<23;
                menuArt[i].color=bright?Dark:Silver;menuName[i].color=bright?Dark:Chalk;
            }
        }
        bool InputBlocked=>Guide||quitPrompt.gameObject.activeSelf||game.Loading||game.OnlineMenu;
        public void ConfirmKey(bool prepare=false){
            if(game.OrdersHeld&&game.CanAct){
                if(!prepare)game.ToggleOrderPause();
                return;
            }
            if(CanNavigateReport){ActiveRows[currentAction].onClick.Invoke();return;}
            if(InputBlocked||s.phase!=Phase.Briefing)return;
            if(page==Page.Home){game.Sound.Click();Launch(pointer);}
            else if(Planning){game.Sound.Click();StartLanding(prepare);}
            else if(page==Page.Operation||page==Page.Story){game.Sound.Click();Deploy();}
            else if(page==Page.Link&&!game.Link.Busy&&!IsEditing)Connect();
        }
        public void Navigate(int delta){
            if(CanNavigateReport){ReportNavigate(delta);return;}
            if(InputBlocked||s.phase!=Phase.Briefing)return;
            if(Planning)SelectRule(delta);
            else if(page==Page.Home)FocusItem((pointer+delta+6)%6);
            else if(page==Page.Operation){mode=BattlePlan.NextRule(mode,delta,sector);RefreshSetup();}
            else if(page==Page.Story){surveyView=false;chapter=Mathf.Clamp(chapter+delta,0,Mathf.Min(2,FieldRecord.Cleared));RefreshSetup();}
        }
        public void Adjust(int delta){
            if(InputBlocked||s.phase!=Phase.Briefing)return;
            if(Planning)Pairing(delta);
            else if(page==Page.Operation)NextSector(delta);
            else if(page==Page.Story)Navigate(delta);
            else if(Archive&&!IndexOpen)game.Cycle(delta);
        }
        public bool Back(){
            if(Guide){ToggleGuide();return true;}
            if(WheelOpen){CloseRing();return true;}
            if(MapOpen){ToggleMap();return true;}
            if(SuppliesOpen&&s.phase==Phase.Running){Fold();return true;}
            if(quitPrompt.gameObject.activeSelf){Visible(quitPrompt,false);return true;}
            if(confirmLayer.gameObject.activeSelf){Visible(confirmLayer,false);return true;}
            if(s.phase!=Phase.Briefing)return false;
            if(CloseIndex())return true;
            if(Archive&&(game.Comparing||game.ShowConcept))return false;
            if(page==Page.Link&&game.Link.Busy){game.Link.Close();RefreshLink();return true;}
            if(Planning){LeaveLanding();return true;}
            if(page!=Page.Home)Main();
            return true;
        }
    }
}
