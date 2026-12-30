using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Strait
{
    // Cache only public terrain. Stamp current influence, traffic and known
    // footprints into the display texture. Placement itself always revalidates.
    public sealed partial class Skirmish
    {
        // The estuary has two layouts (one or three towers). A 6-bit
        // offline lot mask for each avoids a first-use frame hitch after
        // opening several outposts. Only UI uses it, never the simulation.
        public static int FootprintBit(Kind kind)=>kind switch{
            Kind.Dynamo=>1,Kind.Smelter=>2,Kind.Barracks=>4,Kind.Foundry=>8,Kind.Sentry=>16,Kind.Relay=>32,_=>0
        };
        public byte[] SurveyLots(){
            const int W=Grid.X*2+1;
            var data=new byte[W*(Grid.Z*2+1)];
            foreach(Kind kind in Enum.GetValues(typeof(Kind))){
                int bit=FootprintBit(kind);
                if(bit==0)continue;
                float r=kind.Info().radius;
                for(int z=-layout.Z;z<=layout.Z;z++)
                    for(int x=-layout.X;x<=layout.X;x++)
                        if(TerrainError(new Vector2(x,z),r)==null)data[(z+Grid.Z)*W+x+Grid.X]|=(byte)bit;
            }
            return data;
        }
        byte[] estuaryLots;
        readonly byte[][] survey=new byte[Manual.Specs.Length][];
        // Public terrain is immutable for this battle. One pass over the
        // pre-surveyed slopes and a few small exclusion discs cover even a
        // remote outpost order. A tower's reserved approach fully encloses
        // its prop footprint for every purchasable building.
        byte[] ReachLots(Kind kind){
            const int W=Grid.X*2+1;
            if(survey[(int)kind] is byte[] saved)return saved;
            float radius=kind.Info().radius;
            var legal=survey[(int)kind]=new byte[W*(Grid.Z*2+1)];
            layout.terrain.Grade(radius,legal);
            void Protect(Vector2 at,float size){
                int minZ=Math.Max(-Grid.Z,Mathf.CeilToInt(at.y-size));
                int maxZ=Math.Min(Grid.Z,Mathf.FloorToInt(at.y+size));
                int minX=Math.Max(-Grid.X,Mathf.CeilToInt(at.x-size));
                int maxX=Math.Min(Grid.X,Mathf.FloorToInt(at.x+size));
                for(int z=minZ;z<=maxZ;z++){
                    int row=(z+Grid.Z)*W+Grid.X;
                    for(int x=minX;x<=maxX;x++)
                        if((at-new Vector2(x,z)).sqrMagnitude<size*size)legal[row+x]=0;
                }
            }
            foreach(var point in points)Protect(point.pos,radius+5.9f);
            foreach(var vein in layout.ore)Protect(vein,radius+3.3f);
            return legal;
        }
        // Each live, finished building contributes its own immutable set of
        // linked sites. A sale/death stops contributing immediately. Moving
        // units and visible enemy blockers are stamped afresh below.
        readonly System.Runtime.CompilerServices.ConditionalWeakTable<Troop,int[]> influence=new();
        readonly int[] connectedSites=new int[73*73];
        int[] Influence(Troop u){
            if(influence.TryGetValue(u,out var buffer))return buffer;
            const int W=Grid.X*2+1;
            int count=0;
            float range=Zone(u);
            int cx=(int)u.pos.x,cz=(int)u.pos.y;
            bool exact=u.kind!=Kind.Shipyard&&cx==u.pos.x&&cz==u.pos.y&&layout.Contains(u.pos);
            int minX=Math.Max(-Grid.X,Mathf.CeilToInt(u.pos.x-range));
            int maxX=Math.Min(Grid.X,Mathf.FloorToInt(u.pos.x+range));
            int minZ=Math.Max(-Grid.Z,Mathf.CeilToInt(u.pos.y-range));
            int maxZ=Math.Min(Grid.Z,Mathf.FloorToInt(u.pos.y+range));
            for(int z=minZ;z<=maxZ;z++){
                int row=(z+Grid.Z)*W+Grid.X;
                for(int x=minX;x<=maxX;x++){
                    if(exact){
                        if((x-cx)*(x-cx)+(z-cz)*(z-cz)<range*range&&layout.terrain.LandLine(cx,cz,x,z))
                            connectedSites[count++]=row+x;
                    }else if(AllowsBuild(u,new Vector2(x,z)))connectedSites[count++]=row+x;
                }
            }
            buffer=new int[count];Array.Copy(connectedSites,buffer,count);
            influence.Add(u,buffer);
            return buffer;
        }
        public void BuildMask(Kind kind,byte[] cells,bool remote=false){
            const int W=Grid.X*2+1;
            Array.Clear(cells,0,cells.Length);
            if(kind==Kind.Beacon||kind==Kind.Bastion||kind.Info().speed>0||
               structures[player]>=SiteLimit||Need(kind)!=null)return;
            if(kind.Offshore()){HarbourMask(kind,cells,remote);return;}
            float r=kind.Info().radius;
            if(remote&&(!layout.FreeStart||kind!=Kind.Relay))return;
            var lots=layout.FreeStart?ReachLots(kind):survey[(int)kind]??=new byte[cells.Length];
            if(layout==FieldLayout.Delta&&estuaryLots==null){
                var mask=Resources.Load<TextAsset>(plan.Capture?"Ground/DeltaTowers":"Ground/DeltaLots")?.bytes;
                int width=layout.X*2+1,rows=layout.Z*2+1;
                if(mask?.Length==width*rows){
                    estuaryLots=new byte[cells.Length];
                    for(int row=0;row<rows;row++)
                        Buffer.BlockCopy(mask,row*width,estuaryLots,(row+Grid.Z-layout.Z)*W+Grid.X-layout.X,width);
                }else estuaryLots=mask??Array.Empty<byte>();
            }
            int code=estuaryLots?.Length==cells.Length?FootprintBit(kind):0;
            if(remote)Buffer.BlockCopy(lots,0,cells,0,cells.Length);
            else if(layout.FreeStart){
                foreach(var u in units)if(u.alive&&u.side==player&&u.building&&!u.constructing){
                    foreach(int i in Influence(u))cells[i]=lots[i];
                }
            }else foreach(var u in units){
                if(!u.alive||u.side!=player||!u.building||u.constructing)continue;
                float span=Zone(u);
                int l=Math.Max(-layout.X,Mathf.CeilToInt(u.pos.x-span)),right=Math.Min(layout.X,Mathf.FloorToInt(u.pos.x+span));
                int low=Math.Max(-layout.Z,Mathf.CeilToInt(u.pos.y-span)),top=Math.Min(layout.Z,Mathf.FloorToInt(u.pos.y+span));
                for(int z=low;z<=top;z++){
                    if(!layout.Large&&kind==Kind.Foundry&&z*(player==0?1:-1)< -26)continue;
                    int offset=(z+Grid.Z)*W+Grid.X;
                    for(int x=l;x<=right;x++){
                        int i=offset+x;
                        if(cells[i]!=0||lots[i]==1)continue;
                        var p=new Vector2(x,z);
                        if(!AllowsBuild(u,p))continue;
                        if(lots[i]==0){
                            bool flat=code!=0?(estuaryLots[i]&code)!=0:TerrainError(p,r)==null;
                            lots[i]=flat?(byte)255:(byte)1;
                        }
                        if(lots[i]==255)cells[i]=255;
                    }
                }
            }
            foreach(var u in units){
                if(!u.alive||u.side!=player&&!u.spotted||remote&&!u.building)continue;
                float extent=r+u.spec.radius+.59f;
                bool mine=layout.Large&&u.side==player&&u.kind==Kind.Smelter&&u.deposit>=0;
                var v=mine?layout.ore[u.deposit]:u.pos;
                int l=Math.Max(-layout.X,Mathf.CeilToInt(Math.Min(u.pos.x,v.x)-extent)),right=Math.Min(layout.X,Mathf.FloorToInt(Math.Max(u.pos.x,v.x)+extent));
                int low=Math.Max(-layout.Z,Mathf.CeilToInt(Math.Min(u.pos.y,v.y)-extent)),top=Math.Min(layout.Z,Mathf.FloorToInt(Math.Max(u.pos.y,v.y)+extent));
                for(int z=low;z<=top;z++){
                    int offset=(z+Grid.Z)*W+Grid.X;
                    for(int x=l;x<=right;x++){
                        if(cells[offset+x]==0)continue;
                        var p=new Vector2(x,z);
                        if(Grid.Near(u.pos,p,extent)||mine&&HaulRoad(u,p,r))cells[offset+x]=0;
                    }
                }
            }
        }
    }
    // Only public geography contributes to the preview. A supply link can run
    // through an occupied lot, but never across even one cell of open water.
    // The one-cell rim stays zero, so the map and terrain may sample borders.
    public sealed class BuildCoverage
    {
        readonly int radius;
        readonly bool shipyard;
        public readonly int size;
        public readonly byte[] pixels;
        ReachTerrain source;
        int x,z;
        public BuildCoverage(Kind kind){
            shipyard=kind==Kind.Shipyard;
            radius=Skirmish.SupplyRange(kind);
            size=2*radius+1;
            pixels=new byte[size*size];
        }
        public bool Refresh(ReachTerrain terrain,Vector2 at){
            int cx=Mathf.RoundToInt(at.x),cz=Mathf.RoundToInt(at.y);
            if(source==terrain&&cx==x&&cz==z)return false;
            source=terrain;x=cx;z=cz;
            Array.Clear(pixels,0,pixels.Length);
            if(terrain==null||x < -ReachTerrain.X||x>ReachTerrain.X||z < -ReachTerrain.Z||z>ReachTerrain.Z)return true;
            int startX=x,startZ=z;
            if(shipyard){
                var berth=terrain.channels?.Port(at,0,.1f)??default;
                if(!berth.Valid)return true;
                startX=(int)berth.land.x;startZ=(int)berth.land.y;
            }
            int left=Math.Max(1-radius,-ReachTerrain.X-x),right=Math.Min(radius-1,ReachTerrain.X-x);
            int bottom=Math.Max(1-radius,-ReachTerrain.Z-z),top=Math.Min(radius-1,ReachTerrain.Z-z);
            for(int dy=bottom;dy<=top;dy++){
                int row=(dy+radius)*size+radius;
                int max=radius*radius-dy*dy;
                for(int dx=left;dx<=right;dx++)
                    if(dx*dx<max&&terrain.LandLine(startX,startZ,x+dx,z+dy))
                        pixels[row+dx]=255;
            }
            return true;
        }
    }
    // A cell means the same integer placement in the simulation and on the map.
    // Keep the expensive test away from the pointer hot path. The footprint itself
    // is always revalidated immediately by the commander before a build.
    sealed class SurveyGrid : IDisposable
    {
        const int W=Grid.X*2+1,H=Grid.Z*2+1;
        readonly byte[] legal=new byte[W*H];
        readonly Texture2D map;
        readonly BuildCoverage outpost=new(Kind.Relay),wharf=new(Kind.Shipyard);
        Texture2D linkMask;
        readonly GameObject pad;
        readonly ReliefPanel terrain;
        readonly Material layout;
        public readonly Material ghost;
        Kind last;
        int rebuild;

        public SurveyGrid(Transform root){
            var shader=Resources.Load<Shader>("Ground/SurveyGrid");
            layout=new Material(shader){name="Build areas"};
            ghost=new Material(shader){name="Blueprint"};ghost.SetFloat("_Ghost",1);
            map=new Texture2D(W,H,TextureFormat.R8,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            layout.SetTexture("_BaseMap",map);
            pad=GameObject.CreatePrimitive(PrimitiveType.Quad);pad.name="Survey grid";
            Object.Destroy(pad.GetComponent<Collider>());
            pad.transform.SetParent(root,false);
            pad.transform.SetPositionAndRotation(new Vector3(0,.057f,0),Quaternion.Euler(90,0,0));
            pad.transform.localScale=new Vector3(W,H,1);
            var draw=pad.GetComponent<Renderer>();
            draw.sharedMaterial=layout;draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            terrain=new ReliefPanel(pad.transform,W-1,H-1);
            pad.SetActive(false);
        }
        public void Hide(){
            if(pad.activeSelf)pad.SetActive(false);
            rebuild=0;
        }
        bool lastRemote;
        public void Project(Skirmish game,Kind kind,Vector2 p,Color status,bool remote,bool valid){
            if(rebuild==0||game.ticks>=rebuild||kind!=last||remote!=lastRemote){
                terrain.Follow(game.layout);
                last=kind;rebuild=game.ticks+7;
                lastRemote=remote;game.BuildMask(kind,legal,remote);
                map.SetPixelData(legal,0);map.Apply(false,false);
                layout.SetFloat("_Radius",kind.Info().radius);
            }
            if(remote&&valid&&game.layout.FreeStart){
                // The mask travels with the prospective pad. It is small,
                // and moving within a survey cell needs no upload.
                var centre=kind==Kind.Shipyard?p:game.CampAt(p)?.pad??p;
                var zone=kind==Kind.Shipyard?wharf:outpost;
                bool resized=!linkMask||linkMask.width!=zone.size;
                if(resized){
                    if(linkMask)Object.Destroy(linkMask);
                    linkMask=new Texture2D(zone.size,zone.size,TextureFormat.R8,false,true){
                        name="Proposed supply area",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    layout.SetTexture("_Links",linkMask);
                }
                if(zone.Refresh(game.layout.terrain,centre)||resized){
                    linkMask.SetPixelData(zone.pixels,0);
                    linkMask.Apply(false,false);
                }
                layout.SetVector("_Supply",new Vector4(centre.x,centre.y,1f/zone.size,1));
            }else layout.SetVector("_Supply",Vector4.zero);
            layout.SetVector("_At",new Vector4(p.x,p.y,0,0));
            layout.SetColor("_BaseColor",status);ghost.SetColor("_BaseColor",status);
            if(!pad.activeSelf)pad.SetActive(true);
        }
        public void Dispose(){
            if(linkMask)Object.Destroy(linkMask);
            terrain.Dispose();Object.Destroy(pad);Object.Destroy(layout);Object.Destroy(map);Object.Destroy(ghost);
        }
    }
}
