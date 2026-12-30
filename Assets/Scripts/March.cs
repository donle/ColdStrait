using System;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.InteropServices;
using Unity.Burst;

namespace Strait
{
    // The slot travels with its order, including queued legs. A march never owns
    // a unit, so removing a member or changing an order cannot strand the rest.
    public sealed class MarchSlot
    {
        public readonly Vector2 facing,anchor;
        internal March route;
        internal readonly float file,rank;
        internal readonly float arrivalRadius;
        // The final berth remains reserved for a stop order. If the player
        // appends another leg, cross the chosen span in files without parking.
        internal readonly Vector2? pass;
        internal bool released,keepRight,crossed;
        internal int transit;
        internal MarchSlot(March route,Vector2 facing,Vector2 delta,Vector2 anchor,Vector2 travel,Vector2? through,float radius=24){
            arrivalRadius=radius;
            this.facing=facing;this.anchor=anchor;pass=through;this.route=route;
            rank=Vector2.Dot(delta,travel);
            file=delta.x*travel.y-delta.y*travel.x;
        }
    }

    [BurstCompile]
    internal sealed class March
    {
        internal struct Section
        {
            public Vector2 point,normal;
            public float distance,left,right;
        }
        readonly Section[] track;
        readonly Grid grid;
        readonly float cruise,spread;
        readonly Vector2 endpoint;
        int revision,west,east,westLane,eastLane;
        // On the irregular estuary a route may enter the same arm twice.
        // Keep the traversals in travel order, including their direction.
        struct Crossing {
            public int at,id,lane;
        }
        List<Crossing> crossings;
        internal int[] preference {get;private set;}
        // Crossing demand is reconstructed from live orders. Cancellation,
        // reassignment and losses therefore remove their demand immediately.
        public void Reserve(Troop u,Vector2 from,int[] traffic,int[] balance){
            int weight=u.kind.Infantry()?1:2;
            void Count(int index,int lane){
                if(index==0)return;
                var p=track[index];
                if(u.routeDistance>p.distance+11||
                   Mathf.Abs((from-p.point).magnitude-(u.pos-p.point).magnitude)>48)return;
                int id=grid.Crossing(p.point);
                traffic[id]+=weight;
                balance[id]+=weight*lane;
            }
            if(crossings!=null){
                foreach(var hit in crossings)Count(hit.at,hit.lane);
            }else{
                Count(west,westLane);Count(east,eastLane);
            }
        }
        // The tactical chart needs the chosen public crossing, not the
        // detailed navigation path (which can pass unseen buildings).
        internal int Gates(int trail=0){
            if(crossings!=null){
                int code=0,bits=0;
                foreach(var entry in crossings)if(entry.at>=trail){
                    code|=entry.id<<bits;bits+=4;if(bits==28)break;
                }
                return code;
            }
            int w=west>0&&trail<=west?grid.Crossing(track[west].point):0;
            int e=east>0&&trail<=east?grid.Crossing(track[east].point):0;
            if(w==0||e==0)return w+e;
            return west<east?w+e*16:e+w*16;
        }
        int census=-1,members;
        float progress;
        public void Pace(Troop u,int tick){
            if(census!=tick){census=tick;members=0;progress=0;}
            if(u.engaged||u.delayed>2.2f||u.waiting>2)return;
            progress+=u.routeDistance-Mathf.Clamp(u.march.rank,-7,7);
            members++;
        }
        float start=-1,length,passUntil=-1;
        public void Oncoming(float now)=>passUntil=now+3.4f;
        public March(Grid grid,Vector2 at,Vector2 goal,float speed,float width,int[] demand,int[] balance,int count,bool split=false){
            this.grid=grid;cruise=speed;spread=width;
            endpoint=grid.Spawn(goal);
            revision=grid.Revision;
            var origin=grid.Spawn(at);
            var corners=grid.columnPath;
            grid.Path(origin,endpoint,corners,Mathf.Clamp(Mathf.CeilToInt(spread*.6f)+2,2,6),false,demand);
            // One exact-size allocation survives the order. The corner list
            // belongs to this grid and is read synchronously during planning.
            int points=1;
            var cursor=origin;
            for(int i=corners.Count-1;i>=0;i--){
                float len=(corners[i]-cursor).magnitude;
                if(len<.01f)continue;
                points+=Mathf.CeilToInt(len/2.2f);
                cursor=corners[i];
            }
            track=new Section[points];
            int write=1;
            track[0].point=origin;
            for(int i=corners.Count-1;i>=0;i--){
                var delta=corners[i]-origin;
                float len=delta.magnitude;
                if(len<.01f)continue;
                int steps=Mathf.CeilToInt(len/2.2f);
                for(int j=1;j<=steps;j++){
                    float t=(float)j/steps;
                    track[write++]=new Section{point=origin+delta*t,distance=length+t*len};
                }
                origin=corners[i];length+=len;
            }
            if(grid.map.FreeStart)TraceGates(at,balance,count,width);
            else if(grid.map.Large)for(int i=1;i<track.Length;i++){
                int crossing=grid.Crossing(track[i].point);
                if(crossing==0)continue;
                if(crossing<=5)west=i;
                else east=i;
            }
            // The main deck has space for two columns abreast. Pick the
            // less occupied half, with the natural approach as a tie breaker.
            if(!grid.map.FreeStart&&balance!=null&&count<=12&&width<11){
                int Pick(int index,int id){
                    if(index==0||grid.Crossing(track[index].point)!=id)return 0;
                    if(balance[id]!=0)return balance[id]>0?-1:1;
                    return at.y+goal.y*.4f>=0?1:-1;
                }
                westLane=Pick(west,3);eastLane=Pick(east,8);
            }
            // A blocked outer file must rejoin its own wing. Without this,
            // the individual search could throw it onto a different bridge.
            if((split||demand!=null||spread<10)&&(west>0||east>0)){
                preference=new int[11];
                for(int j=1;j<=10;j++){
                    int index=j<=5?west:east;
                    if(index>0&&j!=grid.Crossing(track[index].point))preference[j]=62;
                }
            }
            // Keep the engine's exact normalization (including axial and
            // degenerate segments) so existing replays retain the same files.
            for(int i=0;i<track.Length;i++){
                var tangent=(track[Math.Min(track.Length-1,i+2)].point-track[Math.Max(i-2,0)].point).normalized;
                track[i].normal=new Vector2(tangent.y,-tangent.x);
            }
            grid.ProfileMarch(track,spread);
        }

