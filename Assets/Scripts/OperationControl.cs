using UnityEngine;
using static Strait.Palette;

namespace Strait
{
    public sealed partial class BattleCommand
    {
        public BattlePlan Plan {get;private set;}=BattlePlan.Standard;
        public DuelLink Link {get;private set;}
        public FrameBudget Video {get;private set;}
        public bool OnlineMenu {get;private set;}
        public bool Replaying {get;private set;}
        public bool Loading {get;private set;}
        public bool TakingOver {get;private set;}
        public bool Training=>Plan.difficulty==Challenge.Recruit;
        public bool Gallery=>Battle!=null&&Battle.phase==Phase.Briefing&&Ui.Archive;
        public bool CanAct=>Battle?.phase==Phase.Running&&!OnlineMenu&&!Replaying&&!Loading&&!Ui.Guide&&!Ui.WheelOpen;
        public bool Rival=>board.RivalExhibit;
        public float Rate {get;private set;}=1;
        // Tactical planning stops simulation ticks only. Orders still pass
        // through Issue, so prices, formation slots, cancellations, save games
        // and replays use the same rules as a live command on this tick.
        public bool OrdersHeld {get;private set;}
        public void ToggleOrderPause(){
            if(Plan.duel||!CanAct)return;
            OrdersHeld=!OrdersHeld;
            if(!OrdersHeld){
                if(Ui.MapOpen)Ui.ToggleMap();
                Battle.Note("行动开始   /   ×"+Rate.ToString("0.#"),1.4f);
            }else Battle.Note("时间暂停    /    按数字键选队下令，Enter 继续");
            Ui.ShowOrderPause();
            Video.Reset();
        }
        public Formation Shape {get;private set;}
        public Support Request {get;private set;}
        public Vector2 Ship=>board.Ship;
        public bool Pointing=>liningUp||Blueprint.HasValue||Aim!=OrderAim.None||Request!=Support.None;
        public bool CanSave=>!Battle.plan.duel&&!Replaying&&!Loading&&record!=null&&
            (Battle.phase==Phase.Running||Battle.phase==Phase.Paused);
        public bool HasReplay {get;private set;}
        public float LoadProgress=>record==null?0:Mathf.Clamp01((float)Battle.ticks/Mathf.Max(1,record.until));
        FieldRecord record;
        float accumulator;
        int switchedAt;
        bool leaving;
        public void Difficulty(){
            var p=Plan; p.difficulty=Training?Challenge.Regular:Challenge.Recruit;Plan=p;Sound.Click();
        }
        public void Begin(BattlePlan options){
            record=null;Plan=options;StartRound();
        }
        public void StartRound(){
            if(Plan.duel&&!Link.Playing)return;
            if(record?.handover==true){TakeOver();return;}
            ShowConcept=false;RestoreView();board.PreviewMode=RiflePreview.Ready;
            board.RivalExhibit=false;
            Replaying=Loading=TakingOver=HasReplay=false;
            record=Plan.duel?null:new FieldRecord{plan=Plan,initialFunds=startingFunds,firstWave=secondsToFirstWave};
            ResetRound(Phase.Running);
        }
        public void ContinueStory(){
            if(Plan.Story&&Plan.mode!=Operation.Breakout&&Battle.phase==Phase.Victory)
                Begin(new BattlePlan(Plan.mode+1,Plan.sector,Plan.difficulty));
        }
        internal void Remember(FieldRecord save){
            // Ship tracking can take the lens beyond the land grid. Resume at the
            // command position from which the player entered the tracking view.
            if(TrackingShip){save.centre=beforeShip;save.zoom=previousHeight;save.bearing=previousHeading;}
            save.centre=FieldLayout.For(save.plan.sector).Clamp(save.centre);
            save.formation=Shape;
            save.survey=board.SaveSurvey();
            foreach(var u in Battle.units){
                if(u.hp<=0||u.side!=Battle.player)continue;
                int bits=0;
                for(int i=0;i<teams.Length;i++)if(teams[i].Contains(u))bits|=1<<i;
                if(!u.selected&&bits==0)continue;
                save.locals.Add(new FieldRecord.LocalUnit{id=u.id,selected=u.selected,groups=bits});
            }
            save.locals.Sort((a,b)=>a.id.CompareTo(b.id));
        }
        void RecallLocalState(){
            board.RestoreSurvey(record.survey);
            Shape=record.formation;
            foreach(var entry in record.locals){
                var u=Battle.Find(entry.id,true);
                if(u==null||u.side!=Battle.player)continue;
                u.selected=entry.selected&&u.alive;
                for(int i=0;i<teams.Length;i++)if((entry.groups&(1<<i))!=0)teams[i].Add(u);
            }
            Recount();
        }
        public bool SaveGame()=>CanSave&&record.Write(this,false);
        public bool LoadGame(bool replay=false)=>Restore(FieldRecord.Read(replay),replay,false);
        internal void TakeOver(){
            if(Loading||Plan.duel)return;
            if(!Restore(FieldRecord.Handover(),false,true)){
                Title();Ui.ShowError("无法读取会战记录");
            }
        }
        bool Restore(FieldRecord loaded,bool replay,bool takeover){
            if(loaded==null)return false;
            TakingOver=takeover;
            Link.Close();Plan=loaded.plan;record=loaded;Replaying=HasReplay=replay;Loading=!replay;
            ShowConcept=false;RestoreView();board.PreviewMode=RiflePreview.Ready;board.RivalExhibit=false;
            ResetRound(Phase.Running);
            return true;
        }
        void RestoreCheckpoint(){
            double start=Time.realtimeSinceStartupAsDouble;
            while(Battle.ticks<record.until&&Battle.phase==Phase.Running){
                record.Feed(Battle);Battle.Tick(Skirmish.Step);
                if(Battle.ticks%30==0&&Time.realtimeSinceStartupAsDouble-start>.011)return;
            }
            record.Feed(Battle);
            if(Battle.phase!=Phase.Running||record.signature!=DuelLink.Signature(Battle)){
                Title();Ui.ShowError("存档与当前战局数据不符，未载入");return;
            }
            Loading=false;RecallLocalState();
            if(!TakingOver&&record.heldRate>0){
                Rate=record.heldRate;OrdersHeld=true;
            }
            wanted=Centre=record.centre;Bearing=orientation=record.bearing;Zoom=height=record.zoom;
            Battle.fx=Effects;Battle.supportFx=SupportEffects;
            if(TakingOver){
                // Let a player survey the existing fight before committing.
                Rate=.5f;
                Battle.Note("守住中桥    /    1 队已选中    ·    T 恢复常速",8);
                TakingOver=false;
            }else Battle.Note(OrdersHeld?"布令中    /    指令已恢复，Enter 继续":"已恢复战局");
            Ui.Transition();Ui.ShowOrderPause();Video.Reset();
        }
        public void Title(){
            OnlineMenu=Loading=TakingOver=Replaying=leaving=false;
            Link.Close();record=null;
            Plan=BattlePlan.Standard;
            Ui.Main();board.RivalExhibit=false;ShowConcept=false;RestoreView();
            board.PreviewMode=RiflePreview.Ready;
            ResetRound(Phase.Briefing);
        }
        public void CompareRival(){
            if(!Gallery)return;
            board.RivalExhibit=!board.RivalExhibit;
            ShowConcept=false;board.PreviewMode=RiflePreview.Ready;
            ResetRound(Phase.Briefing);
        }
        public void Pause(){
            if(Loading||Battle.phase!=Phase.Paused&&Battle.phase!=Phase.Running)return;
            if(Battle.plan.duel){
                OnlineMenu=!OnlineMenu;
                armed=Dragging=panning=false;CancelPlace();Ui.Transition();return;
            }
            bool stop=Battle.phase==Phase.Running;CancelPlace();
            Battle.phase=stop?Phase.Paused:Phase.Running;
            armed=Dragging=panning=false;
            Time.timeScale=stop?0:1;Sound.SetGain(stop);Ui.Transition();
        }
        public void Withdraw(){
            if(!Link.Playing||leaving)return;
            leaving=Link.Queue(new FieldOrder{action=Directive.Withdraw});
            OnlineMenu=false;Ui.Transition();
        }
        void Connection(){
            if(!Link.Busy&&!(Link.State==DuelLink.Mode.Dropped&&Battle.plan.duel))return;
            var phase=Battle.phase;
            int tick=Battle.ticks;
            Link.Pump(Battle);
            if(!Link.Host&&Battle.ticks!=tick)accumulator=0;
            if(Link.State==DuelLink.Mode.Ready){
                Link.Start();Begin(Link.Plan);
            }else if(Link.State==DuelLink.Mode.Dropped&&Battle.plan.duel){
                string issue=Link.Problem;Title();Ui.ShowError(issue);
            }else if(phase==Phase.Running&&Battle.phase!=phase)EndRound();
        }
        void EndRound(){
            OnlineMenu=false;Time.timeScale=0;CancelPlace();armed=Dragging=panning=false;
            if(!Replaying&&!FieldBenchmark.Running){
                if(Battle.phase==Phase.Victory&&Plan.Story)FieldRecord.Pass(Plan.Chapter);
                if(!Plan.duel&&record!=null)HasReplay=record.Write(this,true);
            }
            if(Plan.duel)Link.Close();
            Ui.Transition();
            Sound.Play(Battle.phase==Phase.Victory?ActionFx.Capture:ActionFx.Alert,default);
        }
        public void Speed(){
            if(Battle.plan.duel||Battle.phase!=Phase.Running)return;
            if(OrdersHeld){ToggleOrderPause();return;}
            Rate=Rate==1?2:Rate==2?.5f:1;
            Battle.Note(Rate==2?"快速推进   ×2":Rate<1?"战术慢速   ×0.5":"标准速度   ×1",1.4f);
        }
        public void FormationNext(){
            if(!CanAct)return;
            Shape=(Formation)(((int)Shape+1)%3);Battle.Note("行进队形   /   "+ShapeName);
        }
        public string ShapeName=>Shape==Formation.Wedge?"楔形":Shape==Formation.Column?"纵队":"横队";
        public void SupportMode(Support support){
            if(!CanAct)return;
            if(Request==support){CancelPlace();return;}
            CancelPlace();
            float ready=support==Support.Sweep?Battle.scanReady[Battle.player]:Battle.repairReady[Battle.player];
            if(ready>Battle.time){Battle.Note("支援冷却中   "+Mathf.CeilToInt(ready-Battle.time)+" 秒");return;}
            Request=support;
            Battle.Note(support==Support.Sweep?"选择侦察区域，照亮周围 10 秒":"选择抢修区域，为友军恢复 35% 耐久");
        }
        void SupportEffects(Support support,Vector2 p){
            board.Mark(p,support==Support.Sweep?Aqua:Mint);Sound.Play(ActionFx.Capture,p);
        }
        public void CallSupport(Vector2 p){
            if(Request==Support.None)return;
            if(Issue(new FieldOrder{action=Request==Support.Sweep?Directive.Scan:Directive.Repair,point=Battle.layout.Clamp(p)}))CancelPlace();
        }
        bool Issue(FieldOrder o){
            if(!CanAct)return false;
            if(Plan.duel)return Link.Queue(o);
            if(!Battle.Execute(o,Battle.player))return false;
            record?.Track(Battle,o);Ui.DrillOrder(o.action);return true;
        }
        public void Scrap()=>Issue(new FieldOrder{action=Directive.Recycle,target=Focus?.id??0});
        public void Service()=>Issue(new FieldOrder{action=Directive.Maintain,target=Focus?.id??0});
        public void Refund(int index=0)=>Issue(new FieldOrder{action=Directive.Cancel,target=index});
        public void Choose(Kind k){
            if(!CanAct)return;
            var s=Battle;var need=s.Need(k);
            if(need!=null){s.Note(need);return;}
            if(k==Kind.Derrick&&FleetSelected){OilMode();return;}
            if(k==Kind.Shipyard&&FleetSelected&&HasFerry){HarbourMode();return;}
            if(k.Info().speed>0){
                var site=Focus;
                int producer=site!=null&&site.kind==Skirmish.Producer(k)&&!site.constructing?site.id:0;
                Issue(new FieldOrder{action=Directive.Buy,kind=k,target=producer,append=ClickKeys.shift});return;
            }
            if(k.Info().price>s.funds[s.player]){s.Note("资金不足，等待矿车回厂");return;}
            CancelPlace();Blueprint=k;s.Note(k==Kind.Derrick?"点击舰艇附近的油田    /    选舰后右击油田可远程派遣":
                k.Offshore()?"沿岸蓝格可建造    /    Shift 连建    /    右击取消":"左键建造   /   Shift 连建   /   右键取消");
        }
    }
}
