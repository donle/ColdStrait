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
            const int tile=160;
            var map=new Texture2D(8*tile,4*tile,TextureFormat.RGBA32,true) {name=label+" paint",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            var glow=new Texture2D(8,4,TextureFormat.RGBA32,false) {name=label+" optics",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[map.width*map.height];
            var rng=new System.Random(208);
            for(int i=0;i<32;i++) {
                var c=Palette.Hex(chips[i]);
                int bx=i%8*tile,by=i/8*tile;
                bool enamel=i>=1&&i<=9;
                glow.SetPixel(i%8,i/8,i>=12 && i<=14 ? c : new Color(0,0,0));
                for(int y=0;y<tile;y++)for(int x=0;x<tile;x++){
                    float grit=.82f+.21f*Mathf.PerlinNoise(x*.085f+i*17,y*.087f)+(float)rng.NextDouble()*.13f;
                    if(enamel && (y%21==0 || x%32==0))grit*=.91f;
                    if(enamel && (y%21==1 || x%32==1))grit*=1.065f;
                    pixels[(by+y)*map.width+bx+x]=(c*grit).Opacity(1);
                }
                if(enamel)for(int scratch=0;scratch<125;scratch++){
                    int px=bx+rng.Next(4,tile-6), py=by+rng.Next(4,tile-5);
                    for(int k=0;k<rng.Next(1,6);k++) {
                        int idx=(py+k/3)*map.width+px+k;
                        pixels[idx]=Color.Lerp(pixels[idx],scratch%2==0?Palette.Dark:Palette.Silver,.45f);
                    }
                }
            }
            map.SetPixels32(pixels);map.Apply();glow.Apply();
            var mat=new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial){name=label, enableInstancing=true};
            mat.color=new Color(.785f,.813f,.84f);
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
                            // Blender Z up -> Unity Y up is a reflection. Restore outward winding.
                            (pos[t+1],pos[t+2])=(pos[t+2],pos[t+1]);
                            Vector3 n=Vector3.Cross(pos[t+1]-pos[t],pos[t+2]-pos[t]);
                            n=new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z));
                            for(int k=0;k<3;k++){
                                int ix=t+k;indexes[ix]=ix;var v=pos[ix]+origin;
                                // Box-projected chip wear without seams across coplanar triangles.
                                float x=n.x>Mathf.Max(n.y,n.z)?v.z:v.x;
                                float y=n.y>Mathf.Max(n.x,n.z)?v.z:v.y-2;
                                uv[ix]=new Vector2((chip%8+.5f+x*.108f)/8,(chip/8+.5f+y*.097f)/4);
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
