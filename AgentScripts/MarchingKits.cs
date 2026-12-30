using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Strait;
using Object=UnityEngine.Object;

// Build a pair of single-material tactical models. The original prefabs and
// rig remain untouched. Retain the exposed colour chips on metal equipment.
public static class MarchingKits
{
    sealed class Vertex {
        public Vector3 p,n;
        public BoneWeight weights;
        public int count;
        public double nearest=double.MaxValue;
        public Color32 finish;
    }
    sealed class Hull {
        public List<Vertex> points=new();
        public List<int> indices=new();
        readonly List<Transform> bones=new();
        readonly List<Matrix4x4> bind=new();
        readonly Transform root;
        readonly bool heavy;
        public int sourceTriangles;
        public Hull(Transform group,bool heavy){root=group;this.heavy=heavy;}
        int Bind(Transform bone){
            if(!bone)return 0;
            int id=bones.IndexOf(bone);
            if(id>=0)return id;
            bones.Add(bone);
            bind.Add(bone.worldToLocalMatrix*root.localToWorldMatrix);
            return bones.Count-1;
        }
        byte Shade(string name,Vector3 n,Vector3 p){
            if(name.EndsWith("Cap1"))return 9;
            if(name.Contains("Pants"))return (byte)(heavy?2:35);
            if(name.Contains("Shirt"))return (byte)(heavy?10:34);
            if(name.Contains("Boot"))return 0;
            if(name.Contains("Glove"))return (byte)(p.y>1.35?34:1);
            if(name.Contains("Vest"))return (byte)(n.y>.5?43:35);
            if(name.Contains("Backpack"))return 43;
            if(name.Contains("Head"))return 33;
            return 2;
        }
        public void Merge(Renderer r){
            var rs=r as SkinnedMeshRenderer;
            var src=rs?rs.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
            var t=root.worldToLocalMatrix*r.transform.localToWorldMatrix;
            var inverse=t.inverse.transpose;
            var names=rs?rs.bones:null;
            int[] map=rs?Array.ConvertAll(names,Bind):null;
            int rigid=rs?0:Bind(r.transform);
            Mesh baked=null;
            if(rs){baked=new Mesh();rs.BakeMesh(baked,false);}
            var v=baked?baked.vertices:src.vertices;
            var normal=baked?baked.normals:src.normals;
            var weights=rs?src.boneWeights:null;
            var chips=src.colors32;
            bool paint=chips.Length==v.Length&&r.sharedMaterial.name=="Fjord";
            var bins=new Dictionary<Vector3Int,int>();
            int[] ids=new int[v.Length];
            float cell=rs?.060f:paint?.037f:.029f;
            for(int i=0;i<v.Length;i++){
                var p=t.MultiplyPoint3x4(v[i]);var n=inverse.MultiplyVector(normal[i]).normalized;
                Vector3Int key=Vector3Int.RoundToInt(p/cell);
                if(!bins.TryGetValue(key,out int use)){use=points.Count;bins.Add(key,use);points.Add(new Vertex());}
                ids[i]=use;
                var value=points[use];value.p+=p;value.n+=n;value.count++;
                float dist=(p-(Vector3)key*cell).sqrMagnitude;
                if(value.nearest<=dist)continue;
                value.nearest=dist;
                if(rs){
                    BoneWeight w=weights[i];
                    float main=w.weight0/Mathf.Max(.0001f,w.weight0+w.weight1);
                    value.weights=new BoneWeight{weight0=main,weight1=1-main,boneIndex0=map[w.boneIndex0],boneIndex1=map[w.boneIndex1]};
                }else value.weights=new BoneWeight{boneIndex0=rigid,weight0=1};
                value.finish=paint?chips[i]:new Color32(Shade(r.name,n,p),(byte)Mathf.Clamp(181+n.y*32+p.y*18,120,255),70,255);
            }
            var tris=src.triangles;
            sourceTriangles+=tris.Length/3;
            var used=new HashSet<(int,int,int)>();
            bool flip=t.determinant<0;
            for(int i=0;i<tris.Length;i+=3){
                int x=ids[tris[i]],y=ids[tris[i+1]],z=ids[tris[i+2]];
                if(x==y||y==z||x==z)continue;
                int a=Math.Min(x,Math.Min(y,z)),b=Math.Max(x,Math.Max(y,z));
                if(!used.Add((a,b,x+y+z-a-b)))continue;
                indices.Add(x);indices.Add(flip?z:y);indices.Add(flip?y:z);
            }
            if(baked)Object.DestroyImmediate(baked);
        }
        void PreservePaint(){
            // Shipyard encodes a discrete material index in red. Split seam vertices
            // so a triangle cannot interpolate through unrelated emissive paints.
            var byFinish=new Dictionary<(int,byte),int>();
            for(int i=0;i<indices.Count;i+=3){
                var x=points[indices[i]].finish.r;
                var y=points[indices[i+1]].finish.r;
                var z=points[indices[i+2]].finish.r;
                var index=y==z?y:x;
                if(index>=28&&index<=31)index=9;
                for(int k=i;k<i+3;k++){
                    int j=indices[k];
                    var old=points[j];
                    if(old.finish.r==index)continue;
                    if(!byFinish.TryGetValue((j,index),out int copy)){
                        copy=points.Count;
                        var finish=old.finish;finish.r=index;
                        points.Add(new Vertex{p=old.p,n=old.n,weights=old.weights,count=old.count,finish=finish});
                        byFinish[(j,index)]=copy;
                    }
                    indices[k]=copy;
                }
            }
        }
        public string Save(string name){
            PreservePaint();
            string path="Assets/Resources/Front/"+name+"March.asset";
            var data=AssetDatabase.LoadAssetAtPath<MarchingKit>(path);
            if(!data){
                data=ScriptableObject.CreateInstance<MarchingKit>();
                data.name=name+" marching kit";
                AssetDatabase.CreateAsset(data,path);
                data.body=new Mesh{name=name+" field uniform"};
                AssetDatabase.AddObjectToAsset(data.body,data);
            }
            var m=data.body;m.Clear();
            int n=points.Count;
            var v=new Vector3[n];var normal=new Vector3[n];var weights=new BoneWeight[n];var chip=new Color32[n];
            for(int i=0;i<n;i++){
                var hit=points[i];v[i]=hit.p/hit.count;
                normal[i]=hit.n.sqrMagnitude<.00001f?Vector3.up:hit.n.normalized;
                weights[i]=hit.weights;chip[i]=hit.finish;
            }
            m.vertices=v;m.normals=normal;m.colors32=chip;m.boneWeights=weights;m.bindposes=bind.ToArray();
            m.SetTriangles(indices,0);m.RecalculateBounds();
            data.joints=bones.ConvertAll(t=>AnimationUtility.CalculateTransformPath(t,root)).ToArray();
            if(m.bounds.size.y>3||m.bounds.size.y<1.4f)throw new Exception("Unexpected dimensions "+m.bounds);
            EditorUtility.SetDirty(m);EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            return name+" "+sourceTriangles+" -> "+indices.Count/3+" triangles, "+n+" vertices, "+bones.Count+" joints. "+m.bounds;
        }
    }
    public static string Run(){
        var log=new StringBuilder();
        foreach(string name in new[]{"Rifle","Grenadier"}){
            var asset=Resources.Load<GameObject>("Forces/"+name);
            var instance=Object.Instantiate(asset);
            try{
                var kit=new Hull(instance.transform,name=="Grenadier");
                foreach(var item in instance.GetComponentsInChildren<Renderer>())kit.Merge(item);
                log.AppendLine(kit.Save(name));
            }finally{Object.DestroyImmediate(instance);}
        }
        return log.ToString();
    }
}
