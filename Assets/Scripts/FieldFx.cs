using UnityEngine;
using UnityEngine.Rendering;
using static Strait.Palette;
using Object=UnityEngine.Object;

namespace Strait
{
    // One scattering pass, one tracked spotlight, and a fixed budget for flashes.
    // Particle counts are bounded even when the whole army fires on the same frame.
    sealed class FieldFx
    {
        public FieldLayout layout;
        readonly Transform anchor;
        readonly Material haze,smoke,glow;
        readonly GameObject air;
        readonly Camera view;
        readonly ParticleSystem clouds,flame,sparks,snow;
        float snowCredit;
        readonly Light search;
        readonly Light[] flashes=new Light[6];
        readonly float[] energy=new float[6],time=new float[6],duration=new float[6];
        int next;
        float sweep;
        static readonly Color Amber=new Color(1,.56f,.24f);
        public FieldFx(Transform root) {
            anchor=root;
            var shader=Resources.Load<Shader>("Ground/Plume");
            smoke=new Material(shader);
            glow=new Material(shader);
            glow.SetFloat("_Dst",(float)BlendMode.One);glow.SetFloat("_Glow",4.46f);
            clouds=Pool("Smoke and dust",smoke,400);
            flame=Pool("Incandescence",glow,240);
            sparks=Pool("Hot fragments",glow,360,true);
            snow=Pool("Windborne snow",smoke,1600);
            var flake=snow.GetComponent<ParticleSystemRenderer>();
            flake.renderMode=ParticleSystemRenderMode.Stretch;flake.lengthScale=2.1f;flake.velocityScale=.021f;
            var particles=snow.sizeOverLifetime;particles.enabled=false;
            for(int i=0;i<flashes.Length;i++)flashes[i]=Lamp("Flash "+i);
            search=Lamp("Watch light");search.type=LightType.Spot;
            search.color=new Color(1,.844f,.566f);
            search.shadowStrength=.83f;search.shadowBias=.045f;search.shadowNormalBias=.15f;
            search.shadows=LightShadows.Soft;
            haze=new Material(Resources.Load<Shader>("Ground/LightShafts"));
            air=GameObject.CreatePrimitive(PrimitiveType.Quad);
            air.name="Sea mist";Object.Destroy(air.GetComponent<Collider>());
            view=Camera.main;
            air.transform.SetParent(view.transform,false);
            air.transform.localPosition=Vector3.forward*2;
            var layer=air.GetComponent<MeshRenderer>();layer.sharedMaterial=haze;
            layer.shadowCastingMode=ShadowCastingMode.Off;
        }
        Light Lamp(string name) {
            var light=new GameObject(name,typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(anchor,false);light.type=LightType.Point;
            light.enabled=false;light.color=Amber;light.renderMode=LightRenderMode.ForcePixel;
            return light;
        }
        ParticleSystem Pool(string label,Material material,int limit,bool stretch=false) {
            var go=new GameObject(label);go.transform.SetParent(anchor,false);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.maxParticles=limit;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            main.startSpeed=0;main.gravityModifier=stretch?1.53f:0;main.loop=true;
            var shape=ps.shape;shape.enabled=false;var emission=ps.emission;emission.enabled=false;
            bool fog=material==smoke;
            var ramp=new Gradient();
            ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(fog?new Color(.84f,.87f,.89f):new Color(1,.32f,.058f),1)},
                new[]{new GradientAlphaKey(fog?.36f:1,0),new GradientAlphaKey(1,.13f),new GradientAlphaKey(0,1)});
            var tint=ps.colorOverLifetime;tint.enabled=true;tint.color=ramp;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,fog?.46f:1,1,fog?1.67f:.16f));
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            if(stretch){r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.045f;r.lengthScale=2.1f;}
            else r.sortMode=ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }
        public void Clear(){
            clouds.Clear();flame.Clear();sparks.Clear();snow.Clear();snowCredit=0;sweep=0;
            for(int i=0;i<flashes.Length;i++){time[i]=0;flashes[i].enabled=false;}
        }
        public void Dispose() {
            Object.Destroy(haze);Object.Destroy(smoke);Object.Destroy(glow);Object.Destroy(air);
        }
        public void Update(Skirmish s,float dt){
            bool high=!FrameBudget.Economical;
            bool intro=s.phase==Phase.Briefing;
            if(air.activeSelf!=high)air.SetActive(high);
            for(int i=0;i<flashes.Length;i++){
                time[i]-=dt;
                flashes[i].enabled=time[i]>0 && (high||i<2);
                if(time[i]>0)flashes[i].intensity=energy[i]*Mathf.Pow(time[i]/duration[i],2);
            }
            if(!intro&&s.plan.sector==Sector.Glacier){
                snowCredit+=Mathf.Min(.085f,dt)*(high?366:139);
                int flakes=(int)snowCredit;snowCredit-=flakes;
                for(int j=0;j<flakes;j++){
                    var flakeOrigin=new Vector3(Random.Range(-60,53),Random.Range(8f,12f),Random.Range(-39,43));
                    var wind=new Vector3(1.46f+Mathf.Sin(s.time*.32f),-2.62f,-.66f)+Random.insideUnitSphere*.72f;
                    Puff(snow,flakeOrigin,wind,Random.Range(.046f,.13f),3.65f,new Color(.95f,1,1,.69f));
                }
            }
            if(!high){search.enabled=false;return;}
            sweep+=dt;
            search.enabled=intro||(!s.Low() && s.headquarters[s.player].alive);
            // Same cone, falloff and colour for the object light and the airborne scattering.
            Vector3 origin=intro?BattleCommand.Turntable.Ground(6.65f)+new Vector3(-4.6f,0,3.2f):s.headquarters[s.player].pos.Ground(4.34f)+new Vector3(1.84f,0,-.94f);
            Vector3 target=intro?BattleCommand.Turntable.Ground()+new Vector3(1.03f,0,-.22f+Mathf.Sin(sweep*.42f)*.87f):
                s.headquarters[s.player].pos.Ground()+new Vector3(10.4f,0,Mathf.Sin(sweep*.41f)*7.2f-1);
            search.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(target-origin));
            search.range=intro?15:18;search.spotAngle=intro?24:26;search.innerSpotAngle=intro?14:16;
            search.intensity=intro?77:201;
            float outer=Mathf.Cos(search.spotAngle*.5f*Mathf.Deg2Rad);
            float inner=Mathf.Cos(search.innerSpotAngle*.5f*Mathf.Deg2Rad);
            Vector3 forward=search.transform.forward;
            Color power=search.color.linear*(search.enabled?search.intensity*1.53f:0);
            haze.SetVector("_Lamp",new Vector4(origin.x,origin.y,origin.z,1/(search.range*search.range)));
            haze.SetVector("_Aim",new Vector4(forward.x,forward.y,forward.z,outer));
            haze.SetVector("_Radiance",new Vector4(power.r,power.g,power.b,1/(inner-outer)));
            haze.SetFloat("_Density",intro?.006f:.0095f);
            haze.SetFloat("_Steps",intro||QualitySettings.lodBias>1.9f?14:view.orthographicSize>66?5:8);
        }
        static void Puff(ParticleSystem ps,Vector3 pos,Vector3 velocity,float size,float life,Color color){
            var e=new ParticleSystem.EmitParams {
                position=pos,velocity=velocity,startSize=size*Random.Range(.75f,1.35f),
                startLifetime=life*Random.Range(.78f,1.2f),startColor=color,
                rotation=Random.Range(0f,360f),angularVelocity=Random.Range(-32f,32f)
            };
            ps.Emit(e,1);
        }
        // Submit both blend states and both particle vertex layouts on the
        // first render. Use transparent particles with no random parameters,
        // without taking a real muzzle-light slot or producing a sound.
        public void Prepare(Vector3 position){
            var seed=new ParticleSystem.EmitParams{
                position=position,velocity=Vector3.up,startSize=.1f,startLifetime=.6f,startColor=Color.clear
            };
            clouds.Emit(seed,1);flame.Emit(seed,1);sparks.Emit(seed,1);
        }
        public void Smoke(Vector3 point,float size,float life,Color c,float rise) {
            Puff(clouds,point,new Vector3(.53f,rise,-.27f)+Random.insideUnitSphere*.34f,size,life,c);
        }
        public void Exhaust(Vector3 from,Vector3 to,float scale){
            // Space puffs along the travelled segment so fast shots leave no gaps at 24 fps.
            float length=Vector3.Distance(from,to);
            if(length<.0001f)return;
            int n=Mathf.Clamp(Mathf.CeilToInt(length/(.12f+.058f*scale)),1,12);
            for(int i=1;i<=n;i++){
                var p=Vector3.Lerp(from,to,i/(float)n);
                var v=new Vector3(.19f,.326f,-.18f)+Random.insideUnitSphere*.176f;
                Puff(clouds,p,v,.665f*scale+.116f,.717f,Silver.Opacity(.33f));
            }
            Puff(flame,to,Random.insideUnitSphere*.22f,.246f*scale,.085f,Gold);
        }
        public void Stack(Troop u,float dt,Transform a,Transform b,bool brief){
            if(!a||dt<=0||u.constructing)return;
            bool plant=u.kind==Kind.Dynamo,small=u.kind==Kind.Foundry;
            for(int j=0;j<2;j++){
                Transform port=j==0?a:b;
                if(!port || Random.value>dt*(brief?2.3f:small?3.2f:5.1f))continue;
                float size=plant?1.22f:small?.398f:.71f;
                var tint=plant?Silver:Ash;
                Smoke(port.position,size,brief?1.47f:2f,tint.Opacity(brief?.238f:plant?.37f:.51f),1.12f);
            }
        }
        void Flash(Vector3 p,float value,float range,float lifetime) {
            int i=next++%flashes.Length;
            flashes[i].transform.position=p;flashes[i].range=range;
            energy[i]=value;time[i]=duration[i]=lifetime;
        }
        public void Spray(Vector3 at,float energy){
            Puff(clouds,at,new Vector3(0,.3f,0)+Random.insideUnitSphere*.36f,.54f*energy,.47f,
                new Color(.72f,.96f,1,.67f));
        }
        public void Hit(ActionFx what,Vector2 point,Kind k,Vector3? muzzle=null) {
            if(layout.Naval&&layout.terrain.channels.Water(point)&&
                (what==ActionFx.Destroy||what==ActionFx.Impact||k==Kind.Torpedo&&what==ActionFx.Shot)){
                var at=point.Ground(FieldLayout.Waterline+.18f);
                int jets=what==ActionFx.Destroy?18:8;
                for(int i=0;i<jets;i++){
                    var v=Random.insideUnitSphere;
                    Puff(clouds,at+v*.347f,v*2.76f+Vector3.up*(i%4+2.6f),.29f+.107f*(i%5),.54f,
                        new Color(.61f,.879f,.93f,.69f));
                }
                if(what==ActionFx.Shot)return;
                muzzle=at+Vector3.up*.76f;
            }
            if(what==ActionFx.Build||what==ActionFx.Capture||what==ActionFx.Income) {
                bool income=what==ActionFx.Income;
                for(int i=0;i<(income?6:23);i++)
                    Puff(sparks,layout.World(point,income?1.72f:.54f)+Random.insideUnitSphere*.67f,Random.insideUnitSphere*2+Vector3.up*5,.11f,.62f,income?Gold:Aqua);
                return;
            }
            bool shot=what==ActionFx.Shot,kill=what==ActionFx.Destroy;
            if(!shot&&!kill&&what!=ActionFx.Impact)return;
            if(k==Kind.Rifle||(kill&&k==Kind.Grenadier)){
                if(kill){
                    for(int j=0;j<6;j++)
                        Puff(clouds,layout.World(point,.23f)+Random.insideUnitSphere*.25f,Vector3.up*.42f+Random.insideUnitSphere*.6f,
                            .55f,.69f,Sand.Opacity(.56f));
                    return;
                }
                var at=muzzle??layout.World(point,shot?1.55f:1.16f);
                if(shot){
                    Flash(at,2.6f,1.38f,.09f);
                    Puff(flame,at,Vector3.up*.27f,.185f,.092f,new Color(1,.83f,.39f));
                }
                for(int j=0;j<3;j++){
                    Vector3 velocity=Random.insideUnitSphere*1.66f+Vector3.up*.69f;
                    Puff(sparks,at,velocity,.034f,shot?.103f:.17f,Gold);
                }
                Puff(clouds,at,Vector3.up*.47f+Random.insideUnitSphere*.29f,
                    shot?.19f:.23f,.38f,Ash.Opacity(.44f));
                return;
            }
            float scale=kill?(k.Info().speed==0?2.96f:1.79f):k switch{
                Kind.Kite or Kind.Cutter=>.36f,Kind.Monitor=>1.17f,Kind.Grenadier=>shot?.52f:.641f,Kind.Volley=>1.04f,_=>.9f};
            var p=muzzle??layout.World(point,shot?k==Kind.Volley?2.84f:1.57f:kill?1.37f:.93f);
            Flash(p,scale*(shot?14:29),scale*5.41f,shot?.15f:kill?.49f:.26f);
            int count=Mathf.CeilToInt((shot?4:10)*scale);
            for(int i=0;i<count;i++){
                var v=Random.insideUnitSphere;
                var fireTint=i%4==0?new Color(1,.884f,.473f):Fire;
                float radiance=shot?.91f:kill?.46f:.68f;
                Puff(flame,p+v*scale*(shot?.24f:.41f),v*scale*1.58f+Vector3.up*1.35f,
                    scale*(shot?1.12f:1.57f),shot?.15f:kill?.64f:.33f,fireTint.Opacity(radiance));
                if(kill && i%3==0)
                    Puff(clouds,p+v*.48f*scale,v*1.47f+Vector3.up*2.04f,scale*1.69f,
                        1.78f,new Color(.192f,.163f,.147f,.63f));
                Puff(sparks,p,v*(kill?11:7)+Vector3.up*3.2f,.146f,shot?.22f:.68f,Gold);
                if(i%2==0)Puff(clouds,p+v*scale*.45f,v*scale*.81f+Vector3.up*1.8f,
                    scale*1.52f,shot?.68f:kill?2.1f:1.17f,(kill?Ink:Ash).Opacity(kill?.84f:.64f));
            }
        }
    }
}
