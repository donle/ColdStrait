using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        readonly System.Random draws=new();
        Page returnTo;
        RectTransform landing,landingLink;
        LandingChart plotter;
        RawImage available,chart;
        Label register,stats;
        Button exchange;
        readonly int[] portStarts=new int[4];
        BattlePlan plotted;
        int savedA,savedB,onlineA,onlineB;
        Opening savedForce,onlineForce;
        byte savedRival;
        Label sitingHint,approachNote;
        float markerAlert,previewRivalsUntil;
        string markerInfo;
        int savedSize=-1;
        Label mapReading,plotTitle,plotRoute,landingCode,dropMode,dropStrength,dropForce,dropRival,dropHint,dropApproach,dropCash,dropDifficulty;
        readonly Label[] coordinates=new Label[2],pinNames=new Label[8];
        readonly Image[] pinMarks=new Image[8],strips=new Image[2];
        readonly RectTransform[] entries=new RectTransform[5];
        Button launchDrop,padsSwitch,planDrop;
        RectTransform launchShortcut;
        Approach pairing;
        bool showDropArea;
        public bool Planning=>page==Page.Landing;
        BattlePlan ApplyDrop(BattlePlan plan)=>plan.Sea?plan.WithLanding(portStarts[plan.duel?2:0],
            portStarts[plan.duel?3:1],plan.duel?onlineForce:savedForce).Against(savedRival):plan.duel?plan.WithLanding(onlineA,onlineB,onlineForce):
            plan.WithLanding(savedA,savedB,savedForce).Against(savedRival);

        void BuildLanding(){
            landingLink=Box(home,"Field planning",-406,-222,360,80,1,0);
            var hot=Key(landingLink,"",0,0,360,80,SeaLanding);hot.name="海陆联战";
            var faceplate=(DeckSurface)hot.targetGraphic;
            faceplate.color=Hex("0B232A").Opacity(.96f);faceplate.edge=Gold.Opacity(.76f);
            Gradient(landingLink,3,4,202,72,Team.Opacity(.33f));
            Plate(landingLink,0,13,4,54,Aqua);
            Glyph(landingLink,Sign.Map,21,18,42,Aqua);
            Text(landingLink,"海陆联战",79,6,184,40,24,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Text(landingLink,"潮门三角洲   /   自由部署",79,43,264,28,16,Silver);
            Text(landingLink,"F8",269,9,43,36,17,Aqua,Centred,true);
            Glyph(landingLink,Sign.Forward,312,15,24,Aqua);

            landing=Layer(scenery,"Operation headwaters");
            Shade(landing,Hex("04111A").Opacity(.87f),true);
            var body=Box(landing,"Survey table",-632,-417,1264,834,.5f,.5f);
            LinkKey(body,Sign.Back,"返回   ESC",0,3,142,LeaveLanding);
            register=Text(body,"SECTOR   41      /      TIDAL   REACH",170,3,316,42,15,Cool);
            Tracking(register,3.8f);
            Limit(register,13);
            string key=Application.platform==RuntimePlatform.OSXPlayer||Application.platform==RuntimePlatform.OSXEditor?"Cmd":"Ctrl";
            Key(body,"复制开局   "+key+"+C",497,4,163,39,CopyDrop,false,15);
            Key(body,"粘贴开局   "+key+"+V",671,4,163,39,PasteDrop,false,15);
            landingCode=Text(body,"",846,3,417,42,15,Aqua,Right,true);
            Limit(landingCode,12);
            Plate(body,0,52,1264,1,Edge.Opacity(.77f));Plate(body,0,51,102,3,Gold);
            var bezel=Box(body,"Coastal survey",0,71,881,759);
            var mat=Film(bezel,Ink.Opacity(.98f),true,14);mat.edge=Bezel;
            Plate(bezel,15,15,850,680,Dark);
            var viewport=Box(bezel,"Coastline",15,15,850,680);
            viewport.gameObject.AddComponent<RectMask2D>();
            chart=Photo(viewport,0,0,850,680,Resources.Load<Texture2D>("Front/ReconReach"));
            chart.color=new Color(.88f,.94f,.99f);
            available=Photo(viewport,0,0,850,680,Resources.Load<Texture2D>("Front/ReachPads"));
            available.color=Aqua.Opacity(.26f);
            plotter=Layer(viewport,"Landing pins").gameObject.AddComponent<LandingChart>();
            plotter.raycastTarget=true;plotter.place=ChooseDrop;plotter.point=InspectLanding;
            for(int i=0;i<pinNames.Length;i++){
                var pin=pinMarks[i]=Plate(viewport,0,0,21,21,Dark.Opacity(.81f));
                pin.rectTransform.localRotation=Quaternion.Euler(0,0,0);
                Frame(pin.rectTransform,Silver.Opacity(.55f),1);
                pinNames[i]=Text(pin.transform,(i+1).ToString(),0,-.5f,21,21,13,Paper,Centred,true);
            }
            Frame(viewport,Silver.Opacity(.42f),1.2f);
            for(int j=0;j<2;j++)for(int i=1;i<34;i++)
                Plate(bezel,15+i*25,j==0?8:696,1.2f,i%5==0?6:3,Edge);
            for(int j=0;j<2;j++)for(int i=1;i<27;i++)
                Plate(bezel,j==0?8:866,15+i*25,i%5==0?6:3,1.2f,Edge);
            Glyph(bezel,Sign.Map,25,712,24,Aqua);
            mapReading=Text(bezel,"",61,704,627,41,16,Paper);
            Limit(mapReading,13);
            padsSwitch=Key(bezel,"可用区   ALT",696,707,169,38,()=>{
                showDropArea=!showDropArea;RefreshPlotOverlay();
            },false,15);
            var sidePanel=Box(body,"Campaign desk",891,71,388,759);
            var armour=Film(sidePanel,Ink.Opacity(.965f),false,14);armour.edge=Bezel;
            Gradient(sidePanel,4,4,370,78,Team.Opacity(.11f));
            var right=Box(body,"Deployment orders",906,73,358,756);
            plotTitle=Text(right,"回澜群岬",0,-6,334,60,37,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Tracking(plotTitle,3.8f);
            exchange=Key(right,"",234,3,124,40,SwapChart,false,15);
            stats=Text(right,"350 × 280 米   /   6 桥   4 浅滩   20 矿区",1,53,356,27,15,Silver);
            Limit(stats,13);
            for(int side=0;side<2;side++){
                int n=side;
                var color=side==0?Aqua:Enemy;
                var line=Box(right,side==0?"Friendly HQ":"Hostile HQ",0,99+side*49,298,43);
                var switchSide=Plate(line,0,0,298,43,Color.clear,true,"Set landing side");
                strips[side]=Plate(line,0,0,3.4f,43,color);
                Gradient(line,4,0,280,43,color.Opacity(.12f));
                Glyph(line,side==0?Sign.Home:Sign.Rival,14,9,25,color);
                Text(line,side==0?"我方":"对手",49,0,63,42,17,color,TextAlignmentOptions.MidlineLeft,true);
                coordinates[side]=Text(line,"",103,0,187,42,16,Paper,Right);
                Hook(switchSide,EventTriggerType.PointerClick,e=>{if(Primary(e))SetSide(n);});
            }
            Rotary(right,Sign.Return,308,119,48,"","交换基地",SwitchBases,Gold);
            plotRoute=Text(right,"",0,202,358,31,16,Gold,TextAlignmentOptions.MidlineLeft,true);
            Limit(plotRoute,13);
            Plate(right,0,246,358,1,Edge.Opacity(.62f));
            dropMode=OptionRow(right,0,258,"交战规则",SelectRule);
            dropDifficulty=OptionRow(right,1,311,"对手难度",AdjustDifficulty);
            dropStrength=OptionRow(right,2,364,"战斗兵力",AdjustStrength);
            dropForce=OptionRow(right,3,417,"先遣编成",AdjustForce);
            dropRival=OptionRow(right,4,470,"对手编成",AdjustRival);
            dropHint=Text(right,"",0,480,358,65,16,Silver,TextAlignmentOptions.TopLeft);
            Wrap(dropHint);
            approachNote=Text(right,"",0,480,358,42,15,Cool,TextAlignmentOptions.TopLeft);
            Wrap(approachNote);
            sitingHint=Text(right,"",0,517,358,26,15,Gold);
            Limit(sitingHint,13);
            dropCash=Text(right,"",0,544,358,31,16,Aqua,TextAlignmentOptions.MidlineLeft,true);
            Limit(dropCash,13);
            Plate(right,0,584,358,1,Edge.Opacity(.62f));
            dropApproach=Text(right,"",42,595,137,42,16,Paper,Centred,true);
            Rotary(right,Sign.Back,0,598,36,"","上一种重选策略",()=>Pairing(-1),Silver);
            Rotary(right,Sign.Forward,186,598,36,"","下一种重选策略",()=>Pairing(1),Silver);
            var roll=Key(right,"重选双方",236,593,121,40,()=>RollDrops(false),false,16);
            roll.name="重新抽取部署点";
            var opponent=Key(right,"仅换对手  9",236,640,121,40,()=>RollDrops(true),false,15);
            opponent.name="保留我方基地";
            var keys=Text(right,"1–8 推荐点   /   0 互换基地",0,646,224,28,14,Cool);
            Limit(keys,12);
            planDrop=Key(right,"先布令",0,691,131,62,()=>StartLanding(true),false,19);
            Caption(planDrop).rectTransform.anchoredPosition=new Vector2(0,11);
            Text(planDrop.transform,"Shift + Enter",0,34,131,23,13,Aqua,Centred,true);
            Explain(planDrop.targetGraphic,"时间暂停时安排多队开局，按 Enter 一起出发");
            launchDrop=ActionKey(right,Sign.Play,"进入战场",141,691,217,62,()=>StartLanding(false),true,20);
            launchShortcut=Text(launchDrop.transform,"ENTER",261,0,74,60,12,Dark,Right,true).rectTransform;
            Visible(landing,false);
        }
        Label OptionRow(RectTransform parent,int index,float y,string caption,System.Action<int> action){
            var line=entries[index]=Box(parent,caption,0,y,358,47);
            Text(line,caption,0,0,114,47,16,Silver);
            Rotary(line,Sign.Back,118,4,39,"","减少"+caption,()=>action(-1),Aqua);
            var readout=Text(line,"",159,0,156,47,18,Paper,Centred,true);
            Rotary(line,Sign.Forward,318,4,39,"","增加"+caption,()=>action(1),Aqua);
            return readout;
        }
        public void SeaLanding(){
            if(InputBlocked||page!=Page.Home||s.phase!=Phase.Briefing)return;
            PlotLanding(ApplyDrop(BattlePlan.OilFields));
        }
        void SwapChart(){
            if(!Planning)return;
            plotted=ApplyDrop(new BattlePlan(plotted.Oil?Operation.Assault:plotted.mode,plotted.Sea?Sector.Reach:Sector.Tide,plotted.difficulty,plotted.duel,savedSize));
            pairing=Approach.Any;plotter.active=0;markerInfo=null;UpdateLanding();
        }
        public void FreeLanding(){
            if(InputBlocked||page!=Page.Home||s.phase!=Phase.Briefing)return;
            PlotLanding(ApplyDrop(BattlePlan.OpenField));
        }
        void PlotLanding(BattlePlan setup){
            returnTo=page;plotted=setup;
            markerInfo=null;markerAlert=previewRivalsUntil=0;
            savedSize=setup.Sized?setup.extraGroups:setup.duel?hostStrength:openingSize;
            plotter.active=0;showDropArea=false;
            Open(Page.Landing);
        }
        void LeaveLanding(){
            if(!Planning)return;
            Open(returnTo);
        }
        public string ScenarioCode=>Planning?LandingCode.Write(plotted):"";
        public void CopyDrop(){
            if(!Planning||InputBlocked)return;
            GUIUtility.systemCopyBuffer=ScenarioCode;
            PlotAlert("已复制开局码    /    在自由部署页粘贴即可恢复双方选址和编成");
        }
        public void PasteDrop(){
            if(!Planning||InputBlocked)return;
            ImportLanding(GUIUtility.systemCopyBuffer);
        }
        public bool ImportLanding(string data){
            if(!Planning||InputBlocked)return false;
            if(!LandingCode.Read(data,plotted.duel,out var next)){
                PlotAlert(plotted.duel?"开局码无效    /    联机支持交锋、三塔、扩张与潮门油田争夺":"开局码无效    /    请粘贴完整的 T51 或 R41 开局码");
                return false;
            }
            plotted=next;
            if(plotted.Sized)savedSize=plotted.extraGroups;
            pairing=Approach.Any;plotter.active=0;
            UpdateLanding();
            PlotAlert("已载入    /    "+plotted.Title+"    /    "+plotted.ForceName+(plotted.duel?"    /    双人对战":"    /    "+plotted.Difficulty));
            return true;
        }
        void StartLanding(bool prepare){
            if(!Planning||!plotted.ValidStart)return;
            RecordLanding();
            if(plotted.duel){
                var setup=plotted;
                linkSector=setup.sector;linkRule=setup.mode;hostStrength=setup.extraGroups;
                Open(Page.Link);
                Host(setup);RefreshLink();
            }else{
                game.Begin(plotted);
                if(prepare){
                    game.ToggleOrderPause();
                    if(!plotted.Build){
                        game.Team(0,false,false,false);
                        ToggleMap();
                    }
                }
            }
        }
        void RecordLanding(){
            if(plotted.Sea){
                int slot=plotted.duel?2:0;
                portStarts[slot]=plotted.landingA;portStarts[slot+1]=plotted.landingB;
            }
            if(plotted.duel){
                if(!plotted.Sea){onlineA=plotted.landingA;onlineB=plotted.landingB;}
                if(!plotted.Build)onlineForce=plotted.opening;
            }else{
                if(!plotted.Sea){savedA=plotted.landingA;savedB=plotted.landingB;}
                if(!plotted.Build){savedForce=plotted.opening;savedRival=plotted.rival;}
            }
        }
        void SetSide(int side){
            plotter.active=side;previewRivalsUntil=0;
            for(int i=0;i<2;i++){
                strips[i].color=(i==0?Aqua:Enemy).Opacity(i==side?1:.26f);
                coordinates[i].color=i==side?Chalk:Silver;
            }
            InspectLanding(0,0);
        }
        void SwitchBases(){
            var map=plotted.Chart;
            plotted=plotted.WithLanding(map.Drop(plotted,1),map.Drop(plotted,0),plotted.opening);
            UpdateLanding();
        }
        void ChooseDrop(int side,int id){
            var map=plotted.Chart;
            int old=map.Drop(plotted,side);
            if(!map.Suitable(id)||id==old)return;
            int other=map.Drop(plotted,1-side);
            bool shifted=!map.Pairable(id,other);
            if(shifted){
                // The player can put either marker on any eligible square.
                // Automatically slide the opposing marker to the nearest
                // legal location and display the measured separation.
                other=map.Nearest(ReachTerrain.Position(other),id);
            }
            plotted=plotted.WithLanding(side==0?id:other,side==0?other:id,plotted.opening);
            UpdateLanding();
            if(shifted)PlotAlert((side==0?"对手":"我方")+"基地已移至最近的合规位置    /    基地间距至少 76 米");
        }
        void PlotAlert(string text){
            markerInfo=text;markerAlert=FieldTime.Now+2.2f;
            mapReading.text=text;mapReading.color=Gold;
        }
        void InspectLanding(int id,float gap){
            if(plotter.Comparison!=null){
                mapReading.color=Paper;mapReading.text=plotter.Comparison;return;
            }
            if(markerInfo!=null&&FieldTime.Now<markerAlert){
                mapReading.color=Gold;mapReading.text=markerInfo;return;
            }
            mapReading.color=Paper;
            if(id==0){
                mapReading.text=plotter.active==0?plotted.Sea?"左拖我方  ·  右击对手  ·  悬停油田看航程，悬停基地看舰炮射界":"左拖我方  ·  右击对手  ·  间距 ≥ 76 米  ·  悬停矿点或塔比较行程":
                    "正在部署对手    /    按住 Alt 查看符合筛选的红区    /    手动选址不限";
                return;
            }
            var data=plotted.Chart;
            string note=!data.Pairable(id,data.Drop(plotted,1-plotter.active))?"间距不足，对方标记将自动移开":
                gap>1.5f?$"就近吸附  {gap:0} 米":"地势平整，可以部署";
            mapReading.text=SiteReading(id)+"    /    "+note;
        }
        string SiteReading(int id){
            var p=ReachTerrain.Position(id);
            return plotted.Chart.Region(id)+"    "+(p.x>=0?"东":"西")+Mathf.Abs(p.x).ToString("000")+
                "   "+(p.y>=0?"北":"南")+Mathf.Abs(p.y).ToString("000");
        }
        string ApproachName=>pairing switch{
            Approach.Neighbours=>"同岸近战",Approach.Across=>"隔河对峙",
            Approach.Distant=>"远距发展",_=>"全域随机"
        };
        const string NoRival="当前基地没有符合筛选的对手落点    /    可更换条件或重选双方";
        void Pairing(int delta){
            pairing=(Approach)(((int)pairing+delta+4)%4);
            dropApproach.text=ApproachName;
            previewRivalsUntil=FieldTime.Now+2.2f;
            RefreshPlotOverlay();
            int count=plotter.Candidates;
            PlotAlert(count==0?NoRival:$"红区共 {count:N0} 个对手落点    /    保留当前部署    /    按 9 仅换对手");
        }
        void RollDrops(bool lockFirst){
            var map=plotted.Chart;
            if(!lockFirst){
                plotted=map.Roll(plotted,pairing,draws);
                markerInfo=null;UpdateLanding();return;
            }
            var next=map.Opponent(plotted,pairing,draws,out int count);
            if(next.landingB==plotted.landingB){
                PlotAlert(count==0?NoRival:"当前对手已在唯一符合筛选的落点    /    可更换条件或重选双方");
                return;
            }
            plotted=next;UpdateLanding();
            PlotAlert($"已保留我方基地    /    {ApproachName}    /    共 {count:N0} 个对手落点");
        }
        void SelectRule(int delta){
            Operation next=BattlePlan.NextRule(plotted.mode,delta,plotted.sector,plotted.duel);
            if(plotted.Sized)savedSize=plotted.extraGroups;
            plotted=new BattlePlan(next,plotted.sector,plotted.difficulty,plotted.duel,savedSize)
                .WithLanding(plotted.landingA,plotted.landingB,plotted.duel?onlineForce:savedForce).Against(savedRival);
            UpdateLanding();
        }
        void AdjustDifficulty(int delta){
            if(plotted.duel)return;
            plotted.difficulty=(Challenge)(((int)plotted.difficulty+delta+3)%3);
            UpdateLanding();
        }
        void AdjustForce(int delta){
            if(plotted.Build)return;
            plotted.opening=(Opening)(((int)plotted.opening+delta+4)%4);
            UpdateLanding();
        }
        void AdjustRival(int delta){
            if(plotted.duel||plotted.Build)return;
            plotted=plotted.Against((byte)((plotted.rival+5+delta)%5));
            UpdateLanding();
        }
        void AdjustStrength(int delta){
            if(!plotted.Sized)return;
            plotted.extraGroups=NextSizeFor(plotted.sector,plotted.extraGroups,delta);
            UpdateLanding();
        }
        public bool HintLanding(int n,bool enemy){
            if(!Planning||s.phase!=Phase.Briefing||InputBlocked)return false;
            if(n<8)ChooseDrop(enemy?1:plotter.active,plotted.Chart.hints[n]);
            else if(n==8)RollDrops(true);
            else SwitchBases();
            return true;
        }
        void UpdateLanding(){
            RecordLanding();
            var t=plotted.Chart;
            int a=t.Drop(plotted,0),b=t.Drop(plotted,1);
            var local=ReachTerrain.Position(a);var rival=ReachTerrain.Position(b);
            chart.texture=Resources.Load<Texture2D>("Front/Recon"+plotted.sector);
            available.texture=Resources.Load<Texture2D>("Front/"+plotted.sector+"Pads");
            register.text=plotted.Sea?"SECTOR   51      /      TIDEMOUTH":"SECTOR   41      /      TIDAL   REACH";
            plotTitle.text=plotted.Sea?"潮门三角洲":"回澜群岬";
            Caption(exchange).text=plotted.Sea?"切换至群岬":"切换至潮门";
            stats.text=plotted.Sea?"350 × 280 米   /   7 桥   3 浅滩   10 油田":"350 × 280 米   /   6 桥   4 浅滩   20 矿区";
            plotter.Display(plotted);
            landingCode.text=(plotted.duel?"房主":"部署")+"    /    "+LandingCode.Write(plotted);
            coordinates[0].text=SiteReading(a);coordinates[1].text=SiteReading(b);
            SetSide(plotter.active);
            plotRoute.text=$"{(t.Shore(a)==t.Shore(b)?"同岸":"隔河")}    /    直线 {(local-rival).magnitude:0} 米    /    参考行程 {plotter.distance} 米";
            for(int i=0;i<pinNames.Length;i++){
                var p=ReachTerrain.Position(t.hints[i]);
                pinMarks[i].rectTransform.anchoredPosition=plotter.Pin(p)+new Vector2(-10.5f,10.5f);
                Visible(pinMarks[i],(local-p).sqrMagnitude>14*14&&(rival-p).sqrMagnitude>14*14);
            }
            dropMode.text=plotted.Title;dropDifficulty.text=plotted.Difficulty;
            int ForceSize(int side)=>10*(plotted.extraGroups+1)-(plotted.Force(side)==Opening.Industry?2:0);
            dropStrength.text=plotted.rival==0?ForceSize(0)+(plotted.Sea?" 陆军":" 单位"):ForceSize(0)+" 对 "+ForceSize(1);
            dropRival.text=plotted.rival==0?"跟随我方":BattlePlan.ForceLabel(plotted.Force(1));
            dropForce.text=plotted.ForceName;
            Visible(entries[1],!plotted.duel);
            Visible(entries[2],plotted.Sized);Visible(entries[3],!plotted.Build);
            Visible(entries[4],!plotted.Build&&!plotted.duel);
            int rows=0;
            float step=entries[4].gameObject.activeSelf&&plotted.Sized?47:53;
            float top=step==47?249:258;
            foreach(var entry in entries)if(entry.gameObject.activeSelf){
                entry.anchoredPosition=new Vector2(0,-(top+rows*step));rows++;
            }
            dropHint.rectTransform.anchoredPosition=new Vector2(0,-(top+rows*step+(rows==5?1:6)));
            dropHint.text=plotted.Oil?(plotted.difficulty==Challenge.Recruit?"左上角有海战引导，可随时关闭。":"采油台每 5 秒交付 1 批，缺电停产。"):plotted.Sea?(plotted.Build?"自建船坞，争夺内海油田。":"另有船坞、巡逻艇和满载的登陆艇。"):plotted.Forces;
            sitingHint.rectTransform.anchoredPosition=new Vector2(0,rows==5?-528:-517);
            dropCash.rectTransform.anchoredPosition=new Vector2(0,rows==5?-551:-544);
            // Three or fewer rows leave room for a second tactical note.
            Visible(approachNote,rows<4);
            if(rows<4){
                approachNote.rectTransform.anchoredPosition=new Vector2(0,-(315+rows*53));
                approachNote.rectTransform.sizeDelta=new Vector2(358,198-rows*53);
                approachNote.text=plotted.Build?"兵营可独立开工。第一批步兵就能按 O 开分矿，或用 Shift + O 抢占远处地块。":
                    plotted.Defence?"每轮援军从对手的基地出发。选远距开局可以争取更多布防时间。":
                    "双方采用相同编成。房主确定选址，对手加入后同步部署。";
            }
            float close=10000,rich=10000;
            for(int i=0;i<t.seams.Length;i++){
                float d=(t.seams[i]-local).magnitude;
                close=Mathf.Min(close,d);
                if(i>=t.seams.Length-6)rich=Mathf.Min(rich,d);
            }
            sitingHint.text=plotted.Sea?$"船坞距基地 {plotter.HomeDistance} 米    /    最近分矿 {close:0} 米":$"直线    最近分矿 {close:0} 米    /    富矿 {rich:0} 米";
            dropApproach.text=ApproachName;
            int cash=plotted.StartingCash(plotted.duel?2950:game.startingFunds)+(plotted.opening==Opening.Industry?600:0);
            dropCash.text=$"资金 {cash:N0}    /    "+plotted.Task;
            Visible(planDrop,!plotted.duel);
            var main=(RectTransform)launchDrop.transform;
            main.anchoredPosition=new Vector2(plotted.duel?0:141,-691);
            Resize(main,plotted.duel?358:217,62);
            var label=Caption(launchDrop);
            Resize(label.rectTransform,plotted.duel?358:217,62);
            label.text=plotted.duel?"创建房间":"进入战场";
            Visible(launchShortcut,plotted.duel);
            RefreshPlotOverlay();
        }
        void RefreshPlotOverlay(){
            if(markerInfo!=null&&FieldTime.Now>=markerAlert){
                markerInfo=null;InspectLanding(0,0);
            }
            bool held=Keyboard.current!=null&&Keyboard.current.altKey.isPressed;
            bool on=showDropArea||held;
            bool rivals=on&&plotter.active==1||FieldTime.Now<previewRivalsUntil;
            plotter.PreviewRivals(rivals,pairing);
            bool showAll=on&&!rivals;
            if(available.gameObject.activeSelf!=showAll||padsSwitch.targetGraphic.color!=(on?Gold:Rib)){
                Visible(available,showAll);ActiveKey(padsSwitch,on);
            }
        }
    }
}
