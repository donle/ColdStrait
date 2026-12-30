using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // Each bough has a curved centre spine. Branchlets attach to it in opposed
    // pairs. Vertex channels carry tip colour, skylight exposure and snow depth.
    internal sealed class FirGeometry
    {
        readonly List<Vector3> vertices=new();
        readonly List<int> indices=new();
        readonly List<Color32> pigments=new();
        readonly List<Vector3> normals=new();
        readonly System.Random random;
        readonly bool close;
        readonly float height,girth;
        readonly Vector3 lean;
        static readonly Vector3 Up=Vector3.up;
        float Range(float a,float b)=>a+(b-a)*(float)random.NextDouble();
        Vector3 Centre(float f)=>Up*(height*f)+lean*(f*f);
        void Vertex(Vector3 p,Vector3 n,float shade,float tip,float snow){
            vertices.Add(p);normals.Add(n.normalized);pigments.Add(new Color(shade,tip,snow));
        }
        void Tri(int i,int j,int k){indices.Add(i);indices.Add(j);indices.Add(k);}
        static Vector3 Dir(float angle)=>new(Mathf.Cos(angle),0,Mathf.Sin(angle));
        void Trunk(){
            int sides=close?10:6;
            for(int ring=0;ring<4;ring++){
                float f=ring==0?-.064f:ring==1?.13f:ring==2?.62f:.988f;
                for(int j=0;j<sides;j++){
                    var n=Dir(j*2*Mathf.PI/sides);
                    int i=vertices.Count;
                    Vertex(Centre(f)+n*((1-f)*.072f+.012f+(ring==0?.057f:0)),n,.18f+f*.53f,0,0);
                    if(ring==0)continue;
                    int next=i+(j==sides-1?1-sides:1);
                    Tri(i-sides,i,next);Tri(next,next-sides,i-sides);
                }
            }
        }
        // A folded, toothed spray with a drooping tip. The lower silhouette is
        // retained in both meshes, the closer one grows individual offshoots.
        void Spray(Vector3 start,Vector3 axis,float width,float light,float snow,int pairs,bool tip){
            Vector3 across=Vector3.Cross(axis,Up).normalized;
            var n=(axis.normalized*.67f+Up).normalized;
            int last=vertices.Count;
            Vertex(start,n,light*.47f,.17f,snow*.43f);
            for(int j=1;j<=pairs;j++){
                float t=(float)j/(pairs+1);
                var point=start+axis*t+Up*(Mathf.Sin(t*Mathf.PI)*width*.42f);
                float w=width*(1-t*.67f)*Range(.89f,1.18f);
                int i=vertices.Count;
                var c=light*(.75f+.25f*t);
                Vector3 side=point+axis*(.42f/pairs)-Up*w*.51f;
                Vertex(side-across*w,n-across*.52f,c,.54f+t*.35f,snow*Range(.05f,.69f));
                Vertex(point,n,c,.23f+t*.4f,snow);
                Vertex(side+across*w,n+across*.52f,c,.54f+t*.35f,snow*Range(.05f,.69f));
                if(j>1){
                    int left=i,right=i+2;
                    if(!tip){
                        // Stagger the tips so the branch has an irregular silhouette.
                        left=vertices.Count;right=left+1;
                        Vertex(point-across*w*.61f-Up*w*.14f,n-across*.28f,c*.95f,.63f,snow*.86f);
                        Vertex(point+across*w*.61f-Up*w*.14f,n+across*.28f,c*.95f,.63f,snow*.86f);
                        Tri(left,i,i+1);Tri(right,i+1,i+2);
                    }
                    Tri(last-1,left,i+1);
                    Tri(last-1,i+1,last);
                    Tri(last+1,last,i+1);
                    Tri(last+1,i+1,right);
                }else{
                    Tri(last,i,i+1);Tri(last,i+1,i+2);
                }
                last=i+1;
            }
            int end=vertices.Count;
            Vertex(start+axis,n,light,.91f,snow*.53f);
            Tri(last-1,end,last);Tri(last,end,last+1);
        }
        void Crown(int variant){
            var local=new System.Random(706+variant);
            float Noise()=>(float)local.NextDouble();
            const int levels=11;
            for(int tier=0;tier<levels;tier++){
                float t=tier/(float)levels;
                float f=.278f+.70f*t;
                float length=girth*(1-.83f*Mathf.Pow(t,1.45f));
                int count=9-(int)(3.4f*t);
                for(int branch=0;branch<count;branch++){
                    float angle=branch*Mathf.PI*2/count+2.4f*tier+Noise()*.31f;
                    Vector3 d=Dir(angle);
                    Vector3 at=Centre(f)+Up*(Noise()-.5f)*.28f;
                    Vector3 axis=d*(length*(.74f+.4f*Noise()))+
                        Up*(length*(t*.48f-.54f+Noise()*.22f)+t*.11f);
                    float tint=(.52f+f*.48f)*(.76f+Noise()*.29f);
                    float mantle=.63f+Noise()*.37f;
                    Spray(at,axis,length*(close?.236f:.346f),tint,mantle,close?6:3,false);
                    if(!close)continue;
                    var side=Vector3.Cross(d,Up);
                    for(int j=1;j<=5;j++){
                        float a=j*.151f;
                        for(int sign=-1;sign<=1;sign+=2){
                            float len=length*(1-a*.56f)*Range(.85f,1.15f);
                            var o=at+axis*a+Up*(length*.045f);
                            var tip=axis*(1-a)*.85f+len*(side*sign*.389f+Up*Range(-.18f,.19f));
                            Spray(o,tip,len*.153f,tint*Range(.93f,1.18f),mantle,3,true);
                        }
                    }
                }
            }
            for(int j=0;j<8;j++)
                Spray(Centre(.88f),Up*Range(.42f,.81f)+Dir(j*2.39f)*Range(.043f,.29f),.124f,.97f,.98f,3,false);
        }
        FirGeometry(int variant,bool close){
            random=new System.Random(610+variant);this.close=close;
            height=variant==0?4.31f:variant==1?3.76f:4.55f;
            girth=variant==0?1.18f:variant==1?1.3f:1.02f;
            lean=Dir(variant*2.39f)*(.06f+.067f*variant);
            Trunk();Crown(variant);
        }
        public static Mesh Create(int variant,bool near){
            var fir=new FirGeometry(variant,near);
            var mesh=new Mesh{name="Coastal fir "+(variant+1)+(near?" / twigs":" / crown")};
            mesh.SetVertices(fir.vertices);mesh.SetNormals(fir.normals);mesh.SetColors(fir.pigments);
            mesh.SetTriangles(fir.indices,0);mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
