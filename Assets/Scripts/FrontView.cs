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
            public RifleMotion rifle;
            public SkinnedMeshRenderer march;
            public EquipmentMotion machinery;
            public Transform turret,rotor,cargo,ring;
            public FieldInfantry field;
            public Renderer[] surfaces;
            public float animationDebt;

        }
        readonly FieldFx effects;
        readonly MarchingKit rifleKit=Resources.Load<MarchingKit>("Front/RifleMarch");
        readonly MarchingKit antiTankKit=Resources.Load<MarchingKit>("Front/GrenadierMarch");
        bool distantInfantry;
        readonly CompanyView company;
        public int Instanced=>company.Count;
        public void Detail(float zoom,Camera lens=null){
            company.Detail(zoom,lens);
            float boundary=FrameBudget.Economical?8:QualitySettings.lodBias>=1.9f?15:11.6f;
            distantInfantry=zoom>(distantInfantry?boundary-1:boundary+.5f);
        }
        readonly GameObject deck;
        readonly Material slate;
        public bool Workshop {get;private set;}=true;
        // Fit the silhouette of a manually rotated vehicle or building inside the UI.
        // Inspect only the active exhibit, never the battle, and reuse the fit while stationary.
        MeshFilter[] exhibitMeshes;
        readonly List<Vector3> coordinates=new();
        (float yaw,float tilt,float space,RiflePreview pose) lastAngle;
        float fit;
        public float InspectionSize(float yaw,float tilt,float height,float space){
            if(exhibitMeshes==null)return 0;
            var key=(yaw,tilt,space,PreviewMode);
            if(fit>0 && key==lastAngle)return fit;
            lastAngle=key;
            var frame=Matrix4x4.TRS(BattleCommand.Turntable.Ground(height),
                Quaternion.Euler(tilt,yaw,0),Vector3.one).inverse;
            float width=0,above=0,below=0;
            foreach(var part in exhibitMeshes){
                var mesh=part.sharedMesh;
                if(!mesh || !mesh.isReadable)continue;
                var transform=frame*part.transform.localToWorldMatrix;
                mesh.GetVertices(coordinates);
                for(int i=0;i<coordinates.Count;i++){
                    var p=transform.MultiplyPoint3x4(coordinates[i]);
                    width=Mathf.Max(width,Mathf.Abs(p.x));
                    above=Mathf.Max(above,p.y);
                    below=Mathf.Max(below,-p.y);
                }
            }
            // Reserve the top buttons and bottom command strip. The target sits slightly
            // above centre so there is more room below the subject than above it.
            float lift=.038f*Mathf.Cos(tilt*Mathf.Deg2Rad);
            float vertical=Mathf.Max(above/(.762f-lift),below/(.70f+lift));
            fit=Mathf.Max(width/Mathf.Max(.21f,space-.064f),vertical);
            return fit;
        }
        public void Stage(bool brief,Kind exhibit){
            deck.SetActive(brief&&Workshop);
            if(!brief)return;
            float radius=exhibit switch {
                Kind.Kite=>2.37f,Kind.Mule=>3.546f,Kind.Volley=>3.19f,Kind.Lancer=>3.01f,
                Kind.Bastion=>4.523f,Kind.Barracks=>3.882f,Kind.Dynamo=>3.539f,
                Kind.Foundry=>5.143f,Kind.Smelter=>4.893f,Kind.Relay=>3.563f,
                Kind.Cutter=>2.89f,Kind.Torpedo=>2.81f,Kind.Monitor=>3.77f,Kind.Ferry=>3.19f,
                Kind.Battery=>2.94f,Kind.Derrick=>3.71f,Kind.Shipyard=>5.85f,
                Kind.Sentry=>2.543f,Kind.Beacon=>2.846f,_=>.827f};
            var centre=BattleCommand.Turntable;
            slate.SetVector("_Plate",new Vector4(centre.x,centre.y,radius,0));
        }
        public void Floor(Kind kind){Workshop=!Workshop;Stage(true,kind);}
        public RiflePreview PreviewMode {get;set;}
        public System.Action<Kind> PreviewShot;
        readonly Material foe=Resources.Load<Material>("Forces/Cinder"),ally=Resources.Load<Material>("Forces/Fjord");
        CoastalStage coast;
        TideSurface tides;
        public void InstallPost(Transform basin){
            if(basin)coast=new CoastalStage(root,basin,ally,foe);
        }
        public void Configure(Skirmish s){
            match=s;effects.layout=flights.layout=s.layout;
            veilSurface.transform.localScale=Vector3.one*(s.plan.FreeStart?384:256);
            fogTerrain.Follow(s.layout);
            coast?.Setup(s);
            if(s.plan.Sea){
                company.LoadFleet(ally,foe);
                tides??=new TideSurface(root);
                tides.Setup(s);s.onSinking=tides.Sink;
                foreach(var kind in Skirmish.SeaSites)Prefab(kind);
                foreach(var kind in Skirmish.ShipTypes)Prefab(kind);
            }else tides?.Clear();
            for(int j=0;j<territories.Length;j++){
                bool show=s.phase!=Phase.Briefing&&j<s.points.Length;
                territories[j].gameObject.SetActive(show);
                if(show){territories[j].position=s.points[j].pos.Ground(.112f);postTerrain[j].Follow(s.layout);}
            }
            veilSurface.enabled=s.phase!=Phase.Briefing;
            cover.SetVector("_Extents",s.plan.FreeStart?new Vector4(116,92,1,0):s.layout.Large?new Vector4(110,75,0,0):new Vector4(40,30.8f,0,0));
            if(s.plan.FreeStart){
                cover.SetTexture("_Coast",Resources.Load<Texture2D>(s.plan.Sea?"Ground/TideSurvey":"Ground/ReachSurvey"));
                ShoreGuide.For(s.layout,s.plan.Capture);
            }
            local=s.player;
            flights.player=s.player;
            if(s.plan.Wide&&s.phase!=Phase.Briefing){
                // Load the detail assets while setting up the map. The first
                // zoom into a crowded fight should only instantiate the rigs.
                Prefab(Kind.Lancer);Prefab(Kind.Lancer,rival:true);
                Prefab(Kind.Kite);Prefab(Kind.Volley);
                Prefab(Kind.Rifle);Prefab(Kind.Grenadier);
            }
        }
        public Vector2 Ship=>coast?.ShipPosition??default;
        public void DrawScenery(Camera lens,float zoom){
            flights.Prepare(lens);
            coast?.Draw(lens,zoom);company.Draw(lens);
        }
        public void Range(Troop unit,bool preview,Vector2 point){
            bool show=preview||unit!=null;
            if(reachGuide.enabled!=show)reachGuide.enabled=show;
            if(!show)return;
            var site=preview?point:unit.pos;
            float radius=preview?Kind.Sentry.Info().reach:unit.weapon?unit.spec.reach:match.Vision(unit);
            if(!preview&&unit.kind==Kind.Relay&&match.Low(unit.side))radius=10;
            reachGuide.transform.position=site.Ground(.136f);
            reachGuide.transform.localScale=Vector3.one*(2.4f*radius);rangeTerrain.Follow(match.layout);
            Tint(reachGuide,preview?Gold:unit.side==local?Aqua:Enemy);
        }
        public void Target(Support ability,Vector2 at){
            bool show=ability!=Support.None;
            target.gameObject.SetActive(show);
            if(!show)return;
            target.position=at.Ground(.19f);
            target.localScale=Vector3.one*(2.4f*(ability==Support.Sweep?19:8));aimTerrain.Follow(match.layout);
            Tint(target.GetComponent<Renderer>(),ability==Support.Sweep?Aqua:Mint);
        }
        readonly Transform root;
        readonly Material signal,red,shadow,cover;
        readonly Material[] stencils=new Material[5];
        readonly SurveyGrid survey;
        Skirmish match;
        readonly MaterialPropertyBlock paint=new();
        readonly Texture2D veil;
        readonly Color32[] pixels=new Color32[256*256];
        readonly bool[] surveyed=new bool[256*256];
        readonly Dictionary<Troop,Model> models=new();
        // Keep a short reserve per side and type. A destroyed tank is never
        // rented to a different faction or to the rotating gallery model.
        readonly Stack<Model>[] reserve=new Stack<Model>[Manual.Specs.Length*2];
        // The delta can lose a whole wave while the camera is on the other
        // shore. Retain a bounded share of that wave for the next close-up.
        const int SmallLimit=28, LargeLimit=112;
        int stored;
        internal int Created{get;private set;}
        internal int Reused{get;private set;}
        static int Rack(Troop u)=>(int)u.kind*2+u.side;
        void Retire(Troop u,Model model){
            if(!u.building&&stored<(match.plan.Wide?LargeLimit:SmallLimit)&&match.phase!=Phase.Briefing){
                int perType=match.plan.Wide&&u.kind!=Kind.Mule?18:4;
                var rack=reserve[Rack(u)]??=new Stack<Model>(perType);
                if(rack.Count<perType){
                    model.root.SetActive(false);
                    rack.Push(model);stored++;return;
                }
            }
            Object.Destroy(model.root);
        }
        void EmptyReserve(){
            foreach(var rack in reserve){
                if(rack==null)continue;
                while(rack.Count>0)Object.Destroy(rack.Pop().root);
            }
            stored=Created=Reused=0;
        }
        readonly List<Troop> remove=new();
        readonly FlightView flights;
        float reveal;
        GameObject ghost;
        Kind showing;
        Transform footprint;
        readonly Transform pointer;
        readonly Transform[] territories=new Transform[3];
        readonly Transform target;
        readonly Renderer reachGuide;
        readonly Renderer veilSurface;
        readonly ReliefPanel fogTerrain,rangeTerrain,aimTerrain,pingTerrain;
        readonly ReliefPanel[] postTerrain=new ReliefPanel[3];
        readonly float[] exposure=new float[256*256];
        int local;
        MeshRenderer[] ghostParts;
        bool? validGhost;
        public bool RivalExhibit {get;set;}
        float pulse;
        readonly Dictionary<string,GameObject> source=new();

        public FrontView(Transform parent) {
            root=parent;company=new CompanyView(ally,foe);
            signal=Resources.Load<Material>("Models/Signal");red=Resources.Load<Material>("Models/Cinder");
            var shader=Resources.Load<Shader>("Ground/Cover");
            cover=new Material(shader);shadow=new Material(shader);
            cover.SetFloat("_Field",1);
            veil=new Texture2D(256,256,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            cover.SetTexture("_BaseMap",veil);
            var ao=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<4096;i++) {
                float radius=new Vector2(i%64-31.5f,i/64-31.5f).magnitude/31.5f;
                ao.SetPixel(i%64,i/64,Dark.Opacity(.62f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,radius)))));
            }
            ao.Apply();shadow.SetTexture("_BaseMap",ao);
            veilSurface=Flat(root,"Recon",256,.011f,cover);
            var ink=Resources.Load<Shader>("Ground/Stencil");
            for(int i=0;i<stencils.Length;i++){
                stencils[i]=new Material(ink){name="Range mark "+i};stencils[i].SetFloat("_Mode",i);
            }
            survey=new SurveyGrid(parent);
            pointer=Circle(root,1,Gold,3);
            pointer.gameObject.SetActive(false);
            for(int i=0;i<3;i++)territories[i]=Circle(root,6,Gold,1);
            target=Circle(root,1,Aqua,2);target.gameObject.SetActive(false);
            reachGuide=Flat(root,"Rangefinder",1,.14f,stencils[4]);
            reachGuide.enabled=false;
            fogTerrain=new ReliefPanel(veilSurface.transform,256,256);
            rangeTerrain=new ReliefPanel(reachGuide.transform,54,54);
            aimTerrain=new ReliefPanel(target,44,44);
            pingTerrain=new ReliefPanel(pointer,8,8);
            for(int i=0;i<3;i++)postTerrain[i]=new ReliefPanel(territories[i],16,16);
            effects=new FieldFx(parent);
            flights=new FlightView(parent,effects,signal,ally,foe);
            deck=GameObject.CreatePrimitive(PrimitiveType.Plane);
            deck.name="Inspection deck";
            Object.Destroy(deck.GetComponent<Collider>());
            deck.transform.SetParent(root,false);
            deck.transform.localScale=new Vector3(32,1,32);
            deck.transform.position=BattleCommand.Turntable.Ground(.013f);
            slate=new Material(Resources.Load<Shader>("Ground/Inspection"));
            slate.SetTexture("_Patina",ally.GetTexture("_Patina"));
            var surface=deck.GetComponent<MeshRenderer>();
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.sharedMaterial=slate;
        }
        public void Dispose(){
            EmptyReserve();
            fogTerrain.Dispose();rangeTerrain.Dispose();aimTerrain.Dispose();pingTerrain.Dispose();
            foreach(var panel in postTerrain)panel.Dispose();
            survey.Dispose();foreach(var decal in stencils)Object.Destroy(decal);
            tides?.Dispose();company.Dispose();coast?.Dispose();effects.Dispose();Object.Destroy(slate);Object.Destroy(cover);Object.Destroy(veil);Object.Destroy(shadow.GetTexture("_BaseMap"));Object.Destroy(shadow);
        }
        public void Clear(){
            exhibitMeshes=null;fit=0;EmptyReserve();company.Reset();
            foreach(var m in models.Values){m.root.SetActive(false);Object.Destroy(m.root);}
            models.Clear();System.Array.Clear(surveyed,0,surveyed.Length);reveal=0;
            effects.Clear();tides?.Clear();
            survey.Hide();if(ghost)Object.Destroy(ghost);ghost=null;
            flights.Clear();
            pulse=0;target.gameObject.SetActive(false);pointer.gameObject.SetActive(false);reachGuide.enabled=false;
        }
        static Renderer Flat(Transform par,string label,float size,float height,Material mat){
            var o=GameObject.CreatePrimitive(PrimitiveType.Quad);o.name=label;
            Object.Destroy(o.GetComponent<Collider>());
            var r=o.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var t=o.transform;t.SetParent(par,false);t.localPosition=Vector3.up*height;
            t.localRotation=Quaternion.Euler(90,0,0);t.localScale=Vector3.one*size;return r;
        }
        void Tint(Renderer r,Color c){
            paint.Clear();paint.SetColor("_BaseColor",c);r.SetPropertyBlock(paint);
        }
        Transform Circle(Transform parent,float radius,Color c,int style=0){
            var mark=Flat(parent,"Perimeter",radius*2.4f,.103f,stencils[style]);
            Tint(mark,c);return mark.transform;
        }
        public void Mark(Vector2 pos,Color color){
            pointer.position=pos.Ground(.15f);Tint(pointer.GetComponent<Renderer>(),color);pulse=.66f;
        }
        GameObject Prefab(Kind kind,bool previous=false,bool rival=false) {
            string path=rival&&!previous&&kind==Kind.Lancer?"Forces/Boreal":(previous?"Models/":"Forces/")+kind;
            if(!source.TryGetValue(path,out var go)){
                go=Resources.Load<GameObject>(path);
                if(!go&&!previous&&kind.Infantry())go=Prefab(kind,true);
                source[path]=go;
            }
            return go;
        }
        public bool HasOriginal(Kind kind)=>!kind.Marine()&&(!kind.Infantry()||Prefab(kind)!=Prefab(kind,true));
        GameObject Make(Kind kind,bool previous=false,bool rival=false) {
            var clone=Object.Instantiate(Prefab(kind,previous,rival),root);clone.name=kind.ToString();
            return clone;
        }
        public void Preview(Kind? kind,Vector2 at,bool valid,bool remote=false){
            if(!kind.HasValue){survey.Hide();if(ghost&&ghost.activeSelf)ghost.SetActive(false);return;}
            if(!ghost||showing!=kind){
                if(ghost)Object.Destroy(ghost);
                showing=kind.Value;ghost=Make(showing);validGhost=null;ghostParts=ghost.GetComponentsInChildren<MeshRenderer>(true);
                foreach(var part in ghostParts){
                    part.sharedMaterial=survey.ghost;
                    part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                footprint=Circle(ghost.transform,showing.Info().radius*1.2f,Aqua,2);
            }
            ghost.SetActive(true);ghost.transform.position=match.layout.OnSurface(showing,at,.13f);
            if(showing==Kind.Shipyard||showing==Kind.Battery){
                var dir=match.Sea.Port(at,0,12).Facing;
                ghost.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg,0);
            }
            var tint=valid?Aqua:Enemy;
            survey.Project(match,showing,at,tint,remote,valid);
            if(validGhost==valid)return;
            validGhost=valid;Tint(footprint.GetComponent<Renderer>(),tint);
        }
        Model Add(Troop u,bool brief){
            if(!brief&&!u.building&&reserve[Rack(u)] is {Count:>0} rack){
                var reuse=rack.Pop();stored--;Reused++;
                reuse.animationDebt=0;
                reuse.machinery?.ResetDrive();
                models.Add(u,reuse);
                return reuse;
            }
            Created++;
            bool old=brief&&!u.kind.Marine()&&PreviewMode==RiflePreview.Original;
            bool rival=brief?RivalExhibit:u.side!=local;
            var go=Make(u.kind,old,rival);
            var t=go.transform;
            var m=new Model{root=go,turret=t.Find("Turret"),
                rotor=t.Find("Rotor"),cargo=t.Find("Cargo"),surfaces=go.GetComponentsInChildren<Renderer>()};
            m.rifle=go.GetComponent<RifleMotion>();
            if(m.rifle){
                m.rifle.Team(rival?1:0);
                var kit=u.kind==Kind.Grenadier?antiTankKit:rifleKit;
                if(!brief&&kit)m.march=kit.Attach(t,rival?foe:ally);
            }
            else{
                if(u.kind.Infantry()){
                    m.field=new FieldInfantry(t,u.kind);
                    old=true;
                }else if(!old)m.machinery=new EquipmentMotion(t,m.surfaces,u.kind);
                if(rival)foreach(var r in m.surfaces)r.sharedMaterial=old?red:foe;
            }
            if(brief&&!u.kind.Infantry())exhibitMeshes=go.GetComponentsInChildren<MeshFilter>();
            Flat(t,"Contact",u.spec.radius*3.48f,.033f,shadow);
            m.ring=Circle(t,u.spec.radius*1.33f,rival?Enemy:Aqua);
            models.Add(u,m);return m;
        }
        // Stamp only each scout's bounding rectangle. Saturated interior pixels skip the square root.
        void Stamp(Vector2 centre,float radius){
            if(match.plan.FreeStart){centre*=2f/3;radius*=2f/3;}
            float cx=centre.x+127.5f,cz=centre.y+127.5f,r=radius+3;
            int x0=Mathf.Max(0,Mathf.CeilToInt(cx-r)),x1=Mathf.Min(255,Mathf.FloorToInt(cx+r));
            int z0=Mathf.Max(0,Mathf.CeilToInt(cz-r)),z1=Mathf.Min(255,Mathf.FloorToInt(cz+r));
            float inner=(radius-3)*(radius-3);
            for(int z=z0;z<=z1;z++){
                float dz=(z-cz)*(z-cz);
                for(int x=x0;x<=x1;x++){
                    int i=x+256*z;if(exposure[i]>=6)continue;
                    float d=(x-cx)*(x-cx)+dz;
                    if(d<inner)exposure[i]=6;
                    else if(d<r*r)exposure[i]=Mathf.Max(exposure[i],r-Mathf.Sqrt(d));
                }
            }
        }
        // Exploration is visual state, distinct from the live line-of-sight simulation.
        public byte[] SaveSurvey(){
            var bits=new byte[surveyed.Length/8];
            for(int i=0;i<surveyed.Length;i++)if(surveyed[i])bits[i>>3]|=(byte)(1<<(i&7));
            return bits;
        }
        public void RestoreSurvey(byte[] bits){
            if(bits==null||bits.Length!=surveyed.Length/8)return;
            for(int i=0;i<surveyed.Length;i++)surveyed[i]=(bits[i>>3]&(1<<(i&7)))!=0;
            reveal=0;
        }
        void Fog(Skirmish state){
            System.Array.Clear(exposure,0,exposure.Length);
            foreach(var post in state.points)if(post.owner==local)Stamp(post.pos,18);
            if(state.radarUntil[local]>state.time)Stamp(state.sweep[local],19);
            foreach(var u in state.units)if(u.side==local&&u.alive&&!u.constructing)
                Stamp(u.pos,state.Vision(u));
            for(int i=0;i<pixels.Length;i++){
                float f=exposure[i]/6;
                if(f>.5f)surveyed[i]=true;
                pixels[i]=new Color32(6,14,22,(byte)((surveyed[i]?100:174)*(1-f*f*(3-2*f))));
            }
            veil.SetPixels32(pixels);veil.Apply(false);
        }
        public void Sync(Skirmish s,Troop hover,float dt,float blend=1){
            company.Reset();effects.Update(s,dt);
            coast?.Update(s,dt);
            if(s.plan.Sea)tides.Update(s,dt,blend,company,effects);
            flights.BeginFrame();
            reveal-=dt;
            if(reveal<=0&&s.phase!=Phase.Briefing){Fog(s);reveal=.154f;}
            foreach(var pair in models)if(!pair.Key.alive){Retire(pair.Key,pair.Value);remove.Add(pair.Key);}
            foreach(var k in remove)models.Remove(k);remove.Clear();
            foreach(var u in s.units){
                if(!u.alive)continue;
                models.TryGetValue(u,out var m);
                if(!u.visible){
                    if(m!=null&&m.root.activeSelf)m.root.SetActive(false);
                    continue;
                }
                bool brief=s.phase==Phase.Briefing;
                var visual=brief?u.pos:Vector2.LerpUnclamped(u.previous,u.pos,blend);
                float facing=brief?u.heading:Mathf.LerpAngle(u.oldHeading,u.heading,blend);
                var location=s.layout.OnSurface(u.kind,visual);
                bool afloat=s.plan.Sea&&u.kind.Vessel()&&!brief;
                float seaMotion=(s.ticks+blend)*.058f+u.id*3.5567f;
                if(afloat)location.y+=.043f*Mathf.Sin(seaMotion);
                // Offscreen static buildings keep their model but skip belts,
                // rotor motion and steam until they approach the camera again.
                if(!brief&&s.plan.Wide&&u.building&&!u.weapon&&!u.constructing&&m!=null&&
                   m.root.activeSelf&&company.Outside(location,22))continue;
                if(!brief&&s.plan.Wide&&company.Use(u,m!=null&&m.root.activeSelf,location)){
                    if(m!=null&&m.root.activeSelf)m.root.SetActive(false);
                    company.Submit(u,u.side!=local,u.selected||u==hover,visual,location,facing,blend,s.layout);
                    if(!u.kind.Infantry()){
                        if(u.hp<u.spec.hp*.35f&&Random.value<dt*6)
                            effects.Smoke(location+Vector3.up*1.72f,1.74f,1.79f,Ink.Opacity(.75f),1.66f);
                        if(!afloat&&u.motion>.3f&&Random.value<dt*9){
                            var back=Quaternion.Euler(0,facing,0)*Vector3.back;
                            effects.Smoke(location+back*1.48f+Vector3.up*.19f,1.47f,.88f,Sand.Opacity(.46f),.45f);
                        }
                    }
                    continue;
                }
                m??=Add(u,brief);
                if(!m.root.activeSelf)m.root.SetActive(true);
                var t=m.root.transform;
                float pitch=Mathf.Sin(u.travel*4.8f)*u.motion*.52f;
                float bob=u.building||brief?0:Mathf.Sin(u.travel*6.4f)*.012f*u.motion;
                if(m.rifle){
                    if(m.march&&m.march.enabled!=distantInfantry){
                        m.march.enabled=distantInfantry;
                        foreach(var renderer in m.surfaces)renderer.enabled=!distantInfantry;
                    }
                    float yaw=brief||u.motion>.05f?facing:Mathf.LerpAngle(u.oldAim,u.aim,blend);
                    t.SetPositionAndRotation(location,Quaternion.Euler(0,yaw,0));
                    m.animationDebt+=dt;
                    float interval=u.motion>.01f||u.engaged?.03f:.065f;
                    if(brief||m.animationDebt>=interval||dt==0){
                        bool fired=m.rifle.Step(u,m.animationDebt,brief?PreviewMode:null);
                        m.animationDebt=0;
                        if(fired&&brief){
                            var socket=m.rifle.muzzle;
                            effects.Hit(ActionFx.Shot,u.pos,u.kind,socket.position);
                            flights.Demonstrate(u.kind,socket.position,socket.forward);
                            PreviewShot?.Invoke(u.kind);
                        }
                    }
                }else{
                    var rotation=Quaternion.Euler(pitch,facing,0);
                    if(afloat)rotation=Quaternion.Euler(.74f*Mathf.Sin(seaMotion+.42f)-u.motion*.86f,
                        facing,1.36f*Mathf.Cos(.792f*seaMotion));
                    else if(s.plan.Wide&&!u.building&&(s.plan.FreeStart||Mathf.Abs(visual.y)>27))
                        rotation=Quaternion.FromToRotation(Vector3.up,s.layout.Normal(visual))*rotation;
                    t.SetPositionAndRotation(location+Vector3.up*bob,rotation);
                }
                t.localScale=new Vector3(1,u.constructing?.1f+u.ready*.9f:1,1);
                m.ring.gameObject.SetActive(u.selected||u==hover);
                if(m.machinery!=null){
                    if(m.machinery.Step(s,u,dt,brief,PreviewMode)){
                        var start=m.machinery.Fire(u.kind);
                        effects.Hit(ActionFx.Shot,u.pos,u.kind,start);
                        flights.Demonstrate(u.kind,start,m.turret?m.turret.forward:t.forward);
                        if(brief)PreviewShot?.Invoke(u.kind);
                    }
                }else{
                    if(m.rotor&&!u.constructing&&!s.Low(u.side))m.rotor.Rotate(0,dt*53,0);
                    if(m.turret&&m.field==null)m.turret.rotation=Quaternion.Euler(0,u.aim,0);
                    if(m.cargo)m.cargo.localScale=new Vector3(1,brief?1:.024f+u.ore/340f,1);
                }
                if(m.field!=null&&m.field.Step(u,dt,blend,facing,brief?PreviewMode:null)){
                    var start=m.field.Muzzle;
                    effects.Hit(ActionFx.Shot,u.pos,u.kind,start);
                    flights.Demonstrate(u.kind,start,m.field.Direction);
                    PreviewShot?.Invoke(u.kind);
                }

                // Let the impact lights illuminate the physical material without hiding its detail.
                if(u.building && m.machinery!=null && !s.Low(u.side))
                    effects.Stack(u,dt,m.machinery.stackA,m.machinery.stackB,brief);
                if(!u.kind.Infantry() && u.hp<u.spec.hp*.35f&&!u.constructing && Random.value<dt*6)
                    effects.Smoke(s.layout.OnSurface(u.kind,u.pos,u.building?3:1.72f),1.74f,1.79f,Ink.Opacity(.75f),1.66f);
                if(!afloat&&!u.kind.Infantry() && u.motion>.3f && Random.value<dt*9)
                    effects.Smoke(t.position-t.forward*1.48f+Vector3.up*.19f,1.47f,.88f,(s.plan.sector==Sector.Glacier?Paper:Sand).Opacity(.46f),.45f);
            }
            if(s.phase!=Phase.Briefing)for(int i=0;i<s.points.Length;i++){
                var point=s.points[i];
                var fill=Mathf.Abs(point.control);
                int owner=point.owner;
                var shade=owner<0?Gold:owner==local?Aqua:Enemy;
                paint.Clear();
                paint.SetColor("_BaseColor",point.contested?Fire:shade);
                paint.SetColor("_Second",(point.control>=0?0:1)==local?Aqua:Enemy);
                paint.SetFloat("_Claim",fill>=1?0:fill);
                territories[i].GetComponent<Renderer>().SetPropertyBlock(paint);
            }
            pulse-=dt;pointer.gameObject.SetActive(pulse>0);
            if(pulse>0){pointer.localScale=Vector3.one*(2.4f*(.54f+pulse*2.25f));pingTerrain.Follow(s.layout);}
            flights.Preview(dt);
            foreach(var shot in s.shots){
                if(!shot.source.visible&&!shot.victim.visible)continue;
                var kind=shot.source.kind;
                if(!shot.muzzle.HasValue){
                    Vector3 start=s.layout.OnSurface(kind,shot.start,kind==Kind.Volley?2.91f:1.5f);
                    if(shot.source.visible){
                        if(company.Muzzle(shot.source,out var port))start=port;
                        else if(models.TryGetValue(shot.source,out var shooter)){
                            if(shooter.rifle)start=shooter.rifle.muzzle.position;
                            else if(shooter.field!=null)start=shooter.field.Muzzle;
                            else if(shooter.machinery!=null)start=shooter.machinery.Fire(kind);
                        }
                        effects.Hit(ActionFx.Shot,shot.source.pos,kind,start);
                    }
                    shot.muzzle=start;shot.exhaust=start;
                }
                flights.Draw(shot,shot.muzzle.Value,dt);
            }
            flights.EndFrame();
        }
        public void Hit(ActionFx what,Vector2 p,Kind k){
            if(what==ActionFx.Shot)return; // fired at the animated muzzle in Sync
            coast?.Impact(what,p,k);effects.Hit(what,p,k);
        }
    }
}
