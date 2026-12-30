using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Strait.Editor
{
    // The Asset Store sources stay separate from the prefab and its URP materials.
    public static class RifleImporter
    {
        const string Root="Assets/Art/Rifleman/";
        const string PathOut=Root+"Field/";
        const string Prefab="Assets/Resources/Models/Rifleman.prefab";

        static T Load<T>(string relative) where T:Object {
            var asset=AssetDatabase.LoadAssetAtPath<T>(Root+relative);
            return asset?asset:throw new FileNotFoundException(relative);
        }
        static AnimationClip Clip(string name){
            var clip=Load<AnimationClip>("Motion/HumanM@"+name+".fbx");
            if(!clip.humanMotion)throw new InvalidOperationException(name+" needs a Humanoid Avatar");
            return clip;
        }

        static Color32[] Pixels(Texture map){
            if(!map)return null;
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try{
                t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(map)));
                return t.GetPixels32();
            }finally{Object.DestroyImmediate(t);}
        }

        // URP Lit reads metal in R, AO in G, and smoothness in A.
        static Texture Packed(Material source){
            string path=PathOut+source.name+"_mask.png";
            var rough=Pixels(source.GetTexture("_SpecGlossMap"));
            if(rough==null)return null;
            var metal=Pixels(AssetDatabase.LoadAssetAtPath<Texture2D>(
                AssetDatabase.GetAssetPath(source.GetTexture("_SpecGlossMap")).Replace("_rough.png","_metalness.png")));
            var ao=Pixels(source.GetTexture("_OcclusionMap"));
            int side=Mathf.RoundToInt(Mathf.Sqrt(rough.Length));
            for(int i=0;i<rough.Length;i++)
                rough[i]=new Color32(metal==null?(byte)0:metal[i].r,ao[i].g,0,(byte)(255-rough[i].r));
            var tex=new Texture2D(side,side,TextureFormat.RGBA32,false,true);
            try{tex.SetPixels32(rough);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
            finally{Object.DestroyImmediate(tex);}
            AssetDatabase.ImportAsset(path);
            var settings=(TextureImporter)AssetImporter.GetAtPath(path);
            settings.sRGBTexture=false;
            settings.maxTextureSize=1024;
            settings.alphaSource=TextureImporterAlphaSource.FromInput;
            settings.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Surface(Material original){
            if(original.name.StartsWith("Cap1"))original=Load<Material>("Kit/Cap1_Skin1.mat");
            string path=PathOut+original.name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.SetTexture("_BaseMap",original.GetTexture("_MainTex"));
            mat.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
            mat.SetFloat("_BumpScale",original.name=="Head1"?.78f:1);
            mat.EnableKeyword("_NORMALMAP");
            var mask=Packed(original);
            if(mask){
                mat.SetTexture("_MetallicGlossMap",mask);
                mat.SetTexture("_OcclusionMap",mask);
                mat.SetFloat("_OcclusionStrength",.73f);
                mat.SetFloat("_Smoothness",.77f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.EnableKeyword("_OCCLUSIONMAP");
            }else{
                mat.SetFloat("_Metallic",0);
                mat.SetFloat("_Smoothness",.82f);
            }
            bool gear=original.name.StartsWith("Vest")||original.name.StartsWith("Backpack")||original.name.StartsWith("Pouches");
            mat.color=gear?new Color(1.4f,1.49f,1.5f):Color.white;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static AvatarMask Arms(){
            string path=PathOut+"Arms.mask";
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if(!mask){
                mask=new AvatarMask();
                for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++){
                    var p=(AvatarMaskBodyPart)i;
                    mask.SetHumanoidBodyPartActive(p,p is AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm
                        or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers);
                }
                AssetDatabase.CreateAsset(mask,path);
            }
            return mask;
        }

        static Transform AttachRifle(Animator body){
            var gun=Object.Instantiate(Load<GameObject>("Weapon/Rifle_HK416.prefab"));
            gun.name="HK416";
            var oldAnimator=gun.GetComponent<Animator>();
            if(oldAnimator)Object.DestroyImmediate(oldAnimator);
            string path=PathOut+"Parkerized.mat";
            var finish=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!finish){
                finish=new Material(gun.GetComponentInChildren<MeshRenderer>().sharedMaterial);
                AssetDatabase.CreateAsset(finish,path);
            }
            finish.SetFloat("_Smoothness",.46f);
            finish.SetFloat("_BumpScale",.85f);
            EditorUtility.SetDirty(finish);
            foreach(var piece in gun.GetComponentsInChildren<MeshRenderer>())piece.sharedMaterial=finish;
            var hand=body.GetBoneTransform(HumanBodyBones.RightHand);
            var t=gun.transform;
            t.SetParent(hand,false);
            // Calibrated from the retargeted aim pose. The barrel points along local +X.
            var grip=Quaternion.Inverse(new Quaternion(-.4805f,-.5776f,-.4355f,.4958f));
            t.localPosition=grip*new Vector3(-.049f,.043f,.095f);
            t.localRotation=grip*Quaternion.Euler(0,-90,0);
            t.localScale=Vector3.one*1.97f;
            var end=new GameObject("Muzzle").transform;
            end.SetParent(t,false);end.localPosition=new Vector3(.30f,.0365f,0);
            return end;
        }

        [MenuItem("Cold Strait/Prepare coast infantry")]
        public static void Bake(){
            if(!AssetDatabase.IsValidFolder(Root+"Field"))AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Field");
            var root=new GameObject("Rifleman");
            try{
                var instance=Object.Instantiate(Load<GameObject>("Kit/Survivalist (4).prefab"),root.transform);
                instance.name="Infantry";
                foreach(var child in instance.GetComponentsInChildren<Transform>(true))
                    if(child && !child.gameObject.activeSelf)Object.DestroyImmediate(child.gameObject);
                var body=instance.GetComponent<Animator>();
                if(!body.isHuman || !body.avatar.isValid)throw new InvalidOperationException("Missing humanoid rig");
                body.applyRootMotion=false;
                body.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    var slots=r.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)slots[i]=Surface(slots[i]);
                    r.sharedMaterials=slots;
                }
                var motion=root.AddComponent<RifleMotion>();
                motion.body=body;motion.arms=Arms();
                motion.idle=Clip("Idle01");motion.walk=Clip("Walk01_Forward");motion.run=Clip("Run01_Forward");
                motion.aim=Clip("AssaultRifle_Aim01");motion.recoil=Clip("AssaultRifle_Aim01_Shoot01");
                motion.carry=Clip("WeaponHold_AssaultRifle01");
                motion.muzzle=AttachRifle(body);
                PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool saved);
                if(!saved)throw new IOException(Prefab);
                AssetDatabase.SaveAssets();
            }finally{Object.DestroyImmediate(root);}
        }
    }
}
