using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // All orders reserve space against other formations and their queued destinations.
    // Regenerated on demand from simulation state. Camera selection is never authoritative.
    public sealed partial class Skirmish
    {
        // A truck needs sqrt(1.72² + 2.94²) metres from centre to corner.
        // Checking one ring of bins requires a bin at least two radii wide.
        const int Cell=7,Cols=Grid.X*2/Cell+3,Rows=Grid.Z*2/Cell+3;
        readonly int[] lotHeads=new int[Cols*Rows];
        readonly bool[] nearLot=new bool[Cols*Rows];
        struct Lot {
            public Vector2 point,axis;
            public float width,depth,radius;
            public int previous;
        }
        Lot[] lots=new Lot[UnitLimit*3+1];
        int lotCount,driveCount;
        readonly (Vector2 from,Vector2 delta,float length)[] drives=new (Vector2,Vector2,float)[BuildingLimit];
        readonly Vector2[] localSlots=new Vector2[UnitLimit],origins=new Vector2[UnitLimit];
        readonly Troop[] owners=new Troop[UnitLimit];
        readonly Vector2[] positions=new Vector2[UnitLimit];
        static int Bucket(Vector2 p)=>(int)(p.x+Grid.X)/Cell+1+((int)(p.y+Grid.Z)/Cell+1)*Cols;
        static float HalfWidth(Kind k)=>k.Infantry()?.68f:1.72f;
        static float HalfDepth(Kind k)=>k.Infantry()?.73f:k==Kind.Mule?2.94f:2.56f;
        // Slightly round up the half-diagonal of each footprint. Most
        // infantry queries can discard a vehicle lot without four projections.
        static float RadiusBound(Kind k)=>k.Infantry()?1f:k==Kind.Mule?3.41f:3.09f;
        static Vector2 Right(Vector2 axis)=>new(axis.y,-axis.x);
        static Vector2 Forward(float heading)=>new(Mathf.Sin(heading*Mathf.Deg2Rad),Mathf.Cos(heading*Mathf.Deg2Rad));
        void Reserve(Vector2 p,Kind kind,Vector2 axis){
            int key=Bucket(p);
            if(lotHeads[key]==0)for(int row=key-Cols;row<=key+Cols;row+=Cols)
                nearLot[row-1]=nearLot[row]=nearLot[row+1]=true;
            if(++lotCount==lots.Length)Array.Resize(ref lots,lotCount*2);
            lots[lotCount]=new Lot{point=p,axis=axis,width=HalfWidth(kind),depth=HalfDepth(kind),radius=RadiusBound(kind),previous=lotHeads[key]};
            lotHeads[key]=lotCount;
        }
        // Reserve planned construction for destinations only. Paths can
        // still cross a site. An opponent's plans must never change a
        // preview or a rally point on this side of the fog.
        readonly List<Expedition> pendingSites=new(12);
        void Occupancy(int side,List<Troop> moving,bool deployment=false){
            pendingSites.Clear();
            if(layout.FreeStart&&!deployment){
                foreach(var job in outposts)
                    if(job.side==side&&job!=protectedMine)pendingSites.Add(job);
                for(int i=0;i<layout.ore.Length;i++){
                    var job=expeditions[side,i];
                    if(job!=null&&job!=protectedMine)pendingSites.Add(job);
                }
            }
            driveCount=0;
            if(layout.Large&&!deployment)foreach(var u in units){
                if(u.side!=side||!u.alive||u.kind!=Kind.Smelter||u.deposit<0||driveCount==drives.Length)continue;
                var deposit=layout.ore[u.deposit];
                var d=u.pos-deposit;
                drives[driveCount++]=(deposit,d,d.sqrMagnitude);
            }
            lotCount=0;Array.Clear(lotHeads,0,lotHeads.Length);Array.Clear(nearLot,0,nearLot.Length);
            if(moving!=null&&moving.Count>1)IndexMembers(moving);
            foreach(var u in units){
                if(u.building||u.kind.Vessel()||!u.alive||!deployment&&u.side!=side)continue;
                if(moving!=null&&moving.Count>0&&
                    (moving.Count==1?u==moving[0]:pendingMembers.ContainsKey(u)))continue;
                if(deployment){
                    Reserve(u.pos,u.kind,Forward(u.heading));continue;
                }
                if(!u.directed||u.engaged)Reserve(u.pos,u.kind,Forward(u.heading));
                if(u.directed){
                    var p=u.LastStop;
                    var axis=u.march!=null?u.march.facing:(p-u.pos).normalized;
                    Reserve(p,u.kind,axis.sqrMagnitude<.9f?Vector2.up:axis);
                    if((p-u.goal).sqrMagnitude>1)Reserve(u.goal,u.kind,axis.sqrMagnitude<.9f?Vector2.up:axis);
                }
            }
        }
        Expedition protectedMine;
        bool InsideWorksite(Vector2 p,Expedition job){
            if(job.deposit<0)return Grid.Near(p,job.pad,5.85f);
            var vein=layout.ore[job.deposit];
            var delta=p-vein;
            float distance=delta.sqrMagnitude;
            if(distance<6.15f*6.15f)return true;
            if(distance>26*26||job.pad==Vector2.zero)return false;
            if(Grid.Near(p,job.pad,6.1f))return true;
            var run=job.pad-vein;
            float t=Mathf.Clamp01(Vector2.Dot(delta,run)/Mathf.Max(1,run.sqrMagnitude));
            return (delta-run*t).sqrMagnitude<25;
        }
        bool Space(Vector2 p,Kind k,Vector2 axis,bool preview,bool tight=false,int bank=0){
            if(!grid.Parkable(p,bank,tight||k.Infantry(),preview))return false;
            if(deploymentArea!=null&&!grid.Reached(p,deploymentArea))return false;
            if(protectedMine!=null&&InsideWorksite(p,protectedMine))return false;
            for(int i=0;i<pendingSites.Count;i++)
                if(InsideWorksite(p,pendingSites[i]))return false;
            if(k!=Kind.Mule)for(int i=0;i<driveCount;i++){
                var lane=drives[i];
                Vector2 q=p-lane.from;
                if(q.sqrMagnitude>21*21)continue;
                float t=Mathf.Clamp01(Vector2.Dot(q,lane.delta)/Mathf.Max(1,lane.length));
                if((q-lane.delta*t).sqrMagnitude<4.1f*4.1f)return false;
            }
            if(lotCount==0)return true;
            int key=Bucket(p);
            if(!nearLot[key])return true;
            var across=Right(axis);
            float w=HalfWidth(k),l=HalfDepth(k),radius=RadiusBound(k);
            for(int row=key-Cols;row<=key+Cols;row+=Cols)
                for(int col=row-1;col<=row+1;col++)for(int i=lotHeads[col];i>0;i=lots[i].previous){
                    ref var lot=ref lots[i];
                    float x=p.x-lot.point.x,z=p.y-lot.point.y,r=radius+lot.radius;
                    if(x*x+z*z>r*r)continue;
                    float c=Mathf.Abs(axis.x*lot.axis.x+axis.y*lot.axis.y);
                    float s=Mathf.Abs(across.x*lot.axis.x+across.y*lot.axis.y);
                    if(Mathf.Abs(x*axis.x+z*axis.y)<l+c*lot.depth+s*lot.width&&
                       Mathf.Abs(x*across.x+z*across.y)<w+c*lot.width+s*lot.depth&&
                       Mathf.Abs(x*lot.axis.x+z*lot.axis.y)<lot.depth+c*l+s*w&&
                       Mathf.Abs(x*lot.axis.y-z*lot.axis.x)<lot.width+c*w+s*l)return false;
                }
            return true;
        }
#if UNITY_EDITOR
        int tightTests,berthTests,slotFailures;
#endif
        Vector2 OpenSlot(Vector2 aim,Kind k,Vector2 axis,bool preview,bool tight=false,int bank=0){
            aim=layout.Clamp(aim);
            if(Space(aim,k,axis,preview,tight,bank))return aim;
            var best=aim;
            float score=float.MaxValue;
            for(int ring=1;ring<=44&&ring*ring<=score;ring++){
                for(int x=-ring;x<=ring;x++){
                    int step=Math.Abs(x)==ring?1:2*ring;
                    for(int y=-ring;y<=ring;y+=step){
#if UNITY_EDITOR
                        tightTests++;
#endif
                        var v=aim+new Vector2(x,y);
                        float cost=x*x+y*y+.35f*Mathf.Abs(x*axis.x+y*axis.y);
                        if(cost>=score||!Space(v,k,axis,preview,tight,bank))continue;
                        score=cost;best=v;
                    }
                }
            }
            if(score<float.MaxValue)return best;
            if(!tight)return OpenSlot(aim,k,axis,preview,true,bank);
            if(bank!=0)return OpenSlot(aim,k,axis,preview,true);
            return preview?aim:grid.Spawn(aim);
        }
        // During one dispatch the reserved set only grows. A failed
        // integer fallback position cannot become free for the next identical
        // hull. Each of the three footprints rejects it at most once. Exact
        // (sub-cell) ideal slots always take precedence over the fallback.
        const int BerthStride=Grid.X*2+1;
        readonly byte[] unavailable=new byte[BerthStride*(Grid.Z*2+1)];
        // Once a peninsula fills up, many hulls need to search much
        // farther than their immediate neighbours. For each footprint,
        // continue the same outward sweep at the tail of the company.
        // A tested slot stays occupied for the rest of this dispatch.
        readonly int[] fringe=new int[5];
        Vector2 Fringe(Vector2 aim,Kind k,Vector2 axis,bool preview,int bank,int bit){
            int x0=Mathf.RoundToInt(aim.x),z0=Mathf.RoundToInt(aim.y);
            int cx=x0+Grid.X,cz=z0+Grid.Z;
            int count=fringe[bit];
            for(int ring=(int)Math.Sqrt(count)/2;ring<=80;ring++){
                int start=ring==0?0:(2*ring-1)*(2*ring-1);
                int last=(2*ring+1)*(2*ring+1);
                for(int n=count;n<last;n++){
                    // Circular order around the edge of the square.
                    int side=ring==0?0:(n-start)/(2*ring);
                    int along=n-start-side*ring*2-ring;
                    int x=cx+(side==0?along:side==1?ring:side==2?-along:-ring);
                    int z=cz+(side==0?-ring:side==1?along:side==2?ring:-along);
                    if((uint)x>=BerthStride||(uint)z>=Grid.Z*2+1)continue;
                    int key=x+z*BerthStride;
                    if((unavailable[key]&bit)!=0)continue;
                    unavailable[key]|=(byte)bit;
                    var p=new Vector2(x-Grid.X,z-Grid.Z);
                    if(!Space(p,k,axis,preview,false,bank))continue;
                    fringe[bit]=n+1;
                    return p;
                }
                count=last;
            }
            fringe[bit]=count;
            return OpenSlot(aim,k,axis,preview,true,bank);
        }
        Vector2 Berth(Vector2 ideal,Kind k,Vector2 axis,bool preview,int bank,Vector2? rally=null,Vector2? home=null){
            var aim=layout.Clamp(ideal);
            if(Space(aim,k,axis,preview,false,bank)&&(!home.HasValue||grid.DetourPenalty(aim,home.Value)==0))return aim;
            int cx=Mathf.RoundToInt(aim.x),cz=Mathf.RoundToInt(aim.y);
            int bit=k.Infantry()?1:k==Kind.Mule?4:2;
            float best=float.MaxValue;
            Vector2 goal=aim;
            int search=rally.HasValue?18:54;
            for(int ring=0;ring<=search&&(ring-.5f)*(ring-.5f)<=best;ring++){
                int left=cx-ring,right=cx+ring,bottom=cz-ring,top=cz+ring;
                int xMax=Math.Min(layout.X,right),xMin=Math.Max(-layout.X,left);
                for(int z=Math.Max(-layout.Z,bottom);z<=Math.Min(layout.Z,top);z++){
                    bool entire=z==bottom||z==top;
                    int start=entire?xMin:left< -layout.X?right:left;
                    int stride=entire?1:ring*2;
                    int row=(z+Grid.Z)*BerthStride+Grid.X;
                    for(int x=start;x<=xMax;x+=stride){
#if UNITY_EDITOR
                        berthTests++;
#endif
                        int key=row+x;
                        if((unavailable[key]&bit)!=0)continue;
                        float dx=x-aim.x,dz=z-aim.y;
                        float cost=dx*dx+dz*dz+.35f*Mathf.Abs(dx*axis.x+dz*axis.y);
                        if(cost>=best)continue;
                        var p=new Vector2(x,z);
                        if(!Space(p,k,axis,preview,false,bank)){
                            unavailable[key]|=(byte)bit;
                            continue;
                        }
                        if(home.HasValue){cost+=grid.DetourPenalty(p,home.Value);if(cost>=best)continue;}
                        best=cost;goal=p;
                    }
                }
            }
#if UNITY_EDITOR
            if(best==float.MaxValue)slotFailures++;
#endif
            if(best<float.MaxValue)return goal;
            return rally.HasValue?Fringe(rally.Value,k,axis,preview,bank,bit):OpenSlot(aim,k,axis,preview,true,bank);
        }
        bool SameBank(Vector2 a,Vector2 b){
            if(layout.FreeStart)return grid.Shore(b)==0||grid.Shore(a)==grid.Shore(b);
            if(!layout.Large||DeltaTerrain.Bank(b)<1.4f)return true;
            int Island(Vector2 p){
                int side=p.x<0?-1:1;
                return Mathf.Abs(p.x)<DeltaTerrain.Channel(p.y*side)?0:side;
            }
            return DeltaTerrain.Bank(a)>=1.4f&&Island(a)==Island(b);
        }
        // Moving ranks can press a stationary rear guard back onto a bridge.
        // If the order was to continue inland, find another berth beyond the
        // ramp. Never relocate an explicit hold or a guard ordered onto a deck.
        void ClearRamp(Troop u){
            int zone=grid.Parking(u.parkAnchor);
            if(zone<8||grid.Parking(u.pos)==zone)return;
            // The siting mask also excludes a narrow buffer around the
            // sea. A unit nudged onto that strip after it has arrived
            // is not blocking a crossing. Only reopen an actual ramp.
            if(layout.FreeStart&&grid.Shore(u.pos)==(zone&7)&&layout.terrain.Ramp(u.pos)==0)return;
            group.Clear();group.Add(u);
            Occupancy(u.side,group);
            Vector2 facing=Forward(u.parkYaw);
            // A wall may run between the ramp and its nearest opening. Search
            // on the objective side of the jam, not back along the convoy.
            var aim=layout.FreeStart?Vector2.MoveTowards(u.pos,u.parkAnchor,15):u.pos;
            var slot=OpenSlot(aim,u.kind,facing,false,false,zone);
            if(grid.Parking(slot)!=zone||!SameBank(slot,u.parkAnchor))return;
            u.Go(slot,false,null,new MarchSlot(null,facing,default,u.parkAnchor,facing,null));
        }
        // A fast vehicle can reach a rear berth before the assigned
        // lead tank. Uncross their final approaches while the area is open.
        // Never trade between orders or modify a player's queued route.
        void ReviseRanks(){
            for(int i=0;i<units.Count;i++){
                var a=units[i];
                if(layout.Large&&a.stationed&&a.parkTime<29&&!a.directed&&
                   !a.engaged&&a.escort==null&&a.kind!=Kind.Mule&&!a.holding&&a.alive)ClearRamp(a);
                if(!a.directed||a.target!=null||a.engaged||a.march?.route==null||a.patrol!=null||a.shifts>0||a.kind==Kind.Mule)continue;
                // A through order has no parking berth to trade. Its entry
                // bank and mid-span progress belong to the actual vehicle.
                if(layout.FreeStart&&a.march.pass.HasValue&&a.waypoints.Count>0)continue;
                var d=a.goal-a.pos;
                if(d.sqrMagnitude>32*32||d.sqrMagnitude<1)continue;
                Troop best=null;
                float gain=4;
                for(int j=i+1;j<units.Count;j++){
                    var b=units[j];
                    if(b.march?.route!=a.march.route||b.target!=null||b.engaged||b.patrol!=null||b.shifts>0||
                       b.kind.Infantry()!=a.kind.Infantry()||b.kind==Kind.Mule||!b.alive||!b.directed)continue;
                    if(layout.FreeStart&&b.march.pass.HasValue&&b.waypoints.Count>0)continue;
                    float saved=Vector2.Dot(a.pos-b.pos,b.goal-a.goal);
                    if(saved<=gain||(b.goal-b.pos).sqrMagnitude>32*32||
                       !grid.Clear(a.pos,b.goal)||!grid.Clear(b.pos,a.goal))continue;
                    best=b;gain=saved;
                }
                if(best!=null)a.TradeSlot(best);
            }
        }
        bool Arriving(Troop u){
            if(u.march.pass.HasValue&&u.waypoints.Count>0)return false;
            int bank=grid.Shore(u.march.anchor);
            if(bank!=0&&grid.Shore(u.pos)!=bank)return false;
            float limit=layout.Large?24:14;
            // At a narrow headland even the nearest rank can still be a
            // bend away. Do not park a trailing unit early on a ramp or
            // swap its berth to the back of an unrelated traffic queue.
            if(layout.FreeStart&&grid.Parking(u.march.anchor)>=8&&
               (grid.Parking(u.pos)<8||
                (u.pos-u.march.anchor).sqrMagnitude>u.march.arrivalRadius*u.march.arrivalRadius))return false;
            if((u.pos-u.goal).sqrMagnitude>limit*limit&&(u.pos-u.march.anchor).sqrMagnitude>limit*limit){
                // A 143-strong block can extend well beyond the normal
                // arrival radius. Only settle beside its own tail, on the
                // destination bank and beyond the ramp. Never shortcut a
                // queued crossing, patrol, escort or attack.
                var anchor=u.march.anchor;
                if(!layout.FreeStart||bank==0||u.delayed<6.2f||u.waypoints.Count>0||
                    u.patrol!=null||u.advance||u.escort!=null||u.target!=null||
                    (u.pos-anchor).sqrMagnitude>u.march.arrivalRadius*u.march.arrivalRadius||grid.Parking(u.pos)<8)return false;
                int settled=0;
                foreach(var other in units){
                    if(other.side!=u.side||other.directed||!other.stationed||!other.alive||
                       (other.parkAnchor-anchor).sqrMagnitude>.04f||
                       (other.pos-u.pos).sqrMagnitude>=13*13||grid.Shore(other.pos)!=bank||!grid.Clear(u.pos,other.pos))continue;
                    if(++settled==3)return true;
                }
                return false;
            }
            int count=0;
            foreach(var v in units){
                if(v.side==u.side&&v!=u&&v.alive&&!v.building&&!v.directed&&
                   (v.pos-u.pos).sqrMagnitude<12*12&&++count>=2)return true;
            }
            return false;
        }
        bool Settle(Troop u){
            group.Clear();group.Add(u);
            Occupancy(u.side,group);
            protectedMine=u.escort;
            Vector2 direction=u.march.facing;
            int bank=grid.Parking(u.march.anchor);
            Vector2 aim=u.pos,best=aim;
            float score=float.MaxValue;
            for(int r=1;r<=10&&r*r<score;r++)
                for(int x=-r;x<=r;x++){
                    int step=Math.Abs(x)==r?1:r*2;
                    for(int z=-r;z<=r;z+=step){
                        var p=aim+new Vector2(x,z);
                        float radial=(p-u.march.anchor).sqrMagnitude;
                        if(layout.FreeStart&&bank>=8&&radial>u.march.arrivalRadius*u.march.arrivalRadius)continue;
                        float cost=x*x+z*z+.75f*(p-u.goal).sqrMagnitude+.2f*radial;
                        if(cost>=score||!Space(p,u.kind,direction,false,false,bank)||!grid.Clear(u.pos,p))continue;
                        bool clear=true;
                        foreach(var v in units){
                            if(v==u||!v.alive||v.building||v.side!=u.side||v.directed)continue;
                            var segment=p-u.pos;
                            var near=Vector2.Lerp(u.pos,p,Vector2.Dot(segment,v.pos-u.pos)/Mathf.Max(.01f,segment.sqrMagnitude));
                            float gap=HalfWidth(v.kind)+HalfWidth(u.kind)-.55f;
                            if((near-v.pos).sqrMagnitude<gap*gap){clear=false;break;}
                        }
                        // If there is no clear aisle and the unit has been
                        // stationary for several seconds, let it pass through
                        // yielding ranks to an empty pocket. Never displace Hold.
                        if(!clear&&u.waiting>=4&&layout.Large)cost+=30;
                        if(cost<score&&(clear||u.waiting>=4&&layout.Large)){score=cost;best=p;}
                    }
                }
            protectedMine=null;
            if(score==float.MaxValue)return false;
            u.goal=best;return true;
        }
        // A rally is a stream of births, often from multiple production sites.
        // Use one bearing and a common lattice at the flag so the last arrivals
        // extend the ranks. The same parking and yielding rules apply as for J.
        void Reinforce(Troop u,Vector2 aim,bool flag){
            group.Clear();group.Add(u);
            Occupancy(u.side,group);
            var axis=(aim-u.pos).normalized;
            if(axis.sqrMagnitude<.9f)axis=Vector2.up;
            if(!flag||!layout.Large){
                u.Go(OpenSlot(aim,u.kind,axis,false,true,grid.Parking(aim)),true);
                return;
            }
            var approach=aim-headquarters[u.side].pos;
            if(approach.sqrMagnitude>4)axis=Forward(Mathf.Round(Yaw(approach)/45)*45);
            var across=Right(axis);
            int bank=grid.Parking(aim);
            bool foot=u.kind.Infantry();
            float width=foot?1.88f:3.76f,depth=foot?1.95f:5.55f;
            float best=24*24;
            Vector2 point=aim;
            for(int row=-6;row<=6;row++){
                float z=depth*row;
                float rowCost=z*z+Mathf.Max(0,foot?z:-z)*4;
                if(rowCost>best)continue;
                for(int file=-10;file<=10;file++){
                    float x=width*file;
                    float cost=rowCost+x*x;
                    if(cost>=best)continue;
                    var p=aim+across*x+axis*z;
                    if(!Space(p,u.kind,axis,false,false,bank))continue;
                    point=p;best=cost;
                }
            }
            if(best>=24*24)point=OpenSlot(aim,u.kind,axis,false,false,bank);
            u.Go(point,true,null,new MarchSlot(null,axis,default,aim,axis,null));
        }
        // Ranks are centred and sized to the actual hull type. A narrow column
        // grows extra files before it would run off the back of the map.
        float Ranks(int start,int count,int columns,float width,float step,float depth,Formation shape){
            float back=depth;
            for(int i=0;i<count;i++){
                int row=i/columns;
                float offset=i%columns-(Math.Min(columns,count-row*columns)-1)*.5f;
                float v=depth+row*step+(shape==Formation.Wedge?Mathf.Abs(offset)*width*.4f:0);
                localSlots[start+i]=new Vector2(offset*width,-v);
                back=Mathf.Max(back,v);
            }
            return back;
        }
        // A whole wing can shift away from the construction order to keep
        // its ranks clear of a cliff or the starting base. In that case put
        // one of the nearest guards inside working range before uncrossing.
        void AssignGuard(Expedition task,Vector2 axis,int armour){
            bool mine=task.deposit>=0;
            var aim=mine?layout.ore[task.deposit]:task.pad;
            float radius=mine?9.9f:11.5f;
            int first=-1,second=-1;
            for(int i=0;i<group.Count;i++){
                var p=positions[i];
                float d=(p-aim).sqrMagnitude;
                if(d<=radius*radius&&grid.Linked(aim,p))return;
                ref int index=ref (i>=armour?ref first:ref second);
                if(index<0||d<(positions[index]-aim).sqrMagnitude)index=i;
            }
            int shore=grid.Shore(aim);
            for(int pass=0;pass<2;pass++){
                int index=pass==0?first:second;
                if(index<0)continue;
                var origin=positions[index];
                float best=float.MaxValue;
                for(int r=7;r<=radius;r++)for(int i=0;i<48;i++){
                    var p=aim+Forward(i*7.5f)*r;
                    float cost=(origin-p).sqrMagnitude;
                    if(cost>=best||!Space(p,owners[index].kind,axis,false,false,shore)||!grid.Linked(aim,p))continue;
                    best=cost;positions[index]=p;
                }
                if(best<float.MaxValue)return;
            }
        }
        void Arrange(Vector2 aim,Formation shape,bool append,bool preview,ushort direction=0){
            int n=group.Count;
            int foot=0;
            Vector2 origin=default;
            bool miners=false;
            foreach(var u in group){
                if(u.kind.Infantry())foot++;
                if(u.kind==Kind.Mule)miners=true;
                origin+=append?Departure(u):u.pos;
            }
            origin/=n;
            Vector2 axis=direction==0?(aim-origin).normalized:Forward(direction-1);
            if(axis.sqrMagnitude<.1f)axis=Vector2.up;
            Vector2 across=Right(axis);
            int armour=n-foot;
            int carRows=layout.Large?6:4;
            int cars=shape switch{
                Formation.Column=>Mathf.Max(2,(armour+carRows-1)/carRows),
                Formation.Line=>Mathf.Min(layout.Large?14:9,Math.Max(1,armour)),
                _=>Math.Max(1,Mathf.CeilToInt(Mathf.Sqrt(armour*1.4f)))};
            int files=shape switch{
                Formation.Column=>Mathf.Max(3,(foot+(layout.Large?7:4))/(layout.Large?8:5)),
                Formation.Line=>Mathf.Min(layout.Large?24:14,Math.Max(1,foot)),
                _=>Math.Max(armour>0?cars*2:1,Mathf.CeilToInt(Mathf.Sqrt(foot*1.45f)))};
            float back=Ranks(0,armour,cars,3.82f,miners?6.2f:5.55f,0,shape);
            if(foot>0)back=Ranks(armour,foot,files,1.87f,2.05f,armour==0?0:back+(miners?4.4f:4),shape);
            int a=0,b=armour;
            for(int i=0;i<n;i++){
                var u=group[i];
                int j=u.kind.Infantry()?b++:a++;
                owners[j]=u;
                origins[j]=append?Departure(u):u.pos;
            }
            if(preview)grid.Observe(units,group[0].side);
            Occupancy(group[0].side,group);
            // Move the whole block first. A second squad sent to a busy flag
            // can occupy the neighbouring patch without scattering between ranks.
            for(int i=0;i<n;i++){
                var local=localSlots[i];
                positions[i]=across*local.x+axis*(local.y+back*.47f);
            }
            int bank=grid.Parking(aim);
            var center=aim;
            float best=float.MaxValue;
            if(n>=3){
                for(int r=0;r<=(layout.Large?8:4);r++){
                    if(r*r*9>=best)break;
                    for(int j=0;j<(r==0?1:12);j++){
                        var offset=Forward(j*30)*r*3;
                        var c=aim+offset;
                        float score=offset.sqrMagnitude+.15f*Vector2.Dot(offset,axis);
                        for(int i=0;i<n&&score<best;i++){
                            if(!Space(c+positions[i],owners[i].kind,axis,preview,false,bank))score+=(layout.Large?485f:142f)/n;
                        }
                        if(score<best){best=score;center=c;}
                    }
                }
            }
            // Count nearby reserved slots as part of the same gathering.
            // This includes the last one to three members of a large army
            // sent in small batches, even when their orders arrive separately.
            int gathered=n;
            if(layout.FreeStart&&bank>=8&&n+lotCount>=100)
                for(int i=1;i<=lotCount&&gathered<100;i++)
                    if((lots[i].point-aim).sqrMagnitude<=42*42)gathered++;
            bool crowded=n>=28||n>=4&&lotCount>=64||gathered>=100;
            if(crowded)Array.Clear(unavailable,0,unavailable.Length);
            Vector2? rally=null;
            if(layout.FreeStart&&gathered>=100&&bank>=8){
                Array.Clear(fringe,0,fringe.Length);
                rally=aim;
            }
            for(int i=0;i<n;i++){
                var slot=crowded?Berth(center+positions[i],owners[i].kind,axis,preview,bank,rally):
                    OpenSlot(center+positions[i],owners[i].kind,axis,preview,n==1,bank);
                positions[i]=slot;
                Reserve(slot,owners[i].kind,axis);
            }
            if(preview){PreviewHeading=axis;PreviewArmour=armour;return;}
            if(layout.FreeStart&&protectedMine!=null)AssignGuard(protectedMine,axis,armour);
            // Uncross pairs by minimising the sum of squared travel distances.
            // Order is stable across both peers. Never swap unequal footprints.
            for(int pass=0;pass<8;pass++){
                bool changed=false;
                for(int i=0;i<n;i++){
                    var o=origins[i];
                    var p=positions[i];
                    int end=i<armour?armour:n;
                    for(int j=i+1;j<end;j++){
                        if(miners&&(owners[i].kind==Kind.Mule)!=(owners[j].kind==Kind.Mule))continue;
                        var other=origins[j];
                        var q=positions[j];
                        if((o.x-other.x)*(p.x-q.x)+(o.y-other.y)*(p.y-q.y)>=-.01f)continue;
                        (owners[i],owners[j])=(owners[j],owners[i]);
                        origins[j]=o;o=other;changed=true;
                    }
                    origins[i]=o;
                }
                if(!changed)break;
            }
            facing=axis;
        }
        Vector2 facing;
        internal Vector2 PreviewHeading {get;private set;}
        internal int PreviewShips {get;private set;}
        internal int PreviewArmour {get;private set;}
        internal void ShowFormation(Vector2 aim,Formation shape,List<Vector2> slots,bool append=false,ushort direction=0){
            group.Clear();slots.Clear();flotilla.Clear();
            foreach(var u in units)if(u.selected&&u.alive&&!u.building&&u.side==player)
                (u.kind.Vessel()?flotilla:group).Add(u);
            PreviewShips=flotilla.Count;PreviewArmour=0;
            if(flotilla.Count>0)FleetLayout(aim,shape,append,true,direction,slots);
            if(group.Count==0)return;
            if(plan.Sea&&Sea.Water(aim))aim=Sea.Beach(aim,0,true).land;
            Arrange(aim,shape,append,true,direction);
            PreviewArmour+=PreviewShips;
            for(int i=0;i<group.Count;i++)slots.Add(positions[i]);
        }
    }
}