        // Probe a whole corridor in one synchronous call. Consume the same
        // width samples, in the same order, as Grid.Room and its map bounds.
        // The spans never escape and no separate path cache can go stale.
        [BurstCompile(CompileSynchronously=true,FloatMode=FloatMode.Strict)]
        internal static void Profile(ref Section first,int count,ref byte room,int halfX,int halfZ,float spread){
            int stride=halfX*2+1;
            var path=MemoryMarshal.CreateSpan(ref first,count);
            var cells=MemoryMarshal.CreateReadOnlySpan(ref room,stride*(halfZ*2+1));
            float extent=Mathf.Min(30,Mathf.Max(6,spread+1));
            for(int i=0;i<count;i++){
                ref var s=ref path[i];
                s.left=Reach(s.point,-s.normal,extent,cells,halfX,halfZ,stride);
                s.right=Reach(s.point,s.normal,extent,cells,halfX,halfZ,stride);
            }
            // Propagate tight corners before and after the bottleneck.
            for(int i=1;i<count;i++)Taper(ref path[i],ref path[i-1]);
            for(int i=count-2;i>=0;i--)Taper(ref path[i],ref path[i+1]);
        }
        static float Reach(Vector2 p,Vector2 d,float extent,ReadOnlySpan<byte> field,int hx,int hz,int width){
            float r=0;
            while(r<extent){
                Vector2 at=p+d*(r+.85f);
                if(Mathf.Abs(at.x)>hx||Mathf.Abs(at.y)>hz)break;
                int id=Mathf.RoundToInt(at.x)+hx+(Mathf.RoundToInt(at.y)+hz)*width;
                int room=field[id];
                if(room<2)break;
                r+=.85f;
                // Clearance k guarantees a usable band through k-2 cells.
                // Preserve the original float additions for replay accuracy.
                int skip=(int)((room-2)*1.17f);
                while(skip-->0&&r<extent)r+=.85f;
            }
            return r;
        }
        void TraceGates(Vector2 startPoint,int[] balance,int count,float width){
            for(int i=1;i<track.Length;i++){
                int id=grid.Crossing(track[i].point);
                if(id==0)continue;
                int first=i;
                while(i+1<track.Length&&grid.Crossing(track[i+1].point)==id)i++;
                var gate=grid.map.terrain.gates[id];
                int lane=0;
                if(balance!=null&&gate.width==22&&count<=12&&width<11){
                    lane=balance[id]!=0?(balance[id]>0?-1:1):
                        Vector2.Dot(startPoint-gate.centre,gate.Right)>0?1:-1;
                }
                crossings??=new List<Crossing>(3);
                crossings.Add(new Crossing{at=i,id=id,lane=lane});
                startPoint=track[first].point;
            }
            if(crossings==null)return;
            preference=new int[11];
            for(int i=1;i<=10;i++)preference[i]=54;
            foreach(var hit in crossings)preference[hit.id]=0;
        }
        // While traversing a ramp laterally, give this hull right of way.
        // Otherwise the entire through column can carry it out over the
        // water even when its own steering points back towards the bank.
        internal bool CrossingTraffic(Vector2 p){
            if(preference==null)return false;
            if(grid.map.FreeStart){
                int ramp=grid.map.terrain.Ramp(p);
                return ramp!=0&&preference[ramp]!=0;
            }
            if(Mathf.Abs(Mathf.Abs(p.x)-32)>17)return false;
            float towardsSpan=Mathf.Sign(Mathf.Sign(p.x)*32-p.x);
            int gate=grid.Crossing(p+Vector2.right*(towardsSpan*2.7f));
            return gate!=0&&preference[gate]!=0;
        }
        static void Taper(ref Section a,ref Section b){
            float step=Mathf.Abs(a.distance-b.distance)*.52f;
            a.left=Mathf.Min(a.left,b.left+step);a.right=Mathf.Min(a.right,b.right+step);
        }
        internal bool Outdated=>revision!=grid.Revision;
        internal int BlockedAt {get;private set;}
        internal Vector2 Destination=>endpoint;
        internal bool Intact(){
            if(revision==grid.Revision)return true;
            if(revision==-1)return false;
            revision=grid.Revision;
            for(int i=1;i<track.Length;i++)
                if(!grid.Clear(track[i-1].point,track[i].point)){revision=-1;BlockedAt=i;return false;}
            return true;
        }
        public bool Guide(Troop u,float now,out Vector2 waypoint,out float speed){
            var station=u.march;
            waypoint=u.goal;speed=1;
            if(station.released||track.Length<2||length<8||!Intact())return false;
            if(start<0)start=now;
            // A rolling search window prevents jumping between close hairpins.
            int max=Math.Min(track.Length-1,u.trail+(u.routeDistance==0?24:5));
            float best=float.MaxValue,along=0;
            int bestIndex=0;
            for(int i=Math.Max(0,u.trail-4);i<max;i++){
                var a=track[i];var b=track[i+1];
                var d=b.point-a.point;float l=b.distance-a.distance;
                float off=Mathf.Clamp(Vector2.Dot(d,u.pos-a.point)/l,i==0?-35:0,l);
                float gap=(a.point+d*(off/l)-u.pos).sqrMagnitude;
                if(gap<best){best=gap;bestIndex=i;along=a.distance+off;}
            }
            along=Mathf.Max(along,u.routeDistance);
            if(grid.map.Large&&bestIndex>u.trail)u.delayed=0;
            u.routeDistance=along;u.trail=Math.Max(u.trail,bestIndex);
            float remaining=length-along;
            float distance=(u.goal-u.pos).sqrMagnitude;
            if(remaining<Mathf.Max(8,-station.rank+8)||distance<64||best>32*32||
               now-start>length/cruise*1.85f+10||u.waiting>=4){
                station.released=true;return false;
            }
            float ahead=along+Mathf.Clamp(6.3f+Mathf.Sqrt(best)*.26f,6,10);
            int j=bestIndex;
            while(j+1<track.Length-1&&track[j+1].distance<ahead)j++;
            var cur=track[j];var next=track[j+1];
            float t=Mathf.InverseLerp(cur.distance,next.distance,ahead);
            Vector2 axis=Vector2.LerpUnclamped(cur.normal,next.normal,t);
            float left=Mathf.Lerp(cur.left,next.left,t),right=Mathf.Lerp(cur.right,next.right,t);
            // Passing convoys share a right-hand rule. Move the whole file,
            // including the rear guard, before it reaches the oncoming hulls.
            float shift=0;
            if(passUntil>now){
                float bias=Mathf.Clamp01((passUntil-now)*.58f);
                shift=Mathf.Min(4.8f,right*.59f)*bias;
                right-=shift;left=Mathf.Lerp(left,Mathf.Max(0,shift-1.4f),bias);
            }
            float room=station.file<0?left:right;
            float scale=Mathf.Min(1,room/spread);
            var basePoint=Vector2.LerpUnclamped(cur.point,next.point,t);
            waypoint=basePoint+axis*(shift+station.file*scale);
            int lane=basePoint.x<0?westLane:eastLane;
            if(crossings!=null&&passUntil<=now){
                foreach(var hit in crossings){
                    if(hit.lane==0||Mathf.Abs(track[hit.at].distance-ahead)>31)continue;
                    var gate=grid.map.terrain.gates[hit.id];
                    var offset=basePoint-gate.centre;
                    float alongGate=Mathf.Abs(Vector2.Dot(offset,gate.axis));
                    float direction=Vector2.Dot(axis,gate.Right);
                    if(alongGate>=19||Mathf.Abs(direction)<.55f)continue;
                    float blend=Mathf.SmoothStep(0,1,(19-alongGate)/11);
                    float deckScale=Mathf.Min(1,3.76f/spread);
                    float lateral=hit.lane*4.82f+Mathf.Sign(direction)*station.file*deckScale;
                    waypoint+=gate.Right*((lateral-Vector2.Dot(waypoint-gate.centre,gate.Right))*blend);
                    scale=Mathf.Lerp(scale,deckScale,blend);
                    break;
                }
            }else if(lane!=0&&passUntil<=now&&Mathf.Abs(basePoint.y)<15&&Mathf.Abs(axis.y)>.54f){
                float distanceToPier=Mathf.Abs(Mathf.Abs(basePoint.x)-32);
                float blend=Mathf.SmoothStep(0,1,(20-distanceToPier)/11);
                float deckScale=Mathf.Min(1,3.76f/spread);
                float z=lane*4.82f+Mathf.Sign(axis.y)*station.file*deckScale;
                waypoint.y=Mathf.Lerp(waypoint.y,z,blend);
                scale=Mathf.Lerp(scale,deckScale,blend);
            }
            if(!grid.Free(waypoint))waypoint=basePoint;
            // Pace fast scouts to the slowest member. Rows naturally lengthen
            // at a choke as the outer files yield to the inner ones.
            float stagger=(1-scale)*Mathf.Abs(station.file)*.87f;
            float scheduled=(now-start)*cruise+station.rank-stagger;
            // An obstructed formation can run behind its timetable. Bound
            // each file's lead by actual progress rather than letting the
            // scouts sprint away as soon as they find an opening.
            if(length>84&&members>=3&&remaining>16&&passUntil<=now){
                float limit=progress/members+4+Mathf.Min(5,spread*.23f);
                scheduled=Mathf.Min(scheduled,limit+Mathf.Clamp(station.rank,-7,7)-stagger*.35f);
            }
            float catchUp=Mathf.Clamp((scheduled-along)*.115f,-.62f,.7f);
            speed=Mathf.Clamp(cruise*(1+catchUp)/u.spec.speed,.24f,1);
            return true;
        }
        public void Remaining(Skirmish game,Troop u,List<Vector2> line){
            for(int i=u.trail+2;i<track.Length;i+=3){
                if(!game.See(track[i].point,u.side))break;
                line.Add(track[i].point);
            }
        }
    }

