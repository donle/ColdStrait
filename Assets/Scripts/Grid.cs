using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // Bake terrain once. Only the small footprint of each building changes on refresh.
    public sealed class Grid
    {
        public const int X=ReachTerrain.X,Z=ReachTerrain.Z;
        int W,H,N,halfX,halfZ;
        internal readonly List<Vector2> columnPath=new(48);
        internal void ProfileMarch(March.Section[] path,float spread)=>
            March.Profile(ref path[0],path.Length,ref clearance[0],halfX,halfZ,spread);
        bool[] closed,props,terrain;
        byte[] traffic,clearance,price,shore,publicRoom,observed,parking,passage;
        Surface[] surface;
        bool[] summit,obscured;
        int[] ridgeline;
        RouteSearch search;
        Vector3[] ridges=Bluffs;
        public FieldLayout map {get;private set;}
        public int Revision {get;private set;}
        public void Configure(Transform basin,FieldLayout layout,RadioPost[] points){
            map=layout;halfX=map.X;halfZ=map.Z;
            loading=null;mainland=-1;frontier=null;reached=null;
            W=halfX*2+1;H=halfZ*2+1;N=W*H;
            closed=new bool[N];props=new bool[N];terrain=new bool[N];
            traffic=new byte[N];clearance=new byte[N];price=new byte[N];shore=new byte[N];parking=new byte[N];publicRoom=new byte[N];observed=new byte[N];passage=new byte[N];surface=new Surface[N];summit=new bool[N];obscured=new bool[N];
            search=new RouteSearch(W,H,clearance,price,traffic,passage,map.terrain?.distances,map.terrain?.crossings){columns=map.terrain?.columns};
            ridges=layout.rocks;
            if(layout==FieldLayout.Mine)AddScenery(basin);
            foreach(var tower in points)Block(props,tower.pos,2.45f);
            for(int i=0;i<N;i++){
                var at=At(i);
                int cell=map.FreeStart?ReachTerrain.Cell(at):0;
                var type=map.FreeStart?map.terrain.At(cell):BlockedByRock(at,1.05f)?Surface.Rock:map.Large?DeltaTerrain.At(at):Surface.Ground;
                surface[i]=type;
                if(map.FreeStart){
                    var terrainMap=map.terrain;
                    summit[i]=terrainMap.High(cell);passage[i]=terrainMap.GateAt(cell);
                    shore[i]=terrainMap.Shore(cell);parking[i]=terrainMap.Parking(cell);
                    obscured[i]=terrainMap.Obscures(cell);
                }else if(map.Large){
                    summit[i]=DeltaTerrain.Height(at)>1.72f;
                    if(type==Surface.Bridge||type==Surface.Ford)
                        passage[i]=(byte)((at.x<0?3:8)+Mathf.RoundToInt(at.y/25));
                    // Zero is neutral. A deliberate order ON a deck, ford or
                    // waterline is free to use both banks. Land orders are not.
                    if(type!=Surface.Bridge&&type!=Surface.Ford&&DeltaTerrain.Bank(at)>1.5f)
                        shore[i]=(byte)(Mathf.Abs(at.x)<DeltaTerrain.Channel(at.y*(at.x<0?-1:1))?1:at.x<0?2:3);
                    if(shore[i]!=0){
                        bool egress=DeltaTerrain.Deck(at)<4.3f||
                            DeltaTerrain.Bank(at)<5.2f&&DeltaTerrain.Shallows(at)<2.4f;
                        parking[i]=(byte)(shore[i]|(egress?0:8));
                    }
                    obscured[i]=type==Surface.Rock&&BlockedByRock(at,-.2f);
                }
                terrain[i]=props[i]||type==Surface.River||type==Surface.Rock;
                price[i]=(byte)(type switch{Surface.Road=>9,Surface.Bridge=>10,Surface.Marsh=>15,Surface.Ford=>19,_=>11});
            }
            // Integral image over the solid part of each ridge. In open
            // terrain the direct-fire test now costs four reads, any range.
            if(map.Large){
                ridgeline=new int[(W+1)*(H+1)];
                for(int y=1;y<=H;y++){
                    int count=0;
                    for(int x=1;x<=W;x++){
                        if(obscured[(y-1)*W+x-1])count++;
                        ridgeline[y*(W+1)+x]=ridgeline[(y-1)*(W+1)+x]+count;
                    }
                }
            }
            for(int i=0;i<N;i++){
                if(terrain[i])continue;
                bool edge=i<W||i>=N-W||i%W==0||i%W==W-1;
                bool near=edge||terrain[i-1]||terrain[i+1]||terrain[i-W]||terrain[i+W]||
                    terrain[i-W-1]||terrain[i-W+1]||terrain[i+W-1]||terrain[i+W+1];
                publicRoom[i]=(byte)(near?1:2);
            }
        }
        // Preview sees known buildings and the public map only. Mark each structure
        // once, including the single-cell margin needed for parking a vehicle.
        internal void Observe(List<Troop> units,int side){
            Array.Copy(publicRoom,observed,N);
            foreach(var u in units){
                if(!u.alive||!u.building||u.kind.Offshore()||u.side!=side&&!u.spotted)continue;
                float d=u.spec.radius+.9f;
                int l=Mathf.FloorToInt(u.pos.x-d),r=Mathf.CeilToInt(u.pos.x+d);
                int b=Mathf.FloorToInt(u.pos.y-d),t=Mathf.CeilToInt(u.pos.y+d);
                for(int y=Math.Max(b,-halfZ);y<=Math.Min(t,halfZ);y++)
                    for(int x=Math.Max(l,-halfX);x<=Math.Min(r,halfX);x++){
                        int i=x+halfX+(y+halfZ)*W;
                        if(x>l&&x<r&&y>b&&y<t)observed[i]=0;
                        else if(observed[i]>1)observed[i]=1;
                    }
            }
        }
        // If an order ends well past a bridge or ford, reserve the exit for
        // following files. Orders issued directly on a crossing can still hold it.
        internal int Parking(Vector2 p)=>map.Large&&map.Contains(p)?parking[Id(p)]:0;
        internal bool Parkable(Vector2 p,int bank,bool narrow,bool preview){
            if(Mathf.Abs(p.x)>halfX||Mathf.Abs(p.y)>halfZ)return false;
            int i=Id(p);
            if(bank!=0&&parking[i]!=bank&&(bank>=8||shore[i]!=bank))return false;
            return (preview?observed[i]:clearance[i])>=(narrow?1:2);
        }
        void Block(bool[] cells,Vector2 p,float extent){
            int left=Mathf.Max(-halfX,Mathf.FloorToInt(p.x-extent)+1),right=Mathf.Min(halfX,Mathf.CeilToInt(p.x+extent)-1);
            int bottom=Mathf.Max(-halfZ,Mathf.FloorToInt(p.y-extent)+1),top=Mathf.Min(halfZ,Mathf.CeilToInt(p.y+extent)-1);
            for(int y=bottom;y<=top;y++)for(int x=left;x<=right;x++)cells[x+halfX+(y+halfZ)*W]=true;
        }
        void AddScenery(Transform basin) {
            // Index objects once. Only trunks obstruct a vehicle under the broad tree canopy.
            if(!basin)return;
            foreach(Transform t in basin) {
                string id=t.name;
                bool pine=id.StartsWith("Pine");
                if(!pine&&!id.StartsWith("Moss")&&!id.StartsWith("Crate")&&id!="Barricade"&&id!="Beacon")continue;
                Vector2 p=new Vector2(t.position.x,t.position.z);
                if(Mathf.Abs(p.x)>halfX+1||Mathf.Abs(p.y)>halfZ+1)continue;
                Vector2 radius;
                if(pine)radius=Vector2.one*.94f;
                else if(id=="Barricade")radius=new Vector2(2.12f,1.22f);
                else if(id=="Beacon")radius=Vector2.one*2.26f;
                else radius=Vector2.one*(.73f+.82f*t.localScale.x);
                for(int x=Mathf.CeilToInt(p.x-radius.x);x<=p.x+radius.x;x++)
                    for(int z=Mathf.CeilToInt(p.y-radius.y);z<=p.y+radius.y;z++)
                        if(Mathf.Abs(x)<=halfX&&Mathf.Abs(z)<=halfZ)props[Id(new Vector2(x,z))]=true;
            }
        }
        public bool Occupied(Vector2 site,float half){
            for(int x=Mathf.CeilToInt(site.x-half);x<=site.x+half;x++)
                for(int z=Mathf.CeilToInt(site.y-half);z<=site.y+half;z++)
                    if(Mathf.Abs(x)<=halfX&&Mathf.Abs(z)<=halfZ&&props[Id(new Vector2(x,z))])return true;
            return false;
        }
        int Id(Vector2 p) => Mathf.RoundToInt(p.x)+halfX+W*(Mathf.RoundToInt(p.y)+halfZ);
        Vector2 At(int i) => new Vector2(i%W-halfX,i/W-halfZ);
        public static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x,-X,X),Mathf.Clamp(p.y,-Z,Z));
        public static readonly Vector3[] Bluffs={
            new(-12,8,3.1f),new(-15,9,3.4f),new(-18,11,2.4f),
            new(12,-8,3.1f),new(15,-9,3.4f),new(18,-11,2.4f),
            new(-4,-22,3.2f),new(-7,-23,2.6f),new(4,22,3.2f),new(7,23,2.6f),
            new(-31,6,2.2f),new(31,-6,2.2f),new(37,-22,3),new(-37,22,3)
        };
        // A crescent between a depot, cliff and shoreline can be level
        // yet completely cut off. Flood once after both bases have landed.
        // The same four-neighbour rule as the route search excludes corner cuts.
        // Mark both docking positions and the run between them, including
        // when the truck has temporarily moved to the other end. This is a
        // deployment constraint and a cost for detours, never a wall for
        // explicit orders. The public preview grid never receives the list.
        byte[][] loading;
        void MarkDrive(Troop refinery){
            var vein=map.ore[refinery.deposit];
            var delta=refinery.pos-vein;
            float length=delta.sqrMagnitude;
            if(length<.01f||length>16*16)return;
            var costs=loading[refinery.side];
            int left=Math.Max(-halfX,Mathf.CeilToInt(Math.Min(vein.x,refinery.pos.x)-6));
            int right=Math.Min(halfX,Mathf.FloorToInt(Math.Max(vein.x,refinery.pos.x)+6));
            int low=Math.Max(-halfZ,Mathf.CeilToInt(Math.Min(vein.y,refinery.pos.y)-6));
            int high=Math.Min(halfZ,Mathf.FloorToInt(Math.Max(vein.y,refinery.pos.y)+6));
            for(int z=low;z<=high;z++){
                int row=halfX+(z+halfZ)*W;
                for(int x=left;x<=right;x++){
                    var d=new Vector2(x-vein.x,z-vein.y);
                    float t=Mathf.Clamp01(Vector2.Dot(d,delta)/length);
                    float sq=(d-t*delta).sqrMagnitude;
                    if(sq<4.4f*4.4f)costs[row+x]=222;
                    else if(sq<6*6&&costs[row+x]==0)costs[row+x]=42;
                }
            }
        }
        int mainland=-1;
        int[] frontier;
        bool[] reached;
        internal bool[] Mainland(){
            if(mainland==Revision)return reached;
            mainland=Revision;
            frontier??=new int[N];
            reached??=new bool[N];
            Array.Clear(reached,0,N);
            int head=0,tail=0;
            void Admit(int n){
                if(closed[n]||reached[n]||loading!=null&&(loading[0][n]>100||loading[1][n]>100))return;
                reached[n]=true;frontier[tail++]=n;
            }
            Admit(Id(Spawn(map.Passage(3))));
            while(head<tail){
                int n=frontier[head++];
                if(n>=W)Admit(n-W);
                if(n<N-W)Admit(n+W);
                if(n%W>0)Admit(n-1);
                if(n%W<W-1)Admit(n+1);
            }
            return reached;
        }
        // Route backwards towards the mine so the first leg out of the
        // yard can be read from the predecessor chain. Keep that strip
        // free of starting formations, including the outside of bends.
        // Grid.Update after deployment releases the temporary reservation.
        internal void Departure(int side){
            int last=Id(Spawn(map.Base(1-side)));
            if(!reached[last])last=Id(Spawn(map.Passage(3)));
            var origin=map.Base(side);
            int begin=Id(map.ore[side]);
            int current=search.Find(last,begin,4,false,null);
            if(current!=begin)return;
            for(int n=0;current!=last&&n<56;n++,current=search.Previous(current)){
                var point=At(current);
                if((point-origin).sqrMagnitude>33*33)break;
                int x=current%W,y=current/W;
                for(int row=Math.Max(0,y-6);row<=Math.Min(H-1,y+6);row++){
                    int r=row*W;
                    int width=(row-y)*(row-y);
                    for(int col=Math.Max(0,x-6);col<=Math.Min(W-1,x+6);col++)
                        if((col-x)*(col-x)+width<=36)reached[r+col]=false;
                }
            }
        }
        // Multi-source walk from the exits of this HQ. A winding inlet may
        // separate two tiles of the same bank by a full minute of driving.
        // The work queue and the empty traffic buffer are reused at tick zero.
        internal void DeploymentDistances(Vector2 home){
            int side=Shore(home),head=0,tail=0;
            Array.Clear(traffic,0,N);
            void Visit(int id,byte d){
                if(traffic[id]!=0||closed[id]||shore[id]!=side)return;
                traffic[id]=d;frontier[tail++]=id;
            }
            for(int x=-7;x<=7;x++)for(int y=-7;y<=7;y++){
                if(x*x+y*y<=49)Visit(Id(home+new Vector2(x,y)),1);
            }
            while(head<tail){
                int n=frontier[head++];
                byte d=(byte)(traffic[n]+1);
                if(d>65)break;
                if(n>=W)Visit(n-W,d);
                if(n<N-W)Visit(n+W,d);
                if(n%W>0)Visit(n-1,d);
                if(n%W<W-1)Visit(n+1,d);
            }
        }
        internal float DetourPenalty(Vector2 p,Vector2 home){
            int walk=traffic[Id(p)];
            if(walk==0)return 3400;
            float expected=Mathf.Abs(p.x-home.x)+Mathf.Abs(p.y-home.y);
            float excess=Mathf.Max(0,walk-expected-7);
            return Mathf.Min(3400,excess*excess*1.9f);
        }
        internal void EndDeployment()=>Array.Clear(traffic,0,N);
        internal bool Reached(Vector2 p,bool[] active)=>map.Contains(p)&&active[Id(p)];
        public bool BlockedByRock(Vector2 p,float r){
            foreach(var b in ridges)if((p-(Vector2)b).sqrMagnitude<(b.z+r)*(b.z+r))return true;
            return false;
        }
        public void Update(List<Troop> list){
            Array.Copy(terrain,closed,N);
            if(loading!=null){Array.Clear(loading[0],0,N);Array.Clear(loading[1],0,N);}
            foreach(var u in list){
                if(u.alive&&u.building&&!u.kind.Offshore()){
                    Block(closed,u.pos,u.spec.radius+.9f);
                    if(map.FreeStart&&u.kind==Kind.Smelter&&u.deposit>=0&&(uint)u.side<2){
                        loading??=new[]{new byte[N],new byte[N]};
                        MarkDrive(u);
                    }
                }
                // Keep the original movement order on legacy maps so that
                // older recorded battles still play back identically.
                if(!map.Naval)u.reroute=0;
            }
            // Chebyshev distance transform gives hulls and squads room to turn.
            Revision++;
            for(int i=0;i<N;i++){
                if(closed[i]){clearance[i]=0;continue;}
                if(i<W||i%W==0||i%W==W-1){clearance[i]=1;continue;}
                clearance[i]=(byte)Math.Min(30,1+Math.Min(Math.Min(clearance[i-1],clearance[i-W]),
                    Math.Min(clearance[i-W+1],clearance[i-W-1])));
            }
            for(int i=N-1;i>=0;i--){
                if(closed[i])continue;
                if(i>=N-W){clearance[i]=1;continue;}
                if(clearance[i]>1)clearance[i]=(byte)Math.Min(clearance[i],1+Math.Min(Math.Min(clearance[i+1],clearance[i+W]),
                    Math.Min(clearance[i+W+1],clearance[i+W-1])));
            }
            // Most terrain changes are nowhere near the unit's next turn.
            // Test the saved polyline against the updated clearance map.
            // Releasing every path at once can start 100+ searches in one tick.
            if(!map.Naval)return;
            foreach(var u in list){
                if(!u.alive||u.building||u.kind.Vessel()||u.path.Count==0)continue;
                var from=u.pos;
                for(int j=u.path.Count-1;j>=0;j--){
                    if(!Clear(from,u.path[j])){
                        u.reroute=0;u.path.Clear();break;
                    }
                    from=u.path[j];
                }
            }
        }
        internal int Crossing(Vector2 p)=>map.Large&&map.Contains(p)?passage[Id(p)]:0;
        public int Shore(Vector2 p)=>map.Large&&map.Contains(p)?shore[Id(p)]:0;
        public bool High(Vector2 p)=>map.Large&&map.Contains(p)&&summit[Id(p)];
        public bool Direct(Vector2 a,Vector2 b){
            if(!map.Large)return true;
            if(map.Contains(a)&&map.Contains(b)){
                int ax=Mathf.RoundToInt(a.x),bx=Mathf.RoundToInt(b.x),ay=Mathf.RoundToInt(a.y),by=Mathf.RoundToInt(b.y);
                int l=Math.Min(ax,bx)+halfX,r=Math.Max(ax,bx)+halfX+1;
                int bottom=(Math.Min(ay,by)+halfZ)*(W+1),top=(Math.Max(ay,by)+halfZ+1)*(W+1);
                if(ridgeline[top+r]-ridgeline[top+l]==ridgeline[bottom+r]-ridgeline[bottom+l])return true;
            }
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*1.3f);
            for(int i=1;i<steps;i++){
                var q=Vector2.LerpUnclamped(a,b,(float)i/steps);
                if(map.Contains(q)&&obscured[Id(q)])return false;
            }
            return true;
        }
        public Surface Material(Vector2 p)=>map.Contains(p)?surface[Id(p)]:Surface.River;
        public float Speed(Vector2 p,bool infantry)=>Material(p) switch{
            Surface.Ford=>infantry?.74f:.54f,Surface.Marsh=>infantry?.9f:.68f,
            Surface.Road=>1.18f,Surface.Bridge=>1.09f,_=>1f
        };
        public bool Ground(Vector2 p)=>map.Contains(p)&&!terrain[Id(p)];
        public int Room(Vector2 p)=>map.Contains(p)?clearance[Id(p)]:0;
        public bool Lot(Vector2 p,float r)=>Mathf.Abs(p.x)<=halfX-r&&Mathf.Abs(p.y)<=halfZ-r&&
            !Occupied(p,r-.26f)&&(map.FreeStart?map.terrain.Level(p,r):
            !BlockedByRock(p,r+.65f)&&(!map.Large||DeltaTerrain.CanBuild(p,r)&&DeltaTerrain.Level(p,r)));
        // A power line can cross a street or a factory, but not a bay,
        // ridge or strait. Sample the static survey, never transient units.
        public bool Linked(Vector2 a,Vector2 b){
            int bank=Shore(a);
            if(bank==0||bank!=Shore(b))return false;
            if(map.FreeStart){
                if(a.x==(int)a.x&&a.y==(int)a.y&&b.x==(int)b.x&&b.y==(int)b.y)
                    return map.terrain.LandLine((int)a.x,(int)a.y,(int)b.x,(int)b.y);
                if(map.terrain.ClearBank(a,b))return true;
            }
            int count=Mathf.CeilToInt(Mathf.Max(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y))*1.5f);
            for(int i=1;i<count;i++)
                if(shore[Id(Vector2.LerpUnclamped(a,b,(float)i/count))]!=bank)return false;
            return true;
        }
        public static bool Near(Vector2 a,Vector2 b,float r) => Mathf.Max(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y))<r;
        public bool Free(Vector2 p) => Mathf.Abs(p.x)<=halfX && Mathf.Abs(p.y)<=halfZ && !closed[Id(p)];
        public Vector2 Spawn(Vector2 p)=>Approach(p,p);
        Vector2 Approach(Vector2 p,Vector2 fromPoint){
            p=map.Clamp(p);
            if(Free(p))return p;
            int cx=Mathf.RoundToInt(p.x),cy=Mathf.RoundToInt(p.y);
            Vector2 best=p;float cost=float.MaxValue;
            for(int r=1;r<=W;r++){
                for(int y=Mathf.Max(cy-r,-halfZ);y<=Mathf.Min(cy+r,halfZ);y++)
                    for(int x=Mathf.Max(cx-r,-halfX);x<=Mathf.Min(cx+r,halfX);x++){
                        if(x!=cx-r&&x!=cx+r&&y!=cy-r&&y!=cy+r)continue;
                        var v=new Vector2(x,y);if(!Free(v))continue;
                        float d=(v-p).sqrMagnitude+.012f*(v-fromPoint).sqrMagnitude;
                        if(d<cost){best=v;cost=d;}
                    }
                if(cost<float.MaxValue)break;
            }
            return best;
        }
        // Only slow movers query the live traffic. The extra cost may be
        // crossed in a narrow gap, so a queue never makes land impassable.
        void Congestion(Troop unit,List<Troop> neighbours){
            // A vehicle already in the loading area must be able to leave.
            // Stacking a second heat map over a nearby truck saturates
            // the byte cost, hiding the difference between it and a free lane.
            if(loading!=null&&unit.detour>0&&unit.kind!=Kind.Mule&&(uint)unit.side<2&&
                loading[unit.side][Id(unit.pos)]==0)
                Array.Copy(loading[unit.side],traffic,N);
            else Array.Clear(traffic,0,N);
            bool truck=map.FreeStart&&unit.kind==Kind.Mule;
            foreach(var other in neighbours){
                if(other.kind.Marine())continue;
                if(other==unit||other.building||!other.alive||(other.pos-unit.pos).sqrMagnitude>(truck?52*52:16*16))continue;
                if(map.FreeStart&&unit.Joining(other))continue;
                bool docked=map.FreeStart&&other.kind==Kind.Mule&&!other.directed;
                bool parked=map.FreeStart&&unit.detour>0&&unit.waiting>=3&&
                    (!other.directed||other.holding||other.stationed);
                bool jam=map.FreeStart&&unit.detour>0&&other.waiting>=2;
                float r=docked?(unit.kind.Infantry()?4.55f:6.1f):unit.spec.radius+other.spec.radius+
                    (other.directed&&!other.engaged?.75f:unit.kind.Infantry()?.9f:1.42f);
                if(parked&&!docked)r+=.95f;
                if(truck)r=docked?6.55f:other.kind.Infantry()?3.45f:5.9f;
                int l=Mathf.Max(-halfX,Mathf.CeilToInt(other.pos.x-r)),right=Mathf.Min(halfX,Mathf.FloorToInt(other.pos.x+r));
                int low=Mathf.Max(-halfZ,Mathf.CeilToInt(other.pos.y-r)),top=Mathf.Min(halfZ,Mathf.FloorToInt(other.pos.y+r));
                float radius2=r*r;
                int hard=docked||parked?244:jam?96:other.motion>.6f?13:26;
                int soft=docked||parked?141:jam?42:other.motion>.6f?4:9;
                if(truck&&!docked){
                    hard=other.holding?244:other.directed?16:53;
                    soft=other.directed?4:14;
                }
                for(int y=low;y<=top;y++){
                    int row=halfX+(y+halfZ)*W;
                    float dz=y-other.pos.y;
                    for(int x=l;x<=right;x++){
                        float dx=x-other.pos.x;
                        float d=dx*dx+dz*dz;
                        if(d>=radius2)continue;
                        int cell=x+row;
                        traffic[cell]=(byte)Math.Min(map.FreeStart?254:60,(d<radius2*.58f?hard:soft)+traffic[cell]);
                    }
                }
            }
            // A physical contact can close an otherwise legal narrow cut.
            // Remember the blocked mouth for this unit only, not the entire
            // pass. This is a high price, never an impassable grid cell.
            if(unit.obstruction is Vector2 centre){
                int x=Mathf.RoundToInt(centre.x),z=Mathf.RoundToInt(centre.y);
                for(int j=Math.Max(-halfZ,z-2);j<=Math.Min(halfZ,z+2);j++){
                    int row=halfX+(j+halfZ)*W;
                    for(int i=Math.Max(-halfX,x-2);i<=Math.Min(halfX,x+2);i++)
                        if((i-x)*(i-x)+(j-z)*(j-z)<=4)traffic[row+i]=255;
                }
            }
        }
        // Supercover traversal. At a diagonal corner both side cells must be free.
        public bool Clear(Vector2 a,Vector2 b,int room=1)=>Line(a,b,room,false,255);
        internal bool SurveyLane(Vector2 a,Vector2 b)=>Line(a,b,2,false,255,null,observed);
        bool Line(Vector2 a,Vector2 b,int room,bool live,int maxPrice,int[] delay=null,byte[] survey=null){
            var roomMap=survey??clearance;
            if(!map.Contains(a)||!map.Contains(b))return false;
            int i=Id(a),end=Id(b);
            if(i==end)return roomMap[i]>=room;
            int sx=b.x<a.x?-1:1,sz=b.y<a.y?-1:1,sy=sz*W;
            int x=i%W,z=i/W,toX=end%W,toZ=end/W;
            float dx=Mathf.Abs(a.x-b.x),dy=Mathf.Abs(a.y-b.y);
            float tx=dx<1e-7f?float.PositiveInfinity:(.5f+sx*(x-halfX-a.x))*dy;
            float ty=dy<1e-7f?float.PositiveInfinity:(.5f+sz*(z-halfZ-a.y))*dx;
            while(i!=end){
                if(z==toZ||x!=toX&&tx<ty-1e-6f){i+=sx;x+=sx;tx+=dy;}
                else if(x==toX||ty<tx-1e-6f){i+=sy;z+=sz;ty+=dx;}
                else{
                    if(roomMap[i+sx]==0||roomMap[i+sy]==0)return false;
                    i+=sx+sy;x+=sx;z+=sz;tx+=dy;ty+=dx;
                }
                if(roomMap[i]<room||price[i]>maxPrice||(live&&traffic[i]>0)||delay!=null&&delay[passage[i]]>0)return false;
            }
            return true;
        }
        readonly int[] preference=new int[11];
        // A wing and a single vehicle must price a marked bridge alike.
        // Penalise other crossings of this arm without closing any exit.
        internal void PreferGate(int id,int[] costs){
            for(int j=1;j<costs.Length;j++)
                costs[j]=id!=0&&map.Family(j)==map.Family(id)&&j!=id?180:0;
        }
        public void Route(Troop u,Vector2 p,List<Troop> neighbours=null,bool column=true){
            bool detour=neighbours!=null;
            if(detour)Congestion(u,neighbours);
            int[] delay=column&&u.waiting<7&&u.detour<=0?u.march?.route?.preference:null;
            if(u.waypoints.Count>0&&u.march?.pass is Vector2 via){
                // An explicit crossing takes precedence over traffic cost. Keep
                // the alternatives usable if a structure blocks the approach.
                PreferGate(Crossing(via),preference);
                delay=preference;
            }
            int room=u.detour>0?(u.kind.Infantry()?3:5):u.kind.Infantry()?1:2;
            if(map.FreeStart&&u.kind==Kind.Mule)room=4;
            Path(u.pos,p,u.path,room,detour,delay);
        }
        public void Path(Vector2 origin,Vector2 end,List<Vector2> path,int margin=2,bool live=false,int[] delay=null){
            path.Clear();
            origin=map.Clamp(origin);
            Vector2 p=Approach(end,origin);
            if(Line(origin,p,Math.Min(margin,3),live,11,delay)){path.Add(p);return;}
            int start=Id(origin),target=Id(p);
            int best=search.Find(start,target,margin,live,delay);
            if(best==start){if(Free(p)&&start==target)path.Add(p);return;}
            Vector2 goal=best==target?p:At(best);
            path.Add(goal);
            // Only pull the string tight when it preserves the chosen surface and clearance.
            int required=Math.Min(margin,(int)clearance[best]),limit=price[best];
            for(int i=search.Previous(best);i!=start;i=search.Previous(i)){
                int next=search.Previous(i);
                required=Math.Min(required,(int)clearance[i]);
                limit=Math.Max(limit,(int)price[i]);
                int testRoom=Math.Min(required,(int)clearance[next]);
                if(!Line(goal,next==start?origin:At(next),Math.Max(1,testRoom),live,Math.Max(11,Math.Max(limit,(int)price[next])))){
                    goal=At(i);path.Add(goal);
                    required=Math.Min(margin,(int)clearance[i]);limit=price[i];
                }
            }
            if(!Clear(origin,path[^1])&&Free(origin))path.Add(At(start));
        }
    }
}
