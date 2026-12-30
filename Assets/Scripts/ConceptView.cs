using UnityEngine;
using UnityEngine.UI;

namespace Strait
{
    // The concept paintings are single sheets. Their silhouettes overhang the centre
    // line in different places. Sample inside the paper gutter, keeping all source files intact.
    public sealed class ConceptView : RawImage
    {
        int sheet=-1, cell;
        bool whole;
        public void Show(Texture2D source,int page,int which,bool all){
            if(texture==source && page==sheet && cell==which && whole==all)return;
            texture=source;sheet=page;cell=which;whole=all;
            SetVerticesDirty();
        }
        // Coordinates refer to the 1254 x 1254 source plates, measured from the top left.
        (float left,float top,float right,float bottom) Bounds()=> (sheet*4+cell) switch{
            0=>(0,0,656,623),1=>(632,0,1253,638),
            2=>(0,628,615,1253),3=>(556,630,1253,1253),
            4=>(0,0,612,601),5=>(615,0,1253,593),
            6=>(0,622,613,1253),7=>(614,590,1253,1253),
            8=>(0,0,659,588),9=>(615,0,1253,574),
            10=>(0,586,712,1253),_=>(678,558,1253,1253)
        };
        float Split(float y){
            if(sheet==0){
                if(cell<2)return Mathf.Lerp(680,608,Mathf.InverseLerp(309,426,y));
                if(y<955)return Mathf.Lerp(661,619,Mathf.InverseLerp(833,955,y));
                if(y<=1003)return Mathf.Lerp(619,605,Mathf.InverseLerp(955,1003,y));
                return Mathf.Lerp(605,543,Mathf.InverseLerp(1003,1085,y));
            }
            if(sheet==1){
                if(cell<2)return 615;
                return 629-31*Mathf.InverseLerp(1102,1146,y);
            }
            if(cell<2){
                if(y<421)return Mathf.Lerp(664,630,Mathf.InverseLerp(365,421,y));
                return Mathf.Lerp(630,592,Mathf.InverseLerp(455,510,y));
            }
            return Mathf.Lerp(734,634,Mathf.InverseLerp(1037,1119,y));
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            if(whole||sheet==3||sheet<0){base.OnPopulateMesh(vh);return;}
            vh.Clear();
            var area=GetPixelAdjustedRect();
            var (left,top,right,bottom)=Bounds();
            float side=Mathf.Max(right-left,bottom-top)*1.078f;
            float cx=(left+right)*.5f,cy=(top+bottom)*.5f;
            const int rows=212;
            const int columns=20;
            for(int j=0;j<=rows;j++){
                float v=(float)j/rows;
                float sy=cy+(v-.5f)*side;
                float y=Mathf.Clamp(sy,top+1,bottom-2);
                float low=cell%2==0?2:Split(y)+2;
                float high=cell%2==0?Split(y)-2:1251;
                float p=cx-side*.5f;
                float u0=Mathf.Clamp01((low-p)/side),u1=Mathf.Clamp01((high-p)/side);
                for(int k=0;k<=columns;k++){
                    float u=k==0?0:k==columns?1:Mathf.Lerp(u0,u1,(k-1f)/(columns-2));
                    float x=Mathf.Clamp(p+u*side,low,high),ty=y;
                    if(sheet==2&&(cell==1||cell==3)){
                        float boundary=Mathf.Lerp(582,555,Mathf.InverseLerp(835,911,x));
                        ty=cell==1?Mathf.Clamp(sy,2,boundary-2):Mathf.Clamp(sy,boundary+2,1250);
                    }
                    vh.AddVert(new Vector3(area.xMin+u*area.width,area.yMax-v*area.height),color,new Vector2(x/1254,1-ty/1254));
                    if(j==0||k==0)continue;
                    int i=(columns+1)*j+k;
                    vh.AddTriangle(i-columns-2,i-columns-1,i);
                    vh.AddTriangle(i-columns-2,i,i-1);
                }
            }
        }
    }
}
