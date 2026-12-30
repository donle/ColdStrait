using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    // Dial markings stay in one mesh, including the live recharge arc.
    public sealed class DialScale : ScopeGraphic
    {
        public float fill=1;
        public bool calibrated=true;
        public void Set(float ratio,Color tone){
            color=tone;
            if(Mathf.Abs(ratio-fill)>.003f||ratio!=fill&&ratio>=1){fill=ratio;SetVerticesDirty();}
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();pen=vh;
            var rect=rectTransform.rect;
            var c=rect.center;float radius=rect.width*.5f;
            for(int j=0;j<40;j++){
                var a=CommandWheel.Angle(j*7.6f-152);
                var b=CommandWheel.Angle((j+1)*7.6f-152);
                var tint=j<Mathf.RoundToInt(40*fill)?color:Edge.Opacity(.55f);
                float length=j%5==0?3.2f:1.6f;
                if(calibrated)Stroke(c+a*radius,c+a*(radius-length),1.02f,tint);
                else Stroke(c+a*radius,c+b*radius,1.75f,tint);
            }
            pen=null;
        }
    }

    public sealed partial class CommandPanel
    {
        static readonly Color Carbon=Hex("172730"),Bezel=Hex("4F646B"),Bronze=Hex("AA7A43"),Ice=Hex("88D7DF");
        RectTransform keyword;
        Graphic keySource;
        Label keyText;
        float keyTime;

        void Explain(Graphic source,string note){
            if(string.IsNullOrEmpty(note))return;
            Hook(source,EventTriggerType.PointerEnter,_=>{
                keySource=source;keyTime=FieldTime.Now+.16f;
                keyText.text=note;Visible(keyword,false);
            });
            Hook(source,EventTriggerType.PointerExit,_=>{if(keySource==source)HideHint();});
            Hook(source,EventTriggerType.PointerDown,_=>HideHint());
        }
        void HintPlate(){
            keyword=Box(hud,"Key legend",0,0,196,32);
            Film(keyword,Dark.Opacity(.98f),false,5);
            keyText=Text(keyword,"",7,0,182,32,15,Paper,Centred,true);
            Visible(keyword,false);
        }
        void HideHint(){keySource=null;Visible(keyword,false);}
        void HintUpdate(){
            if(!keySource||!keySource.gameObject.activeInHierarchy||game.Pointing||Blocked){
                if(keySource||keyword.gameObject.activeSelf)HideHint();
                return;
            }
            if(FieldTime.Now<keyTime||keyword.gameObject.activeSelf)return;
            var r=keySource.rectTransform;
            float w=Mathf.Ceil(keyText.GetPreferredValues(keyText.text).x)+32;
            Resize(keyword,w,32);Resize(keyText.rectTransform,w-14,32);
            Vector2 p=Local(r.TransformPoint(r.rect.center));
            float y=p.y<-hud.rect.height/2?p.y+r.rect.height/2+39:p.y-r.rect.height/2-7;
            keyword.anchoredPosition=new Vector2(Mathf.Clamp(p.x-w/2,6,hud.rect.width-w-6),Mathf.Clamp(y,-hud.rect.height+36,-5));
            Visible(keyword,true);
        }
        static void Seam(Transform p,float x,float y,float h){
            Plate(p,x,y,1.5f,h,Dark.Opacity(.95f));
            Plate(p,x+1.5f,y,1,h,Silver.Opacity(.25f));
        }
        static void Pins(Transform parent,float x,float y,float distance){
            for(int i=0;i<2;i++){
                float start=x+i*distance;
                Plate(parent,start-1,y-1,5,5,Dark);
                Plate(parent,start,y,3,3,Bezel);
                Plate(parent,start,y,3,1,Silver);
            }
        }
        static DialScale ScaleRim(Transform parent,float x,float y,float size,Color tone,bool ticks=true){
            var scale=Box(parent,"Dial scale",x,y,size,size).gameObject.AddComponent<DialScale>();
            scale.color=tone;scale.calibrated=ticks;scale.raycastTarget=false;return scale;
        }
        Button Rotary(Transform p,Sign symbol,float x,float y,float size,string key,string label,System.Action action,Color tone,bool gauge=false){
            var b=Key(p,key,x,y,size,size,action,false,12);
            b.name=label;
            var chassis=(DeckSurface)b.targetGraphic;
            chassis.style=DeckSurface.Shape.Dial;chassis.color=Carbon;chassis.slope=.46f;
            chassis.edge=Bezel;chassis.rim=1.25f;
            if(gauge)ScaleRim(b.transform,4,4,size-8,tone,false);
            float g=size*(key.Length==0?.5f:.46f);
            Glyph(b.transform,symbol,(size-g)*.5f,(size-g)*.5f-(key.Length==0?0:3.1f),g,tone);
            var t=Caption(b);t.color=Chalk;t.rectTransform.anchoredPosition=new Vector2(0,-size*.295f);
            Explain(chassis,label);
            return b;
        }
    }
}
