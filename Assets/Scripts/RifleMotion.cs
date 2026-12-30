using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Strait
{
    public enum RiflePreview { Ready, Walk, Fire, Original }

    // Only the presentation owns the animation clock. Orders and hits remain in Skirmish.
    public sealed class RifleMotion : MonoBehaviour
    {
        public Animator body;
        public AnimationClip idle, walk, run, carry, aim, recoil;
        public AvatarMask arms;
        public Transform muzzle;
        public bool heavy;

        PlayableGraph graph;
        AnimationMixerPlayable basePose;
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable shot;
        float stride, raise, recovery, lastCooldown, demoTime;
        const float Recovery = .37f;
        bool ready;
        Transform leftArm, leftElbow, leftWrist, rightArm, rightElbow, rightWrist, neck,leftGrip;

        void OnEnable(){
            body.applyRootMotion=false;
            leftArm=body.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftElbow=body.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftWrist=body.GetBoneTransform(HumanBodyBones.LeftHand);
            rightArm=body.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightElbow=body.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightWrist=body.GetBoneTransform(HumanBodyBones.RightHand);
            neck=body.GetBoneTransform(HumanBodyBones.Neck);
            leftGrip=body.GetBoneTransform(HumanBodyBones.LeftMiddleIntermediate);
            stride=raise=recovery=demoTime=0;
            graph=PlayableGraph.Create("Coast infantry");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            basePose=AnimationMixerPlayable.Create(graph,5);
            layers=AnimationLayerMixerPlayable.Create(graph,2);
            var output=AnimationPlayableOutput.Create(graph,"Rifleman",body);
            output.SetSourcePlayable(layers);
            layers.ConnectInput(0,basePose,0,1);
            layers.ConnectInput(1,AnimationClipPlayable.Create(graph,carry),0,1);
            layers.SetLayerMaskFromAvatarMask(1,arms);
            var clips=new[]{idle,walk,run,aim,recoil};
            for(int i=0;i<clips.Length;i++){
                var p=AnimationClipPlayable.Create(graph,clips[i]);
                p.SetApplyFootIK(false);
                if(i==4){shot=p;shot.SetSpeed(recoil.length/Recovery);}
                basePose.ConnectInput(i,p,0,i==0?1:0);
            }
            graph.Play();
            graph.Evaluate(0);
            ready=false;
        }
        void OnDisable(){if(graph.IsValid())graph.Destroy();}

        public void Team(int side){
            var paint=new MaterialPropertyBlock();
            foreach(var r in body.GetComponentsInChildren<SkinnedMeshRenderer>()){
                var id=r.name;
                bool red=side==1;
                Color tint;
                if(id.EndsWith("Cap1"))tint=red?new Color(2.18f,.58f,.48f):new Color(.55f,1.32f,1.5f);
                else if(id.EndsWith("Shirt3"))tint=heavy?new Color(.59f,.66f,.77f):new Color(1.12f,1.08f,.81f);
                else if(id.EndsWith("Pants2"))tint=heavy?new Color(.56f,.59f,.65f):new Color(1.08f,.99f,.79f);
                else if(id.Contains("Backpack"))tint=heavy?new Color(1.24f,1.28f,.97f):new Color(1.32f,1.34f,1.14f);
                else continue;
                paint.SetColor("_BaseColor",tint);
                r.SetPropertyBlock(paint);
            }
            var finish=Resources.Load<Material>("Forces/"+(side==0?"Fjord":"Cinder"));
            if(finish)foreach(var r in body.GetComponentsInChildren<MeshRenderer>()){
                if(r.sharedMaterial&&r.sharedMaterial.shader==finish.shader)r.sharedMaterial=finish;
            }
        }

        // Retarget the hip-level animation to the stock of this particular rifle.
        // Keep the wrist rotation and the clip's original recoil displacement.
        static void Reach(Transform arm,Transform elbow,Transform wrist,Vector3 offset,Vector3 pole){
            var target=wrist.position+offset;
            var wristRotation=wrist.rotation;
            var to=target-arm.position;
            float upper=Vector3.Distance(elbow.position,arm.position);
            float lower=Vector3.Distance(wrist.position,elbow.position);
            float span=Mathf.Clamp(to.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.001f);
            float along=(upper*upper-lower*lower+span*span)/(2*span);
            var bend=Vector3.ProjectOnPlane(pole,to).normalized;
            var joint=to.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,joint)*arm.rotation;
            elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,target-elbow.position)*elbow.rotation;
            wrist.rotation=wristRotation;
        }
        void Shoulder(){
            var axes=transform.rotation;
            var shift=axes*new Vector3(-.064f,.287f,-.061f)*raise;
            var down=axes*Vector3.down;
            var outwards=axes*Vector3.right;
            var rightPole=Vector3.Lerp(rightElbow.position-rightArm.position,down+.55f*outwards,raise);
            Reach(rightArm,rightElbow,rightWrist,shift,rightPole);
            neck.rotation=axes*Quaternion.Euler(6*raise,0,-13*raise)*Quaternion.Inverse(axes)*neck.rotation;
        }

        public bool Step(Troop u,float dt,RiflePreview? preview){
            bool display=preview.HasValue;
            bool firing=preview==RiflePreview.Fire;
            bool kick=!display && u.cooldown>0 && (ready?u.cooldown>lastCooldown:u.cooldown>u.spec.cooldown-.09f);
            lastCooldown=u.cooldown;
            if(firing){
                demoTime+=dt;
                float interval=heavy?1.79f:.57f;
                if(demoTime>=interval){demoTime-=interval;kick=true;}
            }else demoTime=0;
            if(kick){
                shot.SetTime(0);
                recovery=Recovery;
            }
            float speed=display?(preview==RiflePreview.Walk?1.75f:0):u.spec.speed*u.motion;
            float desiredRaise=firing||(!display && (u.engaged || recovery>0))?1:0;
            raise=kick||!ready?desiredRaise:Mathf.MoveTowards(raise,desiredRaise,dt*7);
            stride=Mathf.MoveTowards(stride,speed,dt*26);
            float moving=Mathf.Clamp01(stride/1.75f);
            float sprint=Mathf.InverseLerp(1.95f,3.85f,stride);
            float burst=Mathf.Min(1,recovery/.075f)*raise;
            basePose.SetInputWeight(0,(1-raise)*(1-moving));
            basePose.SetInputWeight(1,(1-raise)*moving*(1-sprint));
            basePose.SetInputWeight(2,(1-raise)*moving*sprint);
            basePose.SetInputWeight(3,raise-burst);
            basePose.SetInputWeight(4,burst);
            layers.SetInputWeight(1,1-raise);
            graph.Evaluate(dt);
            if(heavy){
                if(raise>0){
                    Reach(rightArm,rightElbow,rightWrist,transform.right*.052f*raise,transform.right-transform.up);
                    neck.rotation=transform.rotation*Quaternion.Euler(-2*raise,0,6*raise)*Quaternion.Inverse(transform.rotation)*neck.rotation;
                }
            }else if(raise>0)Shoulder();
            // The left hand follows the actual foregrip during the carry, aim and kick transitions.
            // The two weapons use different local axes and scales.
            var grip=heavy?new Vector3(.025f,-.151f,.278f):new Vector3(.147f,.031f,-.016f);
            var socket=muzzle.parent.TransformPoint(grip);
            var delta=Vector3.ClampMagnitude(socket-leftGrip.position,heavy?.198f:.43f);
            var pole=Vector3.Lerp(leftElbow.position-leftArm.position,-transform.right*(heavy?.65f:.42f)-transform.up,heavy?.74f:raise);
            Reach(leftArm,leftElbow,leftWrist,delta,pole);
            recovery=Mathf.Max(0,recovery-dt);
            ready=true;
            return kick;
        }
    }
}
