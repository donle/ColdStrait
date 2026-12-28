using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;
using static Strait.Palette;
using Object=UnityEngine.Object;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed class CommandPanel
    {
        readonly BattleCommand game;
        Skirmish s=>game.Battle;
        readonly TMP_FontAsset face;
        readonly Canvas canvas;
        readonly RectTransform safe,brief,hud,modal,guide,group,toast,bandbox;
        readonly Image fade;
        readonly Texture2D scope;
        readonly RawImage radar,portrait;
        readonly Dictionary<Kind,Texture2D> art=new();
        readonly Color32[] map=new Color32[240*160];
        readonly Color32[] terrain=new Color32[240*160];
        readonly List<(RectTransform box,Image fill)> gauges=new();
        readonly Image[] tiles=new Image[6];
        readonly RawImage[] icons=new RawImage[6];
        readonly Label[] captions=new Label[6],prices=new Label[6],badges=new Label[6];
        readonly Label balance,power,timer,wave,objective,help,queue,info,amount,notice,arrived,stance,
            subtitle,pauseTitle,stats,difficulty,level,mainAction,secondary,volume,queuesCount,mode,tab1,tab2,graphics,modelName,modelTip;
        readonly Image electricity,loading,hp,buildTab,unitTab;
        readonly Button stop,march,recycle,service,cancel,third;
        bool vehicles;
        int over=-1;
        float fading,refresh,shownFunds,cashUntil;
        Vector2 cashAt;
        Rect lastSafe;
        Phase last;
        public bool Guide=>guide.gameObject.activeSelf;
        Kind Tile(int n)=>vehicles?(n<4?(Kind)(6+n):n==4?Kind.Rifle:Kind.Grenadier):(n==5?Kind.Barracks:(Kind)(1+n));
        const int TileCount=6;

        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h,float ax=0,float ay=1){
            var tr=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            tr.SetParent(parent,false);
            tr.anchorMin=tr.anchorMax=new Vector2(ax,ay);tr.pivot=new Vector2(0,1);
            tr.sizeDelta=new Vector2(w,h);tr.anchoredPosition=new Vector2(x,-y);return tr;
        }
        static void Stretch(RectTransform r){
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
        }
        static RectTransform Layer(Transform parent,string name){
            var r=Box(parent,name,0,0,0,0);Stretch(r);return r;
        }
        static Image Plate(Transform p,float x,float y,float w,float h,Color color,bool hit=false,string name="Plate"){
            var img=Box(p,name,x,y,w,h).gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=hit;return img;
        }
        static Image Shade(Transform p,Color c,bool hit=false){
            var img=Plate(p,0,0,0,0,c,hit,"Filter");Stretch(img.rectTransform);return img;
        }
        static RawImage Photo(Transform p,float x,float y,float w,float h,Texture tex){
            var r=Box(p,"Illustration",x,y,w,h).gameObject.AddComponent<RawImage>();
            r.texture=tex;r.raycastTarget=false;return r;
        }
        Label Text(Transform p,string text,float x,float y,float w,float h,float size,Color tone,
                   TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft,bool bold=false) {
            var t=Box(p,string.IsNullOrEmpty(text)?"Readout":text,x,y,w,h).gameObject.AddComponent<Label>();
            t.font=face;t.fontSize=size;t.color=tone;t.alignment=align;t.text=text;t.raycastTarget=false;
            t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Overflow;
            if(bold)t.characterSpacing=1.35f;return t;
        }
        Button Key(Transform p,string label,float x,float y,float w,float h,System.Action action, bool accent=false,float size=17){
            var back=Plate(p,x,y,w,h,accent?Gold:Rib,true,label);var r=back.rectTransform;
            Plate(r,0,0,w,1.4f,(accent?Paper:Edge).Opacity(.81f));Plate(r,0,h-3,w,3,Dark.Opacity(.47f));
            var btn=back.gameObject.AddComponent<Button>();btn.targetGraphic=back;btn.navigation=new Navigation{mode=Navigation.Mode.None};
            var tint=btn.colors;tint.highlightedColor=new Color(1.29f,1.3f,1.33f);tint.pressedColor=Silver;tint.fadeDuration=.067f;btn.colors=tint;
            btn.onClick.AddListener(()=>{game.Sound.Click();action();});
            Text(r,label,0,-1,w,h,size,accent?Dark:Paper,TextAlignmentOptions.Center,true);
            return btn;
        }
        static Label Caption(Button b)=>b.GetComponentInChildren<Label>(true);
        static void Hook(Graphic g,EventTriggerType type,UnityEngine.Events.UnityAction<BaseEventData> callback){
            var go=g.gameObject;var t=go.GetComponent<EventTrigger>()??go.AddComponent<EventTrigger>();
            var item=new EventTrigger.Entry {eventID=type};item.callback.AddListener(callback);t.triggers.Add(item);
        }
        static void Stripes(Transform p,float x,float y,int n,float size,Color c){
            for(int i=0;i<n;i++){
                var r=Plate(p,x+i*size*.78f,y,size*.39f,size,c).rectTransform;
                r.localRotation=Quaternion.Euler(0,0,-26);
            }
        }
        static void Frame(RectTransform p,Color c,float w=1.7f){
            for(int i=0;i<4;i++){
                var t=Plate(p,0,0,0,0,c).rectTransform;
                t.anchorMin=new Vector2(i==1?1:0,i==2?1:0);
                t.anchorMax=new Vector2(i==0?0:1,i==3?0:1);
                t.offsetMin=new Vector2(i==1?-w:0,i==2?-w:0);
                t.offsetMax=new Vector2(i==0?w:0,i==3?w:0);
            }
        }
        static void Logo(Transform p,float x,float y,float scale){
            var r=Box(p,"Fjord / insignia",x,y,66,62);r.localScale=Vector3.one*scale;
            for(int s=0;s<2;s++){
                var t=Plate(r,34,s*19,36,11,s==0?Gold:Aqua).rectTransform;t.localRotation=Quaternion.Euler(0,0,-32);
                var b=Plate(r,3,19+s*19,37,11,s==0?Gold:Aqua).rectTransform;b.localRotation=Quaternion.Euler(0,0,32);
            }
        }
        public CommandPanel(BattleCommand commander){
            game=commander;
            face=TMP_FontAsset.CreateFontAsset("PingFang SC","Semibold",54)
                ?? TMP_FontAsset.CreateFontAsset("Hiragino Sans GB","W6",54)
                ?? TMP_FontAsset.CreateFontAsset("Microsoft YaHei","Regular",54)
                ?? TMP_Settings.defaultFontAsset;
            if(face!=TMP_Settings.defaultFontAsset)face.material.SetFloat("_FaceDilate",-.199f);
            foreach(Kind k in System.Enum.GetValues(typeof(Kind)))art[k]=Resources.Load<Texture2D>("Icons/"+k);
            var go=new GameObject("Command deck",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var sc=go.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution=new Vector2(1440,900);sc.matchWidthOrHeight=1;
            safe=Layer(canvas.transform,"Safe area");
            hud=Layer(safe,"Tactical");
            bandbox=Box(hud,"Selection",0,0,80,80);Shade(bandbox,Aqua.Opacity(.12f));Frame(bandbox,Aqua);
            var top=Box(hud,"Objectives",19,19,435,73);
            Shade(top,Dark.Opacity(.94f),true);Plate(top,0,0,5,73,Gold);
            Logo(top,17,16,.76f);
            Text(top,"09   /   断 崖 矿 区",82,8,178,22,15,Aqua);
            objective=Text(top,"摧毁东部敌军指挥部",82,30,220,33,21,Paper);
            Plate(top,294,12,1,49,Edge);
            timer=Text(top,"00:00",301,10,125,23,20,Paper,TextAlignmentOptions.Center,true);
            wave=Text(top,"",301,35,125,29,15,Gold,TextAlignmentOptions.Center);
            var zoom=Box(hud,"Map controls",-403,19,103,42,1);
            Key(zoom,"−",0,0,46,42,()=>game.MoveLens(2),false,26);
            Key(zoom,"+",50,0,46,42,()=>game.MoveLens(-2),false,25);
            toast=Box(hud,"Radio",-381,102,492,42,.5f);Shade(toast,Dark.Opacity(.89f));
            notice=Text(toast,"",0,0,492,42,18,Gold,TextAlignmentOptions.Center,true);
            arrived=Text(hud,"+340",0,0,110,30,24,Gold,TextAlignmentOptions.Center,true);
            arrived.gameObject.AddComponent<Shadow>().effectColor=Dark;
            var rail=Box(hud,"Steel console",-284,0,284,900,1);
            Shade(rail,Ink,true);Plate(rail,0,0,7,900,Dark);Plate(rail,7,0,3,900,Edge);
            Plate(rail,10,0,274,67,Dark);Plate(rail,10,0,274,4,Team);
            Text(rail,"战备金",23,13,82,22,16,Silver);Text(rail,"C  /  09",23,35,91,22,14,Edge);
            balance=Text(rail,"",91,8,177,48,36,Gold,TextAlignmentOptions.MidlineRight,true);
            Plate(rail,21,74,250,32,Dark);
            electricity=Plate(rail,26,79,1,22,Team.Opacity(.74f));
            for(int j=0;j<20;j++)Plate(rail,26+j*12,79,1,22,Dark.Opacity(.54f));
            power=Text(rail,"",32,74,228,31,15,Paper,TextAlignmentOptions.Center,true);
            var casing=Box(rail,"Radar housing",20,116,252,172);Shade(casing,Dark);Frame(casing,Edge);
            scope=new Texture2D(240,160,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};
            radar=Photo(casing,6,6,240,160,scope);radar.raycastTarget=true;
            Hook(radar,EventTriggerType.PointerDown,RadarPress);Hook(radar,EventTriggerType.Drag,RadarPress);
            for(int i=0;i<map.Length;i++){
                var p=FromMap(i%240,i/240);
                Color c=Grid.Rock(p,0)?Rib:Mathf.Abs(p.y-.55f*p.x)<2.05f||Mathf.Abs(p.x-.28f*p.y)<1.75f?Edge:Panel;
                terrain[i]=i%24==0||i/240%16==0?Color.Lerp(c,Silver,.16f):c;
            }
            Key(rail,"基地",21,296,80,35,game.Home);
            Key(rail,"全军",106,296,80,35,game.SelectAll);
            Key(rail,"暂停",191,296,80,35,game.Pause);
            var b1=Key(rail,"基建",21,344,122,42,()=>Tab(false));
            var b2=Key(rail,"部队",148,344,123,42,()=>Tab(true));
            buildTab=b1.image;unitTab=b2.image;tab1=Caption(b1);tab2=Caption(b2);
            for(int i=0;i<6;i++){
                int slot=i;
                var rim=Plate(rail,21+127*(i%2),393+(i/2)*107,122,101,Dark,true,"Production "+i);tiles[i]=rim;
                var r=rim.rectTransform;
                for(int j=0;j<6;j++)Plate(r,2,2+j*12,118,12,Color.Lerp(Panel,Edge,j*.085f));
                Frame(r,Edge,1.18f);
                icons[i]=Photo(r,7,3,108,72,null);
                Plate(r,2,75,118,24,Ink);
                captions[i]=Text(r,"",0,74,122,26,15.6f,Paper,TextAlignmentOptions.Center);
                var tag=Plate(r,2,2,49,21,Dark.Opacity(.93f)).rectTransform;
                prices[i]=Text(tag,"",1,0,46,20,14.9f,Gold,TextAlignmentOptions.Center,true);
                badges[i]=Text(r,"",56,3,60,21,14,Aqua,TextAlignmentOptions.Center,true);
                Hook(rim,EventTriggerType.PointerEnter,_=>over=slot);
                Hook(rim,EventTriggerType.PointerExit,_=>{if(over==slot)over=-1;});
                Hook(rim,EventTriggerType.PointerClick,e=>{
                    if(((PointerEventData)e).button==PointerEventData.InputButton.Right){if(vehicles)s.Cancel();else game.CancelPlace();return;}
                    game.Sound.Click();if(slot<TileCount)game.Choose(Tile(slot));else if(slot==5)game.Home();else game.SelectAll();
                });
            }
            Plate(rail,21,719,250,52,Dark);
            loading=Plate(rail,24,762,1,6,Aqua);
            queue=Text(rail,"",29,725,166,30,15,Paper);
            cancel=Key(rail,"取消",206,725,59,30,()=>s.Cancel(),false,14);
            queuesCount=Text(rail,"",168,725,35,30,14,Aqua);
            help=Text(rail,"",23,779,250,60,15.6f,Silver);help.textWrappingMode=TextWrappingModes.Normal;
            Key(rail,"操作指南",21,846,122,40,ToggleGuide,false,16);
            volume=Caption(Key(rail,"声音",148,846,123,40,game.Mute,false,16));
            group=Box(hud,"Orders",19,-121,652,102,0,0);Shade(group,Dark.Opacity(.94f),true);
            Plate(group,0,0,5,102,Aqua);portrait=Photo(group,9,7,132,88,null);
            info=Text(group,"",152,10,241,34,23,Paper,TextAlignmentOptions.MidlineLeft,true);
            amount=Text(group,"",152,43,227,26,15,Silver);
            Plate(group,152,77,217,7,Rib);hp=Plate(group,152,77,217,7,Mint);
            stop=Key(group,"停止   X",392,18,112,65,game.Halt,false,16);
            march=Key(group,"进攻   G",511,18,124,65,game.AttackMode,true,16);
            service=Key(group,"维修",392,18,112,65,()=>{if(game.Focus!=null)game.Focus.repair=!game.Focus.repair;});
            recycle=Key(group,"回收",511,18,124,65,()=>{s.Salvage(game.Focus);});
            var strip=Box(hud,"Place",0,0,195,32);Shade(strip,Dark.Opacity(.93f));
            stance=Text(strip,"",0,0,195,32,16,Paper,TextAlignmentOptions.Center,true);
            var taskPlate=Box(hud,"Hint",19,-66,394,47,0,0);Shade(taskPlate,Dark.Opacity(.9f));
            mode=Text(taskPlate,"",0,0,394,47,17,Paper,TextAlignmentOptions.Center);
            brief=Layer(safe,"Deployment");
            var hero=Box(brief,"Dossier",0,0,515,900);
            Shade(hero,Dark.Opacity(.984f),true);Plate(hero,0,0,515,7,Gold);Plate(hero,511,7,4,893,Dark);
            Plate(hero,40,64,426,1,Edge);
            Logo(hero,44,102,1.03f);
            Text(hero,"F J O R D    /    北 岬 联 盟",134,106,322,30,19,Aqua);
            Text(hero,"第 07 装甲旅      ·      战区司令部",134,136,338,27,15,Silver);
            Text(hero,"寒峡行动",39,208,460,124,95,Paper,TextAlignmentOptions.MidlineLeft,true);
            Text(hero,"C O L D    S T R A I T",47,324,400,52,35,Gold,TextAlignmentOptions.MidlineLeft,true);
            Plate(hero,46,416,422,2,Edge);Stripes(hero,54,407,6,20,Gold);
            Text(hero,"遭遇战     /     09     断崖矿区",47,460,425,39,23,Paper,TextAlignmentOptions.MidlineLeft,true);
            Text(hero,"部署工业基地，集结装甲部队。\n占领山口的中继塔，摧毁敌军指挥部。",47,511,462,79,19,Silver);
            Key(hero,"开 始 作 战                       >>",46,633,420,68,game.StartRound,true,23);
            difficulty=Caption(Key(hero,"标准",46,714,204,52,game.Difficulty));
            Key(hero,"操作指南",262,714,204,52,ToggleGuide);
            level=Text(hero,"",46,781,439,39,16,Silver);
            Plate(hero,46,850,422,1,Edge);
            Text(hero,"CS – 09     /     LOCAL SKIRMISH",46,853,400,31,13,Edge);
            var caption=Box(brief,"Equipment",-484,-110,458,78,1,0);
            Shade(caption,Dark.Opacity(.93f));Plate(caption,0,0,4,78,Gold);
            Key(caption,"<",10,10,53,58,()=>game.Cycle(-1),false,23);
            Key(caption,">",395,10,53,58,()=>game.Cycle(1),false,23);
            modelName=Text(caption,"",83,7,301,35,21,Paper,TextAlignmentOptions.MidlineLeft,true);
            modelTip=Text(caption,"",83,42,305,29,15,Silver);
            modal=Layer(safe,"After action");Shade(modal,Dark.Opacity(.66f),true);
            var dialog=Box(modal,"Debrief",-270,-251,540,502,.5f,.5f);
            Shade(dialog,Ink,true);Plate(dialog,0,0,540,5,Gold);Stripes(dialog,37,32,5,22,Gold);
            subtitle=Text(dialog,"",139,24,365,40,17,Silver,TextAlignmentOptions.MidlineRight);
            pauseTitle=Text(dialog,"",33,78,460,82,52,Paper,TextAlignmentOptions.MidlineLeft,true);
            stats=Text(dialog,"",35,161,477,48,19,Silver);
            mainAction=Caption(Key(dialog,"继续",34,231,472,54,()=>{if(s.phase==Phase.Paused)game.Pause();else game.StartRound();},true,20));
            secondary=Caption(Key(dialog,"重新部署",34,299,230,48,()=>{if(s.phase==Phase.Paused)game.StartRound();else game.Title();}));
            third=Key(dialog,"返回主菜单",276,299,230,48,()=>{if(s.phase==Phase.Paused)game.Title();else ToggleGuide();});
            AudioSlider(dialog,35,372,"音效",true);AudioSlider(dialog,277,372,"风声",false);
            graphics=Caption(Key(dialog,"画质",34,431,472,46,SwitchGraphics,false,17));
            guide=Layer(safe,"Field manual");Shade(guide,Dark.Opacity(.82f),true);
            var notes=Box(guide,"Pages",-377,-299,754,598,.5f,.5f);
            Shade(notes,Ink,true);Plate(notes,0,0,754,5,Aqua);
            Text(notes,"野战手册     /     断崖矿区",37,30,655,67,35,Paper,TextAlignmentOptions.MidlineLeft,true);
            string[] topics={"01     建设","02     生产","03     指挥","04     侦察","05     制胜"};
            string[] tips={
                "从右栏选涡轮电站，左击基地附近的空地，再建战车厂。\n青色圈可放置，红色圈需换位置。右击取消。",
                "点击部队页生产。步兵需要兵营，车辆需要战车厂。\n矿车自动往返，熔炼厂会附送一辆新矿车。",
                "左击或框选，右击移动或攻击。按 G 再左击可沿途迎敌。\nF 选全军，X 停止，按住 Shift 加选，Ctrl + 1 至 5 编队。",
                "WASD 或中键拖动镜头，滚轮缩放，Q / E 旋转。\n空格回基地，点击雷达跳转。选中工厂或兵营后右击设集结点。",
                "派部队驻守中央中继塔以赚取额外资金。\n用坦克保护火箭车，击毁东部红方指挥部即可获胜。"
            };
            for(int i=0;i<5;i++){
                Plate(notes,37,106+i*78,680,1,Rib);
                Text(notes,topics[i],38,117+i*78,130,48,18,Gold,TextAlignmentOptions.MidlineLeft,true);
                Text(notes,tips[i],173,113+i*78,565,62,17.5f,Silver);
            }
            Key(notes,"返回",37,514,680,54,ToggleGuide,true,19);guide.gameObject.SetActive(false);
            fade=Shade(canvas.transform,Dark);SetSafe(Screen.safeArea);
        }


        void AudioSlider(RectTransform p,float x,float y,string name,bool sfx){
            Text(p,name,x,y,60,34,16,Silver);
            var bar=Box(p,name+"Level",x+53,y,172,34);
            Shade(bar,Panel,true);
            var fill=Plate(bar,0,0,0,0,Team); Stretch(fill.rectTransform);
            var ctrl=bar.gameObject.AddComponent<Slider>();ctrl.fillRect=fill.rectTransform;
            ctrl.navigation=new Navigation{mode=Navigation.Mode.None};
            ctrl.value=sfx?game.Sound.effects:game.Sound.wind;
            ctrl.onValueChanged.AddListener(v=>{if(sfx)game.Sound.effects=v;else game.Sound.wind=v;game.Sound.SetGain(s.phase==Phase.Paused);});
        }
        public void SetSafe(Rect px){
            lastSafe=px;
            safe.anchorMin=new Vector2(px.xMin/Screen.width,px.yMin/Screen.height);
            safe.anchorMax=new Vector2(px.xMax/Screen.width,px.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        bool resumeAfter;
        void SwitchGraphics(){
            QualitySettings.SetQualityLevel(QualitySettings.GetQualityLevel()==0?1:0,true);
            UpdateQuality();
        }
        void UpdateQuality(){
            graphics.text=QualitySettings.GetQualityLevel()==0?"画质    流畅    /    点击开启体积光":"画质    精细    /    点击切换流畅";
        }
        public void ToggleGuide(){
            if(!Guide){
                resumeAfter=s.phase==Phase.Running;
                if(resumeAfter)game.Pause();guide.gameObject.SetActive(true);
            }else{
                guide.gameObject.SetActive(false);
                if(resumeAfter&&s.phase==Phase.Paused)game.Pause();resumeAfter=false;
            }
        }
        public void Transition(){
            fading=.245f;last=s.phase;over=-1;
            if(last==Phase.Running && s.time==0){Tab(false);cashUntil=0;shownFunds=s.funds[0];refresh=0;}
            hud.gameObject.SetActive(last==Phase.Running);
            brief.gameObject.SetActive(last==Phase.Briefing);
            modal.gameObject.SetActive(last!=Phase.Briefing&&last!=Phase.Running);
            UpdateQuality();
            bool paused=last==Phase.Paused;
            subtitle.text=paused?"09  /  断崖矿区":"09  /  战斗报告";
            pauseTitle.text=paused?"行动暂停":last==Phase.Defeat?"基地失守":"行动胜利";
            pauseTitle.color=paused?Paper:last==Phase.Defeat?Enemy:Gold;
            stats.text="用时  "+Clock(s.time)+"      击毁  "+s.kills+"      采矿收入  "+s.earned;
            mainAction.text=paused?"继续作战":"再战一局";
            secondary.text=paused?"重新部署":"返回主菜单";
            Caption(third).text=paused?"返回主菜单":"操作指南";
        }
        public void Credit(Vector2 p){cashAt=p;cashUntil=s.time+1.47f;}
        public void Tab(bool units){
            vehicles=units;over=-1;game.CancelPlace();
            buildTab.color=units?Rib:Gold;tab1.color=units?Paper:Dark;
            unitTab.color=units?Gold:Rib;tab2.color=units?Dark:Paper;
            for(int i=0;i<6;i++){
                bool order=i<TileCount;
                Kind kind=order?Tile(i):i==5?Kind.Bastion:Kind.Lancer;
                var data=kind.Info();
                icons[i].texture=art[kind];
                captions[i].text=order?data.name:i==5?"返回基地":"选中全军";
                prices[i].text=order?data.price.ToString():i==5?"空格":"F";
            }
        }
        static string Clock(float t)=>$"{(int)t/60:00}:{(int)t%60:00}";
        static Vector2 FromMap(float x,float y)=>new Vector2((x-120)*.4375f,(y-80)*.475f);
        void RadarPress(BaseEventData arg){
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(radar.rectTransform,((PointerEventData)arg).position,null,out var p))return;
            var w=FromMap(p.x,p.y+160);
            if(((PointerEventData)arg).button==PointerEventData.InputButton.Right)game.Send(w,true);else game.LookAt(w);
        }
        static Vector2 ToMap(Vector2 p)=>new Vector2(120+p.x/.4375f,80+p.y/.475f);
        void Plot(Vector2 p,int r,Color color){
            var at=ToMap(p);int x=Mathf.RoundToInt(at.x),y=Mathf.RoundToInt(at.y);
            for(int j=y-r;j<=y+r;j++)for(int i=x-r;i<=x+r;i++)if(j>=0&&i>=0&&i<240&&j<160)map[j*240+i]=color;
        }
        void Scan(){
            System.Array.Copy(terrain,map,map.Length);
            foreach(var v in Skirmish.Fields)Plot(v,3,Gold);
            Plot(Vector2.zero,4,s.owner<0?Silver:s.owner==0?Aqua:Enemy);
            foreach(var u in s.units){
                if(!u.visible && u.kind!=Kind.Bastion)continue;
                Plot(u.pos,u.building?5:3,Dark);
                Plot(u.pos,u.building?4:2,u.side==1?Enemy:u.selected?Paper:Aqua);
            }
            Vector2 extent=new Vector2(Screen.width-284*canvas.scaleFactor,Screen.height);
            Vector2[] quad={default,new Vector2(extent.x,0),extent,new Vector2(0,extent.y)};
            for(int j=0;j<4;j++){
                var a=game.Ground(quad[j]);var b=game.Ground(quad[(j+1)%4]);
                for(int k=0;k<196;k++)Plot(Vector2.Lerp(a,b,k/196f),0,Paper);
            }
            scope.SetPixels32(map);scope.Apply(false);
        }
        Vector2 Pixel(Vector2 p)=>new Vector2((p.x-lastSafe.xMin)/canvas.scaleFactor,(p.y-lastSafe.yMax)/canvas.scaleFactor);
        void Bars(){
            int n=0;
            foreach(var u in s.units){
                if(!u.visible||!u.alive||(!u.selected&&u!=game.Hover&&!u.constructing&&u.hp>=u.spec.hp))continue;
                var pos=Pixel(game.Project(u.pos,u.building?u.kind==Kind.Bastion?6.4f:4.8f:2.55f));
                if(pos.x<0||pos.x>safe.rect.width-285||pos.y>0||pos.y< -900)continue;
                if(n==gauges.Count){
                    var r=Box(hud,"Condition",0,0,64,7);r.SetAsFirstSibling();
                    Shade(r,Dark);gauges.Add((r,Plate(r,1.5f,1.5f,61,4,Mint)));
                }
                var g=gauges[n++];g.box.gameObject.SetActive(true);g.box.anchoredPosition=pos+new Vector2(-32,8);
                float frac=u.constructing?u.ready:(float)u.hp/u.spec.hp;
                g.fill.color=u.constructing?Gold:u.side==1?Enemy:frac>.55f?Mint:frac>.28f?Gold:Enemy;
                g.fill.rectTransform.sizeDelta=new Vector2(61*frac,4);
            }
            for(int j=n;j<gauges.Count;j++)gauges[j].box.gameObject.SetActive(false);
        }
        public void Draw(){
            if(lastSafe!=Screen.safeArea)SetSafe(Screen.safeArea);
            fading=Mathf.Max(0,fading-Time.unscaledDeltaTime);fade.color=Dark.Opacity(fading*2.86f);
            if(last!=s.phase)Transition();
            if(last==Phase.Briefing){
                var kind=game.Exhibit;
                modelName.text=(kind==Kind.Lancer?"LC – 7     /     ":kind.Infantry()?"步兵     /     ":kind.Info().speed==0?"设施     /     ":"车辆     /     ")+kind.Info().name;
                modelTip.text=kind==Kind.Lancer?"重型履带底盘    ·    独立炮塔":kind.Info().tip.Split('。')[0];
                difficulty.text=game.Training?"新手模式   >":"标准模式   >";
                level.text=game.Training?"新手补给   +1,800    /    首次进攻延后":"可切换新手模式，获得额外资金和备战时间";
                return;
            }
            if(last!=Phase.Running)return;
            Bars();
            var a=Pixel(game.Anchor);var b=Pixel(game.Cursor);
            bandbox.gameObject.SetActive(game.Dragging&&!game.Blueprint.HasValue&&!game.March);
            if(game.Dragging){bandbox.anchoredPosition=new Vector2(Mathf.Min(a.x,b.x),Mathf.Max(a.y,b.y));bandbox.sizeDelta=new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y));}
            bool placing=game.Blueprint.HasValue && b.x<safe.rect.width-284;
            stance.transform.parent.gameObject.SetActive(placing);
            if(placing) {
                var error=s.Invalid(game.Blueprint.Value,game.Landing);
                stance.text=error??"左击部署";stance.color=error==null?Aqua:Enemy;
                ((RectTransform)stance.transform.parent).anchoredPosition=new Vector2(Mathf.Clamp(b.x-97,2,safe.rect.width-482),Mathf.Max(b.y-29,45-safe.rect.height));
            }
            group.gameObject.SetActive(game.Focus!=null);
            if(game.Focus!=null){
                var f=game.Focus;
                bool structure=f.building;
                portrait.texture=art[f.kind];info.text=game.Selected>1?"作战编队   /   "+game.Selected:f.spec.name;
                amount.text=f.constructing?"施工进度    "+(int)(f.ready*100)+"%":$"耐久   {Mathf.Max(f.hp,0)} / {f.spec.hp}"+(f.kind==Kind.Mule?"    矿 "+f.ore:f.weapon?"    击毁 "+f.kills:"");
                hp.rectTransform.sizeDelta=new Vector2(217*Mathf.Clamp01((float)f.hp/f.spec.hp),7);
                stop.gameObject.SetActive(!structure);march.gameObject.SetActive(!structure);
                service.gameObject.SetActive(structure&&!f.constructing);
                if(structure){Caption(service).text=f.repair?"停止维修":"维修";service.interactable=f.hp<f.spec.hp;}
                recycle.gameObject.SetActive(structure&&f.kind!=Kind.Bastion);
            }
            arrived.gameObject.SetActive(cashUntil>s.time);
            if(cashUntil>s.time)arrived.rectTransform.anchoredPosition=Pixel(game.Project(cashAt,2.8f))+new Vector2(-55,62-(cashUntil-s.time)*39);
            toast.gameObject.SetActive(s.time<s.messageUntil);notice.text=s.message??"";
            bool free=game.Focus==null && !placing;
            mode.transform.parent.gameObject.SetActive(free);
            if(free)mode.text=s.Count(Kind.Dynamo)==0?"第一步    /    在基地旁部署涡轮电站":s.Count(Kind.Foundry)==0?"第二步    /    建造战车厂，解锁装甲部队":"左键框选    /    右键指挥    /    F 选全军";
            refresh-=Time.unscaledDeltaTime;
            if(refresh>0)return;
            refresh=.095f;Scan();
            volume.text=game.Muted?"声音   关":"声音   开";
            shownFunds=Mathf.Lerp(shownFunds,s.funds[0],.52f);balance.text=Mathf.RoundToInt(shownFunds).ToString("N0");
            power.text=(s.Low()?"电力不足   ":"负荷   ")+s.drain[0]+"  /  "+s.capacity[0];
            electricity.color=s.Low()?Enemy.Opacity(.75f):Team.Opacity(.81f);
            electricity.rectTransform.sizeDelta=new Vector2(240*Mathf.Clamp01((float)s.drain[0]/Mathf.Max(1,s.capacity[0])),22);
            timer.text=Clock(s.time);wave.text="敌袭  "+Clock(s.waveTime);
            objective.text=s.owner==0?"中继塔在线   +15 / 秒":"摧毁东部敌军指挥部";
            for(int i=0;i<6;i++){
                bool order=i<TileCount;
                var k=order?Tile(i):Kind.Bastion;
                bool unlocked=!order||s.Need(k)==null;
                icons[i].color=(unlocked?Paper:Edge).Opacity(unlocked?1:.47f);
                captions[i].color=unlocked?Paper:Silver;
                prices[i].color=order&&s.funds[0]<k.Info().price?Enemy:Gold;
                badges[i].text=!unlocked?"未解锁":order&&k.Info().speed==0&&s.Count(k)>0?"×"+s.Count(k):"";
                tiles[i].transform.GetChild(0).GetComponent<Image>().color=game.Blueprint==k?Gold:over==i?Team:Panel;
            }
            cancel.gameObject.SetActive(s.queue.Count>0);
            queuesCount.text=s.queue.Count>1?"×"+s.queue.Count:"";
            queue.text=s.queue.Count==0?"生产队列空闲":(s.Need(s.queue.Peek())!=null?"停产   ":"")+s.queue.Peek().Info().name+" "+Mathf.FloorToInt(100*s.progress)+"%";
            loading.rectTransform.sizeDelta=new Vector2(244*s.progress,5);
            if(over>=0&&over<TileCount){
                var k=Tile(over);help.text=(s.Need(k)!=null?s.Need(k)+"   ":"")+k.Info().tip;
            }else help.text=s.Low()?"缺电，炮台离线。请加建电站。":game.Hover?.spec.tip??(s.Count(Kind.Foundry)>0?"带领装甲车驻守地图中央，夺取中继塔。":"采矿车自动交矿。电力充足时，战车厂可全速生产。");
        }

        public void Dispose(){Object.Destroy(scope);if(face!=TMP_Settings.defaultFontAsset)Object.Destroy(face);}
    }
}
