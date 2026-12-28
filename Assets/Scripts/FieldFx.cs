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
        readonly Transform anchor;
        readonly Material haze,smoke,glow;
        readonly GameObject air;
        readonly ParticleSystem clouds,flame,sparks;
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
            glow.SetFloat("_Dst",(float)BlendMode.One);glow.SetFloat("_Glow",6.3f);
            clouds=Pool("Smoke and dust",smoke,400);
            flame=Pool("Incandescence",glow,240);
            sparks=Pool("Hot fragments",glow,360,true);
            for(int i=0;i<flashes.Length;i++)flashes[i]=Lamp("Flash "+i);
            search=Lamp("Watch light");search.type=LightType.Spot;
            search.color=new Color(1,.844f,.566f);
            search.shadowStrength=.83f;search.shadowBias=.045f;search.shadowNormalBias=.15f;
            search.shadows=LightShadows.Soft;
            haze=new Material(Resources.Load<Shader>("Ground/LightShafts"));
            air=GameObject.CreatePrimitive(PrimitiveType.Quad);
            air.name="Sea mist";Object.Destroy(air.GetComponent<Collider>());
            air.transform.SetParent(Camera.main.transform,false);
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
            clouds.Clear();flame.Clear();sparks.Clear();sweep=0;
            for(int i=0;i<flashes.Length;i++){time[i]=0;flashes[i].enabled=false;}
        }
        public void Dispose() {
            Object.Destroy(haze);Object.Destroy(smoke);Object.Destroy(glow);Object.Destroy(air);
        }
        public void Update(Skirmish s,float dt){
            bool high=QualitySettings.GetQualityLevel()==QualitySettings.names.Length-1;
            bool intro=s.phase==Phase.Briefing;
            if(air.activeSelf!=high)air.SetActive(high);
            for(int i=0;i<flashes.Length;i++){
                time[i]-=dt;
                flashes[i].enabled=time[i]>0 && (high||i<2);
                if(time[i]>0)flashes[i].intensity=energy[i]*Mathf.Pow(time[i]/duration[i],2);
            }
            if(!high){search.enabled=false;return;}
            sweep+=dt;
            search.enabled=intro||(!s.Low() && s.headquarters[0].alive);
            // Same cone, falloff and colour for the object light and the airborne scattering.
            Vector3 origin=intro?BattleCommand.Turntable.Ground(6.65f)+new Vector3(-4.6f,0,3.2f):s.headquarters[0].pos.Ground(4.34f)+new Vector3(1.84f,0,-.94f);
            Vector3 target=intro?BattleCommand.Turntable.Ground()+new Vector3(1.03f,0,-.22f+Mathf.Sin(sweep*.42f)*.87f):
                s.headquarters[0].pos.Ground()+new Vector3(10.4f,0,Mathf.Sin(sweep*.41f)*7.2f-1);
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
        }
        static void Puff(ParticleSystem ps,Vector3 pos,Vector3 velocity,float size,float life,Color color){
            var e=new ParticleSystem.EmitParams {
                position=pos,velocity=velocity,startSize=size*Random.Range(.75f,1.35f),
                startLifetime=life*Random.Range(.78f,1.2f),startColor=color,
                rotation=Random.Range(0f,360f),angularVelocity=Random.Range(-32f,32f)
            };
            ps.Emit(e,1);
        }
        public void Smoke(Vector3 point,float size,float life,Color c,float rise) {
            Puff(clouds,point,new Vector3(.53f,rise,-.27f)+Random.insideUnitSphere*.34f,size,life,c);
        }
        public void Stack(Troop u,float dt){
            if(dt<=0||u.constructing)return;
            if(u.kind==Kind.Foundry && Random.value<dt*4.5f)Smoke(u.pos.Ground(4.56f)+new Vector3(2.307f,0,1.358f),1.23f,1.9f,Ash.Opacity(.59f),1.4f);
            bool plant=u.kind==Kind.Dynamo;
            if(!plant && u.kind!=Kind.Smelter)return;
            for(int j=0;j<2;j++)if(Random.value<dt*5.6f){
                var p=plant?new Vector3(j*2-1,4.45f,.23f):new Vector3(-1.263f,6.35f-.48f*j,.518f+j*1.119f);
                Smoke(u.pos.Ground()+p,plant?1.31f:1.17f,2.04f,plant?Silver.Opacity(.35f):Ash.Opacity(.62f),1.22f);
            }
        }
        void Flash(Vector3 p,float value,float range,float lifetime) {
            int i=next++%flashes.Length;
            flashes[i].transform.position=p;flashes[i].range=range;
            energy[i]=value;time[i]=duration[i]=lifetime;
        }
        public void Hit(ActionFx what,Vector2 point,Kind k) {
            if(what==ActionFx.Build||what==ActionFx.Capture||what==ActionFx.Income) {
                bool income=what==ActionFx.Income;
                for(int i=0;i<(income?6:23);i++)
                    Puff(sparks,point.Ground(income?1.72f:.54f)+Random.insideUnitSphere*.67f,Random.insideUnitSphere*2+Vector3.up*5,.11f,.62f,income?Gold:Aqua);
                return;
            }
            bool shot=what==ActionFx.Shot,kill=what==ActionFx.Destroy;
            if(!shot&&!kill&&what!=ActionFx.Impact)return;
            float scale=kill?(k.Info().speed==0?3.52f:2.26f):k==Kind.Rifle?.28f:k==Kind.Kite?.48f:k==Kind.Volley?1.35f:1;
            var p=point.Ground(shot?k==Kind.Volley?2.84f:1.57f:kill?1.37f:.93f);
            Flash(p,scale*(shot?16:42),scale*5.6f,shot?.15f:kill?.56f:.26f);
            int count=Mathf.CeilToInt((shot?4:10)*scale);
            for(int i=0;i<count;i++){
                var v=Random.insideUnitSphere;
                Puff(flame,p+v*scale*.32f,v*scale*1.83f+Vector3.up*1.32f,scale*(shot?1.15f:2.1f),
                    shot?.16f:kill?.73f:.38f,i%3==0?new Color(1,.89f,.51f):Fire);
                Puff(sparks,p,v*(kill?11:7)+Vector3.up*3.2f,.146f,shot?.22f:.68f,Gold);
                if(i%2==0)Puff(clouds,p+v*scale*.45f,v*scale*.81f+Vector3.up*1.8f,
                    scale*1.52f,shot?.68f:kill?2.1f:1.17f,(kill?Ink:Ash).Opacity(kill?.84f:.64f));
            }
        }
    }
}
