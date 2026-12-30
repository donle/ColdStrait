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
        FieldMarks worldMarks;
        RectTransform controls,annotations,timeTray;
        int uiSize;
        readonly RectTransform[] callout=new RectTransform[3],handover=new RectTransform[3];
        readonly Label[] marker=new Label[3];
        readonly Label[] pennants=new Label[3];
        public bool ShowFlags=>game.PlacingFlag||s.time<game.FlagUntil||game.ProducerSelected;
        public Vector2? SiteFlag=>game.ProducerSelected?game.Focus.localFlag:null;
        public bool ShowCommon=>!SiteFlag.HasValue&&(!s.infantryFlag[s.player].HasValue||!s.armourFlag[s.player].HasValue);
        RectTransform callBars,resourceBar;
        Label mineCount,mineOrder,campOrder;
        RectTransform campBar;
        readonly Label[] district=new Label[ReachTerrain.MaxDeposits];
        public string ScaleName=>uiSize==0?"紧凑":uiSize==1?"标准":"放大";
        public void NextSize(){
            uiSize=(uiSize+1)%3;PlayerPrefs.SetInt("strait.deck",uiSize);
            HideHint();FitControls();
            if(Guide)SyncOptions();
        }
        void FitControls(){
            if(!controls||hud.rect.width<1)return;
            float k=uiSize==0?.855f:uiSize==1?.94f:Mathf.Min(1.16f,hud.rect.width/1310f);
            Vector2 size=hud.rect.size*(1/k-1);
            if(controls.localScale.x!=k)controls.localScale=Vector3.one*k;
            if(controls.sizeDelta!=size)controls.sizeDelta=size;
        }
        Label modeName,targetLabel,countdown,threat,bank,energy,army,rateText;
        string originalHeading;
        Troop alertFocus,readout;
        int readoutHealth;
        bool readoutLow,readoutConstruction,readoutHigh;
        Surface readoutGround;
        Insignia missionSign;
        Label issueText,toastText,mapTitle,mapOrder,chartId,reserve;
        RectTransform powerBar,toast,issuePanel,scoreTray,mapLayer;
        RectTransform oilClock;
        Label oilPayout;
        Image oilFill;
        Button rateKey,clockContinue,mapContinue;
        RadarChart radar,largeMap;
        readonly Label[] postName=new Label[3],mapTags=new Label[3],scoreValue=new Label[2];
        readonly RectTransform[] postBar=new RectTransform[3];
        readonly Button[] postButton=new Button[3];
        readonly Label[] plus=new Label[6];
        readonly Vector2[] receipts=new Vector2[6];
        readonly float[] receiptTime=new float[6];
        int nextCredit;
        float refresh;
        int over=-1;
        static Color Tint(int side,int player)=>side<0?Silver:side==player?Aqua:Enemy;

        void BuildTactical(){
            var marks=annotations=Layer(hud,"Field annotations");
            marks.gameObject.AddComponent<Canvas>();
            worldMarks=Layer(marks,"Selection and health").gameObject.AddComponent<FieldMarks>();
            worldMarks.game=game;worldMarks.raycastTarget=false;
            for(int i=0;i<plus.Length;i++){
                plus[i]=Text(marks,"",0,0,99,33,19,Gold,Centred,true);
                ShadowText(plus[i]);Visible(plus[i],false);
            }
            for(int i=0;i<3;i++){
                var baseTag=Box(marks,"Reinforcement "+i,0,0,52,26);
                Film(baseTag,Carbon.Opacity(.94f),false,6);
                var pennant=pennants[i]=Text(baseTag,i==0?"共用":i==1?"步兵":"战车",0,0,54,26,15,
                    i==0?Mint:i==1?Aqua:Gold,Centred,true);
                Visible(baseTag,false);
                var tag=callout[i]=Box(marks,"Post "+Code(i),0,0,31,26);
                var plate=Film(tag,Carbon.Opacity(.91f),false,7);plate.rim=.6f;
                marker[i]=Text(tag,Code(i),0,-1,31,26,15,Chalk,Centred,true);
                handover[i]=Plate(tag,3,23,25,3,Aqua).rectTransform;Visible(tag,false);
            }
            uiSize=Mathf.Clamp(PlayerPrefs.GetInt("strait.deck",1),0,2);
            controls=Layer(hud,"Instruments");controls.pivot=new Vector2(.5f,.5f);Stretch(controls);FitControls();
            // The objective fades into the scene. Only the enamel badge catches the pointer.
            var mission=Box(controls,"Orders",13,11,303,54);
            var visor=Gradient(mission,23,0,317,54,Dark.Opacity(.97f));
            visor.slope=-.65f;
            var badge=PanelFace(mission,0,0,54,54,Carbon,true,"Current objective");
            badge.style=DeckSurface.Shape.Dial;badge.rim=1.6f;badge.edge=Bronze;
            Hook(badge,EventTriggerType.PointerClick,e=>{if(Primary(e))JumpToOrder();});
            Explain(badge,"定位任务或警报   /   K 查看遇袭点");
            ScaleRim(mission,5,5,44,Gold);
            missionSign=Glyph(mission,Sign.Target,14,13,26,Gold);
            modeName=Text(mission,"",65,2,234,21,13,Ice,TextAlignmentOptions.MidlineLeft,true);
            targetLabel=Text(mission,"",64,20,238,31,17,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Limit(modeName,11);Limit(targetLabel,14);ShadowText(modeName);ShadowText(targetLabel);
            Gradient(mission,60,51,172,1.5f,Gold);
            var centre=timeTray=Box(controls,"Operations clock",-138,-8,276,52,.5f);
            var topPlate=Film(centre,Carbon,true,16);topPlate.rim=1.4f;
            Pins(centre,9,20,255);
            countdown=Text(centre,"",17,7,77,39,20,Chalk,Centred,true);
            rateKey=Key(centre,"",98,10,43,31,game.Speed,false,14);
            rateKey.name="Speed";
            (rateKey.targetGraphic as DeckSurface).color=Dark;
            rateText=Caption(rateKey);rateText.color=Ice;
            Hook(rateKey.targetGraphic,EventTriggerType.PointerClick,e=>{
                if(e is PointerEventData mouse&&mouse.button==PointerEventData.InputButton.Right)
                    game.ToggleOrderPause();
            });
            Explain(rateKey.targetGraphic,"T  变速    /    右击或 Shift + T 暂停布令");
            Seam(centre,146,15,19);
            threat=Text(centre,"",151,7,109,39,14,Gold,Centred,true);Limit(threat,12);
            clockContinue=Key(centre,"",91,7,173,38,game.ToggleOrderPause,true,15);
            clockContinue.name="执行布令";
            Visible(clockContinue,false);
            scoreTray=Box(centre,"Stations",22,51,232,36);
            Film(scoreTray,Dark.Opacity(.975f),true,12);
            scoreValue[0]=Text(scoreTray,"",5,0,44,35,18,Aqua,Centred,true);
            scoreValue[1]=Text(scoreTray,"",183,0,44,35,18,Enemy,Centred,true);
            for(int i=0;i<3;i++){
                int n=i;
                var button=postButton[i]=Key(scoreTray,Code(i),51+i*45,2,40,30,()=>game.LookAt(s.points[n].pos),false,16);
                postName[i]=Caption(button);
                postBar[i]=Plate(button.transform,3,28,34,2.5f,Aqua).rectTransform;
                Explain(button.targetGraphic,"查看 "+Code(i)+" 塔");
            }
            oilClock=Box(scoreTray,"Oil deliveries",50,2,132,31);
            var barrels=Plate(oilClock,0,0,132,31,Color.clear,true,"Oilfields");
            Glyph(oilClock,Sign.Oil,7,4,19,Gold);
            oilPayout=Text(oilClock,"",27,0,103,26,14,Paper,Centred,true);
            Plate(oilClock,8,26,116,2,Rib);
            oilFill=Plate(oilClock,8,26,116,2,Gold);
            Hook(barrels,EventTriggerType.PointerClick,e=>{if(Primary(e))ToggleMap();});
            Explain(barrels,"每 5 秒各台交付 1 批    /    点击查看油田");
            var finance=Box(controls,"Resources",-382,9,371,44,1);
            var money=Film(finance,Carbon,true,10);
            money.rim=1.35f;
            Glyph(finance,Sign.Cash,10,10,24,Gold);
            bank=Text(finance,"",38,0,75,42,20,Gold,TextAlignmentOptions.MidlineLeft,true);Limit(bank,15);
            Seam(finance,115,10,23);
            Glyph(finance,Sign.Power,122,10,21,Aqua);
            energy=Text(finance,"",143,3,72,27,14,Chalk,Centred,true);Limit(energy,11);
            Plate(finance,147,29,65,4,Dark);
            powerBar=Plate(finance,147,29,65,4,Aqua).rectTransform;
            for(int i=1;i<8;i++)Plate(finance,146+i*8.2f,29,1.55f,4,Dark);
            Seam(finance,221,10,23);
            Glyph(finance,Sign.Squad,230,10,22,Silver);
            army=Text(finance,"",252,0,39,42,17,Paper,Centred,true);
            Explain(Plate(finance,9,3,106,34,Color.clear,true,"Funds"),"资金   /   矿车自动采集");
            Explain(Plate(finance,121,3,97,34,Color.clear,true,"Electricity"),"电力消耗   /   总产能");
            Explain(Plate(finance,226,3,66,34,Color.clear,true,"Strength"),"现役部队   /   大型战场上限 144，其他战场 64");
            Rotary(finance,Sign.Book,296,5,34,"","F1   指挥手册",ToggleGuide,Paper);
            Rotary(finance,Sign.Pause,331,5,34,"","Esc   战局菜单",game.Pause,Paper);
            resourceBar=Box(finance,"Ore network",150,47,216,32);
            var ledge=Film(resourceBar,Carbon,true,7);ledge.edge=Bezel;ledge.rim=1;
            var buttonMine=Plate(resourceBar,1,1,121,30,Color.clear,true,"Commission a mine");
            Glyph(buttonMine.transform,Sign.Cash,5,6,17,Gold);
            mineOrder=Text(buttonMine.transform,"O  分矿   920",23,0,95,30,14,Gold,Centred,true);
            Explain(buttonMine,"选中部队按 O，点击矿脉开分矿，再点待建矿区撤销");
            Hook(buttonMine,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.OpenMine();game.SuppressPointer();}});
            Seam(resourceBar,122,7,18);
            var cycle=Plate(resourceBar,124,1,89,30,Color.clear,true,"Cycle outposts");
            mineCount=Text(cycle.transform,"",0,0,87,30,13,Aqua,Centred,true);
            Hook(cycle,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.CycleMine();game.SuppressPointer();}});
            Explain(cycle,"F5   轮巡己方矿区与待建分矿");
            campBar=Box(resourceBar,"Field command",-151,0,149,32);
            var strip=Film(campBar,Carbon,true,7);strip.edge=Bezel;strip.rim=1;
            var camp=Plate(campBar,0,0,149,32,Color.clear,true,"Forward base");
            Glyph(camp.transform,Sign.Tower,7,7,18,Aqua);
            campOrder=Text(camp.transform,"Shift+O  设哨  920",26,0,118,32,13,Aqua,Centred,true);
            Hook(camp,EventTriggerType.PointerClick,e=>{if(Primary(e)){game.OpenOutpost();game.SuppressPointer();}});
            Explain(camp,"选小队后 Shift+O 在远处设哨，完工后可在同岸 36 米内扩建。再点工地可撤单");
            BuildNavalStrip(finance);
            toast=Box(controls,"Battle message",-233,57,466,33,.5f);
            var notice=Film(toast,Dark.Opacity(.87f),false,13);notice.rim=.8f;
            callBars=Box(toast,"Wireless",10,12,24,9);Stripes(callBars,0,0,3,8,Gold);
            toastText=Text(toast,"",34,0,411,33,15,Paper,Centred,true);Limit(toastText,12);
            issuePanel=Box(hud,"Order cursor",0,0,248,33);
            Film(issuePanel,Dark.Opacity(.94f),false,7);
            issueText=Text(issuePanel,"",6,0,236,33,15,Paper,Centred,true);Limit(issueText,12);

            var chart=Box(controls,"Intelligence",10,-172,198,162,0,0);
            var rim=Film(chart,Carbon,true,9);rim.rim=1.6f;rim.edge=Bezel;
            radar=Chart(chart,8,8,182,125);
            var expand=Plate(chart,36,131,96,30,Color.clear,true,"Expand map");
            Glyph(expand.transform,Sign.Map,3,7,16,Ice);
            chartId=Text(expand.transform,"",18,-1,78,30,13,Ice,Centred,true);
            Hook(expand,EventTriggerType.PointerClick,e=>{if(Primary(e))ToggleMap();});
            Explain(expand,"Tab   战区全图");
            Rotary(chart,Sign.Home,7,131,29,"","空格   基地全景",game.Home,Silver);
            Rotary(chart,Sign.Minus,133,131,29,"","拉远镜头",()=>game.MoveLens(3),Chalk);
            Rotary(chart,Sign.Plus,162,131,29,"","拉近镜头",()=>game.MoveLens(-3),Chalk);
            BuildProduction();BuildSelection();BuildStrips(centre);BuildCoach();HintPlate();BuildWheel();
            mapLayer=Layer(hud,"Theatre map");Shade(mapLayer,Dark.Opacity(.81f),true);
            var map=Box(mapLayer,"Overview",-480,-402,960,804,.5f,.5f);
            Film(map,Glass);
            mapTitle=Text(map,"",34,14,283,54,24,Chalk,TextAlignmentOptions.MidlineLeft,true);Limit(mapTitle,17);
            mapContinue=ActionKey(map,Sign.Play,"",34,17,273,45,game.ToggleOrderPause,true,17);
            mapContinue.name="地图执行布令";
            Visible(mapContinue,false);
            BuildMapWings(map);
            ActionKey(map,Sign.Close,"关闭    TAB",749,17,177,45,ToggleMap,false,16);
            largeMap=Chart(map,34,80,892,614,true);
            for(int i=0;i<3;i++){
                mapTags[i]=Text(largeMap.transform,Code(i),0,0,33,31,21,Paper,Centred,true);
                ShadowText(mapTags[i]);
            }
            for(int i=0;i<district.Length;i++){
                district[i]=Text(largeMap.transform,"",0,0,66,23,13,Gold,Centred,true);
                ShadowText(district[i]);
            }
            for(int i=0;i<concessions.Length;i++){
                concessions[i]=Text(largeMap.transform,"油 "+(i+1).ToString("00"),0,0,54,20,13,Gold,Centred,true);
                ShadowText(concessions[i]);
            }
            BuildPlanMarkers();
            BuildRelief(map);
            reserve=Text(map,"",727,705,196,34,15,Aqua,Right,true);Limit(reserve,13);
            mapOrder=Text(map,"",37,744,891,42,17,Paper);Limit(mapOrder,14);
        }

        void JumpToOrder(){
            if(s.Distress!=null)game.JumpToRaid();
            else if(s.plan.Oil)ToggleMap();
            else if(s.plan.Defence)game.Home();
            else if(s.plan.Capture||s.plan.mode==Operation.Signal)game.LookAt(s.points[0].pos);
            else game.LookAt(s.headquarters[s.Opponent].pos);
        }
        public void ToggleMap(){
            if(s.phase!=Phase.Running||game.OnlineMenu||game.Loading||Guide)return;
            if(WheelOpen)CloseRing();
            bool show=!MapOpen;Fold();HideHint();
            Visible(mapLayer,show);over=-1;
            if(show){
                game.ResetPointer();Visible(issuePanel,false);
                largeMap.Bind(s.plan,charts);BindFields();
                Visible(reliefSwitch,s.plan.Wide);reliefPinned=false;RefreshRelief();
                mapTitle.text=s.layout.title+"  /  "+s.plan.Title;
                for(int i=0;i<district.Length;i++){
                    var tag=district[i];Visible(tag,s.plan.Wide&&i<s.layout.ore.Length);
                    if(!s.plan.Wide||i>=s.layout.ore.Length)continue;
                    tag.rectTransform.anchoredPosition=largeMap.At(s.layout.ore[i])+new Vector2(-33,-14);
                    tag.text=(s.layout.Rich(i)?"富矿  ":"")+(i+1).ToString("00");
                }
                for(int i=0;i<3;i++){
                    var tag=mapTags[i];Visible(tag,i<s.points.Length);
                    if(i<s.points.Length)tag.rectTransform.anchoredPosition=largeMap.At(s.points[i].pos)+new Vector2(14,29);
                }
            }
            if(!show)game.SuppressPointer();
            refresh=0;
        }
        public void ShowOrderPause(){
            bool held=game.OrdersHeld;
            Visible(rateKey,!s.plan.duel&&!held);Visible(threat,!held);
            Visible(clockContinue,held);Visible(mapContinue,held);Visible(mapTitle,!held);
            if(held){
                var go=s.ticks==0?"开战":"继续";
                Caption(clockContinue).text="Enter    /    "+go;
                Caption(mapContinue).text="布令中    /    Enter "+go;
            }
            refresh=0;
        }
        void ResetTactical(){
            radar.Bind(s.plan,charts);StartLesson();
            jobPage=0;Visible(shipping,false);
            Visible(resourceBar,s.plan.Wide&&!game.Replaying);Visible(campBar,s.plan.FreeStart);
            alertFocus=readout=null;modeName.color=Ice;missionSign.color=Gold;
            modeName.text=originalHeading=(game.Replaying?"回放":s.plan.duel?"双人":s.plan.Story?"战役":"遭遇战")+"    /    "+s.plan.Title;
            targetLabel.text=s.plan.Task;
            missionSign.symbol=RuleSign(s.plan.mode);missionSign.SetVerticesDirty();
            chartId.text=s.layout.title;
            Visible(outerProduction,!game.Replaying);Visible(selection,!game.Replaying);Visible(supportRow,!game.Replaying);
            Visible(scoreTray,s.plan.Capture||s.plan.Oil);
            Visible(oilClock,s.plan.Oil);
            foreach(var button in postButton)Visible(button,s.plan.Capture);
            Visible(transport,s.plan.mode==Operation.Lifeline);previousTransport=0;Visible(groupBar,false);
            ShowOrderPause();
            for(int i=0;i<plus.Length;i++){receiptTime[i]=-100;Visible(plus[i],false);}
            Fold();HideHint();
        }
        public void Credit(Vector2 p,int amount){
            int n=nextCredit++%plus.Length;
            receipts[n]=p;receiptTime[n]=FieldTime.Now;
            plus[n].text="+"+amount;
        }
        Vector2 Local(Vector2 px){
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,px,null,out var pt);
            return pt-new Vector2(hud.rect.xMin,hud.rect.yMax);
        }
        // Reuse the objective instrument. Hover inspection and a raid never
        // introduce another pointer target or shift the player's controls.
        void Instrument(){
            var view=game.Inspected;
            var alarm=s.Distress;
            bool low=view!=null&&view.building&&s.Low(view.side);
            // A moving unit can change ground without changing HP or selection.
            var ground=view==null||view.building||view.kind.Marine()?Surface.Ground:s.grid.Material(view.pos);
            bool high=view!=null&&!view.kind.Marine()&&s.grid.High(view.pos)&&!(view.kind==Kind.Relay&&low);
            if(view==readout&&alertFocus==alarm&&readoutGround==ground&&readoutHigh==high){
                if(view==null&&(alarm==null||alarm.alive==(readoutHealth>0)))return;
                if(view!=null&&view.hp==readoutHealth&&low==readoutLow&&view.constructing==readoutConstruction)return;
            }
            alertFocus=alarm;readout=view;readoutLow=low;readoutGround=ground;readoutHigh=high;
            if(view!=null){
                readoutHealth=view.hp;readoutConstruction=view.constructing;
                bool own=view.side==s.player;
                string surface=ground switch{
                    Surface.Road=>"公路",Surface.Bridge=>"桥面",
                    Surface.Marsh=>"湿地",Surface.Ford=>"浅滩",_=>null
                };
                string travel="";
                if(surface!=null){
                    int change=Mathf.RoundToInt((s.grid.Speed(view.pos,view.kind.Infantry())-1)*100);
                    travel=(high?"  ":"  ·  ")+surface+(change>0?" +":" ")+change+"%";
                }
                modeName.text=(own?"我方":"敌方")+(high&&surface!=null?" ":"  /  耐久 ")+view.hp+"/"+view.spec.hp+(high?"  高地视野+4":"")+travel;
                modeName.color=missionSign.color=own?Aqua:Fire;
                string name=!own&&view.kind==Kind.Lancer?"北极星主战坦克":view.spec.name;
                string stat=view.constructing?"建设中":view.weapon?
                    low?"缺电停火":"射程 "+view.spec.reach.ToString("0.##"):
                    "视野 "+s.Vision(view);
                string effect=view.kind.Infantry()&&ground==Surface.Marsh?"  直射 -20%":"";
                targetLabel.text=effect==""?name+"   /   "+stat:name+" / "+stat+effect;
                missionSign.symbol=view.kind==Kind.Derrick?Sign.Oil:view.kind.Marine()?Sign.Anchor:view.weapon?Sign.Target:Sign.Scan;
            }else{
                readoutHealth=alarm?.hp??0;
                modeName.text=alarm==null?originalHeading:"K   定位    /    "+alarm.spec.name+(alarm.alive?"遇袭":"被毁");
                modeName.color=alarm==null?Ice:Gold;
                targetLabel.text=s.plan.Task;
                missionSign.color=alarm==null?Gold:Enemy;
                missionSign.symbol=alarm==null?RuleSign(s.plan.mode):Sign.Shield;
            }
            missionSign.SetVerticesDirty();
        }
        void WorldReadouts(){
            worldMarks.SetVerticesDirty();
            var now=FieldTime.Now;
            for(int i=0;i<plus.Length;i++){
                float elapsed=now-receiptTime[i];
                bool alive=elapsed>=0&&elapsed<1.7f;
                Visible(plus[i],alive);if(!alive)continue;
                plus[i].rectTransform.anchoredPosition=Local(game.Project(receipts[i],4))+new Vector2(-49,elapsed*22+16);
                plus[i].color=Gold.Opacity(Mathf.Min(1,(1.7f-elapsed)*2.5f));
            }
            for(int i=0;i<3;i++){
                Vector2? rallyAt=i==0?SiteFlag??(ShowCommon?s.rally:null):i==1?s.infantryFlag[s.player]:s.armourFlag[s.player];
                if(i==0)pennants[0].text=SiteFlag.HasValue?"本处":"共用";
                bool label=ShowFlags&&rallyAt.HasValue&&!game.Pointing;
                var tag=(RectTransform)pennants[i].transform.parent;
                if(label){
                    var v=Local(game.Project(rallyAt.Value,.13f));
                    label=v.y<-124&&v.y>55-hud.rect.height&&v.x>35&&v.x<hud.rect.width-45;
                    tag.anchoredPosition=v+new Vector2(-15,60);
                }
                Visible(tag,label);
                bool show=s.plan.Capture;
                if(show){
                    var point=s.points[i];var v=Local(game.Project(point.pos,5.15f));
                    show=v.y<-82&&v.y>55-hud.rect.height&&v.x>20&&v.x<hud.rect.width-20;
                    if(show){
                        callout[i].anchoredPosition=v+new Vector2(-15,27);
                        marker[i].color=point.contested?Gold:Tint(point.owner,s.player);
                        Resize(handover[i],25*Mathf.Abs(point.control),2.5f);
                        handover[i].GetComponent<Image>().color=Tint(point.control>=0?0:1,s.player);
                    }
                }
                Visible(callout[i],show);
            }
            // Keep the aim point clear. Only a rejected building site needs
            // local text. Other orders are explained by the top status strip.
            string bad=game.Blueprint is Kind k&&over<0&&game.Aiming?s.Invalid(k,game.Landing,preview:true):null;
            if(game.Aiming&&game.Aim==OrderAim.Charter&&!game.HarbourPreview.Valid)bad="请移到目标海岸附近";
            if(game.Aiming&&game.Aim==OrderAim.Outpost)bad=s.CampError(game.Landing);
            bool mineHint=false;
            int oil=-1;
            if(game.Aim==OrderAim.Charter&&game.Aiming&&game.HarbourPreview.Valid){
                float d=Vector2.Distance(game.Ground(game.Cursor),game.HarbourPreview.sea);
                if(d>13){
                    mineHint=true;
                    bad=$"深水泊位距此 {Mathf.RoundToInt(d)} 米    /    Tab 查看";
                }
            }
            if(s.plan.Sea&&game.Aiming&&bad==null&&
                (!game.Pointing||game.Aim==OrderAim.Prospect||game.Blueprint==Kind.Derrick)){
                oil=s.Sea.Oil(game.Ground(game.Cursor),game.Aim==OrderAim.Prospect?9:5.4f);
                if(oil>=0){bad=FieldName(oil);mineHint=true;}
            }
            if(game.Aiming&&bad==null&&game.Aim!=OrderAim.Charter&&game.Aim!=OrderAim.Prospect&&(game.Aim==OrderAim.Expansion||game.Focus?.kind==Kind.Mule||s.plan.Wide&&game.Hover==null)){
                int deposit=s.NearestMine(game.Ground(game.Cursor),game.Aim==OrderAim.Expansion?7:3.1f);
                if(deposit>=0){bad=s.DepositName(deposit)+"   /   "+s.MineStatus(deposit);mineHint=true;}
            }
            Visible(issuePanel,bad!=null);
            if(bad!=null){
                var v=Local(game.Cursor);
                float w=Mathf.Min(mineHint?403:248,bad.Length*15+28);
                Resize(issuePanel,w,31);Resize(issueText.rectTransform,w-12,31);
                float left=v.x-w-17,right=v.x+17;
                float top=Mathf.Clamp(v.y-30,-hud.rect.height+35,-3);
                if(oil>=0){
                    // The click tolerance extends well past the marker at close zoom.
                    // Clear both the pointer and the suggested oilfield diamond.
                    var marker=Local(game.ProjectSea(s.Sea.fields[oil]));
                    if(marker.y>top-62&&marker.y<top+31){
                        right=Mathf.Max(right,marker.x+32);
                        left=Mathf.Min(left,marker.x-32-w);
                    }
                }
                float x=right+w+9<=hud.rect.width?right:left;
                if(x<3){
                    x=Mathf.Clamp(v.x-w*.5f,3,hud.rect.width-3-w);
                    top=v.y<-105?v.y+87:v.y-81;
                }
                issuePanel.anchoredPosition=new Vector2(x,top);
                issueText.color=mineHint?Gold:Enemy;issueText.text=bad;
            }
        }
        void DrawTactical(){
            FitControls();HintUpdate();SupplyMotion();Instrument();
            if(WheelOpen)HoverRing();
            bool field=!MapOpen&&!game.OnlineMenu&&!Guide;
            Visible(annotations,field);
            Visible(timeTray,!game.OrdersHeld||!MapOpen);
            if(field)WorldReadouts();
            else Visible(issuePanel,false);
            if(FieldTime.Now<refresh)return;
            refresh=FieldTime.Now+.091f;
            int me=s.player;
            bool low=s.Low();
            DrawStrips();DrawNavalStrip();Teach();
            radar.SetVerticesDirty();
            if(MapOpen){
                largeMap.SetVerticesDirty();
                RefreshMapWings();
                reserve.text=game.OrdersHeld?$"已选 {game.Selected}    /    资金 {s.funds[me]:N0}":
                    "部队  "+s.troops[me]+"/"+s.ArmyLimit+"    已选  "+game.Selected;
                reserve.color=game.OrdersHeld?Gold:Aqua;
                mapOrder.text=game.Aim==OrderAim.Outpost?"左击空地设哨    /    预付 920    /    完工后可在同岸 36 米内扩建    /    再点撤销":game.Aim==OrderAim.Expansion?"单击金色矿脉派兵开矿    /    双菱形为富矿    /    再点待建矿区可撤单":game.Pointing?"左击地图下达当前指令    /    右击取消":game.Replaying?"左击地图跳转视角":game.OrdersHeld?"战局暂停    /    选队后右击进攻    /    Shift 连点排路":"左击地图跳转视角    /    选中部队后右击地图进攻    /    战局仍在继续";
                for(int i=0;i<s.points.Length;i++)mapTags[i].color=Tint(s.points[i].owner,me);
            }
            if(s.plan.Wide){
                mineCount.text="F5   "+s.MineCount()+" / "+s.layout.ore.Length;
                campOrder.color=game.Aim==OrderAim.Outpost?Gold:s.funds[me]<Skirmish.OutpostCost?Silver:Aqua;
                mineOrder.color=game.Aim==OrderAim.Expansion?Aqua:s.funds[me]<920?Silver:Gold;
                if(MapOpen){
                    RefreshRelief();
                    int deposit=largeMap.MineUnder(game.Cursor);
                    bool establishing=game.Aim==OrderAim.Outpost;
                    charts.ShowSites(s,establishing||game.Aim==OrderAim.Charter,game.Aim==OrderAim.Charter?Kind.Shipyard:Kind.Relay);
                    if(establishing&&largeMap.GroundUnder(game.Cursor,out var hover)){
                        var site=new Vector2(Mathf.Round(hover.x),Mathf.Round(hover.y));
                        var camp=s.CampAt(site);
                        if(camp!=null)mapOrder.text=(camp.contested?"哨站遭遇敌军":camp.waiting?"等待清理场地":"设哨部队行进中")+"    /    单击撤销，退还 920";
                        else if(s.CampError(site) is string reason)mapOrder.text=reason+"    /    青色区域可设哨    /    右击取消";
                        else mapOrder.text="左击派兵设哨   920    /    浅绿线内可接入前哨    /    需要 40 电力";
                    }else if(deposit>=0)mapOrder.text=s.DepositName(deposit)+"    /    "+s.MineStatus(deposit);
                    else if(ReliefShown&&largeMap.GroundUnder(game.Cursor,out var ground))mapOrder.text=GroundTip(ground);
                    else if(!game.Pointing&&!game.Replaying)mapOrder.text=game.OrdersHeld?
                        (s.plan.FreeStart?"时间暂停    /    数字切队    /    右击进攻    /    O 开分矿    /    Shift+O 设哨":"时间暂停    /    数字切队    /    右击进攻    /    Shift 连点排路"):
                        "数字切队    /    右击进攻    /    Ctrl 持续下令    /    Shift 连点排路    /    O 开分矿";
                    if(s.plan.Sea)NavalReadout();
                    for(int i=0;i<s.layout.ore.Length;i++)district[i].color=s.Refinery(i)!=null?Aqua:s.expeditions[me,i]?.contested==true?Enemy:Gold;
                }
            }
            bank.text=s.funds[me].ToString("N0");
            energy.text=s.drain[me]+" / "+s.capacity[me];
            army.text=s.troops[me].ToString();
            Resize(powerBar,65*Mathf.Clamp01((float)s.drain[me]/Mathf.Max(1,s.capacity[me])),4);
            powerBar.GetComponent<Image>().color=energy.color=low?Enemy:Aqua;
            countdown.text=game.OrdersHeld?"布令中":Clock(s.plan.Deadline>0?Mathf.Ceil(s.Remaining):s.time);
            countdown.color=game.OrdersHeld||s.plan.Deadline>0&&s.Remaining<30?Gold:Chalk;
            rateText.text="×"+game.Rate.ToString("0.#");
            if(s.plan.Capture||s.plan.Oil){
                scoreValue[0].text=((int)s.score[me]).ToString();scoreValue[1].text=((int)s.score[1-me]).ToString();
            }
            if(s.plan.Oil){
                int rigs=s.Count(Kind.Derrick);
                oilPayout.text=low?"缺电停产":rigs==0?"开采油田":"本轮  +"+rigs+" 批";
                oilPayout.color=low?Enemy:rigs>0?Paper:Gold;
                oilFill.color=low?Enemy:Gold;
                Resize(oilFill.rectTransform,116*(s.ticks%150)/150f,2);
            }
            if(s.plan.Capture){
                for(int i=0;i<3;i++){
                    var post=s.points[i];var bar=postBar[i];
                    postName[i].color=post.contested?Gold:Tint(post.owner,me);
                    postButton[i].targetGraphic.color=post.owner<0?Panel:post.owner==me?Team.Opacity(.55f):Enemy.Opacity(.43f);
                    Resize(bar,34*Mathf.Abs(post.control),2.5f);
                    bar.GetComponent<Image>().color=Tint(post.control>=0?0:1,me);
                }
            }
            var core=s.points[0];bool urgent=s.waveTime<14&&!s.plan.duel;
            threat.color=urgent?Enemy:Gold;
            if(s.plan.mode==Operation.Signal){
                threat.text="传输   "+Mathf.FloorToInt(s.transmission)+" / 20 秒";
                threat.color=core.contested?Enemy:core.owner==me?Aqua:Gold;
            }
            else if(s.plan.Oil)threat.text=s.score[0]>=s.plan.Target&&s.score[0]==s.score[1]?"平局加赛":"目标    "+s.plan.Target+" 批";
            else if(s.plan.Capture)threat.text="目标    "+s.plan.Target+" 分";
            else if(s.plan.duel)threat.text="双人对战";
            else if(s.plan.Defence&&s.waveTime>1000)threat.text="最后一波";
            else threat.text=(s.plan.Defence?"第 "+(s.waves+1)+" 波   ":"敌袭   ")+Clock(Mathf.Ceil(s.waveTime));
            bool note=!game.SettingFront&&s.messageUntil>s.time&&!string.IsNullOrEmpty(s.message);
            string instruction=game.SettingFront?game.ShapeName+"   /   松开右键部署    C 换队形    Esc 取消":
                !game.Pointing||game.Aim==OrderAim.None&&!game.Blueprint.HasValue&&game.Request==Support.None?null:game.Blueprint.HasValue?"左键建造   /   Shift 连建   /   右键取消":
                game.Aim!=OrderAim.None?game.Instruction:
                game.Request==Support.Sweep?"选择侦察区域   /   右键取消":"选择抢修区域   /   右键取消";
            Visible(toast,note||low||instruction!=null);
            if(note||low||instruction!=null){
                toastText.text=note?s.message:instruction??(s.plan.Sea?"缺电    /    采油台停产，防御炮台停火":"电力不足    /    炮台停火，尽快建造电站");
                toastText.color=note?Paper:Gold;
                float w=Mathf.Clamp(toastText.preferredWidth+63,196,466);
                Resize(toast,w,33);Resize(toastText.rectTransform,w-53,33);
                toast.anchoredPosition=new Vector2(-w*.5f,s.plan.Capture||s.plan.Oil||s.plan.mode==Operation.Lifeline?-85:-51);
            }
            if(game.Replaying)return;
            DrawProduction();DrawSelection();
        }
    }
}
