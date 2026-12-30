using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Strait.Editor
{
    // FJ02 is emitted by SourceArt/Drydock/bake.py. Coordinates, normals and winding
    // are already in Unity space. Both levels share the same moving pivots.
    [ScriptedImporter(2, "fjmesh")]
    public sealed class ForceImporter : ScriptedImporter
    {
        const string Surface="Assets/Resources/Forces/Fjord.mat";
        static Vector3 Vector(BinaryReader b)=>new(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        static Transform Child(Transform parent,string name,Vector3 origin) {
            var node=new GameObject(name).transform;
            node.SetParent(parent,false);
            node.position=origin;
            return node;
        }
        static Mesh ReadMesh(BinaryReader b, string id) {
            int vertices=b.ReadInt32(), indices=b.ReadInt32();
            if(vertices<=0||vertices>1500000||indices<=0||indices%3!=0||indices>6000000)
                throw new InvalidDataException("Invalid mesh size in "+id);
            bool moving=b.ReadBoolean();
            var positions=new Vector3[vertices];
            var normals=new Vector3[vertices];
            var colours=new Color32[vertices];
            var motion=moving?new Vector3[vertices]:null;
            var tris=new int[indices];
            for(int j=0;j<vertices;j++) {
                positions[j]=Vector(b);
                normals[j]=new Vector3(b.ReadInt16(),b.ReadInt16(),b.ReadInt16())/32767f;
                colours[j]=new Color32(b.ReadByte(),b.ReadByte(),b.ReadByte(),255);
                if(moving)motion[j]=Vector(b);
            }
            for(int j=0;j<indices;j++) {
                int v=vertices>65535?b.ReadInt32():b.ReadUInt16();
                if((uint)v>=vertices)throw new InvalidDataException("Index outside "+id);
                tris[j]=v;
            }
            var mesh=new Mesh{name=id,indexFormat=vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=positions;
            mesh.normals=normals;
            mesh.colors32=colours;
            if(moving)mesh.SetUVs(2,motion);
            mesh.SetTriangles(tris,0,true);
            if(moving){
                var bounds=mesh.bounds;
                for(int j=0;j<vertices;j++)bounds.Encapsulate(positions[j]+motion[j]);
                mesh.bounds=bounds;
            }
            return mesh;
        }
        public override void OnImportAsset(AssetImportContext ctx) {
            using var fs=File.OpenRead(ctx.assetPath);
            using var b=new BinaryReader(new DeflateStream(fs,CompressionMode.Decompress));
            if(b.ReadUInt32()!=0x32304a46)throw new InvalidDataException("Expected FJ02");
            ctx.DependsOnSourceAsset(Surface);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Surface);
            if(!material)throw new InvalidDataException("Run Prepare shipyard finishes first.");
            var name=Path.GetFileNameWithoutExtension(ctx.assetPath);
            var root=new GameObject(name);
            ctx.AddObjectToAsset("model",root);
            var handles=new Dictionary<string,Transform>();
            int markers=b.ReadByte();
            for(int i=0;i<markers;i++)Child(root.transform,b.ReadString(),Vector(b));
            var levels=new Renderer[2][];
            for(int lod=0;lod<2;lod++) {
                int n=b.ReadUInt16();
                levels[lod]=new Renderer[n];
                for(int i=0;i<n;i++) {
                    string key=b.ReadString();
                    var pivot=Vector(b);
                    if(!handles.TryGetValue(key,out var t)) {
                        int slash=key.LastIndexOf('/');
                        var parent=slash<0?root.transform:handles[key.Substring(0,slash)];
                        handles.Add(key,t=Child(parent,key.Substring(slash+1),pivot));
                    }
                    if(lod>0)t=Child(t,"Distant",pivot);
                    var mesh=ReadMesh(b,name+" "+key+" L"+lod);
                    ctx.AddObjectToAsset(key+"."+lod,mesh);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=t.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=material;
                    renderer.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                    levels[lod][i]=renderer;
                }
            }
            if(levels[1].Length>0) {
                var group=root.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.32f,levels[0]),new LOD(0,levels[1])});
                group.RecalculateBounds();
                // Desktop uses a bias of 2, mobile 1. No final culling LOD.
                // Ship silhouettes expose the railings, masts and pier gantries
                // much earlier than tracked vehicles. Preserve them at tactical zoom.
                bool marine=Enum.TryParse<Kind>(name,out var kind)&&kind.Marine();
                float span=marine?(kind.Offshore()?27:22):10;
                group.SetLODs(new[]{new LOD(Mathf.Clamp(group.size/span,marine?.088f:.146f,.88f),levels[0]),new LOD(0,levels[1])});
            }
            ctx.SetMainObject(root);
        }
    }

    public static class Shipyard
    {
        const string Source="Assets/Art/Drydock/";
        const string Dest="Assets/Resources/Forces/";
        [Serializable] class Chip {
            public string name="",colour="",enemy="";
            public float rough=0,metal=0,emit=0;
        }
        [Serializable] class Library {public Chip[] chips=null;}
        static void Surface(string name,Chip[] chips,bool enemy,Shader shader){
            string path=Source+name+".asset";
            var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!map){
                map=new Texture2D(64,2,TextureFormat.RGBAHalf,false,true){
                    name=name+" paint",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                AssetDatabase.CreateAsset(map,path);
            }
            for(int i=0;i<chips.Length;i++){
                var c=chips[i];
                if(!ColorUtility.TryParseHtmlString("#"+(enemy?c.enemy:c.colour),out var rgb))
                    throw new FormatException(c.name);
                map.SetPixel(i,0,rgb.linear);
                map.SetPixel(i,1,new Color(c.rough,c.metal,c.emit,1));
            }
            map.Apply(false);
            EditorUtility.SetDirty(map);
            var paint=AssetDatabase.LoadAssetAtPath<Material>(Dest+name+".mat");
            if(!paint) {
                paint=new Material(shader);
                AssetDatabase.CreateAsset(paint,Dest+name+".mat");
            }
            paint.shader=shader;
            paint.SetTexture("_Enamel",map);
            paint.SetTexture("_Patina",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Enamel/Patina.png"));
            paint.SetTexture("_PatinaNormal",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Enamel/PatinaNormal.png"));
            paint.SetColor("_BaseColor",Color.white);
            paint.enableInstancing=true;
            EditorUtility.SetDirty(paint);
        }
        [MenuItem("Cold Strait/Prepare shipyard finishes")]
        public static void Bake(){
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Source+"Shipyard.shader");
            if(!shader)throw new FileNotFoundException("Shipyard.shader");
            var library=JsonUtility.FromJson<Library>(File.ReadAllText("SourceArt/Drydock/enamel.json"));
            Surface("Fjord",library.chips,false,shader);
            Surface("Cinder",library.chips,true,shader);
            AssetDatabase.SaveAssets();
        }
    }
}
