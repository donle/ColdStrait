using UnityEngine;
using System.Collections.Generic;
using static Strait.Palette;
using Object=UnityEngine.Object;

namespace Strait
{
    // Unity scene projection: one prefab per unit, with separately articulated parts.
    public sealed class FrontView
    {
        public sealed class Model
        {
            public GameObject root;
            public Transform turret,barrel,rotor,cargo,ring;
            public Renderer[] surfaces;
            public bool flashing;
        }
        sealed class Spark {
            public Transform tr;
            public Vector3 velocity;
            public float life,max,size;
        }
        readonly Transform root;
        readonly Material signal,red,shadow,cover;
        readonly MaterialPropertyBlock paint=new();
        readonly Texture2D veil;
        readonly Color32[] pixels=new Color32[128*128];
        readonly bool[] surveyed=new bool[128*128];
        readonly Dictionary<Troop,Model> models=new();
        readonly List<Troop> remove=new();
        readonly List<Transform> shells=new();
        readonly Spark[] pool=new Spark[200];
        int ptr;
        float reveal;
        GameObject ghost;
        Kind showing;
        Transform footprint;
        readonly Transform pointer;
        readonly Transform territory;
        float pulse;
        readonly Dictionary<string,GameObject> source=new();

        public FrontView(Transform parent) {
            root=parent;
            signal=Resources.Load<Material>("Models/Signal");red=Resources.Load<Material>("Models/Cinder");
            var shader=Resources.Load<Shader>("Ground/Cover");
            cover=new Material(shader);shadow=new Material(shader);
            veil=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            cover.SetTexture("_BaseMap",veil);
            var ao=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<4096;i++) {
                float radius=new Vector2(i%64-31.5f,i/64-31.5f).magnitude/31.5f;
                ao.SetPixel(i%64,i/64,Dark.Opacity(.62f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,radius)))));
            }
            ao.Apply();shadow.SetTexture("_BaseMap",ao);
            Flat(root,"Recon",128,.006f,cover);
            pointer=Circle(root,1,Gold,.108f);
            pointer.gameObject.SetActive(false);
            territory=Circle(root,4.23f,Gold,.131f);
            for(int i=0;i<pool.Length;i++){
                var o=Solid("Particle");o.gameObject.SetActive(false);
                pool[i]=new Spark{tr=o};
            }
        }
        public void Dispose(){
            Object.Destroy(cover);Object.Destroy(veil);Object.Destroy(shadow.GetTexture("_BaseMap"));Object.Destroy(shadow);
        }
        public void Clear(){
            foreach(var m in models.Values)Object.Destroy(m.root);
            models.Clear();System.Array.Clear(surveyed,0,surveyed.Length);reveal=0;
            foreach(var s in pool){s.life=0;s.tr.gameObject.SetActive(false);}
            if(ghost)Object.Destroy(ghost);
            foreach(var t in shells)t.gameObject.SetActive(false);
            pulse=0;
        }
        Transform Solid(string label){
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=label;o.transform.SetParent(root,false);
            Object.Destroy(o.GetComponent<Collider>());
            var r=o.GetComponent<Renderer>();r.sharedMaterial=signal;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return o.transform;
        }
        static void Flat(Transform par,string label,float size,float height,Material mat){
            var o=GameObject.CreatePrimitive(PrimitiveType.Quad);o.name=label;
            Object.Destroy(o.GetComponent<Collider>());
            var r=o.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var t=o.transform;t.SetParent(par,false);t.localPosition=Vector3.up*height;
            t.localRotation=Quaternion.Euler(90,0,0);t.localScale=Vector3.one*size;
        }
        void Tint(Renderer r,Color c){
            paint.Clear();paint.SetColor("_BaseColor",c);r.SetPropertyBlock(paint);
        }
        Transform Circle(Transform parent,float radius,Color c,float width){
            var o=new GameObject("Perimeter",typeof(LineRenderer));
            o.transform.SetParent(parent,false);
            o.transform.localPosition=Vector3.up*.105f;
            var l=o.GetComponent<LineRenderer>();l.sharedMaterial=signal;l.loop=true;
            l.positionCount=64;l.useWorldSpace=false;l.widthMultiplier=width;l.numCornerVertices=2;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<64;i++)l.SetPosition(i,Quaternion.Euler(0,i*5.625f,0)*Vector3.forward*radius);
            Tint(l,c);return o.transform;
        }
        public void Mark(Vector2 pos,Color color){
            pointer.position=pos.Ground(.15f);Tint(pointer.GetComponent<Renderer>(),color);pulse=.66f;
        }
        GameObject Make(Kind kind) {
            string path=kind.ToString();
            if(!source.TryGetValue(path,out var go))source[path]=go=Resources.Load<GameObject>("Models/"+path);
            var clone=Object.Instantiate(go,root);clone.name=path;
            return clone;
        }
        public void Preview(Kind? kind,Vector2 at,bool valid){
            if(!kind.HasValue){if(ghost)ghost.SetActive(false);return;}
            if(!ghost||showing!=kind){
                if(ghost)Object.Destroy(ghost);
                showing=kind.Value;ghost=Make(showing);
                footprint=Circle(ghost.transform,showing.Info().radius*1.35f,Aqua,.155f);
            }
            ghost.SetActive(true);ghost.transform.position=at.Ground(.13f);
            Tint(footprint.GetComponent<Renderer>(),valid?Aqua:Enemy);
            foreach(var r in ghost.GetComponentsInChildren<MeshRenderer>())
                Tint(r,valid?new Color(.4f,1.65f,1.18f):new Color(2,.21f,.11f));
        }
        Model Add(Troop u){
            var go=Make(u.kind);var t=go.transform;var m=new Model{root=go,turret=t.Find("Turret"),barrel=t.Find("Turret/Barrel"),
                rotor=t.Find("Rotor"),cargo=t.Find("Cargo"),surfaces=go.GetComponentsInChildren<Renderer>()};
            if(u.side==1)foreach(var r in m.surfaces)r.sharedMaterial=red;
            Flat(t,"Contact",u.spec.radius*3.48f,.033f,shadow);
            m.ring=Circle(t,u.spec.radius*1.33f,u.side==0?Aqua:Enemy,.094f);
            models.Add(u,m);return m;
        }
        void Fog(Skirmish state){
            for(int i=0;i<pixels.Length;i++){
                Vector2 p=new Vector2(i%128-63.5f,i/128-63.5f);
                float outer=state.owner==0?18-p.magnitude:-99;
                foreach(var u in state.units){
                    if(u.side!=0 || !u.alive || u.constructing)continue;
                    float d=(u.kind==Kind.Relay && state.Low()?10:u.sight)-Vector2.Distance(p,u.pos);
                    outer=Mathf.Max(d,outer);if(outer>3)break;
                }
                if(outer>0)surveyed[i]=true;
                pixels[i]=Dark.Opacity(Mathf.SmoothStep(0,surveyed[i]?.39f:.69f,Mathf.InverseLerp(3,-3,outer)));
            }
            veil.SetPixels32(pixels);veil.Apply(false);
        }
        public void Sync(Skirmish s,Troop hover,float dt){
            reveal-=dt;
            if(reveal<=0){Fog(s);reveal=.18f;}
            foreach(var pair in models)if(!pair.Key.alive){Object.Destroy(pair.Value.root);remove.Add(pair.Key);}
            foreach(var k in remove)models.Remove(k);remove.Clear();
            foreach(var u in s.units){
                if(!u.alive)continue;
                if(!models.TryGetValue(u,out var m))m=Add(u);
                if(m.root.activeSelf!=u.visible)m.root.SetActive(u.visible);
                if(!u.visible)continue;
                var t=m.root.transform;
                float pitch=Mathf.Sin(u.travel*4.8f)*u.motion*1.32f;
                float bob=u.building?0:Mathf.Sin(u.travel*6.4f)*.034f*u.motion+.007f*Mathf.Sin(s.time*3+u.pos.x);
                t.SetPositionAndRotation(u.pos.Ground(bob),Quaternion.Euler(pitch,u.heading,0));
                t.localScale=new Vector3(1,u.constructing?.1f+u.ready*.9f:1,1);
                m.ring.gameObject.SetActive(u.selected||u==hover);
                if(m.rotor&&!u.constructing&&!s.Low(u.side))m.rotor.Rotate(0,dt*53,0);
                if(m.turret)m.turret.rotation=Quaternion.Euler(0,u.aim,0);
                if(m.barrel)m.barrel.localPosition=Vector3.back*(.302f*Mathf.Clamp01(1-(u.spec.cooldown-u.cooldown)*6));
                if(m.cargo)m.cargo.localScale=new Vector3(1,.024f+u.ore/340f,1);
                bool flash=u.hit>.044f;
                if(flash!=m.flashing){
                    m.flashing=flash;foreach(var r in m.surfaces)if(flash)Tint(r,new Color(2.3f,1.21f,.8f));else r.SetPropertyBlock(null);
                }
                if(u.hp<u.spec.hp*.35f&&!u.constructing && Random.value<dt*5)
                    Spray(u.pos.Ground(u.building?3:1.72f),1,.39f,Ash,.66f);
                if(u.motion>.3f && Random.value<dt*9)
                    Spray(t.position-t.forward*1.48f+Vector3.up*.19f,2,.18f,Sand,.35f);
            }
            Tint(territory.GetComponent<Renderer>(),s.owner==0?Aqua:s.owner==1?Enemy:Gold);
            pulse-=dt;pointer.gameObject.SetActive(pulse>0);
            if(pulse>0)pointer.localScale=Vector3.one*(.54f+pulse*2.25f);
            int count=0;
            foreach(var shot in s.shots){
                if(!shot.source.visible&&!shot.victim.visible)continue;
                if(count==shells.Count)shells.Add(Solid("Tracer"));
                Transform t=shells[count++];t.gameObject.SetActive(true);t.position=shot.Position;
                var dir=shot.end-shot.start;
                if(dir.sqrMagnitude>.0001f)t.rotation=Quaternion.LookRotation(dir.Ground());
                t.localScale=new Vector3(.12f,.12f,shot.source.kind==Kind.Volley?1.53f:.97f);
                Tint(t.GetComponent<Renderer>(),shot.source.side==0?Gold*2:Fire*2);
                if(shot.source.kind==Kind.Volley&&dt>0)Spray(t.position,1,.186f,Silver,.48f);
            }
            for(int i=count;i<shells.Count;i++)shells[i].gameObject.SetActive(false);
            foreach(var e in pool)if(e.life>0){
                e.life-=dt;
                if(e.life<=0){e.tr.gameObject.SetActive(false);continue;}
                e.tr.position+=e.velocity*dt;e.velocity+=Vector3.down*(dt*5);
                e.tr.Rotate(99*dt,135*dt,64*dt);
                e.tr.localScale=Vector3.one*(e.size*(.08f+.92f*e.life/e.max));
            }
        }
        public void Spray(Vector3 pos,int n,float size,Color c,float duration) {
            for(int j=0;j<n;j++){
                var e=pool[ptr++%pool.Length];
                e.tr.position=pos;e.tr.gameObject.SetActive(true);
                e.size=size*Random.Range(.54f,1.43f);e.tr.localScale=Vector3.one*e.size;
                e.velocity=Random.insideUnitSphere*(n>8?5:1.3f)+Vector3.up*Random.Range(1.3f,4.8f);
                e.life=e.max=duration*Random.Range(.7f,1.27f);
                Tint(e.tr.GetComponent<Renderer>(),c);
            }
        }
        public void Hit(ActionFx what,Vector2 p,Kind k){
            if(what==ActionFx.Shot)Spray(p.Ground(k==Kind.Volley?2.91f:1.56f),5,.29f,Gold*2.3f,.145f);
            if(what==ActionFx.Build||what==ActionFx.Capture)Spray(p.Ground(.37f),21,.31f,Aqua,.79f);
            if(what==ActionFx.Income)Spray(p.Ground(2.5f),10,.239f,Gold,.67f);
            if(what==ActionFx.Destroy||what==ActionFx.Impact){
                float power=what==ActionFx.Destroy?(k.Info().speed==0?4.8f:2.72f):1;
                Spray(p.Ground(.98f),(int)(13*power),.311f*power,Fire*1.9f,.35f);
                Spray(p.Ground(1.12f),(int)(9*power),.463f*power,Ash,.81f);
                Spray(p.Ground(1.18f),(int)(6*power),.259f*power,Gold*2.6f,.254f);
            }
        }
    }
}
