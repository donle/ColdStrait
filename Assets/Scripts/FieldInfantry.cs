using UnityEngine;

namespace Strait
{
    // The articulated figures in Models/ share their stride and weapon socket
    // with the distant poses baked by ConvoyBake.Portable. No Animator required.
    public sealed class FieldInfantry
    {
        public const float Cycle=2*Mathf.PI/4.16f;
        readonly Transform hipL,hipR,kneeL,kneeR,torso;
        readonly Vector3 socket;
        readonly float interval;
        float clock,demonstration;
        public Vector3 Muzzle=>torso.TransformPoint(socket);
        public Vector3 Direction=>torso.forward;

        public FieldInfantry(Transform root,Kind kind){
            hipL=root.Find("Left");hipR=root.Find("Right");
            kneeL=hipL.Find("LeftCalf");kneeR=hipR.Find("RightCalf");
            torso=root.Find("Turret");
            bool heavy=kind==Kind.Grenadier;
            socket=(heavy?new Vector3(.128f,1.44f,.85f):new Vector3(.006f,1.378f,1.012f))-torso.localPosition;
            interval=heavy?1.87f:.68f;
        }

        public void Pose(float phase,float pace,float yaw,bool engaged,float age){
            float step=Mathf.Sin(phase)*pace*25;
            float bend=Mathf.Cos(phase)*pace*31;
            hipL.localRotation=Quaternion.Euler(step-4,0,0);
            hipR.localRotation=Quaternion.Euler(-step-4,0,0);
            kneeL.localRotation=Quaternion.Euler(7+Mathf.Max(0,-bend),0,0);
            kneeR.localRotation=Quaternion.Euler(7+Mathf.Max(0,bend),0,0);
            float kick=Mathf.Clamp01(1-age/.36f);
            float rest=engaged||kick>0?0:5;
            torso.localRotation=Quaternion.Euler(rest-kick*kick*8,yaw-step*.17f,step*.08f);
        }

        public bool Step(Troop u,float dt,float blend,float facing,RiflePreview? preview){
            float distance=u.travel-(1-blend)*(u.pos-u.previous).magnitude;
            float phase=(distance/Cycle+u.id*.382f)*2*Mathf.PI;
            float age=u.bursts==0?10:Mathf.Max(0,u.spec.cooldown-u.cooldown-(1-blend)*Skirmish.Step);
            if(!preview.HasValue){
                float yaw=u.motion>.04f?0:Mathf.DeltaAngle(facing,Mathf.LerpAngle(u.oldAim,u.aim,blend));
                Pose(phase,u.motion,yaw,u.engaged,age);
                return false;
            }
            clock+=dt;
            bool fire=preview==RiflePreview.Fire;
            demonstration=fire?demonstration+dt:0;
            bool fired=demonstration>=interval;
            if(fired)demonstration-=interval;
            Pose(clock*7.1f,preview==RiflePreview.Walk?1:0,0,fire,fire&&clock>interval?demonstration:10);
            return fired;
        }
    }
}
