using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;
using R = UnityEngine.Random;

namespace Strait.Editor
{
    // Bakes the landscape into the editor so props can be moved without touching the simulation.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BasinBuilder
    {
        static Transform root;
        static void Prop(string asset,Vector2 at,float scale,float yaw=0,float y=0){
            var go=(GameObject)PrefabUtility.InstantiatePrefab(CoastImporter.Variant(asset,at),root);
            go.transform.localScale=Vector3.one*scale;
            go.transform.SetPositionAndRotation(at.Ground(y),Quaternion.Euler(0,yaw,0));
            if(go.name=="Cliff1")go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(1.33f,2.92f,1.33f));
            go.isStatic=true;
        }
        [MenuItem("Cold Strait/Refresh ground normals")]
        public static void GroundNormals() {
            const string path="Assets/Resources/Ground/BasinNormal.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.NormalMap;
            importer.sRGBTexture=false;importer.anisoLevel=6;importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Settings/Plateau.asset");
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/Soil.mat");
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            mat.SetFloat("_BumpScale",.31f);mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();
        }
        [MenuItem("Cold Strait/Create basin in an empty scene")]
        public static void Build(){
            if(GameObject.Find("Basin 09"))return;
            var old=R.state;R.InitState(117);
            root=new GameObject("Basin 09").transform;
            var plane=new GameObject("Coast",typeof(MeshRenderer),typeof(MeshFilter));
            plane.transform.SetParent(root);
            var mesh=new Mesh{name="Plateau"};
            // Overhang the playable bounds, keeping the water beyond the navigation grid.
            const int n=147;
            var v=new Vector3[n*n];var uv=new Vector2[v.Length];var idx=new int[6*(n-1)*(n-1)];
            int t=0;
            for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                int k=i+j*n;float x=i-73,z=j-73;
                v[k]=new Vector3(x,-.024f+Mathf.SmoothStep(0,1,Mathf.Max(0,Mathf.Abs(x)-48)*.25f)*Mathf.PerlinNoise(x*.1f,z*.1f)*5,z);
                uv[k]=new Vector2(x/128+.5f,z/128+.5f);
                if(i==n-1 || j==n-1)continue;
                idx[t++]=k;idx[t++]=k+n;idx[t++]=k+1;idx[t++]=k+1;idx[t++]=k+n;idx[t++]=k+1+n;
            }
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=idx;mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,"Assets/Settings/Plateau.asset");
            var mat=new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial);
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Ground/Basin.png");
            mat.SetFloat("_Smoothness",.088f);mat.mainTexture.wrapMode=TextureWrapMode.Clamp;
            AssetDatabase.CreateAsset(mat,"Assets/Settings/Soil.mat");
            GroundNormals();
            plane.GetComponent<MeshFilter>().sharedMesh=mesh;
            plane.GetComponent<MeshRenderer>().sharedMaterial=mat;
            foreach(var b in Grid.Bluffs) {
                var p=new Vector2(b.x,b.y);
                Prop("Shale",p,b.z*.96f,R.Range(0,360));
                for(int i=0;i<12;i++){
                    var a=R.insideUnitCircle*b.z;
                    if(i%3==0)Prop("Fir",p+a,R.Range(.65f,1.36f),i*36,.49f);
                    else Prop("Shale",p+a,R.Range(.34f,1.215f),i*59);
                }
            }
            foreach(var p in Skirmish.Fields){
                Prop("Ore",p,1.3f,33);
                for(int i=0;i<14;i++)Prop("Ore",p+R.insideUnitCircle*2.77f,R.Range(.34f,.792f),i*21);
            }
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<113;i++){
                    Vector2 p=new Vector2(R.Range(49.1f,59f)*s,R.Range(-35f,35f));
                    Prop(i%4==0?"Shale":"Fir",p,R.Range(.72f,2.3f),i*59,.875f);
                }
                for(int i=0;i<60;i++){
                    float x=R.Range(-50,50);
                    Prop("Shale",new Vector2(x,37.4f*s+1.6f*Mathf.Sin(.19f*x)),R.Range(.38f,1.26f),x*22);
                }
                for(int i=0;i<5;i++) {
                    Prop("Barricade",new Vector2(-29.2f+i*3.03f,-6.03f)*s,.89f,-8);
                    Prop("Barricade",new Vector2(-43.1f+i*3,-28.25f)*s,.87f,3);
                }
                for(int i=0;i<3;i++)
                    Prop("Supply",new Vector2(-44,-18-i*2.1f)*s,.75f,i*24);
                foreach(var cluster in new[]{new Vector2(-29,13),new Vector2(-5,-29),new Vector2(39,-28),new Vector2(-44,1),new Vector2(-12,22),new Vector2(-31,-30)}){
                    for(int i=0;i<13;i++){
                        Vector2 p=(cluster+R.insideUnitCircle*4)*s;
                        Prop(i%5==0?"Shale":"Fir",p,R.Range(.49f,1.1f),i*24);
                    }
                }
            }
            Prop("Beacon",Vector2.zero,1);
            R.state=old;
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            EditorSceneManager.SaveScene(root.gameObject.scene);AssetDatabase.SaveAssets();
        }
    }
}
