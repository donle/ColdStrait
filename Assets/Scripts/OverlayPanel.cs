using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        RectTransform confirmLayer,reportSheet,pauseSheet,overlayFrame;
        Label headline,chapterLine,conclusion,pauseInfo,confirmationText,confirmationDetail;
        readonly Label[] outcome=new Label[4];
        Button continueButton,saveButton,rematchButton,leaveButton,optionsButton,chapterButton,replayButton,homeButton;
        Button[] pauseRows,resultRows;
        int currentAction;
        RectTransform emphasis;
        readonly Insignia[] metrics=new Insignia[4];
        bool resumeAfter,again;
        float opened;
        CanvasGroup overlayAlpha;
        // Keep the battlefield readable while the left-hand command list is open.
        // The gold cursor moves between plain, fully clickable labels on a continuous gradient.
        Button ReportAction(RectTransform area,Sign icon,string label,int row,System.Action action){
            var image=Plate(area,0,0,440,54,Color.clear,true,label);
            var button=image.gameObject.AddComponent<Button>();
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.transition=Selectable.Transition.None;
            button.targetGraphic=image;
            Glyph(image.transform,icon,17,14,25,Silver);
            var caption=Text(image.transform,label,61,0,354,53,22,Paper,TextAlignmentOptions.MidlineLeft,true);
            Tracking(caption,2);
            Hook(image,UnityEngine.EventSystems.EventTriggerType.PointerEnter,_=>Highlight(row));
            button.onClick.AddListener(()=>{
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
                game.Sound.Click();action();
            });
            return button;
        }
        Button[] ActiveRows=>pauseSheet.gameObject.activeSelf?pauseRows:resultRows;
        void Highlight(int row){
            var list=ActiveRows;
            if(row<0||row>=list.Length||!list[row].gameObject.activeSelf)return;
            currentAction=row;
            emphasis.anchoredPosition=((RectTransform)list[row].transform).anchoredPosition+
                ((RectTransform)list[row].transform.parent).anchoredPosition;
            for(int i=0;i<list.Length;i++){
                list[i].GetComponentInChildren<Insignia>(true).color=i==row?Dark:Silver;
                Caption(list[i]).color=i==row?Dark:Chalk;
            }
        }
        void ArrangeReport(){
            int num=0;
            foreach(var item in ActiveRows){
                if(!item.gameObject.activeSelf)continue;
                ((RectTransform)item.transform).anchoredPosition=new Vector2(0,-61*num++);
            }
            pauseInfo.rectTransform.anchoredPosition=new Vector2(3,-61*num-18);
            Highlight(0);
        }
        bool CanNavigateReport=>modal.gameObject.activeSelf&&!confirmLayer.gameObject.activeSelf&&!Guide&&!game.Loading;
        void ReportNavigate(int direction){
            var list=ActiveRows;
            int index=currentAction;
            for(int i=0;i<list.Length;i++){
                index=(index+direction+list.Length)%list.Length;
                if(list[index].gameObject.activeSelf){Highlight(index);break;}
            }
        }
        void BuildOverlay(){
            Shade(modal,Hex("041522").Opacity(.32f),true);
            var shadow=Gradient(modal,0,0,1025,0,Hex("051420").Opacity(.947f));
            shadow.slope=-.36f;
            var cover=shadow.rectTransform;
            cover.anchorMin=Vector2.zero;cover.anchorMax=Vector2.up;
            cover.offsetMin=Vector2.zero;cover.offsetMax=new Vector2(1025,0);
            overlayFrame=Box(modal,"Debrief",87,-328,622,656,0,.5f);
            overlayAlpha=overlayFrame.gameObject.AddComponent<CanvasGroup>();
            Logo(overlayFrame,4,1,.49f);
            chapterLine=Text(overlayFrame,"",52,-7,550,43,17,Aqua,TextAlignmentOptions.MidlineLeft,true);
            Tracking(chapterLine,2.4f);
            Plate(overlayFrame,3,53,67,3,Gold);
            Gradient(overlayFrame,70,54,495,1.3f,Cool);
            headline=Text(overlayFrame,"",0,74,629,91,61,Paper,TextAlignmentOptions.MidlineLeft,true);
            Tracking(headline,4);
            conclusion=Text(overlayFrame,"",4,180,582,110,20,Paper,TextAlignmentOptions.TopLeft);
            Wrap(conclusion);
            emphasis=Box(overlayFrame,"Course selector",0,0,436,55);
            var glow=Gradient(emphasis,0,0,436,54,Gold);
            glow.cut=7;glow.slope=.10f;
            Plate(emphasis,0,7,3.5f,47,Chalk);
            Glyph(emphasis,Sign.Forward,326,16,22,Gold);
            var totals=Box(overlayFrame,"Results",0,293,616,120);
            string[] values={"作战用时","击毁目标","我方损失","采集收入"};
            Sign[] marks={Sign.Clock,Sign.Target,Sign.Squad,Sign.Cash};
            for(int i=0;i<4;i++){
                float x=i*151;
                metrics[i]=Glyph(totals,marks[i],x+4,0,19,Cool);
                Text(totals,values[i],x+32,-7,121,31,16,Silver);
                outcome[i]=Text(totals,"",x+3,24,147,53,28,Paper,TextAlignmentOptions.MidlineLeft,true);
            }
            Gradient(totals,2,96,600,1.4f,Cool);
            reportSheet=Box(overlayFrame,"Figures",0,433,520,195);
            chapterButton=ReportAction(reportSheet,Sign.Forward,"下一章",0,Advance);
            replayButton=ReportAction(reportSheet,Sign.Return,"战术回放",1,()=>Resume(true));
            homeButton=ReportAction(reportSheet,Sign.Home,"返回主菜单",2,game.Title);
            resultRows=new[]{chapterButton,replayButton,homeButton};
            pauseSheet=Box(overlayFrame,"Pause menu",0,250,636,391);
            continueButton=ReportAction(pauseSheet,Sign.Play,"继续作战",0,game.Pause);
            saveButton=ReportAction(pauseSheet,Sign.Save,"保存进度",1,Save);
            optionsButton=ReportAction(pauseSheet,Sign.Adjust,"设置与操作指南",2,ToggleGuide);
            rematchButton=ReportAction(pauseSheet,Sign.Return,"重新开始",3,()=>Confirm(true));
            leaveButton=ReportAction(pauseSheet,Sign.Exit,"返回主菜单",4,()=>Confirm(false));
            pauseRows=new[]{continueButton,saveButton,optionsButton,rematchButton,leaveButton};
            pauseInfo=Text(pauseSheet,"",3,326,530,78,17,Silver);
            Wrap(pauseInfo);
            confirmLayer=Layer(modal,"Leave match");Shade(confirmLayer,Dark.Opacity(.84f),true);
            var prompt=Box(confirmLayer,"Confirm",-290,-128,580,256,.5f,.5f);
            Film(prompt,Glass);
            confirmationText=Text(prompt,"",34,25,520,58,28,Chalk,TextAlignmentOptions.MidlineLeft,true);
            confirmationDetail=Text(prompt,"",34,88,520,54,17,Silver);Wrap(confirmationDetail);
            Key(prompt,"取消",32,166,250,56,()=>Visible(confirmLayer,false));
            Key(prompt,"确认",298,166,250,56,()=>{
                Visible(confirmLayer,false);
                if(s.plan.duel)game.Withdraw();else if(again)game.StartRound();else game.Title();
            },true);
            Visible(confirmLayer,false);
            BuildGuide();
        }
        void Save(){
            pauseInfo.text=game.SaveGame()?"战局已保存。下次可从主菜单继续游戏。":"保存失败，请检查存储空间。";
            pauseInfo.color=Gold;
        }
        void Confirm(bool restart){
            if(game.Replaying&&!restart){game.Title();return;}
            again=restart;Visible(confirmLayer,true);
            confirmationText.text=s.plan.duel?"确认撤出战区？":restart?"重新开始本局？":"返回主菜单？";
            confirmationDetail.text=s.plan.duel?"撤出后对手获胜。":"未保存的进度将会丢失。";
        }
        bool HasNext=>!game.Replaying&&s.phase==Phase.Victory&&s.plan.Story&&s.plan.mode!=Operation.Breakout;
        void Advance(){
            if(HasNext)game.ContinueStory();
            else if(s.plan.duel){game.Title();Open(Page.Link);}
            else game.StartRound();
        }
        void RefreshOverlay(bool paused){
            opened=FieldTime.Now;
            Visible(confirmLayer,false);Visible(reportSheet,!paused);Visible(pauseSheet,paused);
            Visible(metrics[0].transform.parent,!paused);
            chapterLine.text=s.layout.title+"    /    "+s.plan.Title+"    /    "+(game.Replaying?"战术回放":s.plan.duel?"局域网对战":s.plan.Difficulty);
            if(paused){
                headline.text=game.OnlineMenu?"战场菜单":"已暂停";
                headline.color=Paper;
                conclusion.text=game.OnlineMenu?"双方仍在交战，打开菜单不会暂停本局。":Clock(s.time)+"      "+s.plan.Task;
                Visible(saveButton,game.CanSave);Visible(rematchButton,!s.plan.duel&&!game.Replaying);
                Caption(leaveButton).text=s.plan.duel?"撤出战区":"返回主菜单";
                Caption(continueButton).text=game.Replaying?"继续回放":"继续作战";
                pauseInfo.color=Silver;
                pauseInfo.text=s.plan.duel?"局域网房间中无法保存或改变速度。":game.Replaying?"回放期间可以移动镜头、查看地图、暂停和变速。":"保存会覆盖上次的战局。结算时自动保留本局回放。";
                ArrangeReport();
                return;
            }
            bool won=s.phase==Phase.Victory;
            headline.text=won?(s.plan.Story&&s.plan.mode==Operation.Breakout?"白鸥号已脱险":"行动成功"):"行动失利";
            headline.color=won?Gold:Hex("FF815F");conclusion.text=s.Report;
            outcome[0].text=Clock(s.time);outcome[1].text=s.kills.ToString();outcome[2].text=s.losses.ToString();outcome[3].text=s.earned.ToString("N0");
            Caption(chapterButton).text=HasNext?"下一章":s.plan.duel?"双人大厅":"再战一局";
            Visible(replayButton,!s.plan.duel&&game.HasReplay);
            ArrangeReport();
        }
        void DrawOverlay(){
            float enter=game.Video.Reduced?1:Mathf.SmoothStep(0,1,(FieldTime.Now-opened)*5.4f);
            overlayAlpha.alpha=Guide?0:enter;
            overlayFrame.anchoredPosition=new Vector2(87-(1-enter)*23,328);
        }
        public void ToggleGuide(){
            if(game.Loading||MapOpen||quitPrompt.gameObject.activeSelf||confirmLayer.gameObject.activeSelf)return;
            if(WheelOpen)CloseRing();
            if(Guide){
                Visible(guide,false);
                PlayerPrefs.Save();
                if(resumeAfter&&s.phase==Phase.Paused)game.Pause();
                resumeAfter=false;
                return;
            }
            resumeAfter=s.phase==Phase.Running&&!s.plan.duel;
            if(resumeAfter)game.Pause();
            game.ResetPointer();
            Visible(guide,true);SyncOptions();
        }
    }
}
