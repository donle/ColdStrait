using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // Motor positions are purely visual. Movement and cooldowns belong to the simulation.
    public sealed class EquipmentMotion
    {
        readonly Transform root, turret, barrel, fan, crane, hook, door, drill, pennant, radar, load, ramp, kelly;
        public readonly Transform stackA,stackB;
        readonly Renderer[] surfaces,belts;
        readonly Transform[] wheels,ports;
        readonly float metresPerTurn, chainPitch, feedPitch;
        readonly MaterialPropertyBlock paint=new();
        readonly int beltId=Shader.PropertyToID("_Belt"),lightId=Shader.PropertyToID("_Lights");
        int index, ore;
        float clock, powerClock, distance, cutAngle, recoil, openness, demonstration, oreLevel, displayAim;
        bool powered=true;

        public EquipmentMotion(Transform t,Renderer[] renderers,Kind kind){
            root=t;surfaces=renderers;
            turret=t.Find("Turret");barrel=t.Find("Turret/Barrel");
            crane=t.Find("Crane");hook=t.Find("Crane/Hook");door=t.Find("Shutter");
            fan=t.Find("Fan");drill=t.Find("Drill");load=t.Find("Cargo");
            pennant=t.Find("Pennant");radar=t.Find("Rotor");
            ramp=t.Find("Ramp");kelly=t.Find("Kelly");
            stackA=t.Find("Chimney1");stackB=t.Find("Chimney2");
            List<Transform> sockets=new(),axles=new();
            foreach(Transform child in t){
                if(child.name.StartsWith("Wheel"))axles.Add(child);
                if(child.name.StartsWith("Muzzle"))sockets.Add(child);
            }
            wheels=axles.ToArray();
            ports=sockets.ToArray();
            if(barrel)foreach(var port in ports)port.SetParent(barrel,true);
            float radius=kind switch{Kind.Lancer=>.298f,Kind.Kite=>.439f,Kind.Volley=>.482f,_=>.636f};
            metresPerTurn=radius*2*Mathf.PI;
            var pitch=t.Find("Pitch");
            var pace=t.Find("Pace");
            chainPitch=pitch?pitch.localPosition.x:0;
            feedPitch=pace?pace.localPosition.x:0;
            var drive=t.Find("Chain")??t.Find("Conveyor");
            if(drive)belts=drive.GetComponentsInChildren<Renderer>();
        }

        // The first simulation draw writes each wheel, belt and turret transform.
        // Clear the previous vehicle's barrel, launcher index and ore first.
        public void ResetDrive(){
            index=ore=0;
            clock=powerClock=distance=cutAngle=recoil=openness=demonstration=oreLevel=displayAim=0;
        }

        public Vector3 Fire(Kind weapon) {
            if(ports.Length==0)return root.position+Vector3.up*1.5f+root.forward;
            // Alternate the two pods, then advance to the next tube in each pod.
            int port=ports.Length==12?(index%2)*6+(index/2)%6:index%ports.Length;
            index=(index+1)%ports.Length;
            recoil=weapon switch{Kind.Kite=>.051f,Kind.Sentry=>.115f,Kind.Lancer=>.232f,Kind.Monitor=>.184f,Kind.Cutter=>.054f,Kind.Battery=>.18f,_=>0};
            return ports[port].position;
        }

        public bool Step(Skirmish battle,Troop u,float dt,bool preview,RiflePreview pose){
            bool active=!u.building||(!u.constructing&&(preview||!battle.Low(u.side)));
            if(active!=powered){
                powered=active;paint.Clear();
                paint.SetFloat(lightId,active?1:.035f);
                foreach(var surface in surfaces)surface.SetPropertyBlock(active?null:paint);
            }
            clock+=dt;
            if(active)powerClock+=dt;
            if(preview){
                if(pose==RiflePreview.Walk)distance+=dt*2.14f;
            }else distance=u.travel;
            if(wheels.Length>0){
                var angle=Quaternion.Euler(Mathf.Repeat(distance/metresPerTurn,1)*360,0,0);
                foreach(var w in wheels)w.localRotation=angle;
            }
            if(belts!=null){
                paint.Clear();
                float phase=chainPitch>0?distance/chainPitch:powerClock*.63f/Mathf.Max(.001f,feedPitch);
                paint.SetFloat(beltId,Mathf.Repeat(phase,1));
                paint.SetFloat(lightId,active?1:.035f);
                foreach(var r in belts)r.SetPropertyBlock(paint);
            }
            if(kelly)kelly.localRotation=Quaternion.Euler(0,powerClock*147f,0);
            if(ramp){
                float target=preview?pose==RiflePreview.Fire?1:0:u.passage!=null&&u.passage.touching>0?1:0;
                openness=Mathf.MoveTowards(openness,target,dt*1.62f);
                ramp.localRotation=Quaternion.Euler(openness*78,0,0);
                bool full=preview||u.Load>0;
                if(load&&load.gameObject.activeSelf!=full)load.gameObject.SetActive(full);
            }
            if(drill){
                bool working=preview?pose==RiflePreview.Fire:(!u.directed&&u.motion<.05f&&u.ore>ore);
                if(working)cutAngle=Mathf.Repeat(cutAngle+dt*246,360);
                drill.localRotation=Quaternion.Euler(-cutAngle,0,0);
                if(load){
                    float desired=preview?pose==RiflePreview.Fire?Mathf.Clamp01(.18f+Mathf.Repeat(clock*.179f,1)):.995f:u.ore/340f;
                    oreLevel=dt==0&&clock==0?desired:Mathf.MoveTowards(oreLevel,desired,dt*2.1f);
                    float amount=oreLevel;
                    load.localScale=new Vector3(1,Mathf.Lerp(.02f,1,amount),1);
                    if(load.gameObject.activeSelf!=(amount>.015f))load.gameObject.SetActive(amount>.015f);
                }
                if(dt>0)ore=u.ore;
            }
            if(pennant)pennant.localRotation=Quaternion.Euler(0,12*Mathf.Sin(clock*1.8f)+3*Mathf.Sin(clock*4.56f),0);
            if(fan)fan.localRotation=Quaternion.Euler(0,0,123*powerClock);
            if(radar)radar.localRotation=Quaternion.Euler(0,preview?17+Mathf.Sin(powerClock*.54f)*24:powerClock*53,0);
            if(crane){
                crane.localRotation=Quaternion.Euler(0,Mathf.Sin(powerClock*.65f)*7,0);
                hook.localRotation=Quaternion.Euler(0,0,Mathf.Sin(powerClock*1.84f)*6);
                bool assembling=u.jobTick==battle.ticks;
                float amount=preview?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.84f,-Mathf.Cos(powerClock*.92f))):
                    assembling?Mathf.InverseLerp(.77f,.943f,u.jobProgress):0;
                openness=Mathf.MoveTowards(openness,amount,dt*1.24f);
                door.localScale=new Vector3(1,1-.97f*openness,1);
            }
            if(turret){
                if(preview){
                    float sweep=pose==RiflePreview.Fire?Mathf.Sin(clock*1.86f)*9:pose==RiflePreview.Walk?Mathf.Sin(clock*1.24f)*16:0;
                    displayAim=Mathf.MoveTowards(displayAim,sweep,dt*30);
                }
                var yaw=Quaternion.Euler(0,u.aim+displayAim,0);
                if(battle.plan.Wide&&!u.building&&!u.kind.Vessel()&&(battle.plan.FreeStart||Mathf.Abs(u.pos.y)>27))
                    yaw=Quaternion.FromToRotation(Vector3.up,battle.layout.Normal(u.pos))*yaw;
                turret.rotation=yaw;
            }
            if(barrel){
                recoil=Mathf.MoveTowards(recoil,0,dt*1.09f);
                barrel.localPosition=Vector3.back*recoil;
            }
            if(preview && pose==RiflePreview.Fire && u.weapon){
                demonstration-=dt;
                if(demonstration<=0){
                    demonstration=u.kind==Kind.Volley?.683f:Mathf.Max(.28f,u.spec.cooldown);
                    return true;
                }
            }else demonstration=.31f;
            return false;
        }
    }
}
