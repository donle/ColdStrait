using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Strait.Editor
{
    // Mesh parts share a 32-colour enamel atlas. Second army swaps the paint, not the geometry.
    public static class FoundryImporter
    {
        const string Root = "Assets/Resources/Models/";
        static T Persist<T>(T asset, string file) where T:Object {
            T old = AssetDatabase.LoadAssetAtPath<T>(Root+file);
            if (!old) { AssetDatabase.CreateAsset(asset,Root+file); return asset; }
            EditorUtility.CopySerialized(asset,old);
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(asset);
            return old;
        }
        static Material Paint(string label, bool enemy) {
            var chips=(string[])Palette.Enamel.Clone();
            if(enemy) {
                chips[6]="8D3126";chips[7]="D4422F";chips[8]="F27E4E";chips[12]="FFAA71";
                chips[2]="625950";chips[3]="988B78";chips[4]="DAC8A2";
            }
            var map=new Texture2D(32,16,TextureFormat.RGBA32,false) {name=label+" paint",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var glow=new Texture2D(32,16,TextureFormat.RGBA32,false) {name=label+" optics",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<32;i++) for(int j=0;j<16;j++) {
                var c=Palette.Hex(chips[i]);
                map.SetPixel(i,j,(c*(.58f+.032f*j)).Opacity(1));
                glow.SetPixel(i,j,i>=12 && i<=14 ? c : new Color(0,0,0));
            }
            map.Apply();glow.Apply();
            var mat=new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial){name=label, enableInstancing=true};
            mat.SetTexture("_BaseMap",Persist(map,label+"Paint.asset"));
            mat.SetTexture("_EmissionMap",Persist(glow,label+"Optics.asset"));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",new Color(1.7f,1.7f,1.7f));
            mat.SetFloat("_Metallic",.15f);mat.SetFloat("_Smoothness",.33f);
            return Persist(mat,label+".mat");
        }
        static Vector3 Point(BinaryReader input) => new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        [MenuItem("Cold Strait/Rebuild models from SourceArt")]
        public static void Bake() {
            Directory.CreateDirectory(Root);
            var blue=Paint("Fjord",false);
            Paint("Cinder",true);
            foreach(var file in Directory.GetFiles("SourceArt/Geometry","*.csmesh")) {
                string name=Path.GetFileNameWithoutExtension(file);
                var root=new GameObject(name);
                try {
                    using var input=new BinaryReader(File.OpenRead(file));
                    int partCount=input.ReadInt32();
                    for(int p=0;p<partCount;p++) {
                        var part=input.ReadString();
                        var origin=Point(input);
                        var count=input.ReadInt32();
                        var tris=input.ReadInt32();
                        var raw=new Vector3[count];
                        for(int i=0;i<count;i++)raw[i]=Point(input);
                        int len=tris*3;
                        var pos=new Vector3[len];var indexes=new int[len];var uv=new Vector2[len];
                        for(int t=0;t< len;t+=3){
                            for(int k=0;k<3;k++) pos[t+k]=raw[input.ReadInt32()];
                            int chip=input.ReadByte();
                            for(int k=0;k<3;k++) {
                                int ix=t+k;indexes[ix]=ix;
                                // Subtle contact darkening on lower faces.
                                float exposure=Mathf.Clamp01((pos[ix].y+origin.y)*.87f);
                                uv[ix]=new Vector2((chip+.5f)/32,(6.5f+exposure*7.4f)/16);
                            }
                        }
                        var obj=new GameObject(part,typeof(MeshFilter),typeof(MeshRenderer));
                        obj.transform.SetParent(part=="Barrel"?root.transform.Find("Turret"):root.transform,false);
                        obj.transform.position=origin;
                        var mesh=new Mesh {name=name+" "+part,vertices=pos,uv=uv,triangles=indexes};
                        mesh.RecalculateNormals();mesh.RecalculateBounds();
                        obj.GetComponent<MeshFilter>().sharedMesh=Persist(mesh,name+part+".asset");
                        obj.GetComponent<MeshRenderer>().sharedMaterial=blue;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,Root+name+".prefab");
                } finally {Object.DestroyImmediate(root);}
            }
            var unlit=Shader.Find("Universal Render Pipeline/Unlit");
            if(!unlit)throw new InvalidOperationException("URP Unlit missing");
            Persist(new Material(unlit){name="Signal"},"Signal.mat");
            AssetDatabase.SaveAssets();
        }
    }
}
