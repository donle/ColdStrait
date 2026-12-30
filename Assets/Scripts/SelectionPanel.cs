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
        RectTransform selection,detailPlate,battalionLine,buildingLine,roster,health,supportRow;
        Label selectedName,selectedState,hpValue,facilityPrompt;
        RawImage portrait;
        Button march,halt,formation,fix,remove,all,flag,localRally,orders;
        readonly Button[] abilities=new Button[2],picks=new Button[10];
        readonly DialScale[] abilityBars=new DialScale[2];
        readonly Insignia[] supportIcon=new Insignia[2];
        readonly int[] composition=new int[Manual.Specs.Length];
        readonly RawImage[] silhouettes=new RawImage[10];
        Button selectNavy,discharge,prospect;
        Kind Included(int i)=>i<battalion.Length?battalion[i]:Skirmish.ShipTypes[i-battalion.Length];
        int salvageId;
        float salvageUntil;
        void BuildSelection(){
            supportRow=Box(controls,"Command powers",210,-174,42,164,0,0);
            selectNavy=Rotary(supportRow,Sign.Ferry,0,-41,41,"F6","F6   选中舰队    /    连按聚焦",game.SelectFleet,Aqua);
            all=Rotary(supportRow,Sign.Squad,0,0,41,"F","F   选中陆军，连按两次聚焦",game.SelectAll,Aqua);
            for(int i=0;i<2;i++){
                bool scan=i==0;
                var b=abilities[i]=Rotary(supportRow,scan?Sign.Scan:Sign.Medic,0,41+i*41,41,scan?"V":"Z",
                    scan?"V   空中侦察  10 秒":"Z   区域抢修  35%",
                    ()=>game.SupportMode(scan?Support.Sweep:Support.Restore),scan?Aqua:Mint,true);
                abilityBars[i]=b.GetComponentInChildren<DialScale>();
                supportIcon[i]=b.GetComponentInChildren<Insignia>();
            }
            orders=Rotary(supportRow,Sign.Target,0,123,41,"R","打开指令盘",()=>ToggleWheel(true),Gold);

            selection=Box(controls,"Command group",-200,-77,400,65,.5f,0);
            detailPlate=Layer(selection,"Live selection");
            var housing=Film(detailPlate,Carbon,true,15);housing.rim=1.35f;
            var portraitBack=Gradient(detailPlate,3,4,113,56,Team.Opacity(.74f));portraitBack.cut=13;
            portrait=Photo(detailPlate,-6,-8,104,69,null);
            var focus=Plate(detailPlate,5,3,86,59,Color.clear,true,"Focus selection");
            Explain(focus,"聚焦所选单位");
            Hook(focus,EventTriggerType.PointerClick,e=>{
                if(!Primary(e))return;
                game.Sound.Click();game.FrameSelection();game.SuppressPointer();
            });
            selectedName=Text(detailPlate,"",95,3,153,27,17,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Limit(selectedName,14);
            selectedState=Text(detailPlate,"",95,27,152,21,13,Silver);Limit(selectedState,11);
            Plate(detailPlate,95,50,93,5,Dark);
            health=Plate(detailPlate,95,50,93,5,Mint).rectTransform;
            for(int i=1;i<8;i++)Plate(detailPlate,94+11.7f*i,50,1.75f,5,Dark);
            hpValue=Text(detailPlate,"",192,41,60,21,12,Mint,Centred,true);Limit(hpValue,10);
            Seam(detailPlate,256,10,44);
            roster=Box(selection,"Selected types",263,6,318,53);
            for(int i=0;i<picks.Length;i++){
                var kind=Included(i);
                var key=picks[i]=Key(roster,"",i*54,0,52,53,()=>game.SelectKind(kind),false,13);
                key.name="Squad / "+kind;
                key.targetGraphic.color=Ink;((DeckSurface)key.targetGraphic).edge=Bezel;
                silhouettes[i]=Photo(key.transform,-2,-1,56,37,art[kind]);
                Caption(key).rectTransform.anchoredPosition=new Vector2(0,-15);
                Explain(key.targetGraphic,"只选"+kind.Info().name+"   /   Shift 从选择中移除");
            }
            battalionLine=Box(detailPlate,"Squad directives",-159,8,151,49,1,1);
            march=Rotary(battalionLine,Sign.March,0,0,49,"A","进攻移动    /    Shift 追加路线",game.AttackMode,Gold,true);
            halt=Rotary(battalionLine,Sign.Stop,50,0,49,"S","停止行动并清除命令",game.Halt,Paper);
            formation=Rotary(battalionLine,Sign.Group,100,0,49,"C","C   切换队形",game.FormationNext,Aqua);

            discharge=Rotary(battalionLine,Sign.Ferry,150,0,49,"O","O   卸载    /    左击预定登陆地点",game.BeachMode,Mint);
            prospect=Rotary(battalionLine,Sign.Oil,150,0,49,"O","O   派舰开采    /    左击金色油田",game.OilMode,Gold);
            buildingLine=Box(detailPlate,"Structure directives",-210,9,199,47,1,1);
            fix=ActionKey(buildingLine,Sign.Medic,"维修",0,1,92,44,game.Service,false,14);
            remove=ActionKey(buildingLine,Sign.Retire,"回收",96,1,102,44,Retire,false,14);
            flag=Rotary(buildingLine,Sign.Flag,96,0,45,"R","R    设置该兵种集结点   /   Shift + R 重置",()=>game.RallyMode(true,game.Appending),Mint);
            localRally=Rotary(buildingLine,Sign.Plant,143,0,45,"独立","Alt + R    仅限本处增援   /   加 Shift 还原",()=>game.SiteRallyMode(game.Appending),Gold);
            Explain(fix.targetGraphic,"工程队维修   /   每秒 10 资金");
            Explain(remove.targetGraphic,"按剩余耐久回收   /   再按一次确认");
            facilityPrompt=Text(buildingLine,"核心设施",96,0,104,47,15,Silver,Centred,true);
        }
        void Retire(){
            var u=game.Focus;
            if(u==null||!u.building||u.kind==Kind.Bastion)return;
            if(salvageId==u.id&&salvageUntil>FieldTime.Now){game.Scrap();salvageId=0;}
            else{salvageId=u.id;salvageUntil=FieldTime.Now+2.8f;}
            refresh=0;
        }
        static float TypeStep(int count)=>count<=6?54:Mathf.Floor(340f/count);
        void DrawSelection(){
            var u=game.Focus;
            bool mixed=game.Selected>1;
            Visible(selection,u!=null);
            for(int i=0;i<2;i++){
                bool scan=i==0;int me=s.player;
                float sec=Mathf.Max(0,(scan?s.scanReady[me]:s.repairReady[me])-s.time);
                bool targeted=game.Request==(scan?Support.Sweep:Support.Restore);
                Caption(abilities[i]).text=sec>0?Mathf.CeilToInt(sec).ToString():scan?"V":"Z";
                abilities[i].targetGraphic.color=targeted?Team:sec>0?Dark:Carbon;
                var tone=scan?Aqua:Mint;
                supportIcon[i].color=sec>0?Edge:targeted?Chalk:tone;
                abilityBars[i].Set(Mathf.Clamp01(1-sec/(scan?(s.Count(Kind.Relay)>0&&!s.Low()?32:55):85)),tone);
            }
            Visible(selectNavy,s.plan.Sea);
            bool fleet=game.FleetSelected;
            selectNavy.targetGraphic.color=fleet?Team:Carbon;
            all.targetGraphic.color=game.Selected>0&&!fleet?Team:Carbon;
            Caption(orders).text=game.ProducerSelected?"": "R";
            Caption(march).text=game.ClassicKeys?"A":"G";
            Caption(halt).text=game.ClassicKeys?"S":"X";
            if(u==null){salvageId=0;return;}
            int current=u.hp,max=u.spec.hp,kills=u.kills,slot=0;
            if(mixed){
                System.Array.Clear(composition,0,composition.Length);current=max=kills=0;
                foreach(var v in s.units)if(v.selected&&v.alive){
                    current+=v.hp;max+=v.spec.hp;kills+=v.kills;composition[(int)v.kind]++;
                }
                int types=0;
                foreach(int n in composition)if(n>0)types++;
                float step=TypeStep(types);
                for(int i=0;i<picks.Length;i++){
                    int cnt=composition[(int)Included(i)];
                    Visible(picks[i],cnt!=0);
                    if(cnt>0){
                        SupplyRect((RectTransform)picks[i].transform,step*slot++,0,step-2,53);
                        SupplyRect(silhouettes[i].rectTransform,-2,(54-step)*.34f-1,step+2,(step+2)*.66f);
                        Resize(Caption(picks[i]).rectTransform,step-2,53);
                        Caption(picks[i]).text="×"+cnt;
                    }
                }
            }
            Visible(roster,slot>1);
            bool deploy=game.ProducerSelected;
            bool loaded=fleet&&game.HasLandingParty;
            Visible(discharge,loaded);Visible(prospect,fleet&&!loaded);
            discharge.targetGraphic.color=game.Aim==OrderAim.Landing?Team:Carbon;
            prospect.targetGraphic.color=game.Aim==OrderAim.Prospect?Bronze:Carbon;
            battalionLine.anchoredPosition=new Vector2(fleet?-209:-159,-8);
            float w=u.building?(deploy?563:475):425+(fleet?50:0)+(slot>1?TypeStep(slot)*slot:0);
            Resize(selection,w,65);selection.anchoredPosition=new Vector2(-w*.5f,77);
            Visible(battalionLine,!u.building);Visible(buildingLine,u.building);
            portrait.texture=art[u.kind];
            selectedName.text=mixed?(slot==1?u.spec.name:"作战编队")+"   ×"+game.Selected:u.spec.name;
            float fraction=(float)current/Mathf.Max(1,max);
            hpValue.text=mixed?Mathf.CeilToInt(fraction*100)+"%":current+"/"+max;
            hpValue.color=health.GetComponent<Image>().color=fraction<.25f?Enemy:fraction<.58f?Gold:Mint;
            Resize(health,fraction*93,5);
            if(u.building){
                bool hq=u.kind==Kind.Bastion;
                Visible(remove,!hq);Visible(facilityPrompt,hq);Visible(flag,deploy);Visible(localRally,deploy);
                buildingLine.anchoredPosition=new Vector2(deploy?-298:-210,-9);
                ((RectTransform)remove.transform).anchoredPosition=new Vector2(deploy?192:96,-1);
                flag.targetGraphic.color=game.Aim==OrderAim.BranchRally?Team:Carbon;
                localRally.targetGraphic.color=game.Aim==OrderAim.SiteRally?Bronze:u.localFlag.HasValue?Team:Carbon;
                fix.interactable=u.hp<u.spec.hp&&!u.constructing;
                Caption(fix).text=u.repair?"停修":u.hp==u.spec.hp?"完好":"维修";
                int refund=(int)(u.spec.price*(u.constructing?.9f:.55f)*(u.constructing?1f:fraction));
                bool armed=salvageId==u.id&&salvageUntil>FieldTime.Now;
                Caption(remove).text=armed?"确认 +"+refund:"回收";
                remove.targetGraphic.color=armed?Enemy:Rib;
                selectedState.text=u.constructing?"施工中    "+Mathf.FloorToInt(u.ready*100)+"%":u.repair?"工程队维修中":
                    u.kind==Kind.Smelter&&s.layout.Large&&u.deposit>=0?"矿车   "+s.Staffed(u.deposit)+" / 2     ·    每车 "+s.YieldAt(u.deposit):
                    u.kind==Kind.Derrick?(s.Low()?"缺电    /    停产":$"{u.deposit+1:00} 号    /    +{Skirmish.OilYield} 每 5 秒"):
                    u.kind==Kind.Battery?(s.Low()?"缺电    /    停火":"海防    /    击毁  "+kills):
                    u.kind==Kind.Shipyard?(u.localFlag.HasValue?"独立集结    Alt+R":"U 造船    /    R 集结"):
                    deploy?(u.localFlag.HasValue?"独立集结   Alt+R":u.kind==Kind.Barracks?"步兵集结点   R":"战车集结点   R"):u.kind==Kind.Sentry?"击毁    "+kills:
                    "电力    "+(u.spec.power>0?"+":"")+u.spec.power;
            }else{
                march.targetGraphic.color=game.March?Bronze:Carbon;
                march.interactable=u.weapon||mixed;formation.interactable=mixed;
                int holds=0,patrols=0,holdsUsed=0,capacity=0,settling=0,unloading=0,pickups=0,oil=-1;
                foreach(var v in s.units)if(v.selected&&v.alive){
                    if(v.holding)holds++;
                    if(v.Patrolling)patrols++;
                    if(v.kind==Kind.Ferry){
                        capacity+=Troop.Berths;holdsUsed+=v.Load;
                        if(v.HarbourOrder.Valid)settling++;
                        if(v.Landing)unloading++;if(v.Loading)pickups++;
                    }
                    if(v.OilOrder>=0)oil=v.OilOrder;
                }
                string state=u.rendezvous!=null?"前往登船":holds==game.Selected?"原地坚守":patrols==game.Selected?"巡逻中":
                    mixed?game.ShapeName:u.engaged?"交火中":u.directed?(u.advance?"进攻中":"行进中"):"待命";
                selectedState.text=fleet&&settling>0?"远征建港    /    "+settling+" 艘":fleet&&oil>=0?$"驶向 {oil+1:00} 号油田":
                    fleet&&capacity>0?(unloading>0?"抢滩":pickups>0?"接应":holdsUsed>0?"O 登陆":"接载")+"   /   舱位 "+holdsUsed+" / "+capacity:
                    !mixed&&u.kind==Kind.Mule&&!u.holding&&!u.directed?u.dock!=null&&u.lane==0?"候补  /  右击别处矿脉":"矿仓    "+u.ore+" / 340":
                    "击毁  "+kills+"     /     "+state;
            }
        }
    }
}
