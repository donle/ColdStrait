using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        // Resolve all destinations on the same connected stretch of the
        // channel. Picking independent nearest squares would put one wing
        // on the far side of a sand bar, a hundred metres' sailing away.
        sealed class FleetBerths
        {
            const int N=Hydrography.N,W=Hydrography.W;
            readonly int[] seen=new int[N],blocked=new int[N],queue=new int[N];
            readonly ushort[] distance=new ushort[N];
            static readonly int[] step={1,W,-1,-W};
            int visit,count;
            public void Reserve(Vector2 p,float radius=4.95f){
                int x=Mathf.RoundToInt(p.x)+Hydrography.X,z=Mathf.RoundToInt(p.y)+Hydrography.Z;
                int r=Mathf.CeilToInt(radius);
                for(int j=Math.Max(0,z-r);j<=Math.Min(Hydrography.H-1,z+r);j++)
                    for(int i=Math.Max(0,x-r);i<=Math.Min(W-1,x+r);i++){
                        float a=i-Hydrography.X-p.x,b=j-Hydrography.Z-p.y;
                        if(a*a+b*b<radius*radius)blocked[j*W+i]=visit;
                    }
            }
            public void Sample(Tideway lanes,Vector2 p,int extent,bool preview){
                if(++visit==int.MaxValue){
                    Array.Clear(seen,0,N);Array.Clear(blocked,0,N);visit=1;
                }
                int first=Hydrography.Id(p);
                count=1;queue[0]=first;distance[first]=0;seen[first]=visit;
                for(int i=0;i<count;i++){
                    int id=queue[i],d=distance[id]+1;
                    if(d>extent)break;
                    foreach(var delta in step){
                        int k=id+delta;
                        if(seen[k]==visit||!(preview?lanes.chart.prices[k]!=0:lanes.FreeCell(k)))continue;
                        seen[k]=visit;queue[count++]=k;distance[k]=(ushort)d;
                    }
                }
            }
            // Keep the final approach open. Fast escorts often reach a bay
            // before the transport. A free patch of water beside a sandbar
            // might be the only path into the bay, even far from the ramp.
            readonly List<Vector2> approach=new(24);
            public void Fairway(Tideway lanes,Troop boat){
                if(!lanes.Route(boat.pos,boat.goal,approach)||approach.Count==0)return;
                Vector2 p=approach[0];
                float remaining=44;
                Reserve(p,5.9f);
                // Construction changes the water graph. A loaded tender must
                // round the new pier and put its ramp on an adjacent beach.
                if(boat.HarbourOrder.Valid&&boat.Load>0)
                    Reserve(boat.HarbourOrder.sea,17);
                for(int i=1;i<=approach.Count&&remaining>0;i++){
                    var end=i==approach.Count?boat.pos:approach[i];
                    float distance=(p-end).magnitude;
                    int n=Math.Max(1,Mathf.CeilToInt(Math.Min(remaining,distance)*.45f));
                    var limit=Vector2.MoveTowards(p,end,remaining);
                    for(int j=1;j<=n;j++)Reserve(Vector2.Lerp(p,limit,(float)j/n),5.05f);
                    remaining-=distance;p=end;
                }
            }
            public Vector2 Place(Vector2 goal,Tideway lanes,bool precise=false){
                if(precise&&lanes.Free(goal)&&blocked[Hydrography.Id(goal)]!=visit)return goal;
                float best=float.MaxValue;
                int chosen=-1;
                for(int i=0;i<count;i++){
                    int id=queue[i];
                    if(blocked[id]==visit)continue;
                    float cost=(Hydrography.At(id)-goal).sqrMagnitude+.028f*distance[id]*distance[id]+
                        (lanes.chart.prices[id]==14?4:0);
                    if(cost>=best)continue;
                    best=cost;chosen=id;
                }
                if(chosen<0)return Hydrography.At(queue[0]);
                var at=Hydrography.At(chosen);
                Reserve(at);return at;
            }
        }
        readonly List<Troop> flotilla=new(UnitLimit);
        readonly List<Vector2> flotillaSlots=new(UnitLimit);
        FleetBerths slips;
        Tideway previewLanes;
        Vector2 FreeBerth(Vector2 p,Troop self,List<Troop> ignore,int side){
            slips??=new FleetBerths();
            var target=lanes.Nearest(p);
            slips.Sample(lanes,target,37,false);
            foreach(var ship in ships)if(ship!=self&&ship.alive&&(ignore==null||!ignore.Contains(ship))){
                if(ship.side!=side&&!ship.spotted)continue;
                slips.Reserve(ship.pos);
                if(ship.side==side&&ship.directed)slips.Reserve(ship.LastStop);
            }
            return slips.Place(target,lanes);
        }
        void FleetLayout(Vector2 aim,Formation shape,bool append,bool preview,ushort direction,List<Vector2> slots,bool screen=false){
            int count=flotilla.Count;
            if(count==0)return;
            var sea=preview?(previewLanes??=new Tideway(Sea)):lanes;
            var target=sea.Nearest(aim);
            var centre=Vector2.zero;
            int side=flotilla[0].side;
            foreach(var boat in flotilla)centre+=append?boat.LastStop:boat.pos;
            var axis=direction==0?(target-centre/count).normalized:Forward(direction-1);
            if(axis.sqrMagnitude<.2f)axis=Vector2.up;
            if(preview){PreviewHeading=axis;PreviewArmour=count;}
            var lateral=Right(axis);
            slips??=new FleetBerths();
            slips.Sample(sea,target,Math.Min(265,(screen?92:30)+count*4),preview);
            if(preview)foreach(var u in units)if(u.kind.Offshore()&&u.alive&&(u.side==side||u.spotted))
                slips.Reserve(u.pos,u.spec.radius+1.48f);
            foreach(var boat in ships){
                if(!boat.alive||flotilla.Contains(boat)||boat.side!=side&&!boat.spotted)continue;
                if(boat.side==side&&boat.directed){
                    slips.Reserve(boat.LastStop);
                    if(screen&&(boat.Landing||boat.HarbourOrder.Valid||boat.OilOrder>=0)&&
                       (boat.goal-target).sqrMagnitude<44*44)slips.Fairway(sea,boat);
                }
                else slips.Reserve(boat.pos);
            }
            int columns=shape==Formation.Line?Math.Min(count,10):shape==Formation.Column?count<=8?1:2:
                Math.Min(count,Math.Min(7,Mathf.CeilToInt(Mathf.Sqrt(count*1.35f))));
            int rows=(count+columns-1)/columns;
            for(int i=0;i<count;i++){
                int row=i/columns;
                float x=i%columns-(Math.Min(count-row*columns,columns)-1)*.5f;
                float aft=(row-(rows-1)*.4f)*7.1f;
                if(shape==Formation.Wedge)aft+=(Mathf.Abs(x)-(columns-1)*.19f)*3.95f;
                slots.Add(slips.Place(target+lateral*(x*5.74f)-axis*aft,sea,count==1));
            }
        }
        int SailOrder(FieldOrder order,bool cycle,Troop target,bool screen=false){
            int count=flotilla.Count;
            if(count==0)return 0;
            flotillaSlots.Clear();
            FleetLayout(order.point,order.formation,order.append,false,order.direction,flotillaSlots,screen);
            // Assign the nearest remaining hull to each berth to minimise crossings.
            int accepted=0;
            bool fight=order.action==Directive.Attack;
            for(int i=0;i<count;i++){
                var point=flotillaSlots[i];
                float best=float.MaxValue;int pick=i;
                for(int j=i;j<count;j++){
                    var ship=flotilla[j];
                    float d=((order.append?ship.LastStop:ship.pos)-point).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;pick=j;
                }
                var u=flotilla[pick];flotilla[pick]=flotilla[i];flotilla[i]=u;
                var enemy=u.weapon&&target!=null&&CanEngage(u,target)?target:null;
                if(cycle){if(u.Patrol(point,order.append))accepted++;}
                else if(order.append){if(u.Append(point,fight,enemy))accepted++;}
                else{u.Go(point,fight,enemy);accepted++;}
            }
            return accepted;
        }

        // Prefer passing to starboard, slow the following file and leave
        // fixed banks to the global path. Ground collision never sees a ship.
        Vector2 Tiller(Troop u,Vector2 heading,ref float speed){
            var right=Right(heading);float helm=0;
            foreach(var other in ships){
                if(other==u||!other.alive)continue;
                var delta=other.pos-u.pos;
                if(delta.sqrMagnitude>49)continue;
                float ahead=Vector2.Dot(heading,delta);
                if(ahead<.1f)continue;
                float offset=Vector2.Dot(right,delta);
                float space=4.3f-Mathf.Abs(offset);
                if(space<=0)continue;
                bool opposite=other.directed&&Vector2.Dot(heading,Forward(other.heading))<-.18f;
                float sign=opposite||Mathf.Abs(offset)<.42f?1:offset>0?-1:1;
                float steer=space*Mathf.Min(1,(7-ahead)*.37f)*.32f;
                helm+=sign*steer;
                if(ahead<5.4f&&space>1.4f)speed=Mathf.Min(speed,opposite?.76f:
                    !other.directed?.75f:Mathf.Clamp(.34f+.14f*(ahead-2),.35f,.9f));
            }
            if(Mathf.Abs(helm)<.06f)return heading;
            var course=(heading+right*Mathf.Clamp(helm,-1.25f,1.25f)).normalized;
            if(lanes.Clear(u.pos,u.pos+course*2.05f))return course;
            var alternate=(heading-right*Mathf.Clamp(helm,-.78f,.78f)).normalized;
            return lanes.Clear(u.pos,u.pos+alternate*1.6f)?alternate:heading;
        }
        void Sail(Troop u,Vector2 goal,float dt){
            if(u.target!=null)goal=lanes.Nearest(goal);
            if(!lanes.Free(goal))goal=lanes.Nearest(goal);
            float remaining=(goal-u.pos).sqrMagnitude;
            if(remaining<=.58f){
                if(u.target==null){
                    var station=u.goal;
                    u.Arrive();
                    if(!u.directed&&u.passage==null){u.goal=station;u.moored=true;}
                }
                else if(!u.engaged){u.target=null;u.Arrive();}
                return;
            }
            if(u.path.Count==0||ticks>=u.nextCourse&&(goal-u.lastCourse).sqrMagnitude>4){
                lanes.Route(u.pos,goal,u.path);
                u.lastCourse=goal;u.nextCourse=ticks+14;
            }
            while(u.path.Count>=2){
                var next=u.path[^2];
                float d=(u.path[^1]-u.pos).sqrMagnitude;
                if(d>.015f&&((d>8&&ticks%9!=u.id%9)||!lanes.Clear(u.pos,next)))break;
                u.path.RemoveAt(u.path.Count-1);
            }
            if(u.path.Count==0){u.Arrive();return;}
            var mark=u.path[^1];var ray=mark-u.pos;
            float distance=ray.magnitude;
            if(distance<.01f){u.path.Clear();return;}
            var course=ray/distance;
            float rate=1;
            u.delayed+=dt;
            if(remaining<u.bestDistance-.8f){
                u.bestDistance=remaining;u.delayed=0;
            }
            if(distance>1.95f&&remaining>5&&u.delayed<2.5f)course=Tiller(u,course,ref rate);
            if(u.delayed>4.5f){
                if(remaining<18&&u.target==null&&u.passage==null){u.Arrive();return;}
                u.delayed=0;u.bestDistance=float.MaxValue;u.path.Clear();
            }
            float desired=Yaw(course);
            u.heading=Mathf.MoveTowardsAngle(u.heading,desired,dt*(u.kind==Kind.Monitor?102:166));
            float turn=Mathf.Abs(Mathf.DeltaAngle(u.heading,desired));
            float throttle=rate*Mathf.Clamp01(1.27f-turn/108f);
            u.wakeSpeed=Mathf.MoveTowards(u.wakeSpeed,throttle,dt*2.3f);
            float step=Mathf.Min(distance,u.spec.speed*dt*Mathf.Min(u.wakeSpeed,throttle));
            if(step<.0003f)return;
            var nextPosition=u.pos+course*step;
            if(!lanes.Clear(u.pos,nextPosition)){
                nextPosition=Vector2.MoveTowards(u.pos,mark,step);
                if(!lanes.Clear(u.pos,nextPosition)){u.path.Clear();return;}
            }
            u.motion=step/(dt*u.spec.speed);u.travel+=step;
            u.pos=nextPosition;
        }

        bool PushShip(Troop u,Vector2 by){
            Vector2 next=u.pos+by;
            if(!lanes.Clear(u.pos,next))return false;
            u.pos=next;
            return true;
        }
        void SeparateFleet(){
            // Two contact sweeps; iterate the second in reverse to avoid
            // consistently moving the same end of a convoy in a long queue.
            for(int pass=0;pass<2;pass++)for(int i=0;i<ships.Count;i++){
                int ai=pass==0?i:ships.Count-i-1;
                var a=ships[ai];
                if(!a.alive)continue;
                if(pass==0&&!a.directed){
                    a.wakeSpeed=Mathf.Max(0,a.wakeSpeed-.12f);
                    if(a.moored&&!a.engaged&&!a.holding){
                        var rest=a.goal-a.pos;
                        if(rest.sqrMagnitude>.025f&&rest.sqrMagnitude<22*22&&a.nextCourse<=ticks){
                            foreach(var through in ships){
                                if(through!=a&&through.alive&&through.directed&&!through.engaged&&
                                   (through.pos-a.pos).sqrMagnitude<9*9){a.nextCourse=ticks+32;break;}
                            }
                            if(a.nextCourse<=ticks&&lanes.Clear(a.pos,a.goal))
                                PushShip(a,Vector2.ClampMagnitude(rest,.095f));
                        }
                    }
                }
                for(int j=i+1;j<ships.Count;j++){
                    var b=ships[pass==0?j:ships.Count-j-1];
                    if(!b.alive)continue;
                    Vector2 delta=a.pos-b.pos;
                    float d=delta.sqrMagnitude;
                    if(d>28)continue;
                    float length=Mathf.Sqrt(d);
                    Vector2 away=length>.0001f?delta/length:Vector2.right;
                    float needs=a.spec.radius+b.spec.radius+
                        .68f*(Mathf.Abs(Vector2.Dot(Forward(a.heading),away))+Mathf.Abs(Vector2.Dot(Forward(b.heading),away)));
                    if(length>=needs)continue;
                    var split=away*Mathf.Min(.55f,(needs-length)*.9f);
                    float fraction=a.holding&&!b.holding?.14f:b.holding&&!a.holding?.86f:.5f;
                    if(!PushShip(a,split*fraction))PushShip(b,-split);
                    else if(!PushShip(b,-split*(1-fraction)))PushShip(a,split*(1-fraction));
                }
            }
        }
    }
}
