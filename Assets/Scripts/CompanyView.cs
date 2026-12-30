using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using Foot=Strait.ConvoyKit.Infantry;

namespace Strait
{
    // The overhead camera sees very many small articulated hulls. Submit one
    // matrix per body, turret and weapon, or one per captured infantry pose.
    // Close inspections keep their full rig. No simulation depends on this pass.
    sealed class CompanyView : IDisposable
    {
        sealed class DrawList
        {
            readonly Material material;
            readonly Mesh mesh;
            readonly bool paint;
            readonly Matrix4x4[] matrices;
            int count;
            public DrawList(Mesh mesh,Material material,bool paint=false,int extra=0){
                this.mesh=mesh;this.material=material;this.paint=paint;
                matrices=new Matrix4x4[(paint?Skirmish.UnitLimit*2:Skirmish.UnitLimit)+extra];
            }
            public void Reset()=>count=0;
            public void Add(Matrix4x4 matrix){
                if(count<matrices.Length)matrices[count++]=matrix;
            }
            public void Draw(Camera lens){
                if(count==0)return;
                var options=new RenderParams(material){
                    camera=lens,shadowCastingMode=paint?ShadowCastingMode.Off:ShadowCastingMode.On,
                    receiveShadows=!paint,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=ReflectionProbeUsage.Off,
                    layer=0,renderingLayerMask=1,motionVectorMode=MotionVectorGenerationMode.Camera
                };
                Graphics.RenderMeshInstanced(options,mesh,0,matrices,count);
            }
        }
        sealed class Part
        {
            public DrawList body,head,gun;
            public Flotilla hull;
            public ConvoyKit.Vehicle tank;
            public Foot soldier;
            public DrawList[] poses;
            public Vector3 Submit(Troop u,Vector3 at,Quaternion slope,float yaw,float aim,float motion,float age){
                if(hull!=null)return hull.Submit(u,at,yaw,aim,age);
                if(soldier!=null){
                    int index=Foot.Stand;
                    if(age<.36f)index=Foot.Kick+Mathf.Clamp((int)(age/.09f),0,3);
                    else if(u.engaged)index=Foot.Aim;
                    else if(u.motion>.04f){
                        float phase=Mathf.Repeat(motion/soldier.stepLength+u.id*.382f,1);
                        index=Foot.Run+Mathf.Min(Foot.Frames-Foot.Run-1,(int)(phase*(Foot.Frames-Foot.Run)));
                    }
                    var rotation=Quaternion.Euler(0,u.motion>.04f?yaw:aim,0);
                    poses[index].Add(Matrix4x4.TRS(at,rotation,Vector3.one));
                    return at+rotation*soldier.muzzle[index];
                }
                var facing=slope*Quaternion.Euler(Mathf.Sin(motion*4.8f)*u.motion*.52f,yaw,0);
                var weapon=slope*Quaternion.Euler(0,aim,0);
                body.Add(Matrix4x4.TRS(at,facing,Vector3.one));
                var pivot=at+facing*tank.pivot;
                head.Add(Matrix4x4.TRS(pivot,weapon,Vector3.one));
                float kick=u.kind==Kind.Lancer?.232f:u.kind==Kind.Kite?.051f:0;
                pivot+=weapon*Vector3.back*(kick*Mathf.Clamp01(1-age*5.12f));
                gun.Add(Matrix4x4.TRS(pivot,weapon,Vector3.one));
                int port=Mathf.Max(0,u.bursts-1)%tank.ports.Length;
                if(tank.ports.Length==12)port=port%2*6+port/2;
                return pivot+weapon*tank.ports[port];
            }
        }