    public sealed partial class Skirmish
    {
        readonly int[] wings=new int[UnitLimit];
        readonly int[] passageDemand=new int[11],passageBalance=new int[11];
        int[] Queues(int side,Vector2 origin,Vector2 goal,Vector2 objective,bool append){
            Array.Clear(passageBalance,0,passageBalance.Length);
            Array.Clear(passageDemand,0,passageDemand.Length);
            if(!layout.Large)return null;
            int designated=grid.Crossing(goal);
            if(designated!=0){
                if(!layout.FreeStart)return null;
                grid.PreferGate(designated,passageDemand);
                return passageDemand;
            }
            if((origin-goal).sqrMagnitude<35*35)return null;
            foreach(var u in units){
                if(u.side!=side||!u.alive||!u.directed||u.march?.route==null||u.march.released)continue;
                if(!append&&pendingMembers.ContainsKey(u))continue;
                u.march.route.Reserve(u,origin,passageDemand,passageBalance);
            }
            // Give separate fronts their own approach. A route cutting across
            // the middle relay may be a few metres shorter but it exposes a
            // flanking column to that fight. This is a cost, never a hard ban.
            int start=grid.Shore(origin),finish=grid.Shore(objective);
            int crossing=finish==1?start:finish;
            bool local=start!=0&&finish!=0&&start!=finish&&(start==1||finish==1);
            bool busy=false;
            for(int j=1;j<passageDemand.Length;j++){
                int cap=layout.GateWidth(j) switch {22=>31,15=>23,_=>14};
                int extra=Mathf.Clamp((passageDemand[j]-cap)*3/4,0,27);
                if(layout.FreeStart){
                    // Weight queue length by the actual width. The detour
                    // remains optional if the alternative is a long way round.
                    extra=Mathf.Clamp((passageDemand[j]-cap)*4/5,0,42);
                }else if(local&&(j<=5?2:3)==crossing){
                    float lane=((j-1)%5-2)*24.5f;
                    float gap=Mathf.Abs(lane-objective.y);
                    extra+=Mathf.Clamp(Mathf.RoundToInt((gap-10)*.96f),0,24);
                }
                passageDemand[j]=extra;
                busy|=extra>0;
            }
            return busy?passageDemand:null;
        }
        // Repair an interrupted command once per wing. Units already beyond
        // a new obstruction never backtrack to rejoin members behind it.
        static bool NearStation(Troop u)=>u.march.released&&(u.pos-u.goal).sqrMagnitude<24*24;
        void RepairMarch(Troop leader,March old){
            var origin=Vector2.zero;
            float width=1,speed=100;
            bool beyond=leader.trail>=old.BlockedAt;
            group.Clear();
            foreach(var u in units){
                if(!u.alive||u.march?.route!=old||NearStation(u)||!u.directed||
                   beyond!=(u.trail>=old.BlockedAt)||(u.pos-leader.pos).sqrMagnitude>48*48)continue;
                group.Add(u);origin+=u.pos;
                speed=Mathf.Min(speed,u.spec.speed);
                width=Mathf.Max(width,Mathf.Abs(u.march.file));
            }
            if(group.Count==0)return;
            origin/=group.Count;
            var goal=old.Destination;
            IndexMembers(group);
            var delay=Queues(leader.side,origin,goal,leader.march.anchor,false);
            // Preserve an unobstructed approach already being taken. A
            // closure on the far river must not split a wing on the near one.
            if(old.preference!=null){
                int gates=old.Gates();
                while(gates>0){
                    int id=gates&15;gates>>=4;
                    var span=layout.Passage(id);
                    var direction=layout.Axis(id)*8;
                    if((layout.FreeStart?(span-origin).sqrMagnitude>32*32:Mathf.Abs(span.x-origin.x)>32)||
                       !grid.Clear(span-direction,span+direction))continue;
                    delay??=passageDemand;
                    for(int i=1;i<=10;i++)if(layout.Family(id)==layout.Family(i))delay[i]=old.preference[i];
                }
            }
            var route=group.Count>1&&(goal-origin).sqrMagnitude>64?
                new March(grid,origin,goal,speed,width,delay,passageBalance,group.Count):null;
            foreach(var u in group){
                u.march.route=route;u.march.released=false;
                u.trail=u.waiting=0;
                u.routeDistance=u.checkIn=u.bypass=u.delayed=u.reroute=0;
                u.bestDistance=float.MaxValue;u.path.Clear();
            }
        }
        void RepairMarches(){
            foreach(var u in units){
                if(!u.alive||!u.directed||u.march==null||NearStation(u))continue;
                var route=u.march.route;
                if(route!=null&&route.Outdated&&!route.Intact())RepairMarch(u,route);
                if(!u.march.released)u.march.route?.Pace(u,ticks);
            }
        }
        Vector2? Passage(Vector2 point){
            int id=grid.Crossing(point);
            return id==0?null:layout.Passage(id);
        }
        Vector2 Departure(Troop u){
            var last=u.march;
            foreach(var step in u.waypoints)last=step.formation;
            return last?.pass??u.LastStop;
        }
        readonly int[] column=new int[UnitLimit];
        readonly float[] latitude=new float[(UnitLimit+9)/10];

