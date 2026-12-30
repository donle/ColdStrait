using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    // Optional for recruit assaults and oil contests. It follows the actual economy, so building
    // out of order, losing a building or resuming a save never locks the lesson.
    public sealed partial class CommandPanel
    {
        RectTransform coach;
        Label taskTitle,taskAction;
        int step;
        bool finished,waiting;
        float coachRefresh;
        public Vector2? Recommendation {get;private set;}
        public void Practice()=>game.Begin(new BattlePlan(Operation.Assault,Sector.Basin,Challenge.Recruit));
        void BuildCoach(){
            coach=Box(controls,"Field tutor",19,74,324,58);
            var baseTint=Gradient(coach,0,0,324,58,Dark.Opacity(.974f));
            baseTint.slope=-.41f;baseTint.cut=9;
            Plate(coach,1,5,2.6f,49,Gold);
            var hit=Plate(coach,2,0,280,58,Color.clear,true,"Instruction");
            Hook(hit,EventTriggerType.PointerClick,e=>{if(Primary(e))Direct();});
            Hook(hit,EventTriggerType.PointerEnter,_=>hit.color=Gold.Opacity(.077f));
            Hook(hit,EventTriggerType.PointerExit,_=>hit.color=Color.clear);
            taskTitle=Text(coach,"",14,2,242,26,15,Gold);
            taskAction=Text(coach,"",14,25,267,28,14,Paper);
            Limit(taskAction,12);
            Glyph(coach,Sign.Forward,252,8,16,Gold);
            var close=Plate(coach,282,0,42,44,Color.clear,true,"Dismiss tutor");
            PanelFace(close.transform,0,0,31,31,Dark.Opacity(.86f)).style=DeckSurface.Shape.Dial;
            Glyph(close.transform,Sign.Close,7,7,17,Silver);
            Explain(close,"本局隐藏引导");
            Hook(close,EventTriggerType.PointerClick,e=>{
                if(!Primary(e))return;
                Visible(coach,false);Recommendation=null;drilling=false;
                game.SuppressPointer();
            });
        }
        void StartLesson(){
            Recommendation=null;drilling=finished=waiting=false;step=0;coachRefresh=0;
            lessonPier=default;lessonHull=lessonProducer=null;
            Visible(coach,game.Training&&(s.plan.mode==Operation.Assault||s.plan.Oil)&&!game.Replaying&&!s.plan.duel);
        }
        void Direct(){
            if(!game.CanAct)return;
            game.Sound.Click();game.SuppressPointer();Fold();
            if(s.plan.Oil){GuideTide();return;}
            if(s.plan.Wide){GuideEstuary();return;}
            if(drilling){DirectSquad();return;}
            if(step<=2){
                game.Home();
                var kind=step==1?Kind.Dynamo:Kind.Foundry;
                var construction=s.Closest(Vector2.zero,s.player,kind);
                if(waiting&&construction!=null){game.LookAt(construction.pos);return;}
                if(!waiting)game.Choose(kind);
            }else if(step==3){game.Choose(Kind.Lancer);if(!game.Replaying)Tab(true);}
            else if(step==4)game.SelectAll();
            else if(finished){
                game.LookAt(s.headquarters[s.Opponent].pos);
            }else{
                game.LookAt(Vector2.zero);
                if(game.Selected==0||game.Focus.building)game.SelectAll();
                game.AttackMode();
            }
            coachRefresh=0;
        }
        Vector2? Recommend(Kind kind){
            var centre=kind==Kind.Dynamo?new Vector2(-35,-24):new Vector2(-24,-20);
            if(s.Invalid(kind,centre)==null)return centre;
            for(int d=1;d<=8;d++)for(int i=-d;i<=d;i++)for(int j=-d;j<=d;j++){
                if(Mathf.Abs(i)!=d&&Mathf.Abs(j)!=d)continue;
                var p=centre+new Vector2(i,j);
                if(s.Invalid(kind,p)==null)return p;
            }
            return null;
        }
        void Teach(){
            if(!coach.gameObject.activeSelf||FieldTime.Now<coachRefresh)return;
            coachRefresh=FieldTime.Now+.18f;
            if(s.plan.Oil){TeachTide();return;}
            if(s.plan.Wide){TeachEstuary();return;}
            if(drilling){TeachSquad();return;}
            bool power=s.Count(Kind.Dynamo)>0,foundry=s.Count(Kind.Foundry)>0;
            bool units=s.completed>0||s.queue.Count>0;
            if(s.owner==s.player)finished=true;
            int n=!power?1:!foundry?2:!units?3:game.Selected==0||game.Focus.building?4:5;
            step=finished?6:n;
            Recommendation=null;
            var kind=step==1?Kind.Dynamo:Kind.Foundry;
            waiting=step<=2&&s.Count(kind,s.player,true)>0;
            taskTitle.text=step switch{
                1=>"01    /    建造涡轮电站",2=>"02    /    建造战车厂",3=>"03    /    生产一辆主战坦克",
                4=>"04    /    集结部队",5=>"05    /    占领中继塔",_=>"训练完成    /    向东推进"
            };
            if(step<=2){
                if(waiting){taskAction.text="工程施工中，完成后继续";return;}
                if(game.Blueprint==kind){
                    Recommendation=Recommend(kind);
                    taskAction.text=Recommendation.HasValue?"左击金色标记处开工，右击取消":"左击青色空地开工";
                }else taskAction.text=step==1?"按 B 选电站，或点此开始建造":"按 B 选车厂，或点此开始建造";
            }else if(step==3)taskAction.text="按 U 选坦克，或点此排产";
            else if(step==4)taskAction.text="按 F 或点此选中作战部队";
            else if(step==5){
                if(game.March)Recommendation=s.points[0].pos;
                taskAction.text=game.March?"左击中继塔附近，独占 5 秒":game.ClassicKeys?"按 A 进攻，或点此定位中继塔":"按 G 进攻，或点此定位中继塔";
            }else taskAction.text="点此查看敌方基地，右击集火";
        }
    }
}
