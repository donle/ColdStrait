using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Strait
{
    // Vector overlays share a single batch, including the contact marks and map frustum.
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class ScopeGraphic : MaskableGraphic
    {
        protected VertexHelper pen;
        static readonly Vector2 Uv=Vector2.zero;
        protected void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint){
            int first=pen.currentVertCount;
            pen.AddVert(a,tint,Uv);pen.AddVert(b,tint,Uv);pen.AddVert(c,tint,Uv);pen.AddVert(d,tint,Uv);
            pen.AddTriangle(first,first+1,first+2);
            pen.AddTriangle(first,first+2,first+3);
        }
        protected void Stroke(Vector2 a,Vector2 b,float width,Color tint){
            Vector2 d=(b-a).normalized*width*.5f,n=new Vector2(-d.y,d.x);
            Quad(a-n,a+n,b+n,b-n,tint);
        }
        protected void Band(Vector2 p,float width,float height,Color c){
            Quad(p,p+new Vector2(0,height),p+new Vector2(width,height),p+new Vector2(width,0),c);
        }
        // The fill follows one-metre lots. Trace a contour between the
        // centres of adjacent linked and unlinked lots, including concave bays.
        protected sealed class RangePlate
        {
            readonly BuildCoverage area;
            public readonly List<Vector3> fill=new(144);
            public readonly List<Vector4> edge=new(360);
            public RangePlate(Kind kind)=>area=new BuildCoverage(kind);
            public void Trace(ReachTerrain terrain,Vector2 site){
                if(!area.Refresh(terrain,site))return;
                fill.Clear();edge.Clear();
                int w=area.size,r=w/2;
                var m=area.pixels;
                for(int j=1;j<w-1;j++){
                    int k=j*w;
                    for(int i=1;i<w-1;){
                        if(m[k+i]==0){i++;continue;}
                        int start=i;
                        while(m[k+i]!=0)i++;
                        fill.Add(new Vector3(start-r-.5f,j-r-.5f,i-start));
                    }
                }
                for(int j=0;j<w-1;j++)for(int i=0;i<w-1;i++){
                    int k=j*w+i;
                    int cell=(m[k]&1)|(m[k+1]&2)|(m[k+w+1]&4)|(m[k+w]&8);
                    if(cell==0||cell==15)continue;
                    float x=i-r,z=j-r;
                    void Cut(float a,float b,float c,float d)=>edge.Add(new Vector4(x+a,z+b,x+c,z+d));
                    switch(cell){
                        case 1:case 14:Cut(0,.5f,.5f,0);break;
                        case 2:case 13:Cut(.5f,0,1,.5f);break;
                        case 3:case 12:Cut(0,.5f,1,.5f);break;
                        case 4:case 11:Cut(1,.5f,.5f,1);break;
                        case 6:case 9:Cut(.5f,0,.5f,1);break;
                        case 7:case 8:Cut(.5f,1,0,.5f);break;
                        case 5:Cut(0,.5f,.5f,0);Cut(1,.5f,.5f,1);break;
                        case 10:Cut(.5f,0,1,.5f);Cut(.5f,1,0,.5f);break;
                    }
                }
            }
        }
        protected void RangeArea(RangePlate range,Vector2 origin,Vector2 step,Color cover,Color border){
            foreach(var row in range.fill){
                var corner=origin+new Vector2(row.x*step.x,row.y*step.y);
                Band(corner,row.z*step.x,step.y,cover);
            }
            foreach(var line in range.edge){
                var a=origin+new Vector2(line.x*step.x,line.y*step.y);
                var b=origin+new Vector2(line.z*step.x,line.w*step.y);
                Stroke(a,b,1.5f,border);
            }
        }
        protected void FiringArea(FiringChart chart,Rect rect,FieldLayout field){
            var step=new Vector2(rect.width/field.ChartWidth,rect.height/field.ChartDepth);
            foreach(var row in chart.bands){
                var start=rect.center+new Vector2((row.x-.5f)*step.x,(row.y-.5f)*step.y);
                Band(start,step.x*row.z,step.y,Palette.Fire.Opacity(((int)row.y&3)==0?.87f:.57f));
            }
            var a=rect.center+chart.target*step;
            var b=rect.center+chart.nearest*step;
            Stroke(a,b,5,Palette.Dark);
            Stroke(a,b,2,chart.bands.Count>0?Palette.Gold:Palette.Mint);
        }
        protected void FiringDot(FiringChart chart,Vector2 p){
            var tint=chart.bands.Count>0?Palette.Gold:Palette.Mint;
            Ring(p,8,4,Palette.Dark,12);Ring(p,8,2,tint,12);Dot(p,5,tint);
        }
        protected void OilMark(Vector2 p,float scale){
            var amber=new Color(1,.73f,.24f,1);
            Dot(p,13*scale,Palette.Dark);Ring(p,6.5f*scale,2.2f*scale,amber,12);
            Diamond(p,2.8f*scale,amber);
        }
        protected void DockMark(Vector2 p,float scale,Color color){
            Dot(p,16*scale,Palette.Dark);
            void Beam(float a,float b,float c,float d)=>Stroke(p+new Vector2(a,b)*scale,p+new Vector2(c,d)*scale,1.9f*scale,color);
            Beam(0,5,0,-5);Beam(-4,2,4,2);
            Beam(-5,-2,0,-5);Beam(5,-2,0,-5);
            Ring(p+Vector2.up*5*scale,2.6f*scale,1.55f*scale,color,10);
        }
        protected void Dot(Vector2 p,float size,Color tint){
            Band(p-Vector2.one*size*.5f,size,size,tint);
        }
        protected void Diamond(Vector2 p,float size,Color tint){
            Quad(p+Vector2.left*size,p+Vector2.up*size,p+Vector2.right*size,p+Vector2.down*size,tint);
        }
        protected void Wash(Vector2 centre,float radius,Color tint,int sides=56){
            int first=pen.currentVertCount;
            pen.AddVert(centre,tint,Uv);
            for(int i=0;i<sides;i++){
                float angle=i*(Mathf.PI*2/sides);
                var point=centre+radius*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                pen.AddVert(point,tint,Uv);
                if(i!=0)pen.AddTriangle(first,first+i+1,first+i);
            }
            pen.AddTriangle(first,first+1,first+sides);
        }
        protected void Ring(Vector2 p,float radius,float width,Color tint,int edges=28){
            var last=p+Vector2.right*radius;
            float a=6.2831853f/edges;
            for(int i=1;i<=edges;i++){
                var end=p+new Vector2(Mathf.Cos(i*a),Mathf.Sin(i*a))*radius;
                Stroke(last,end,width,tint);last=end;
            }
        }
    }
}
