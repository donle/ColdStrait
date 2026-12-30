using UnityEngine;
using Object=UnityEngine.Object;

namespace Strait
{
    // The overlay is an ordinary -Z-facing quad on legacy levels. Subdivide only
    // the large-map version, sampling the same datum as the units and the lens.
    internal sealed class ReliefPanel : System.IDisposable
    {
        readonly MeshFilter filter;
        readonly Mesh flat;
        readonly int nx,ny;
        Mesh mesh;
        Vector3[] vertices;
        Vector3 last,scale;
        public ReliefPanel(Transform panel,int x,int y){
            filter=panel.GetComponent<MeshFilter>();flat=filter.sharedMesh;nx=x;ny=y;
        }
        void Create(){
            mesh=new Mesh{name="Slope following overlay"};
            if((nx+1)*(ny+1)>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.MarkDynamic();
            vertices=new Vector3[(nx+1)*(ny+1)];
            var uv=new Vector2[vertices.Length];
            int[] indices=new int[6*nx*ny];
            int at=0;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                int k=i+j*(nx+1);
                var p=uv[k]=new Vector2((float)i/nx,(float)j/ny);
                vertices[k]=new Vector3(p.x-.5f,p.y-.5f,0);
                if(i==0||j==0)continue;
                indices[at++]=k-nx-2;indices[at++]=k-1;indices[at++]=k;
                indices[at++]=k;indices[at++]=k-nx-1;indices[at++]=k-nx-2;
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
        }
        FieldLayout previous;
        public void Follow(FieldLayout field){
            if(!field.Large){
                if(filter.sharedMesh!=flat)filter.sharedMesh=flat;
                return;
            }
            if(!mesh)Create();
            var t=filter.transform;
            if(filter.sharedMesh==mesh&&previous==field&&last==t.position&&scale==t.localScale)return;
            previous=field;
            scale=t.localScale;last=t.position;
            for(int i=0;i<vertices.Length;i++){
                ref var v=ref vertices[i];
                v.z=-field.Elevation(new Vector2(last.x+v.x*scale.x,last.z+v.y*scale.y))/scale.z;
            }
            mesh.vertices=vertices;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(1,1,9/scale.z));
            filter.sharedMesh=mesh;
        }
        public void Dispose(){if(mesh)Object.Destroy(mesh);}
    }
}
