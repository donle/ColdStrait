using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Strait
{
    // The ribbon follows the actual stern track, not just the current yaw.
    // One streamed mesh for the entire fleet. Its vertices never participate
    // in pathfinding, sight tests or the lockstep state.
    internal sealed class TideSurface
    {
        const int Steps=18,VerticesPerWake=(Steps+1)*2;
        sealed class Trail {
            public int count;
            public Vector2[] path=new Vector2[Steps+1];
            public float fade;
            public Trail(){}
            public void Touch(Vector2 stern){
                if(count==0||(stern-path[0]).sqrMagnitude>12*12){count=1;path[0]=stern;return;}
                if((stern-path[0]).sqrMagnitude<.43f)return;
                // Cut the track after a reversal. Connecting opposite normals
                // creates concave triangles over otherwise clear water.
                if(count>=2&&Vector2.Dot(stern-path[0],path[0]-path[1])<0)count=1;
                int n=Mathf.Min(count,Steps);
                for(int j=n;j>0;j--)path[j]=path[j-1];
                path[0]=stern;count=n+1;
            }
        }
        internal const int WreckLimit=16;
        struct Wreck {
            public Kind kind;
            public int side;
            public bool loaded;
            public float yaw,lean,age,azimuth,drift;
            public Vector2 point;
        }
        readonly Wreck[] wrecks=new Wreck[WreckLimit];
        int casualty;
        public void Sink(Troop boat){
            wrecks[casualty++%WreckLimit]=new Wreck{
                kind=boat.kind,side=boat.side,loaded=boat.Load>0,point=boat.pos,
                yaw=boat.heading,azimuth=boat.aim-boat.heading,
                lean=(boat.id%2==0?1:-1)*(43+boat.id%11),drift=boat.motion*1.4f
            };
        }
        // Leave a spreading wash after the last mast goes under. Use the
        // same streamed vertices and noise as a propeller wake.
        void Ripple(Vector2 centre,float radius,float width,float opacity,float phase){
            const int segments=32;
            for(int i=0;i<=segments;i++){
                float a=i*(Mathf.PI*2/segments);
                var direction=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                float distance=radius*(1+.033f*Mathf.Sin(5*a+phase)+.054f*Mathf.Cos(3*a));
                int v=points.Count;
                points.Add((centre+direction*distance).Ground(FieldLayout.Waterline+.049f));
                points.Add((centre+direction*(distance+width)).Ground(FieldLayout.Waterline+.049f));
                float crest=opacity*(.69f+.21f*Mathf.Sin(7*a+phase)+.1f*Mathf.Cos(13*a-phase));
                strip.Add(new Vector4(0,.162f,crest,phase));
                strip.Add(new Vector4(1,.162f,crest,phase));
                if(i>0){
                    triangles.Add(v-2);triangles.Add(v);triangles.Add(v+1);
                    triangles.Add(v+1);triangles.Add(v-1);triangles.Add(v-2);
                }
            }
        }
        void Debris(int player,float dt,CompanyView company,FieldFx fx){
            for(int i=0;i<wrecks.Length;i++){
                ref var wreck=ref wrecks[i];
                if(!wreck.kind.Vessel())continue;
                float previous=wreck.age;
                wreck.age+=dt;
                if(wreck.age>3.3f){wreck=default;continue;}
                var pos=wreck.point.Ground(FieldLayout.Waterline);
                if(company.Outside(pos,19))continue;
                float span=wreck.kind==Kind.Monitor?1.18f:1;
                float t=Mathf.Clamp01(wreck.age/(1.84f*span));
                float heading=wreck.yaw*Mathf.Deg2Rad;
                var forward=new Vector2(Mathf.Sin(heading),Mathf.Cos(heading));
                wreck.drift=Mathf.Max(0,wreck.drift-dt*1.5f);
                wreck.point+=forward*(wreck.drift*dt);
                Ripple(wreck.point,.86f+Mathf.Sqrt(wreck.age)*2.41f,1.78f,
                    .68f*(1-Mathf.SmoothStep(0,1,wreck.age/3.3f)),i);
                if(t>=1)continue;
                float tilt=Mathf.SmoothStep(0,1,t);
                var rotation=Quaternion.Euler(-23*tilt,wreck.yaw+tilt*9,wreck.lean*tilt);
                pos.y+=.13f*Mathf.Sin(t*Mathf.PI*2)-span*(.68f*t+3.86f*t*t);
                company.Wreck(wreck.kind,wreck.side!=player,pos,rotation,wreck.azimuth,wreck.loaded);
                if((int)(previous*22)!=(int)(wreck.age*22)){
                    var side=new Vector2(forward.y,-forward.x);
                    var spray=wreck.point+forward*(span*(t*4-2));
                    fx.Spray((spray+side).Ground(FieldLayout.Waterline+.22f),1.5f);
                    fx.Spray((spray-side).Ground(FieldLayout.Waterline+.22f),1.5f);
                }
            }
        }
        readonly Transform root;
        readonly Mesh foam;
        readonly Material surface;
        readonly MeshRenderer renderer;
        readonly List<Vector3> points=new(Skirmish.UnitLimit*2*VerticesPerWake+WreckLimit*66);
        readonly List<Vector4> strip=new(Skirmish.UnitLimit*2*VerticesPerWake+WreckLimit*66);
        readonly List<int> triangles=new(Skirmish.UnitLimit*2*Steps*6+WreckLimit*192);
        readonly ConditionalWeakTable<Troop,Trail> tracks=new();
        Transform[] buoys;
        public TideSurface(Transform parent){
            root=new GameObject("Sea marks").transform;
            root.SetParent(parent,false);
            var mesh=root.gameObject.AddComponent<MeshFilter>();
            foam=new Mesh{name="Propeller wash"};foam.MarkDynamic();mesh.sharedMesh=foam;
            surface=new Material(Resources.Load<Shader>("Ground/Wake")){name="Stern wakes"};
            surface.SetTexture("_Noise",Resources.Load<Texture2D>("Ground/TideSwell"));
            renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        }
        public void Setup(Skirmish battle){
            root.gameObject.SetActive(true);
            if(buoys==null){
                var prefab=Resources.Load<GameObject>("Forces/OilBuoy");
                buoys=new Transform[battle.Sea.fields.Length];
                for(int i=0;i<buoys.Length;i++){
                    buoys[i]=Object.Instantiate(prefab,root,false).transform;
                    buoys[i].name="Oil prospect "+(i+1);
                }
            }
        }
        public void Clear(){
            root.gameObject.SetActive(false);renderer.enabled=false;
            System.Array.Clear(wrecks,0,wrecks.Length);casualty=0;
        }
        public void Dispose(){Object.Destroy(root.gameObject);Object.Destroy(surface);Object.Destroy(foam);}
        public void Update(Skirmish battle,float dt,float blend,CompanyView company,FieldFx fx){
            float clock=(battle.ticks+blend)*Skirmish.Step;
            for(int i=0;i<buoys.Length;i++){
                var buoy=buoys[i];
                bool show=battle.Platform(i,battle.player)==null;
                if(show!=buoy.gameObject.activeSelf)buoy.gameObject.SetActive(show);
                if(!show)continue;
                float phase=clock*2.13f+i*6.92f;
                buoy.SetPositionAndRotation(battle.Sea.fields[i].Ground(FieldLayout.Waterline+.08f*Mathf.Sin(phase)),
                    Quaternion.Euler(3.1f*Mathf.Sin(phase*1.12f),i*57,4.5f*Mathf.Cos(phase)));
            }
            points.Clear();strip.Clear();triangles.Clear();
            if(casualty!=0)Debris(battle.player,dt,company,fx);
            foreach(var u in battle.units){
                if(!u.kind.Vessel()||!u.alive)continue;
                if(!u.visible){
                    if(tracks.TryGetValue(u,out var old)){old.count=0;old.fade=0;}
                    continue;
                }
                var trail=tracks.GetOrCreateValue(u);
                float speed=Mathf.Clamp01(u.motion);
                trail.fade=Mathf.MoveTowards(trail.fade,speed,dt*(speed>trail.fade?3.4f:.73f));
                var p=Vector2.LerpUnclamped(u.previous,u.pos,blend);
                float yaw=Mathf.LerpAngle(u.oldHeading,u.heading,blend)*Mathf.Deg2Rad;
                var ahead=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw));
                float length=u.kind==Kind.Monitor?3.08f:2.33f;
                var stern=p-ahead*(length*.77f);
                if(trail.fade<.014f){trail.count=0;continue;}
                // Track the centre of mass so a turning stern cannot paint
                // a loop of wake while the boat is still alongside the quay.
                trail.Touch(p);
                float beam=u.kind switch{Kind.Ferry=>1.42f,Kind.Monitor=>1.26f,Kind.Torpedo=>1.16f,_=>1};
                int baseId=points.Count;
                var last=p+ahead*(length*.83f);
                int start=0;
                while(start<trail.count&&Vector2.Dot(stern-trail.path[start],ahead)<.28f)start++;
                int usable=Mathf.Min(Steps,4+trail.count-start);
                for(int j=5;j<=usable;j++){
                    var delta=(j==5?stern:trail.path[start+j-6])-trail.path[start+j-5];
                    if(Vector2.Dot(delta.normalized,ahead)<.58f){usable=j-1;break;}
                }
                for(int i=0;i<=usable;i++){
                    float t=(float)i/Steps;
                    var centre=i<4?p+ahead*(length*(.83f-.4f*i)):
                        i==4?stern:trail.path[start+i-5];
                    Vector2 flow=last-centre;
                    if(flow.sqrMagnitude>.02f&&i>=5)ahead=Vector2.Lerp(ahead,flow.normalized,.26f).normalized;
                    var cross=new Vector2(ahead.y,-ahead.x)*(beam*(.38f+Mathf.Min(1,t*6)*.91f)+t*1.76f);
                    float visibility=trail.fade*Mathf.SmoothStep(0,1,(usable-i)*.325f);
                    points.Add((centre-cross).Ground(FieldLayout.Waterline+.046f));
                    points.Add((centre+cross).Ground(FieldLayout.Waterline+.046f));
                    strip.Add(new Vector4(-1,t,visibility,u.id*.47f));
                    strip.Add(new Vector4(1,t,visibility,u.id*.47f));
                    last=centre;
                    if(i==0)continue;
                    int k=baseId+i*2;
                    triangles.Add(k-2);triangles.Add(k);triangles.Add(k+1);
                    triangles.Add(k+1);triangles.Add(k-1);triangles.Add(k-2);
                }
            }
            bool visible=points.Count>0;
            if(renderer.enabled!=visible)renderer.enabled=visible;
            if(!visible)return;
            foam.Clear(false);
            foam.SetVertices(points);foam.SetUVs(0,strip);foam.SetTriangles(triangles,0,false);
            foam.bounds=new Bounds(Vector3.zero,new Vector3(368,6,304));
        }
    }
}
