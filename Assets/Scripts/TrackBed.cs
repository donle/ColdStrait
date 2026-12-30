using UnityEngine;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;
using Object=UnityEngine.Object;

namespace Strait
{
    // One persistent vertex buffer. Reuse the oldest print and upload only newly written ranges.
    // Vehicle positions are sampled from visible game units, never from undiscovered opponents.
    sealed class TrackBed
    {
        const int Count=1536;
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex {
            public Vector3 pos;
            public Vector4 tag;
        }
        const MeshUpdateFlags Fast=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        readonly Vertex[] verts=new Vertex[Count*4];
        readonly Vector2[] last=new Vector2[512];
        readonly int[] ids=new int[512];
        readonly Mesh mesh;
        readonly Material mat;
        readonly MeshRenderer host;
        int cursor,prior;
        public FieldLayout layout;
        float sample,now;
        public TrackBed(Transform root){
            var go=new GameObject("Vehicle tracks and shell scars",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            host=go.GetComponent<MeshRenderer>();host.shadowCastingMode=ShadowCastingMode.Off;
            host.receiveShadows=false;
            mat=new Material(Resources.Load<Shader>("Ground/TrackBed"));host.sharedMaterial=mat;
            mesh=new Mesh{name="Track history"};mesh.MarkDynamic();
            mesh.SetVertexBufferParams(verts.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4));
            int[] tris=new int[Count*6];
            for(int i=0;i<Count;i++){
                int k=6*i,v=i*4;
                tris[k]=v;tris[k+1]=v+1;tris[k+2]=v+2;tris[k+3]=v;tris[k+4]=v+2;tris[k+5]=v+3;
            }
            mesh.SetVertexBufferData(verts,0,0,verts.Length,0,Fast);
            mesh.SetTriangles(tris,0,false);mesh.bounds=new Bounds(Vector3.zero,new Vector3(235,8,166));
            go.GetComponent<MeshFilter>().sharedMesh=mesh;Clear();
        }
        public void Clear(){
            System.Array.Clear(ids,0,ids.Length);System.Array.Clear(verts,0,verts.Length);
            mesh.SetVertexBufferData(verts,0,0,verts.Length,0,Fast);
            cursor=prior=0;now=sample=0;host.enabled=false;
        }
        public void Dispose(){Object.Destroy(mat);Object.Destroy(mesh);}
        public void Impact(ActionFx action,Vector2 pos,Kind kind){
            if(action!=ActionFx.Destroy&&(action!=ActionFx.Impact||kind==Kind.Rifle||kind==Kind.Kite))return;
            float radius=action==ActionFx.Destroy?Mathf.Max(.65f,kind.Info().radius*1.4f):kind==Kind.Volley?1.12f:.63f;
            var along=new Vector2(Mathf.Sin(cursor),Mathf.Cos(cursor))*radius;
            Quad(pos-along,pos+along,new Vector2(-along.y,along.x),action==ActionFx.Destroy?2:1);
        }
        void Quad(Vector2 a,Vector2 b,Vector2 across,float mode){
            int at=(cursor++%Count)*4;
            float height=mode==0?-.012f:-.006f;
            verts[at]=new Vertex{pos=layout.World(a-across,height),tag=new Vector4(-1,-1,now,mode)};
            verts[at+1]=new Vertex{pos=layout.World(b-across,height),tag=new Vector4(-1,1,now,mode)};
            verts[at+2]=new Vertex{pos=layout.World(b+across,height),tag=new Vector4(1,1,now,mode)};
            verts[at+3]=new Vertex{pos=layout.World(a+across,height),tag=new Vector4(1,-1,now,mode)};
        }
        public void Update(Skirmish s){
            now=s.time;if(sample>now)return;
            sample=now+.0664f;
            foreach(var u in s.units) {
                if(!u.alive||u.building||u.kind.Infantry())continue;
                int ix=u.id%last.Length;
                if(!u.visible){ids[ix]=0;continue;}
                if(ids[ix]!=u.id){ids[ix]=u.id;last[ix]=u.pos;continue;}
                var diff=u.pos-last[ix];if(diff.sqrMagnitude<.19f)continue;
                if(diff.sqrMagnitude<4){
                    var dir=diff.normalized;
                    var side=new Vector2(-dir.y,dir.x)*u.spec.radius;
                    Quad(last[ix]-dir*.055f,u.pos+dir*.035f,side,0);
                }
                last[ix]=u.pos;
            }
            mat.SetFloat("_Clock",now);
            if(prior==cursor)return;
            if(!host.enabled)host.enabled=true;
            int first=prior%Count,amount=Mathf.Min(cursor-prior,Count-first);
            mesh.SetVertexBufferData(verts,first*4,first*4,amount*4,0,Fast);
            int extra=Mathf.Min(Count,cursor-prior-amount);
            if(extra>0)mesh.SetVertexBufferData(verts,0,0,extra*4,0,Fast);
            prior=cursor;
        }
    }
}