        sealed class Flotilla
        {
            public DrawList hull,head,gun,radar,ramp,cargo;
            public Vector3 pivot,muzzle,scanner,hinge,payload;
            public Vector3 Submit(Troop u,Vector3 at,float yaw,float aim,float age){
                var turn=Quaternion.Euler(0,yaw,0);
                hull.Add(Matrix4x4.TRS(at,turn,Vector3.one));
                if(radar!=null)radar.Add(Matrix4x4.TRS(at+turn*scanner,Quaternion.Euler(0,yaw+Time.time*53,0),Vector3.one));
                if(ramp!=null){
                    float lower=u.passage!=null&&u.passage.touching!=0?78:0;
                    ramp.Add(Matrix4x4.TRS(at+turn*hinge,turn*Quaternion.Euler(lower,0,0),Vector3.one));
                }
                if(cargo!=null&&u.Load>0)cargo.Add(Matrix4x4.TRS(at+turn*payload,turn,Vector3.one));
                if(head==null)return at;
                var weapon=Quaternion.Euler(0,aim,0);
                var p=at+turn*pivot;
                head.Add(Matrix4x4.TRS(p,weapon,Vector3.one));
                float recoil=u.kind==Kind.Monitor?.18f:u.kind==Kind.Cutter?.051f:0;
                p+=weapon*Vector3.back*(recoil*Mathf.Clamp01(1-age*5.1f));
                gun.Add(Matrix4x4.TRS(p,weapon,Vector3.one));
                return p+weapon*(muzzle-pivot);
            }
        }
        public void LoadFleet(Material ally,Material rival){
            if(!supported||parts[(int)Kind.Cutter*2]!=null)return;
            foreach(var kind in Skirmish.ShipTypes){
                var model=Resources.Load<GameObject>("Forces/"+kind).transform;
                for(int team=0;team<2;team++){
                    DrawList Element(string name,out Vector3 pivot){
                        var t=model.Find(name);
                        pivot=t?t.localPosition:Vector3.zero;
                        if(!t)return null;
                        var mesh=t.Find("Distant").GetComponent<MeshFilter>().sharedMesh;
                        var list=new DrawList(mesh,team==0?ally:rival,false,TideSurface.WreckLimit);
                        draws.Add(list);
                        return list;
                    }
                    var frame=new Flotilla();
                    frame.hull=Element("Hull",out _);
                    frame.head=Element("Turret",out frame.pivot);
                    frame.gun=Element("Turret/Barrel",out _);
                    frame.radar=Element("Rotor",out frame.scanner);
                    frame.ramp=Element("Ramp",out frame.hinge);
                    frame.cargo=Element("Cargo",out frame.payload);
                    if(frame.head!=null)frame.muzzle=model.Find("Muzzle1").localPosition;
                    parts[(int)kind*2+team]=new Part{hull=frame};
                }
            }
        }
        readonly List<DrawList> draws=new(110);
        readonly Part[] parts=new Part[Manual.Specs.Length*2];
        readonly DrawList[] marks=new DrawList[3];
        readonly Material[] ink=new Material[3];
        readonly Plane[] view=new Plane[6];
        readonly Dictionary<Troop,Vector3> muzzles=new(Skirmish.UnitLimit*2);
        readonly bool supported;
        bool far,canCull,footFar;
        int started;
        int sinking;
        public int Count=>muzzles.Count+sinking;
        public CompanyView(Material friendly,Material enemy){
            var kit=Resources.Load<ConvoyKit>("Front/Convoy");
            if(!kit)kit=Resources.Load<ConvoyKit>("Front/FieldColumn");
            supported=kit&&kit.contact&&kit.contact.enableInstancing&&kit.contact.shader.isSupported&&
                      SystemInfo.supportsInstancing&&friendly.enableInstancing&&enemy.enableInstancing;
            if(!supported)return;
            DrawList List(Mesh mesh,Material surface,bool paint=false){
                var list=new DrawList(mesh,surface,paint);draws.Add(list);return list;
            }
            for(int side=0;side<2;side++){
                var mat=side==0?friendly:enemy;
                void Unit(Kind k,ConvoyKit.Vehicle tank,Foot foot=null){
                    var part=new Part{tank=tank,soldier=foot};
                    parts[(int)k*2+side]=part;
                    if(tank!=null){
                        part.body=List(tank.body,mat);
                        part.head=List(tank.head,mat);
                        part.gun=List(tank.gun,mat);
                    }else{
                        part.poses=new DrawList[foot.poses.Length];
                        for(int i=0;i<part.poses.Length;i++)part.poses[i]=List(foot.poses[i],mat);
                    }
                }
                Unit(Kind.Lancer,side==0?kit.lancer:kit.boreal);
                Unit(Kind.Kite,kit.kite);
                Unit(Kind.Volley,kit.volley);
                Unit(Kind.Rifle,null,kit.rifle);
                Unit(Kind.Grenadier,null,kit.grenadier);
            }
            for(int i=0;i<3;i++){
                ink[i]=new Material(kit.contact){enableInstancing=true};
                ink[i].SetColor("_Signal",i==0?Color.clear:i==1?Palette.Aqua:Palette.Enemy);
                marks[i]=List(kit.stamp,ink[i],true);
            }
        }
        public void Detail(float zoom,Camera lens){
            float threshold=FrameBudget.Economical?14:QualitySettings.lodBias>=1.9f?25:18;
            far=zoom>(far?threshold-1:threshold+.5f);
            // At this scale a full animation graph and the intermediate
            // skinned mesh are visually equivalent to the baked poses.
            footFar=zoom>(footFar?threshold*.76f-1:threshold*.76f+.5f);
            canCull=lens;
            if(canCull)GeometryUtility.CalculateFrustumPlanes(lens,view);
        }
        public void Reset(){
            muzzles.Clear();started=0;sinking=0;
            foreach(var d in draws)d.Reset();
        }
        internal bool Outside(Vector3 location,float width)=>
            canCull&&!GeometryUtility.TestPlanesAABB(view,new Bounds(location,Vector3.one*width));
        // A sinking hull has no selection decal, shadow proxy, weapon origin
        // or gameplay body. Its parts go into the same draw lists as the fleet.
        public void Wreck(Kind kind,bool rival,Vector3 at,Quaternion rot,float azimuth,bool loaded){
            if(!supported)return;
            var ship=parts[(int)kind*2+(rival?1:0)]?.hull;
            if(ship==null)return;
            sinking++;
            ship.hull.Add(Matrix4x4.TRS(at,rot,Vector3.one));
            ship.radar?.Add(Matrix4x4.TRS(at+rot*ship.scanner,rot,Vector3.one));
            ship.ramp?.Add(Matrix4x4.TRS(at+rot*ship.hinge,rot,Vector3.one));
            if(loaded)ship.cargo?.Add(Matrix4x4.TRS(at+rot*ship.payload,rot,Vector3.one));
            if(ship.head==null)return;
            var cap=Matrix4x4.TRS(at+rot*ship.pivot,rot*Quaternion.Euler(0,azimuth,0),Vector3.one);
            ship.head.Add(cap);ship.gun.Add(cap);
        }
        public bool Use(Troop u,bool active,Vector3 position){
            if(!supported||u.building||!u.weapon&&u.kind!=Kind.Ferry||parts[(int)u.kind*2]==null)return false;
            if(far||footFar&&u.kind.Infantry()||Outside(position,12))return true;
            // Avoid activating every soldier's full animation graph in a single frame.
            if(active)return false;
            if(started>=3)return true;
            started+=u.kind.Infantry()?3:1;
            return false;
        }
        public bool Muzzle(Troop t,out Vector3 origin)=>muzzles.TryGetValue(t,out origin);
        public void Submit(Troop u,bool rival,bool selected,Vector2 p,Vector3 at,float facing,float blend,FieldLayout field){
            Quaternion slope=u.kind.Vessel()?Quaternion.identity:field.FreeStart||Mathf.Abs(p.y)>27?Quaternion.FromToRotation(Vector3.up,field.Normal(p)):Quaternion.identity;
            var part=parts[(int)u.kind*2+(rival?1:0)];
            float yaw=Mathf.LerpAngle(u.oldAim,u.aim,blend);
            float age=u.bursts==0?10:Mathf.Max(0,u.spec.cooldown-u.cooldown-(1-blend)*Skirmish.Step);
            float distance=u.travel-(1-blend)*(u.pos-u.previous).magnitude;
            muzzles[u]=part.Submit(u,at,slope,facing,yaw,distance,age);
            var ang=slope*Quaternion.Euler(0,facing,0);
            int group=selected?(rival?2:1):0;
            marks[group].Add(Matrix4x4.TRS(at+Vector3.up*(selected?.103f:.048f),ang,Vector3.one*(u.spec.radius*3.46f)));
        }
        public void Draw(Camera lens){
            if(Count==0)return;
            foreach(var d in draws)d.Draw(lens);
        }
        public void Dispose(){foreach(var m in ink)if(m)Object.Destroy(m);}
    }
}
