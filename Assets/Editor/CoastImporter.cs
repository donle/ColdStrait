using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Strait.Editor
{
    // Poly Haven CC0 models. The FBX files already have metre units and grounded pivots.
    public static class CoastImporter
    {
        const string Root="Assets/Art/Coast/";
        static Material Surface(string slug) {
            string file=Root+slug+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!mat){
                mat=new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial);
                AssetDatabase.CreateAsset(mat,file);
            }
            string normal=Root+slug+"_nor_gl_1k.jpg";
            var imp=(TextureImporter)AssetImporter.GetAtPath(normal);
            if(imp.textureType!=TextureImporterType.NormalMap) {
                imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;
                imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();
            }
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+slug+"_diff_1k.jpg"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            if(!mat.GetTexture("_BaseMap") || !mat.GetTexture("_BumpMap"))throw new Exception("Texture missing "+slug);
            bool leaf=slug.EndsWith("twig");
            mat.color=leaf?new Color(.93f,1.19f,1.11f):new Color(.87f,.91f,.95f);
            mat.SetFloat("_BumpScale",leaf?.51f:.87f);
            mat.SetFloat("_Smoothness",leaf?.21f:.18f);mat.SetFloat("_Metallic",0);
            mat.SetFloat("_Cull",leaf?0:2);
            mat.enableInstancing=true;mat.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(mat);
            return mat;
        }
        [MenuItem("Cold Strait/Refresh coast prefabs")]
        public static void Bake(){
            foreach(string file in Directory.GetFiles(Root,"*.fbx")){
                var raw=AssetDatabase.LoadAssetAtPath<GameObject>(file);
                var r=raw.GetComponentInChildren<MeshRenderer>();
                var obj=new GameObject(raw.name,typeof(MeshRenderer),typeof(MeshFilter));
                try {
                    var materials=r.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)materials[i]=Surface(materials[i].name);
                    obj.GetComponent<MeshRenderer>().sharedMaterials=materials;
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                    if(mesh.bounds.size.magnitude>10 || mesh.bounds.size.magnitude<1 || mesh.subMeshCount!=materials.Length)
                        throw new Exception(raw.name+" unexpected size or submesh count "+mesh.bounds.size);
                    PrefabUtility.SaveAsPrefabAsset(obj,Root+raw.name+".prefab");
                } finally {Object.DestroyImmediate(obj);}
            }
            AssetDatabase.SaveAssets();
        }

        public static GameObject Variant(string original,Vector2 p) {
            int variant=Mathf.Abs(Mathf.RoundToInt(p.x*391f+p.y*79f));
            string art=original switch {
                "Fir"=>"Pine"+(1+variant%3),
                "Shale" when Mathf.Abs(p.y)>34 && variant%3!=0=>"Cliff1",
                "Shale"=>"Moss"+(1+variant%6),
                "Supply"=>"Crate1",
                _=>null
            };
            return AssetDatabase.LoadAssetAtPath<GameObject>(art==null?"Assets/Resources/Models/"+original+".prefab":Root+art+".prefab");
        }
        [MenuItem("Cold Strait/Replace prototype scenery")]
        public static int Replace(){
            var root=GameObject.Find("Basin 09").transform;
            int count=0;
            for(int i=root.childCount-1;i>=0;i--){
                var old=root.GetChild(i);
                if(old.name!="Fir" && old.name!="Shale" && old.name!="Supply")continue;
                var p=old.position;
                var asset=Variant(old.name,new Vector2(p.x,p.z));
                var t=((GameObject)PrefabUtility.InstantiatePrefab(asset,root)).transform;
                t.SetPositionAndRotation(p,old.rotation);t.localScale=old.localScale;
                if(t.name=="Cliff1")t.localScale=Vector3.Scale(t.localScale,new Vector3(1.33f,2.92f,1.33f));
                t.gameObject.isStatic=true;
                Undo.RegisterCreatedObjectUndo(t.gameObject,"Import coastal scenery");
                Undo.DestroyObjectImmediate(old.gameObject);
                count++;
            }
            return count;
        }
    }
}
