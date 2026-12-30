using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Strait
{
    // The collection in the scene is the source for reused, fully textured coastal props.
    // Alternate layouts replace its playable interior and keep the same cliff perimeter.
    sealed partial class CoastalStage
    {
        readonly Transform basin, extras;
        readonly Light sun;
        readonly Material shore;
        readonly MeshRenderer ground;
        readonly Material original;
        readonly MeshFilter groundFilter;
        readonly Mesh coastMesh,wholeCoast;
        readonly TrackBed imprints;
        readonly Dictionary<string,GameObject> source=new();
        readonly Headland headland;
        readonly List<GameObject> interior=new();
        readonly List<GameObject> border=new();
        readonly Transform drone,left,right;
        readonly GameObject beacon;
        readonly Material ally,foe;
        readonly Renderer[][] towers=new Renderer[3][];
        readonly int[] owners={-2,-2,-2};
        Transform ferry,receiver;
        bool showing;
        FieldLayout field;
        System.Random random;
        public Vector2 ShipPosition=>ferry?ferry.position.XZ():default;
        public CoastalStage(Transform parent,Transform basin,Material ally,Material foe){
            this.basin=basin;this.ally=ally;this.foe=foe;
            extras=new GameObject("Field scenery").transform;
            extras.SetParent(parent,false);
            sun=GameObject.Find("Sun | 08.15")?.GetComponent<Light>();
            ground=basin.Find("Coast").GetComponent<MeshRenderer>();
            original=ground.sharedMaterial;
            groundFilter=ground.GetComponent<MeshFilter>();
            coastMesh=groundFilter.sharedMesh;wholeCoast=Horizon(coastMesh);
            imprints=new TrackBed(parent);
            shore=new Material(Resources.Load<Shader>("Ground/Tide"));
            shore.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));
            shore.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
            headland=new Headland();
            foreach(Transform prop in basin){
                string name=prop.name;
                if(name=="Coast")continue;
                if(name=="Beacon"||name=="Ore"){prop.gameObject.SetActive(false);continue;}
                if(!source.ContainsKey(name))source.Add(name,prop.gameObject);
                bool outside=Mathf.Abs(prop.position.x)>48||Mathf.Abs(prop.position.z)>35;
                (outside?border:interior).Add(prop.gameObject);
                prop.gameObject.SetActive(false);
            }
            beacon=Resources.Load<GameObject>("Forces/Beacon");
            drone=Object.Instantiate(Resources.Load<GameObject>("Forces/Skua"),parent).transform;
            left=drone.Find("RotorL");right=drone.Find("RotorR");drone.gameObject.SetActive(false);
        }
        // The orthographic lens can see past the original 146 m patch at maximum zoom.
        // Extend the mesh on the GPU-facing copy only. The exact playable surface stays put.
        static Mesh Horizon(Mesh original){
            var expanded=Object.Instantiate(original);expanded.name="Offshore shelf";
            var coords=expanded.vertices;
            for(int i=0;i<coords.Length;i++){
                var point=coords[i];var edge=Mathf.Max(Mathf.Abs(point.x),Mathf.Abs(point.z));
                if(edge>63){
                    float spread=1+Mathf.Pow((edge-63)*.1f,2)*3;
                    point.x*=spread;point.z*=spread;
                }
                float coast=Mathf.Max(Mathf.Abs(point.z)-33,Mathf.Abs(point.x)-49);
                if(coast>0)point.y=Mathf.Lerp(point.y,-.024f,Mathf.SmoothStep(0,1,coast*.16f));
                coords[i]=point;
            }
            expanded.vertices=coords;expanded.RecalculateNormals();expanded.RecalculateBounds();
            return expanded;
        }
        public void Impact(ActionFx what,Vector2 position,Kind kind)=>imprints.Impact(what,position,kind);
        public void Draw(Camera lens,float zoom){
            if(showing&&lens.enabled)headland.Draw(lens,zoom);
        }
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        Transform Prop(string id,Vector2 p,float size,float angle=0,float elevation=0){
            if(!source.TryGetValue(id,out var template))source[id]=template=Resources.Load<GameObject>("Forces/"+id);
            var t=Object.Instantiate(template,extras,false).transform;
            t.name=id;t.SetPositionAndRotation(field.World(p,elevation),Quaternion.Euler(0,angle,0));
            t.localScale=Vector3.one*size;
            t.gameObject.SetActive(true);return t;
        }
        void Landscape(Skirmish s){
            random=new System.Random(175+(int)s.plan.sector);
            bool port=s.plan.sector==Sector.Harbour;
            int number=0;
            foreach(var rock in s.layout.rocks){
                Vector2 v=rock;
                int site=number++%(s.layout.rocks.Length/2);
                if(port&&site%3!=2){
                    // Opposing lanes have the same silhouettes and footprints. The painted
                    // sides alternate to distinguish the stacks from live red armour.
                    bool twin=site==1||site==4||site==6||site==9;
                    float yaw=(site==7?0:90)+(v.x>0?180:0);
                    Prop(twin?"Pallet":"Freight",v,Mathf.Min(1.152f,rock.z*.375f),yaw);
                    continue;
                }
                Prop("Moss"+random.Next(1,7),v,rock.z*.757f,Range(0,360),-.14f);
                for(int j=0;j<8;j++){
                    float a=(j*.785398f)+Range(-.22f,.22f);
                    var p=v+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rock.z*Range(.71f,.89f);
                    if(j%3==0&&!port&&Mathf.Abs(.877f*p.y-.48f*p.x)>3.38f&&Mathf.Abs(.964f*p.x-.267f*p.y)>2.34f)
                        Prop("Pine"+random.Next(1,4),p,Range(.67f,1.18f),j*83,-.035f);
                    else Prop("Moss"+random.Next(1,7),p,Range(.51f,1.19f),j*47,-.084f);
                }
            }
            if(port){
                Prop("Terminal",new Vector2(-28,-37.35f),1,0);
                ferry=Prop("WhiteGull",new Vector2(-28,-43.33f),1.03f,90);
                receiver=ferry.Find("Rotor");
                // The apron starts beyond the northern movement boundary. The southern
                // shipping lane is clear so the evacuation boat can travel its full route.
                foreach(float x in new[]{-33f,-7f,20f})Prop("Quay",new Vector2(x,37.75f),1,0);
                for(int j=0;j<2;j++){
                    foreach(float x in new[]{-25f,1f,29f}){
                        Prop(j==0?"Pallet":"Freight",new Vector2(x+j*5,35.42f),1.06f,90+j*180);
                    }
                    Prop(j==0?"Freight":"Pallet",new Vector2(4+j*5,-35.6f),.94f,90);
                }
            }
        }
        public void Setup(Skirmish s){
            bool play=s.phase!=Phase.Briefing;
            drone.gameObject.SetActive(false);
            if(!play&&!showing)return;
            showing=play;field=imprints.layout=s.layout;
            headland.Clear();
            foreach(Transform child in extras){child.gameObject.SetActive(false);Object.Destroy(child.gameObject);}
            ferry=receiver=null;
            imprints.Clear();
            bool delta=play&&s.plan.Wide;
            bool reach=play&&s.plan.FreeStart;
            if(reach)PrepareReach();else if(delta)PrepareEstuary();
            groundFilter.sharedMesh=reach?promontory:delta?shelf:play?wholeCoast:coastMesh;
            ground.sharedMaterial=reach?reaches:delta?estuary:play?shore:original;
            foreach(var prop in border){
                bool active=play&&!delta;
                if(play&&s.plan.sector==Sector.Harbour){
                    Vector3 p=prop.transform.position;
                    // Keep the crane tracks, their approach and the passenger pier clear.
                    if(p.z>=34&&Mathf.Abs(p.x)<43||p.z<=-34&&(p.x>0&&p.x<14||Mathf.Abs(p.x+28)<10))active=false;
                }
                if(active!=prop.activeSelf)prop.SetActive(active);
            }
            bool initial=play&&s.plan.sector==Sector.Basin;
            foreach(var prop in interior)if(prop.activeSelf!=initial)prop.SetActive(initial);
            bool snow=play&&s.plan.sector==Sector.Glacier,port=play&&s.plan.sector==Sector.Harbour;
            if(sun){
                sun.color=snow?new Color(.94f,.965f,1):port?new Color(1,.697f,.45f):new Color(1,.89f,.725f);
                sun.intensity=snow?1.94f:port?2.01f:2.24f;
                sun.transform.rotation=snow?Quaternion.Euler(34,239,0):port?Quaternion.Euler(24,48,0):Quaternion.Euler(36,359,0);
            }
            RenderSettings.ambientSkyColor=snow?new Color(.55f,.68f,.87f):port?new Color(.67f,.752f,.916f):new Color(.749f,.835f,.973f);
            RenderSettings.ambientEquatorColor=port?new Color(.618f,.685f,.816f):new Color(.612f,.702f,.761f);
            Shader.SetGlobalFloat("_StraitSnow",snow?1:0);
            if(!play)return;
            shore.SetVector("_Ferry",new Vector4(200,200,0,0));
            shore.SetFloat("_Region",(float)s.plan.sector);
            if(reach)Headwaters(s);
            else if(delta)Marshes(s);
            else if(!initial)Landscape(s);
            for(int i=0;i<s.layout.ore.Length;i++)Prop(s.layout.Rich(i)?"Motherlode":"Vein",s.layout.ore[i],.94f+(i%3)*.049f,i*109);
            headland.Gather(basin);headland.Gather(extras);
            for(int j=0;j<s.points.Length;j++){
                var mount=Object.Instantiate(beacon,extras,false);
                mount.transform.position=s.layout.World(s.points[j].pos);
                towers[j]=mount.GetComponentsInChildren<Renderer>();owners[j]=-2;
            }
        }
        public void Update(Skirmish s,float dt){
            if(!showing)return;
            imprints.Update(s);
            for(int j=0;j<s.points.Length;j++){
                int owner=s.points[j].owner;if(owner==owners[j])continue;
                owners[j]=owner;
                foreach(var r in towers[j])r.sharedMaterial=owner<0||owner==s.player?ally:foe;
            }
            if(ferry){
                float t=s.plan.mode==Operation.Lifeline?Mathf.SmoothStep(0,1,Mathf.Clamp01((s.time-44)/166)):
                    Mathf.SmoothStep(0,1,Mathf.PingPong(s.time/96,1));
                bool crossing=s.plan.mode==Operation.Lifeline;
                float rate=crossing?Mathf.Clamp01((s.time-44)*.17f):1;
                float x=Mathf.Lerp(-28,38,t),z=-43.38f+.12f*Mathf.Sin(s.time*.36f);
                ferry.SetPositionAndRotation(new Vector3(x,.05f*Mathf.Sin(s.time*1.3f),z),Quaternion.Euler(.84f*Mathf.Cos(s.time),90,.7f*Mathf.Sin(s.time*.41f)));
                receiver.Rotate(0,dt*95,0);
                shore.SetVector("_Ferry",new Vector4(x,z,rate,0));
            }
            float remain=s.radarUntil[s.player]-s.time;
            bool scanning=remain>0;
            if(drone.gameObject.activeSelf!=scanning)drone.gameObject.SetActive(scanning);
            if(!scanning)return;
            float a=(10-remain)*.81f;
            var orbit=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*8;
            var at=s.sweep[s.player]+orbit;
            float h=6+Mathf.Pow(Mathf.Max(0,Mathf.Abs(5-remain)-3.4f),2)*3.3f;
            drone.SetPositionAndRotation(s.layout.World(at,h),Quaternion.Euler(3,-a*Mathf.Rad2Deg,14));
            left.Rotate(0,880*dt,0);right.Rotate(0,-880*dt,0);
        }
        public void Dispose(){Object.Destroy(promontory);Object.Destroy(reaches);Object.Destroy(shelf);Object.Destroy(estuary);headland.Dispose();imprints.Dispose();Object.Destroy(wholeCoast);Object.Destroy(shore);Shader.SetGlobalFloat("_StraitSnow",0);}
    }
}
