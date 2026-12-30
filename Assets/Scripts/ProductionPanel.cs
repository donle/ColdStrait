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
        sealed class Purchase {
            public Kind kind;
            public DeckSurface panel;
            public RawImage photo;
            public Label name,cost,count;
            public Insignia padlock;
            public RectTransform band;
        }
        readonly Purchase[] productionTiles=new Purchase[7];
        readonly Kind[] facility={Kind.Dynamo,Kind.Smelter,Kind.Foundry,Kind.Barracks,Kind.Sentry,Kind.Relay};
        readonly Kind[] battalion={Kind.Rifle,Kind.Grenadier,Kind.Kite,Kind.Lancer,Kind.Volley,Kind.Mule};
        readonly RectTransform[] jobs=new RectTransform[10];
        readonly RawImage[] jobPics=new RawImage[10];
        readonly Image[] jobTints=new Image[10];
        RectTransform outerProduction,rack,jobLine,jobProgress,tooltip;
        Label jobName,jobStatus,tipHeadline,tipNote,tipFacts;
        readonly Button[] supplyTabs=new Button[3];
        readonly RawImage[] tabPhoto=new RawImage[3];
        readonly Label[] supplyShortcut=new Label[3];
        bool training,pinned,naval,shortTabs;
        float tabTime,leaveAt,hoverAt;
        int tabFocus=-1,jobPage;
        public bool SuppliesOpen=>rack&&rack.gameObject.activeSelf;

        void Launcher(int index,Kind type,string name,string shortcut){
            var key=supplyTabs[index]=Key(outerProduction,name,5+130*index,5,128,49,()=>{
                if(index==2)Navy();else Tab(index==1);
            },false,17);
            var face=(DeckSurface)key.targetGraphic;
            face.cut=8;face.edge=index==2?Aqua.Opacity(.56f):Bezel;face.color=Ink;
            tabPhoto[index]=Photo(key.transform,-5,-6,78,52,art[type]);
            Caption(key).rectTransform.anchoredPosition=new Vector2(19,1);
            supplyShortcut[index]=Text(key.transform,shortcut,104,0,18,48,13,Gold,Centred,true);
            Hook(face,EventTriggerType.PointerEnter,_=>{tabFocus=index;hoverAt=FieldTime.Now+.13f;});
            Hook(face,EventTriggerType.PointerExit,_=>{if(tabFocus==index)tabFocus=-1;});
        }
        static void SupplyRect(RectTransform r,float x,float y,float w,float h){
            r.anchoredPosition=new Vector2(x,-y);Resize(r,w,h);
        }
        void SupplyLayout(bool sea){
            shortTabs=sea;
            Visible(supplyTabs[2],sea);
            for(int i=0;i<3;i++){
                var key=supplyTabs[i];
                SupplyRect((RectTransform)key.transform,5+(sea?86:130)*i,5,sea?84:128,49);
                SupplyRect(tabPhoto[i].rectTransform,sea?13:-5,sea?-8:-6,sea?62:78,sea?41:52);
                var label=Caption(key);
                SupplyRect(label.rectTransform,sea?0:19,sea?26:-1,sea?84:128,sea?21:49);
                label.fontSize=sea?14:17;
                SupplyRect(supplyShortcut[i].rectTransform,sea?3:104,0,sea?21:18,sea?20:48);
            }
        }
        void BuildProduction(){
            outerProduction=Box(controls,"Construction and deployment",-279,-70,268,59,1,0);
            Film(outerProduction,Carbon,true,10).edge=Bezel;
            Launcher(0,Kind.Foundry,"建造","B");Launcher(1,Kind.Lancer,"陆军","U");Launcher(2,Kind.Monitor,"海军","F8");
            SupplyLayout(false);
            rack=Box(outerProduction,"Requisitions",0,-164,268,164);
            Film(rack,Carbon,true,11);
            for(int i=0;i<productionTiles.Length;i++){
                var tile=productionTiles[i]=new Purchase();
                int n=i;
                var face=tile.panel=PanelFace(rack,6+i%3*86,6+i/3*77,84,75,Rib,true,"Supply "+i);
                face.cut=5;face.rim=.7f;face.edge=Bezel;face.slope=.67f;
                var root=face.transform;
                tile.photo=Photo(root,1,1,82,55,null);
                var price=Gradient(root,1,1,52,21,Dark.Opacity(1));price.cut=4;
                tile.cost=Text(root,"",5,0,45,21,13,Gold,TextAlignmentOptions.MidlineLeft,true);
                tile.padlock=Glyph(root,Sign.Lock,61,3,17,Silver);
                tile.count=Text(root,"",47,1,32,20,13,Aqua,Right,true);ShadowText(tile.count);
                tile.band=Plate(root,3,53,76,19,Dark.Opacity(.83f)).rectTransform;
                tile.name=Text(root,"",2,52,80,20,13,Chalk,Centred,true);Limit(tile.name,11);
                Hook(face,EventTriggerType.PointerEnter,_=>{over=n;refresh=0;});
                Hook(face,EventTriggerType.PointerExit,_=>{if(over==n)over=-1;refresh=0;});
                Hook(face,EventTriggerType.PointerClick,e=>{
                    if(!Primary(e)){game.CancelPlace();Fold();game.SuppressPointer();return;}
                    game.Sound.Click();game.Choose(tile.kind);refresh=0;
                    if(game.Blueprint==tile.kind||game.Aim==OrderAim.Prospect||game.Aim==OrderAim.Charter){Fold();game.SuppressPointer();}
                });
            }
            jobLine=Box(outerProduction,"Production queue",0,-57,268,57);
            Film(jobLine,Carbon,true,8);
            jobName=Text(jobLine,"",10,1,160,22,13,Aqua,TextAlignmentOptions.MidlineLeft,true);Limit(jobName,11);
            jobStatus=Text(jobLine,"点击撤单",164,1,97,22,12,Silver,Right);
            jobStatus.raycastTarget=true;
            Hook(jobStatus,EventTriggerType.PointerClick,_=>{
                if(s.queue.Count>10){jobPage=(jobPage+1)%((s.queue.Count+9)/10);refresh=0;game.Sound.Click();}
            });
            Plate(jobLine,9,22,250,2,Dark);
            jobProgress=Plate(jobLine,9,22,250,2,Gold).rectTransform;
            for(int i=0;i<10;i++){
                int n=i;
                var job=jobs[i]=Box(jobLine,"Job "+i,8+25.3f*i,26,24,25);
                var back=jobTints[i]=Shade(job,i==0?Team:Rib,true);
                jobPics[i]=Photo(job,-2,3,28,19,null);
                Hook(back,EventTriggerType.PointerClick,_=>{game.Refund(n+jobPage*10);game.Sound.Click();refresh=0;});
                Hook(back,EventTriggerType.PointerEnter,_=>back.color=Enemy);
                Hook(back,EventTriggerType.PointerExit,_=>back.color=n==0?Team:Rib);
            }
            tooltip=Box(outerProduction,"Field specifications",0,-286,268,118);
            Film(tooltip,Carbon,false,10);
            Plate(tooltip,1,11,2,94,Gold);
            tipHeadline=Text(tooltip,"",14,6,241,28,17,Chalk,TextAlignmentOptions.MidlineLeft,true);Limit(tipHeadline,14);
            tipNote=Text(tooltip,"",14,37,240,51,14,Silver,TextAlignmentOptions.TopLeft);Wrap(tipNote);
            tipFacts=Text(tooltip,"",14,83,239,29,14,Gold);Limit(tipFacts,12);
            Fold();
        }
        int SupplyIndex=>naval?2:training?1:0;
        void Indicate(){
            for(int i=0;i<3;i++)supplyTabs[i].targetGraphic.color=SuppliesOpen&&i==SupplyIndex?Team:Ink;
        }
        public void Navy(bool force=false){
            if(!game.CanAct||MapOpen||!s.plan.Sea)return;
            if(!force&&SuppliesOpen&&naval&&pinned){Fold();return;}
            game.CancelPlace();Unfold(false,true,true);
        }
        public void Fold(){
            over=tabFocus=-1;pinned=false;leaveAt=0;
            Visible(rack,false);Visible(tooltip,false);Indicate();
            refresh=0;
        }
        public void Tab(bool units){
            if(!game.CanAct||MapOpen)return;
            if(SuppliesOpen&&!naval&&training==units&&pinned){Fold();return;}
            game.CancelPlace();
            Unfold(units,true);
        }
        void Unfold(bool units,bool pin,bool fleet=false){
            if(!SuppliesOpen)tabTime=FieldTime.Now;
            over=-1;training=units;pinned=pin;naval=fleet;
            Visible(rack,true);Indicate();
            Visible(productionTiles[6].panel,naval);
            for(int i=0;i<(naval?7:6);i++){
                var tile=productionTiles[i];
                bool ship=naval&&i>=3;
                var k=tile.kind=naval?(ship?Skirmish.ShipTypes[i-3]:Skirmish.SeaSites[i]):(units?battalion:facility)[i];
                float w=ship?62.5f:84;
                SupplyRect(tile.panel.rectTransform,6+(ship?(i-3)*64.5f:i%3*86),i<3?6:83,w,75);
                SupplyRect(tile.photo.rectTransform,ship?-2:1,ship?11:1,ship?67:82,ship?45:55);
                SupplyRect(tile.band,3,53,w-6,19);
                SupplyRect(tile.name.rectTransform,2,52,w-4,20);
                SupplyRect(tile.padlock.rectTransform,w-21,3,17,17);
                SupplyRect(tile.count.rectTransform,w-35,1,32,20);
                tile.name.text=ship?k.Info().name.Substring(2):k.Info().name;
                tile.cost.text=k.Info().price.ToString();tile.photo.texture=art[k];
            }
            refresh=0;
        }
        void SupplyMotion(){
            if(!game.CanAct||MapOpen)return;
            float now=FieldTime.Now;
            if(tabFocus>=0&&!game.Pointing&&!game.Dragging&&now>=hoverAt&&(!SuppliesOpen||tabFocus!=SupplyIndex)){
                Unfold(tabFocus==1,false,tabFocus==2);
            }
            if(!SuppliesOpen)return;
            float k=game.Video.Reduced?1:Mathf.SmoothStep(0,1,(now-tabTime)*9f);
            rack.anchoredPosition=new Vector2(0,164-14*(1-k));
            if(game.Pointing){Fold();return;}
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(outerProduction,game.Cursor)
                    ||RectTransformUtility.RectangleContainsScreenPoint(rack,game.Cursor)
                    ||(jobLine.gameObject.activeSelf&&RectTransformUtility.RectangleContainsScreenPoint(jobLine,game.Cursor));
            if(inside)leaveAt=now+.36f;
            if(!inside&&!pinned&&now>leaveAt)Fold();
        }
        void DrawProduction(){
            if(shortTabs!=s.plan.Sea)SupplyLayout(s.plan.Sea);
            int me=s.player;
            bool inQueue=s.queue.Count>0;
            Visible(jobLine,inQueue);
            int baseLine=SuppliesOpen?164:0;
            if(inQueue){
                jobLine.anchoredPosition=new Vector2(0,baseLine+57);
                int pages=(s.queue.Count+9)/10;
                jobPage=Mathf.Clamp(jobPage,0,pages-1);
                var head=s.queue.Peek();var spec=head.Info();bool suspended=s.Need(head)!=null;
                jobName.text=suspended?"暂停  /  "+s.Need(head):spec.name+"   "+Mathf.FloorToInt(s.progress*100)+"%";
                jobName.color=suspended?Enemy:Aqua;
                Resize(jobProgress,s.progress*250,2);
                int n=0;
                for(int index=jobPage*10;index<s.queue.Count&&n<10;index++,n++){
                    var job=s.queue[index];
                    Visible(jobs[n],true);jobPics[n].texture=art[job.kind];
                    if(jobTints[n].color!=Enemy)jobTints[n].color=job.site!=null?Team:Rib;
                }
                for(;n<10;n++)Visible(jobs[n],false);
                jobStatus.text=pages>1?(jobPage+1)+" / "+pages+"   翻页  ›":
                    s.queue.Active>1?"并行 "+s.queue.Active+"   ·   "+s.queue.Count+"/"+s.QueueLimit:"点按撤单   "+s.queue.Count+"/"+s.QueueLimit;
            }
            if(!SuppliesOpen)return;
            Visible(tooltip,over>=0);
            for(int i=0;i<(naval?7:6);i++){
                var tile=productionTiles[i];var k=tile.kind;var spec=k.Info();
                int count=s.Count(k,me,true);
                string need=s.Need(k);bool can=need==null;
                bool funded=s.funds[me]>=spec.price;
                bool hovering=i==over;
                tile.name.color=can?Paper:Cool;
                tile.cost.color=funded?Gold:Enemy;
                tile.count.text=can&&count>0?"×"+count:"";
                Visible(tile.padlock,!can);
                tile.photo.color=can?Color.white:Silver.Opacity(.55f);
                tile.panel.color=hovering?Team:can?Rib:Ink;
                if(hovering){
                    tooltip.anchoredPosition=new Vector2(0,inQueue?343:286);
                    tipHeadline.text=spec.name+"    /    "+spec.price;
                    tipNote.text=k==Kind.Shipyard&&game.FleetSelected&&game.HasFerry?"派登陆艇远征建港。自动靠岸、建造船坞并卸载。":spec.tip+(spec.speed>0&&k!=Kind.Ferry?"  Shift 连造 5 个。":"");
                    string limits=need??(!funded?"资金不足":spec.speed==0?"电力  "+(spec.power>0?"+":"")+spec.power:
                        k==Kind.Ferry?"右击岸边登陆":k==Kind.Mule?"自动采矿":"射程  "+spec.reach+"    伤害  "+spec.damage);
                    tipFacts.text=(spec.speed>0?"生产  ":"施工  ")+spec.seconds+" 秒     "+limits;
                    tipFacts.color=!can||!funded?Gold:Aqua;
                }
            }
        }
    }
}
