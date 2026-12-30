using UnityEngine;

namespace Strait
{
    sealed partial class CoastalStage
    {
        Mesh shelf;
        Material estuary;
        void PrepareEstuary(){
            if(shelf)return;
            // Flat driving surfaces, inset channels, and a lower offshore shelf.
            // Two outer strips span the horizon at the maximum rotated overview.
            const int width=259,depth=195;
            var verts=new Vector3[width*depth];
            var uv=new Vector2[verts.Length];
            var tris=new int[(width-1)*(depth-1)*6];
            int n=0;
            for(int z=0;z<depth;z++)for(int x=0;x<width;x++){
                int i=x+z*width;
                float u=x==0?-455:x==width-1?455:x-width/2;
                float v=z==0?-455:z==depth-1?455:z-depth/2;
                var p=new Vector2(u,v);
                float coast=DeltaTerrain.Coast(p);
                float ford=Mathf.Abs(u)>51?0:1-Mathf.SmoothStep(0,1,(DeltaTerrain.Shallows(p)+.4f)*.5f);
                float h=-.024f-(1-Mathf.SmoothStep(0,1,(coast+1.2f)*.54f))*Mathf.Lerp(.767f,.026f,ford);
                verts[i]=p.Ground(h+DeltaTerrain.Height(p));
                uv[i]=new Vector2(u/256+.5f,v/192+.5f);
                if(x==0||z==0)continue;
                tris[n++]=i-width-1;tris[n++]=i-1;tris[n++]=i;
                tris[n++]=i;tris[n++]=i-width;tris[n++]=i-width-1;
            }
            shelf=new Mesh{name="Twin distributaries / littoral",vertices=verts,uv=uv,triangles=tris};
            shelf.RecalculateNormals();shelf.RecalculateBounds();
            shelf.UploadMeshData(true);
            estuary=new Material(Resources.Load<Shader>("Ground/Estuary")){name="Salt marsh"};
            estuary.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));
            estuary.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
            estuary.SetTexture("_Survey",Resources.Load<Texture2D>("Ground/DeltaSurvey"));
            estuary.SetTexture("_Sediment",Resources.Load<Texture2D>("Ground/Alluvium"));
        }
        void Scatter(string id,Vector2 p,float size,float elevation=-.075f,float height=1){
            float yaw=Range(0,360);
            if(!source.TryGetValue(id,out var model)||!model)return;
            if(!headland.Scatter(id,model,field.World(p,elevation),Quaternion.Euler(0,yaw,0),new Vector3(size,size*height,size)))
                Prop(id,p,size,yaw,elevation);
        }
        void Marshes(Skirmish s){
            random=new System.Random(9741);
            if(sun){
                sun.color=new Color(1,.907f,.797f);
                sun.intensity=2.18f;
                sun.transform.rotation=Quaternion.Euler(31,333,0);
            }
            for(int side=-1;side<=1;side+=2){
                for(int lane=-1;lane<=1;lane++){
                    var at=new Vector2(DeltaTerrain.Pier(side,lane),DeltaTerrain.Lane(lane));
                    Prop(lane==0?"Viaduct":"Span",at,1,side==1?0:180,-.008f);
                }
                foreach(float y in new[]{25f,-26f})
                    Prop("TideGauge",new Vector2(DeltaTerrain.Channel(y),y)*side,1);
            }
            string Fir()=>"Pine"+random.Next(1,4);
            string Stone()=>"Moss"+random.Next(1,7);
            // Obstacles are confined to the corresponding impassable ridge circles.
            foreach(var b in s.layout.rocks){
                Vector2 center=b;
                if(Mathf.Abs(b.x)==74&&Mathf.Abs(b.y)==32||Mathf.Abs(b.x)==69&&Mathf.Abs(b.y)==34){
                    bool stack=Mathf.Abs(b.x)==69;
                    float yaw=b.x<0?112:292;
                    Prop(stack?"Freight":"Pallet",center,stack?1.145f:.996f,yaw);
                    continue;
                }
                Scatter(Stone(),center,b.z*.767f,-.21f,Range(.78f,1.25f));
                for(int i=0;i<11;i++){
                    var p=center+new Vector2(Mathf.Cos(i*.58f),Mathf.Sin(i*.58f))*Range(.44f,.96f)*b.z;
                    if(i%3==1)Scatter(Fir(),p,Range(.46f,1.03f),-.051f,Range(.88f,1.3f));
                    else Scatter(Stone(),p,Range(.41f,1.11f),-.12f,Range(.52f,1.13f));
                }
            }
            // A broken belt of conifers, granite promontories, and small shingle bars
            // gives distant shores a silhouette without narrowing the playable strip.
            for(int i=0;i<1140;i++){
                int side=i%2==0?1:-1;
                Vector2 p=i%5<3?new Vector2(Range(-116,116),side*Range(78.6f,86)):
                    new Vector2(side*Range(113.6f,120),Range(-83,83));
                float d=DeltaTerrain.Coast(p);
                if(DeltaTerrain.Bank(p)<1.5f||d< -2.3f)continue;
                if(d<.95f)Scatter(Stone(),p,Range(.51f,1.68f),-.62f,Range(.77f,1.36f));
                else if(i%3==0)Scatter(Stone(),p,Range(.84f,2.19f),-.34f,Range(.91f,1.61f));
                else Scatter(Fir(),p,Range(.65f,1.28f),-.12f,Range(.91f,1.31f));
            }
            for(int i=0;i<460;i++){
                float z=Range(-83,83);
                int side=i%2==0?1:-1;
                var p=new Vector2(side*(DeltaTerrain.Channel(z*side)+(i%3==0?-1:1)*Range(3.76f,5.5f)),z);
                if(DeltaTerrain.Shallows(p)<1||DeltaTerrain.Deck(p)<.6f||DeltaTerrain.Bank(p)>0)continue;
                Scatter(Stone(),p,Range(.23f,.79f),Range(-.89f,-.59f),Range(.67f,1.15f));
            }
            // Riparian clusters follow the same low ground as infantry cover.
            // Leave bridge abutments, fields and mineral markers unobstructed.
            for(int i=0;i<8750;i++){
                float z=Range(-75,75);
                int side=(i&1)==0?1:-1;
                var p=new Vector2(Range(-110,110),z);
                if(i<330)p.x=side*(DeltaTerrain.Channel(z*side)+(i%4>1?1:-1)*Range(6.1f,8));
                if(DeltaTerrain.Road(p)<1.55f||DeltaTerrain.Deck(p)<1.6f)continue;
                float bank=DeltaTerrain.Bank(p);
                bool shallow=bank<2.4f;
                if(bank<.51f||shallow&&DeltaTerrain.Shallows(p)<1.05f||
                   !shallow&&DeltaTerrain.Wetland(p)>-.35f)continue;
                if(s.grid.BlockedByRock(p,.87f)||s.NearestMine(p,4.6f)>=0)continue;
                float amount=Mathf.PerlinNoise(p.x*.24f+86,p.y*.21f+50);
                if(amount<(shallow?.31f:.49f))continue;
                float scale=Range(.57f,1.22f);
                var rotation=Quaternion.FromToRotation(Vector3.up,DeltaTerrain.Normal(p))*Quaternion.Euler(0,Range(0,360),0);
                headland.Sedge(field.World(p,-.089f),rotation,new Vector3(scale,scale*Range(.85f,1.27f),scale));
            }
            // Small dockyards outside the playable boundary distinguish the two coasts.
            for(int side=-1;side<=1;side+=2){
                Prop("Quay",new Vector2(71,82.5f)*side,1,side<0?180:0);
                Prop("Freight",new Vector2(80,79.94f)*side,.88f,side<0?90:270);
                Prop("Pallet",new Vector2(86,80.43f)*side,.86f,side<0?90:270);
            }
        }
    }
}
