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
            asset.name=Path.GetFileNameWithoutExtension(file);
            T old = AssetDatabase.LoadAssetAtPath<T>(Root+file);
            if (!old) { AssetDatabase.CreateAsset(asset,Root+file); return asset; }
            // Refresh the graphics buffer of a mesh which is already referenced by a loaded prefab.
            if(old is Mesh dst && asset is Mesh src) {
                dst.Clear();dst.indexFormat=src.indexFormat;dst.vertices=src.vertices;dst.uv=src.uv;
                dst.normals=src.normals;dst.tangents=src.tangents;dst.triangles=src.triangles;
                dst.RecalculateBounds();dst.name=src.name;dst.UploadMeshData(false);
            } else EditorUtility.CopySerialized(asset,old);
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(asset);
            return old;
        }
        const int tile=160;
        static Texture2D Relief() {
            var map=new Texture2D(8*tile,4*tile,TextureFormat.RGBA32,true,true)
                {filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            var pixels=new Color32[map.width*map.height];
            var field=new float[tile*tile];
            var rng=new System.Random(714);
            for(int chip=0;chip<32;chip++) {
                bool plated=chip>=1 && chip<=9;
                bool glass=chip>=12 && chip<=14;
                for(int y=0;y<tile;y++)for(int x=0;x<tile;x++){
                    float h=(float)rng.NextDouble()*(plated?.16f:.29f);
                    if(plated){
                        int ix=x%32,iy=y%21;
                        if(ix==0||iy==0)h-=.64f;
                        if(ix==1||iy==1)h+=.09f;
                        if((ix-4)*(ix-4)+(iy-4)*(iy-4)<=2)h+=.51f;
                    } else if(chip==26 || chip==27)h+=.45f*Mathf.Cos(y*.96f);
                    field[y*tile+x]=glass?0:h;
                }
                for(int y=0;y<tile;y++)for(int x=0;x<tile;x++) {
                    int k=y*tile+x;
                    var n=Vector3.forward;
                    if(x>0 && y>0 && x<tile-1 && y<tile-1)
                        n=new Vector3(field[k-1]-field[k+1],field[k-tile]-field[k+tile],1.48f).normalized;
                    pixels[(y+chip/8*tile)*map.width+x+chip%8*tile]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
                }
            }
            map.SetPixels32(pixels);map.Apply();
            return Persist(map,"EnamelNormal.asset");
        }
        static Texture2D Patina(bool normal) {
            string file="Assets/Art/Enamel/Patina"+(normal?"Normal":"")+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);
            imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            imp.sRGBTexture=false;imp.wrapMode=TextureWrapMode.Repeat;
            imp.anisoLevel=8;imp.textureCompression=TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }
        static Texture2D Alloy() {
            var tex=new Texture2D(8,4,TextureFormat.RGBA32,false,true) {filterMode=FilterMode.Point};
            for(int k=0;k<32;k++){
                bool iron=k==1||k==3||k==26||k==28||k==29;
                bool paint=k<=11;
                float metal=iron?.54f:paint?.245f:.048f;
                float gloss=iron?.53f:paint?.386f:k>=12&&k<=14?.82f:.173f;
                tex.SetPixel(k%8,k/8,new Color(metal,0,0,gloss));
            }
            tex.Apply();
            return Persist(tex,"Alloys.asset");
        }
        static Material Paint(string label, bool enemy,Texture2D normals,Texture2D alloy,Texture2D detail,Texture2D fine) {
            var chips=(string[])Palette.Enamel.Clone();
            if(enemy) {
                chips[6]="76392D";chips[7]="BB4233";chips[8]="DB795A";chips[12]="FFAA71";
                chips[2]="726660";chips[3]="97897C";chips[4]="D4C3AB";
            }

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
                    float grit=.84f+.18f*Mathf.PerlinNoise(x*.085f+i*17,y*.087f)+(float)rng.NextDouble()*.13f;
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
            mat.color=new Color(.844f,.86f,.89f);
            mat.SetTexture("_BaseMap",Persist(map,label+"Paint.asset"));
            mat.SetTexture("_EmissionMap",Persist(glow,label+"Optics.asset"));
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_BumpMap",normals);mat.SetFloat("_BumpScale",.48f);mat.EnableKeyword("_NORMALMAP");
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmission;
            mat.SetColor("_EmissionColor",new Color(.89f,.89f,.89f));
            mat.SetTexture("_MetallicGlossMap",alloy);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_DetailAlbedoMap",detail);mat.SetTexture("_DetailNormalMap",fine);
            mat.SetTextureScale("_DetailAlbedoMap",new Vector2(26.88f,14.96f));
            mat.SetFloat("_DetailAlbedoMapScale",1.15f);mat.SetFloat("_DetailNormalMapScale",.882f);
            mat.EnableKeyword("_DETAIL_SCALED");
            mat.SetFloat("_Metallic",.23f);mat.SetFloat("_Smoothness",.98f);
            return Persist(mat,label+".mat");
        }
        static Vector3 Point(BinaryReader input) => new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
        [MenuItem("Cold Strait/Rebuild models from SourceArt")]
        public static void Bake() {
            Directory.CreateDirectory(Root);
            var normals=Relief();var metals=Alloy();var patina=Patina(false);var fine=Patina(true);
            var blue=Paint("Fjord",false,normals,metals,patina,fine);
            Paint("Cinder",true,normals,metals,patina,fine);
            foreach(var file in Directory.GetFiles("SourceArt/Geometry","*.csmesh")) {
                string name=Path.GetFileNameWithoutExtension(file);
                var root=new GameObject(name);
                try {
                    using var input=new BinaryReader(File.OpenRead(file));
                    int header=input.ReadInt32();
                    if(header>=0)throw new InvalidDataException("Re-export "+name+" with corner normals.");
                    int partCount=-header;
                    var joints=new Dictionary<string,Transform>();
                    for(int p=0;p<partCount;p++) {
                        var part=input.ReadString();
                        var origin=Point(input);
                        var count=input.ReadInt32();
                        var tris=input.ReadInt32();
                        var raw=new Vector3[count];
                        for(int i=0;i<count;i++)raw[i]=Point(input);
                        int len=tris*3;
                        var pos=new Vector3[len];var indexes=new int[len];var uv=new Vector2[len];
                        var src=new int[len];var faces=new Vector3[len];
                        for(int t=0;t< len;t+=3){
                            for(int k=0;k<3;k++) src[t+k]=input.ReadInt32();
                            int chip=input.ReadByte();
                            // Blender Z up -> Unity Y up is a reflection. Restore outward winding.
                            (src[t+1],src[t+2])=(src[t+2],src[t+1]);
                            for(int j=0;j<3;j++)pos[t+j]=raw[src[t+j]];
                            Vector3 n=Vector3.Cross(pos[t+1]-pos[t],pos[t+2]-pos[t]);
                            // Blender split normals preserve the contours across UV / material seams.
                            for(int j=0;j<3;j++){
                                var normal=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())/32767f;
                                faces[t+(j==0?0:3-j)]=normal.sqrMagnitude>.2f?normal.normalized:n.normalized;
                            }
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
                        joints.Add(part,obj.transform);
                        obj.transform.SetParent(root.transform,false);obj.transform.position=origin;
                        var mesh=new Mesh {name=name+" "+part,indexFormat=len>65535?IndexFormat.UInt32:IndexFormat.UInt16,
                            vertices=pos,uv=uv,normals=faces,triangles=indexes};
                        mesh.RecalculateTangents();mesh.RecalculateBounds();
                        obj.GetComponent<MeshFilter>().sharedMesh=Persist(mesh,name+part+".asset");
                        obj.GetComponent<MeshRenderer>().sharedMaterial=blue;
                    }
                    foreach(var joint in joints) {
                        if(joint.Key=="Barrel")joint.Value.SetParent(joints["Turret"],true);
                        if(joint.Key.EndsWith("Calf"))joint.Value.SetParent(joints[joint.Key[..^4]],true);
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
