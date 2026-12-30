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
    public sealed partial class CommandPanel
    {
        readonly BattleCommand game;
        Skirmish s=>game.Battle;
        readonly TMP_FontAsset face,displayFace;
        readonly Material steel,etch;
        readonly Canvas canvas;
        readonly RectTransform safe,brief,hud,modal,guide;
        readonly Image fade;
        readonly Dictionary<Kind,Texture2D> art=new();
        readonly Label meter,loadLabel;
        readonly RectTransform loadingScreen;
        readonly RectTransform briefingStrip;
        readonly RectTransform progressFill;
        Rect lastSafe;
        float fading,nextMetric;
        Phase last;
        public bool Guide=>guide.gameObject.activeSelf;
        public bool MapOpen=>mapLayer&&mapLayer.gameObject.activeSelf;
        public bool Archive=>page==Page.Armoury;
        public bool Blocked=>Guide||MapOpen||WheelOpen||game.OnlineMenu;
        static readonly Color Glass=Hex("0A1823").Opacity(.94f);
        static readonly Color Chalk=Hex("F0F4EF");
        static readonly Color Cool=Hex("90ADB9");
        const TextAlignmentOptions Centred=TextAlignmentOptions.Center,Right=TextAlignmentOptions.MidlineRight;
        static string Clock(float time){
            int t=Mathf.Max(0,(int)time);return $"{t/60:00}:{t%60:00}";
        }
        static void Visible(Component c,bool active){
            if(c&&c.gameObject.activeSelf!=active)c.gameObject.SetActive(active);
        }
        static void Resize(RectTransform t,float w,float h){
            Vector2 size=new(w,h);if(t.sizeDelta!=size)t.sizeDelta=size;
        }
        DeckSurface PanelFace(Transform p,float x,float y,float w,float h,Color colour,bool hit=false,string name="Alloy"){
            var f=Box(p,name,x,y,w,h).gameObject.AddComponent<DeckSurface>();f.material=steel;
            f.color=colour;f.raycastTarget=hit;return f;
        }
        DeckSurface Film(RectTransform t,Color c,bool hit=true,int cut=13){
            var f=PanelFace(t,0,0,0,0,c,hit);Stretch(f.rectTransform);f.cut=cut;f.style=DeckSurface.Shape.Housing;return f;
        }
        DeckSurface Gradient(Transform p,float x,float y,float w,float h,Color c){
            var f=PanelFace(p,x,y,w,h,c);f.cut=f.rim=0;f.style=DeckSurface.Shape.Fade;return f;
        }
        Insignia Glyph(Transform p,Sign key,float x,float y,float size,Color c){
            var g=Box(p,key.ToString(),x,y,size,size).gameObject.AddComponent<Insignia>();
            g.raycastTarget=false;g.material=etch;g.color=c;g.symbol=key;return g;
        }
        Button SymbolKey(Transform parent,Sign icon,float x,float y,float size,System.Action action,string name){
            var b=Key(parent,"",x,y,size,size,action);
            b.name=name;Glyph(b.transform,icon,size*.22f,size*.22f,size*.56f,Paper);
            return b;
        }
        Button ActionKey(Transform parent,Sign icon,string label,float x,float y,float w,float h,System.Action action,bool primary=false,float size=18){
            var button=Key(parent,label,x,y,w,h,action,primary,size);
            float ico=Mathf.Min(27,h*.53f);
            Glyph(button.transform,icon,15,(h-ico)*.5f,ico,primary?Dark:Paper);
            var t=Caption(button);t.rectTransform.anchoredPosition=new Vector2((ico+7)*.5f,1);
            return button;
        }
        static void Tracking(Label t,float spacing){t.characterSpacing=spacing;}
        static void Limit(Label t,float minimum){
            t.fontSizeMax=t.fontSize;t.fontSizeMin=minimum;t.enableAutoSizing=true;
        }
        static void Wrap(Label t){t.textWrappingMode=TextWrappingModes.Normal;t.lineSpacing=12;}
        static void ShadowText(Label t){
            var sh=t.gameObject.AddComponent<Shadow>();sh.effectDistance=new Vector2(1,-1);sh.effectColor=Dark.Opacity(.65f);
        }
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
            if(bold){t.characterSpacing=1.12f;}return t;
        }
        Button Key(Transform p,string label,float x,float y,float w,float h,System.Action action, bool accent=false,float size=17){
            var back=PanelFace(p,x,y,w,h,accent?Gold:Rib,true,label);
            var r=back.rectTransform;back.cut=Mathf.Min(12,h*.19f);
            back.edge=accent?Gold.Opacity(.89f):Edge.Opacity(.55f);
            var btn=back.gameObject.AddComponent<Button>();btn.targetGraphic=back;btn.navigation=new Navigation{mode=Navigation.Mode.None};
            var tint=btn.colors;tint.colorMultiplier=1.35f;tint.normalColor=new Color(.741f,.741f,.741f);
            tint.highlightedColor=new Color(.91f,.98f,1);tint.selectedColor=tint.normalColor;
            tint.pressedColor=new Color(.55f,.58f,.57f);tint.fadeDuration=.116f;btn.colors=tint;
            btn.onClick.AddListener(()=>{EventSystem.current?.SetSelectedGameObject(null);game.Sound.Click();action();});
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

        // Generate common CJK glyphs together, before the first order arrives.
        // Includes combat notices whose first appearance would otherwise force
        // a synchronous font-atlas update while measuring the HUD message.
        const string RadioAlphabet=
            " 0123456789%+-/×·,.:FJOBRUYVCATKQHMIEPSXZ"+
            "空中侦察视野保持秒机正在返航抢修完成已恢复耐久没有受损的友军"+
            "护送队前往矿区富预付资金开工自动派出车熔炼厂就绪生产取消返还"+
            "海岸步兵反装甲枪骑主战坦克风隼骤雨火箭拓荒采新建造电站兵营"+
            "设置集结点目标分路全按旗集合原地坚守停止行进追加线巡逻指令"+
            "公路桥面湿地浅滩高地直伤射程我方敌方选择左右键释放部署楔形横队纵队"+
            "西岸会战接管守住中桥已选恢复常速矿站右翼北南富机动预备"+
            "回澜群岬东岭湾同对手桥头自由部署哨派赴穿攻方向车道行程扩建来路跨度立";
        static TMP_FontAsset Typeface(bool display){
            // Keep the game legible on desktops without the Chinese language pack.
            var point=display?124:54;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-straitBundledFont")<0){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                var native=TMP_FontAsset.CreateFontAsset("Microsoft YaHei",display?"Bold":"Regular",point)
                    ?? TMP_FontAsset.CreateFontAsset("Microsoft YaHei UI",display?"Bold":"Regular",point);
#else
                var native=TMP_FontAsset.CreateFontAsset("PingFang SC","Medium",display?124:66)
                    ?? TMP_FontAsset.CreateFontAsset("Hiragino Sans GB","W6",point);
#endif
                if(native)return native;
            }
            var bundled=Resources.Load<Font>("Fonts/ColdStraitUI");
            if(!bundled)return null;
            return TMP_FontAsset.CreateFontAsset(bundled,point,9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);
        }

        public CommandPanel(BattleCommand commander){
            game=commander;
            etch=new Material(Resources.Load<Shader>("Front/Engraving")){name="Etched insignia"};
            steel=new Material(Resources.Load<Shader>("Front/Instrument")){name="Command instrument steel"};
            var enamel=Resources.Load<Material>("Forces/Fjord");
            if(enamel)steel.SetTexture("_Patina",enamel.GetTexture("_Patina"));
            face=Typeface(false) ?? TMP_Settings.defaultFontAsset;
            if(face!=TMP_Settings.defaultFontAsset){
                face.material.SetFloat("_FaceDilate",face.faceInfo.familyName=="PingFang SC"?-.094f:-.067f);
                face.TryAddCharacters(RadioAlphabet);
            }
            displayFace=Typeface(true) ?? face;
            if(displayFace!=face)displayFace.material.SetFloat("_FaceDilate",-.049f);
            foreach(var k in BattleCommand.Showcase){
                var icon=Resources.Load<Texture2D>("Forces/Icons/"+k);
                if(!icon&&k==Kind.Rifle)icon=Resources.Load<Texture2D>("Icons/Rifleman");
                art[k]=icon?icon:Resources.Load<Texture2D>("Icons/"+k);
            }
            var go=new GameObject("Command deck",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;
            var sc=go.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution=new Vector2(1344,900);sc.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            safe=Layer(canvas.transform,"Safe area");
            hud=Layer(safe,"Tactical");
            brief=Layer(safe,"Deployment");
            modal=Layer(safe,"After action");guide=Layer(safe,"Field manual");
            BuildTactical();BuildFront();Dossier();BuildOverlay();
            loadingScreen=Layer(safe,"Restore");Shade(loadingScreen,Dark,true);
            var endpaper=Photo(loadingScreen,0,0,1,1,homeArt.texture);
            Stretch(endpaper.rectTransform);
            endpaper.color=Chalk.Opacity(.22f);
            var progress=Box(loadingScreen,"Restoring",-260,-104,520,208,.5f,.5f);
            Glyph(progress,Sign.Badge,227,0,66,Gold);
            loadLabel=Text(progress,"还原战局",0,83,520,50,26,Paper,Centred,true);
            Plate(progress,39,151,442,3,Edge);
            progressFill=Plate(progress,39,151,0,3,Gold).rectTransform;
            briefingStrip=Box(progress,"Takeover orders",-160,174,840,85);
            Text(briefingStrip,"1 队守中桥    /    2、3 队包抄    /    4 队预备    /    5、6 队护矿",0,0,840,34,20,Paper,Centred,true);
            Text(briefingStrip,"半速接管    ·    按 T 恢复常速",0,40,840,33,17,Aqua,Centred);
            meter=Text(safe,"",0,0,184,24,13,Paper,Centred);
            meter.rectTransform.anchorMin=meter.rectTransform.anchorMax=new Vector2(1,1);
            meter.rectTransform.anchoredPosition=new Vector2(-202,-57);ShadowText(meter);
            fade=Shade(canvas.transform,Dark);SetSafe(Screen.safeArea);
            Visible(guide,false);Visible(loadingScreen,false);
        }
        public void SetSafe(Rect px){
            lastSafe=px;
            safe.anchorMin=new Vector2(px.xMin/Screen.width,px.yMin/Screen.height);
            safe.anchorMax=new Vector2(px.xMax/Screen.width,px.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
        }

        public void Transition(){
            fading=last==Phase.Briefing&&s.phase==Phase.Briefing?.095f:.235f;last=s.phase;Fold();HideHint();
            Visible(indexPanel,false);Visible(ringRoot,false);Visible(mapLayer,false);Visible(guide,false);
            bool playing=last==Phase.Running;
            bool paused=last==Phase.Paused||game.OnlineMenu;
            if(playing&&s.time==0){ResetTactical();resumeAfter=false;}
            Visible(hud,playing&&!game.Loading);
            Visible(brief,last==Phase.Briefing);
            Visible(modal,paused||last==Phase.Victory||last==Phase.Defeat);
            Visible(loadingScreen,game.Loading);
            if(last==Phase.Briefing)DisplayPage();
            if(modal.gameObject.activeSelf)RefreshOverlay(paused);
            if(playing)refresh=0;
        }
        public void Draw(){
            if(lastSafe!=Screen.safeArea)SetSafe(Screen.safeArea);
            if(last!=s.phase)Transition();
            if(fading>0){
                fading=Mathf.Max(0,fading-FieldTime.Delta);
                fade.color=Dark.Opacity(game.Video.Reduced?0:fading*3.45f);
            }
            Visible(meter,game.Video.Meter);
            if(game.Video.Meter&&FieldTime.Now>=nextMetric){
                meter.text=$"{game.Video.Fps} FPS    /    {game.Video.Name}  {game.Video.Scale*100:0}%";
                nextMetric=FieldTime.Now+.4f;
            }
            if(game.Loading){
                var progress=game.LoadProgress;
                var heading=game.TakingOver?"双汊湾   /   会战接管":"还原战局";
                loadLabel.text=$"{heading}    {progress*100:0}%";
                Resize(progressFill,442*progress,3);
                Visible(briefingStrip,game.TakingOver);
                return;
            }
            if(last==Phase.Briefing){
                if(Archive)DrawDossier();else DrawFront();
            }else if(last==Phase.Running)DrawTactical();
            if(modal.gameObject.activeSelf)DrawOverlay();
        }
        public void Dispose(){
            charts?.Dispose();Object.Destroy(steel);Object.Destroy(etch);
            if(displayFace!=face)Object.Destroy(displayFace);
            if(face!=TMP_Settings.defaultFontAsset)Object.Destroy(face);
            if(canvas)Object.Destroy(canvas.gameObject);
        }
    }
}