        // A whole-company order still has one set of final berths. On a long
        // two-river journey, plan the centre and two flanks separately. Keep
        // the original ten-unit contingents together when assigning flanks.
        // An explicit crossing, queued leg or column takes precedence.
        bool Columns(FieldOrder order){
            int n=group.Count;
            Array.Clear(column,0,n);
            if(!layout.Large||n<50||order.append||order.formation==Formation.Column||
               order.action!=Directive.Attack&&order.action!=Directive.Move)return false;
            int shore=grid.Shore(order.point);
            if(shore==0||!layout.FreeStart&&shore<2)return false;
            int source=5-shore,across=0;
            Vector2 lateral=Vector2.up;
            if(layout.FreeStart){
                var origin=Vector2.zero;
                for(int i=0;i<n;i++){
                    int bank=grid.Shore(origins[i]);
                    if(bank!=0&&bank!=shore)across++;
                    origin+=origins[i];
                }
                var travel=order.point-origin/n;
                if(travel.sqrMagnitude<58*58)return false;
                lateral=Right(travel.normalized);
            }else for(int i=0;i<n;i++)if(grid.Shore(origins[i])==source)across++;
            if(across<n*3/4)return false;
            int teams=(n+9)/10,outer=(teams+1)/4;
            for(int i=0;i<teams;i++){
                int end=Math.Min(n,i*10+10);
                float z=0;
                for(int j=i*10;j<end;j++)z+=Vector2.Dot(group[j].pos,lateral);
                latitude[i]=z/(end-i*10);
            }
            for(int i=0;i<n;i++){
                int team=pendingMembers[owners[i]]/10;
                int rank=0;
                for(int j=0;j<teams;j++)
                    if(latitude[j]<latitude[team]||latitude[j]==latitude[team]&&j<team)rank++;
                column[i]=rank<outer?1:rank>=teams-outer?2:0;
            }
            return true;
        }
        int Dispatch(FieldOrder order,bool cycle,Troop target){
            int n=group.Count,accepted=0;
            var span=Passage(order.point);
            float radius=24;
            if(layout.FreeStart&&n>1){
                // The formation can be much deeper on an inlet than on
                // open ground. Use the real reach of this order's slots.
                float extent=0;
                for(int k=0;k<n;k++)extent=Mathf.Max(extent,(positions[k]-order.point).sqrMagnitude);
                radius=Mathf.Clamp(Mathf.Sqrt(extent)+8,24,72);
            }
            Array.Clear(wings,0,n);
            IndexMembers(group);
            bool split=Columns(order);
            // Widely separated wings approach independently instead of turning
            // back towards an imaginary average position on the other shore.
            for(int band=0;band<(split?3:1);band++)
            for(int i=0;i<n;i++){
                if(wings[i]!=0||column[i]!=band)continue;
                var origin=Vector2.zero;var center=Vector2.zero;
                int count=0;
                float speed=100;
                for(int j=i;j<n;j++){
                    if(column[j]!=band||wings[j]!=0||(origins[j]-origins[i]).sqrMagnitude>44*44)continue;
                    if(layout.FreeStart&&grid.Shore(origins[j])!=grid.Shore(origins[i]))continue;
                    wings[j]=i+1;count++;
                    origin+=origins[j];center+=positions[j];
                    speed=Mathf.Min(speed,owners[j].spec.speed);
                }
                origin/=count;center/=count;
                if(layout.FreeStart){
                    // The average of a crescent can be in open water.
                    // Pick an actual member as the nearest legal pivot.
                    Vector2 Pivot(Vector2 mean,Vector2[] slots){
                        int zone=grid.Shore(slots[i]);
                        if(grid.Free(mean)&&grid.Shore(mean)==zone)return mean;
                        float radius=float.MaxValue;
                        var result=slots[i];
                        for(int k=i;k<n;k++)if(wings[k]==i+1){
                            float gap=(slots[k]-mean).sqrMagnitude;
                            if(gap>=radius)continue;
                            radius=gap;result=slots[k];
                        }
                        return result;
                    }
                    origin=Pivot(origin,origins);center=Pivot(center,positions);
                }
                var travel=order.direction==0?facing:(center-origin).normalized;
                float width=1;
                for(int j=i;j<n;j++)if(wings[j]==i+1)
                    width=Mathf.Max(width,Mathf.Abs(Vector2.Dot(positions[j]-center,Right(travel))));
                var via=span??center;
                var route=count>1&&(origin-via).sqrMagnitude>64?
                    new March(grid,origin,via,speed,width,Queues(group[0].side,origin,via,order.point,order.append),layout.Large&&!span.HasValue?passageBalance:null,count,split):null;
                for(int j=i;j<n;j++){
                    if(wings[j]!=i+1)continue;
                    var u=owners[j];var point=positions[j];
                    // Later wings count the demand already committed by this one.
                    if(split)pendingMembers.Remove(u);
                    Vector2? through=null;
                    if(span.HasValue){
                        int gate=grid.Crossing(order.point);
                        float deck=layout.GateWidth(gate)==0?3.3f:layout.GateWidth(gate)*.5f-2.3f;
                        var across=layout.FreeStart?layout.terrain.gates[gate].Right:Vector2.up;
                        float y=Vector2.Dot(point-center,across);
                        float lateral=Mathf.Clamp(y,-deck,deck);
                        if(deck<4)lateral=u.kind.Infantry()?(y< -1?-3.6f:y>1?3.6f:0):y<0?-1.95f:1.95f;
                        var track=via+across*lateral;
                        through=grid.Free(track)?track:via;
                    }
                    var slot=n>1||order.direction!=0||span.HasValue?
                        new MarchSlot(route,facing,point-center,order.point,travel,through,radius):null;
                    bool fight=order.action==Directive.Attack||order.action==Directive.Expand||order.action==Directive.Establish;
                    var enemy=u.weapon?target:null;
                    if(cycle){if(u.Patrol(point,order.append,slot)){u.escort=null;accepted++;}}
                    else if(order.append){if(u.Append(point,fight,enemy,slot))accepted++;}
                    else {u.Go(point,fight,enemy,slot);accepted++;}
                }
            }
            pendingMembers.Clear();
            return accepted;
        }
        // On Mono the first large movement otherwise compiles the entire
        // formation solver in the input frame. Use private hulls on the
        // initial menu grid. No order is issued to a live army or recorded.
        internal void PrepareNavigation(){
            if(phase!=Phase.Briefing)return;
            // Let Mono compile the command handler too. In the briefing
            // phase Execute always stops at its initial guard.
            Execute(new FieldOrder{action=Directive.Move},player);
            group.Clear();
            var dest=new Vector2(15,2);
            for(int i=0;i<30;i++)
                group.Add(new Troop{kind=i%2==0?Kind.Rifle:Kind.Lancer,pos=new Vector2(-19+i%5,-3+i/5),hp=1});
            Arrange(dest,Formation.Wedge,false,false);
            Dispatch(new FieldOrder{action=Directive.Move,point=dest},false,null);
            // Include the first follow step. Otherwise the projection and
            // local steering routines are compiled on the first simulation
            // tick that happens to share a frame with a large order.
            foreach(var unit in group){
                unit.march?.route?.Pace(unit,ticks);
                Move(unit,unit.goal,Step);
            }
            Array.Clear(owners,0,group.Count);
            group.Clear();
        }
        public void RouteLine(Troop u,List<Vector2> line) {
            line.Clear();
            if(!u.directed)return;
            line.Add(u.pos);
            for(int i=u.path.Count-1;i>=0;i--){
                var p=u.path[i];
                if(!See(p,u.side))break;
                line.Add(p);
            }
            if(u.march!=null&&!u.march.released)u.march.route?.Remaining(this,u,line);
            line.Add(u.goal);
        }
    }
}
