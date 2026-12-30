using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using Object=UnityEngine.Object;

namespace Strait
{
    // Repeated scenery is immutable during a round. Keep its transforms, not
    // independent render loops per tree, and submit just the visible instances.
    internal sealed class Headland : System.IDisposable
    {
        sealed class Patch
        {
            public readonly Mesh near,far;
            public readonly Material material;
            public readonly List<Matrix4x4> poses=new(96);
            public readonly List<Bounds> bounds=new(96);
            public readonly bool fir;
            public Patch(Mesh near,Mesh far,Material mat,bool fir){
                this.near=near;this.far=far;this.material=mat;this.fir=fir;
            }
            public void Place(Matrix4x4 matrix,Vector3 scale){
                poses.Add(matrix);
                var shape=near.bounds;
                var radius=Vector3.Scale(shape.extents,scale);
                float extent=Mathf.Max(radius.x,radius.z)*1.4f;
                // Include the cast shadow beyond the lens boundary.
                var size=new Vector3(extent+radius.y*2.6f,radius.y,extent+radius.y*2.6f)*2;
                bounds.Add(new Bounds(matrix.MultiplyPoint3x4(shape.center),size));
            }
        }
        readonly Dictionary<string,Patch> groups=new(10);
        readonly Matrix4x4[] batch=new Matrix4x4[512];
        readonly Dictionary<string,Material> materials=new();
        // This runtime template is also the build-time INSTANCING_ON reference.
        readonly Material prototype=Resources.Load<Material>("Ground/Outcrop");
        readonly Plane[] planes=new Plane[6];
        bool broad;
        Material Finish(Material existing,bool fir){
            var id=fir?"Fir":existing.name;
            if(materials.TryGetValue(id,out var result))return result;
            var m=new Material(prototype){name="Headland / "+id,enableInstancing=true};
            if(fir){
                m.SetFloat("_Canopy",1);m.SetFloat("_Cull",0);
            }else{
                m.SetTexture("_BaseMap",existing.GetTexture("_BaseMap"));
                m.SetTexture("_BumpMap",existing.GetTexture("_BumpMap"));
            }
            materials.Add(id,m);
            return m;
        }
        public void Clear(){
            foreach(var g in groups.Values){g.poses.Clear();g.bounds.Clear();}
        }
        bool Supported=>SystemInfo.supportsInstancing&&prototype&&prototype.enableInstancing&&prototype.shader.isSupported;
        Patch Get(string name,GameObject prop){
            if(groups.TryGetValue(name,out var patch))return patch;
            bool fir=name.StartsWith("Pine");
            if(!fir&&!name.StartsWith("Moss")&&name!="Cliff1")return null;
            if(!prop.TryGetComponent(out MeshRenderer r)||!prop.TryGetComponent(out MeshFilter f))return null;
            Mesh near,far;
            if(fir){
                int index=name[4]-'1';
                near=FirGeometry.Create(index,true);far=FirGeometry.Create(index,false);
            }else{
                near=f.sharedMesh;
                far=Resources.Load<GameObject>("Front/"+name+"Far").GetComponentInChildren<MeshFilter>().sharedMesh;
            }
            return groups[name]=new Patch(near,far,Finish(r.sharedMaterial,fir),fir);
        }
        Patch reeds;
        public void Sedge(Vector3 point,Quaternion rotation,Vector3 size){
            if(!Supported)return;
            if(reeds==null){
                var m=new Material(prototype){name="Headland / rushes",enableInstancing=true};
                m.SetFloat("_Canopy",2);m.SetFloat("_Cull",0);
                materials.Add("Sedge",m);
                reeds=groups["Sedge"]=new Patch(MarshGrass.Create(true),MarshGrass.Create(false),m,true);
            }
            reeds.Place(Matrix4x4.TRS(point,rotation,size),size);
        }
        public bool Scatter(string name,GameObject prop,Vector3 point,Quaternion rotation,Vector3 size){
            if(!Supported)return false;
            var patch=Get(name,prop);
            if(patch==null)return false;
            patch.Place(Matrix4x4.TRS(point,rotation,size),size);
            return true;
        }
        public void Gather(Transform root){
            if(!Supported)return;
            foreach(Transform prop in root){
                if(!prop.gameObject.activeSelf)continue;
                var patch=Get(prop.name,prop.gameObject);
                if(patch==null)continue;
                patch.Place(prop.localToWorldMatrix,prop.lossyScale);
                prop.GetComponent<MeshRenderer>().enabled=false;
            }
        }
        public void Draw(Camera camera,float zoom){
            bool low=FrameBudget.Economical;
            broad=zoom>(broad?(low?6.3f:9.6f):(low?7.5f:10.9f));
            GeometryUtility.CalculateFrustumPlanes(camera,planes);
            foreach(var g in groups.Values){
                bool grass=g==reeds;
                if(g.poses.Count==0||grass&&zoom>(low?29:48))continue;
                var p=new RenderParams(g.material){camera=camera,shadowCastingMode=grass?ShadowCastingMode.Off:g.fir?ShadowCastingMode.TwoSided:ShadowCastingMode.On,
                    receiveShadows=true,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off,
                    layer=0,renderingLayerMask=1,motionVectorMode=MotionVectorGenerationMode.Camera};
                bool reduced=grass?zoom>(low?12:18):broad;
                int n=0;
                for(int i=0;i<g.poses.Count;i++){
                    if(!GeometryUtility.TestPlanesAABB(planes,g.bounds[i]))continue;
                    batch[n++]=g.poses[i];
                    if(n==batch.Length){Graphics.RenderMeshInstanced(p,reduced?g.far:g.near,0,batch,n);n=0;}
                }
                if(n>0)Graphics.RenderMeshInstanced(p,reduced?g.far:g.near,0,batch,n);
            }
        }
        public void Dispose(){
            foreach(var patch in groups.Values)if(patch.fir){Object.Destroy(patch.near);Object.Destroy(patch.far);}
            foreach(var mat in materials.Values)Object.Destroy(mat);
        }
    }
}
