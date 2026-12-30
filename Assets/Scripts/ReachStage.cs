using UnityEngine;
using UnityEngine.Rendering;

namespace Strait
{
    sealed partial class CoastalStage
    {
        Mesh promontory;
        Material reaches;
        ReachTerrain builtCoast;
        void PrepareReach(){
            if(builtCoast!=field.terrain){
                if(promontory)Object.Destroy(promontory);
                if(reaches)Object.Destroy(reaches);
                builtCoast=field.terrain;
                string layers=field.Naval?"Ground/Tide":"Ground/Reach";
                // One sample per navigation cell and a second ring beyond the
                // coastline. Keep the horizon covered at full zoom and rotation.
                const int width=387,depth=307;
                var vertices=new Vector3[width*depth];
                var uv=new Vector2[vertices.Length];
                var indices=new int[(width-1)*(depth-1)*6];
                int k=0;
                for(int z=0;z<depth;z++)for(int x=0;x<width;x++){
                    int i=x+z*width;
                    int u=x-width/2,v=z-depth/2;
                    bool border=x==0||z==0||x==width-1||z==depth-1;
                    int id=ReachTerrain.Cell(u,v);
                    float depthAt=border?-12:field.terrain.Bank(id);
                    float water=border||field.terrain.At(id)!=Surface.Ford?.767f:.026f;
                    float y=-.024f-(1-Mathf.SmoothStep(0,1,(depthAt+1.2f)*.54f))*water;
                    if(Mathf.Abs(u)==193)u=u<0?-925:925;
                    if(Mathf.Abs(v)==153)v=v<0?-925:925;
                    var p=new Vector2(u,v);
                    // The bridge deck lives on its own mesh. Leave a gap under
                    // the span so wakes, hulls and water remain below the road.
                    float rise=field.Elevation(p);
                    if(field.Naval)rise*=Mathf.SmoothStep(0,1,(depthAt-.1f)*.72f);
                    vertices[i]=p.Ground(y+rise);
                    uv[i]=new Vector2(u/384f+.5f,v/304f+.5f);
                    if(x==0||z==0)continue;
                    indices[k++]=i-width-1;indices[k++]=i-1;indices[k++]=i;
                    indices[k++]=i;indices[k++]=i-width;indices[k++]=i-width-1;
                }
                promontory=new Mesh{name="Headwaters",indexFormat=IndexFormat.UInt32,
                    vertices=vertices,uv=uv,triangles=indices};
                promontory.RecalculateNormals();promontory.RecalculateBounds();
                promontory.UploadMeshData(true);
                reaches=new Material(Resources.Load<Shader>("Ground/Estuary")){name="Tidal channels"};
                reaches.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));
                reaches.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
                reaches.SetTexture("_Survey",Resources.Load<Texture2D>(layers+"Survey"));
                reaches.SetTexture("_RoadDetail",Resources.Load<Texture2D>(layers+"Road"));
                reaches.SetTexture("_Sediment",Resources.Load<Texture2D>("Ground/Alluvium"));
                reaches.SetFloat("_Reach",1);
                if(field.Naval){
                    reaches.SetFloat("_SeaState",1);
                    reaches.SetTexture("_Swell",Resources.Load<Texture2D>("Ground/TideSwell"));
                }
            }
            var a=field.Base(0);var b=field.Base(1);
            reaches.SetVector("_Ports",new Vector4(a.x,a.y,b.x,b.y));
        }
        void Headwaters(Skirmish s){
            random=new System.Random(145532);
            if(sun){
                sun.color=new Color(1,.92f,.788f);
                sun.intensity=2.28f;
                sun.transform.rotation=Quaternion.Euler(33,320,0);
            }
            for(int id=1;id<field.terrain.gates.Length;id++){
                var gate=field.terrain.gates[id];
                float yaw=-Mathf.Atan2(gate.axis.y,gate.axis.x)*Mathf.Rad2Deg;
                Prop(gate.Ford?"TideGauge":gate.width==22?"Viaduct":"Span",gate.centre,1,yaw,-.008f);
            }
            string Fir()=>"Pine"+random.Next(1,4);
            string Stone()=>"Moss"+random.Next(1,7);
            int count=0;
            foreach(var mass in field.rocks){
                Vector2 centre=mass;
                bool scrub=(count++%4)==1;
                Scatter(Stone(),centre,mass.z*.71f,-.33f,Range(.79f,1.48f));
                for(int j=0;j<12;j++){
                    float a=j*2.4f+Range(-.16f,.16f);
                    var p=centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*mass.z*Range(.49f,.97f);
                    if(scrub?j%6==0:j%3!=0)Scatter(Fir(),p,Range(.56f,1.145f),-.088f,Range(.82f,1.34f));
                    else Scatter(Stone(),p,Range(.41f,1.19f),-.17f,Range(.57f,1.37f));
                }
            }
            // Sea stacks and ribbon grass use the same signed shoreline as
            // construction. Never plant a new collision prop in a drivable cell.
            for(int j=0;j<24700;j++){
                var p=new Vector2(Range(-173,173),Range(-135,135));
                int k=ReachTerrain.Cell(p);
                float d=field.terrain.Bank(k);
                if(field.terrain.Ramp(p)!=0||field.Road(p)<1)continue;
                if(d<.39f){
                    if(d<(field.Naval?-.5f:-2.8f))continue;
                    Scatter(Stone(),p,d< -1.1f?Range(.44f,1.37f):Range(.29f,.72f),-.63f,Range(.65f,1.28f));
                }else if(s.grid.Material(p)==Surface.Marsh&&s.NearestMine(p,4.6f)<0){
                    if(Mathf.PerlinNoise(p.x*.24f+86,p.y*.19f+50)<.42f)continue;
                    float scale=Range(.58f,1.32f);
                    var rotation=Quaternion.FromToRotation(Vector3.up,field.Normal(p))*Quaternion.Euler(0,Range(0,360),0);
                    headland.Sedge(field.World(p,-.089f),rotation,new Vector3(scale,scale*Range(.82f,1.21f),scale));
                }
            }
            if(field.Naval)return;
            // Distant pilot vessels give scale to the two sea approaches.
            Prop("WhiteGull",new Vector2(-144,127),.94f,63,-.12f);
            Prop("WhiteGull",new Vector2(149,-111),1.07f,217,-.12f);
        }
    }
}
