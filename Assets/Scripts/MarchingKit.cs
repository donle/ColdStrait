using UnityEngine;

namespace Strait
{
    // Generated from the full equipment and the same rig by AgentScripts/MarchingKits.cs.
    // One skinned silhouette is used for a 30–80 pixel soldier at tactical zoom.
    public sealed class MarchingKit : ScriptableObject
    {
        public Mesh body;
        public string[] joints;

        public SkinnedMeshRenderer Attach(Transform root,Material enamel){
            var bones=new Transform[joints.Length];
            for(int i=0;i<joints.Length;i++){
                bones[i]=string.IsNullOrEmpty(joints[i])?root:root.Find(joints[i]);
                if(!bones[i])return null;
            }
            var instance=new GameObject("Marching silhouette").transform;
            instance.SetParent(root,false);
            var view=instance.gameObject.AddComponent<SkinnedMeshRenderer>();
            view.quality=SkinQuality.Bone2;
            view.bones=bones;view.rootBone=root;
            view.localBounds=new Bounds(new Vector3(0,1,.18f),new Vector3(3,2.8f,3.3f));
            view.sharedMaterial=enamel;view.sharedMesh=body;
            view.skinnedMotionVectors=false;
            view.enabled=false;
            return view;
        }
    }
}
