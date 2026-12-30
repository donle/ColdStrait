using System.IO;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

namespace Strait.Editor
{
    // Keep the imported character intact. Only the two field variants receive the new equipment.
    public static class InfantryOutfit
    {
        const string Kit="Assets/Resources/Forces/InfantryKit.fjmesh";
        static AnimationClip Clip(string label) {
            var path="Assets/Art/Rifleman/Motion/HumanM@"+label+".fbx";
            var result=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!result || !result.humanMotion)throw new InvalidDataException(path);
            return result;
        }
        static void Equip(bool heavy) {
            string role=heavy?"Grenadier":"Rifle";
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Models/Rifleman.prefab");
            var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Kit);
            if(!source||!kit)throw new FileNotFoundException("Prepare coast infantry and the equipment mesh first.");
            var root=Object.Instantiate(source);
            try{
                root.name=role;
                var motion=root.GetComponent<RifleMotion>();
                var body=motion.body;
                motion.heavy=heavy;
                Transform Mount(string part,HumanBodyBones bone) {
                    var t=kit.transform.Find(part);
                    if(!t)throw new FileNotFoundException(Kit+"#"+part);
                    var clone=Object.Instantiate(t.gameObject);
                    clone.name=part;
                    var p=clone.transform;
                    p.SetPositionAndRotation(t.position,t.rotation);
                    p.SetParent(body.GetBoneTransform(bone),true);
                    return p;
                }
                Mount("LeftKnee",HumanBodyBones.LeftLowerLeg);
                Mount("RightKnee",HumanBodyBones.RightLowerLeg);
                Mount("Radio",HumanBodyBones.UpperChest);
                if(heavy){
                    foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                        if(r.name.EndsWith("Cap1"))Object.DestroyImmediate(r.gameObject);
                    Object.DestroyImmediate(motion.muzzle.parent.gameObject);
                    Mount("Helmet",HumanBodyBones.Head);
                    Mount("LeftPauldron",HumanBodyBones.LeftUpperArm);
                    Mount("RightPauldron",HumanBodyBones.RightUpperArm);
                    Mount("Cells",HumanBodyBones.UpperChest);
                    var tube=Mount("Launcher",HumanBodyBones.RightHand);
                    // The retargeted right wrist and grip in Bazooka_Aim01 were sampled in metres.
                    var wrist=Quaternion.Inverse(new Quaternion(-.4747f,-.5886f,-.4427f,.4819f));
                    tube.localRotation=wrist;
                    tube.localPosition=wrist*new Vector3(-.043f,.164f,.1f);
                    var end=new GameObject("Muzzle").transform;
                    end.SetParent(tube,false);
                    end.localPosition=kit.transform.Find("Muzzle").localPosition-kit.transform.Find("Launcher").localPosition;
                    motion.muzzle=end;
                    motion.aim=Clip("Bazooka_Aim01");
                    motion.recoil=Clip("Bazooka_Aim01_Shoot01");
                    motion.carry=Clip("WeaponHold_Bazooka01");
                }else Mount("Insignia",HumanBodyBones.Head);
                var path="Assets/Resources/Forces/"+role+".prefab";
                PrefabUtility.SaveAsPrefabAsset(root,path,out bool saved);
                if(!saved)throw new IOException(path);
            }finally{Object.DestroyImmediate(root);}
        }
        [MenuItem("Cold Strait/Fit field equipment")]
        public static void Bake(){
            Equip(false);Equip(true);
            AssetDatabase.SaveAssets();
        }
    }
}
