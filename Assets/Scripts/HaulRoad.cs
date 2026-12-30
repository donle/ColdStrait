using UnityEngine;

namespace Strait
{
    // A local refinery has two loading bays. Keep the drill facing the vein
    // and back into the hopper instead of turning a six-metre truck around
    // in front of the oncoming one. Long-distance jobs use normal navigation.
    public sealed partial class Skirmish
    {
        static bool AtWork(Troop t)=>t.alive&&!t.holding&&!t.directed&&t.kind==Kind.Mule;
        int AvailableLane(Troop home,Troop self,Vector2 axis){
            bool left=true,right=true;
            foreach(var u in units){
                if(u==self||u.kind!=Kind.Mule||u.dock!=home||u.deposit!=home.deposit||!AtWork(u))continue;
                if(u.lane==2)return 0;
                if(u.lane<0)left=false;
                if(u.lane>0)right=false;
            }
            if(left&&right)return self==null||Vector2.Dot(self.pos-home.pos,Right(axis))<0?-1:1;
            return left?-1:right?1:0;
        }
        void OpenBays(Troop site){
            if(!layout.Large||site.deposit<0)return;
            // Re-route workers still delivering to headquarters before creating
            // the free truck. The outbound truck can then take the other bay.
            var vein=layout.ore[site.deposit];
            var axis=(vein-site.pos).normalized;
            foreach(var u in units)if(u.side==site.side&&u.deposit==site.deposit&&AtWork(u)&&
                (u.home==null||!u.home.alive||u.home.kind==Kind.Bastion||u.assigned)){
                u.home=site;ChooseLane(u,site,vein,axis);
            }
        }
        void TruckStandby(Troop u,Troop home,Vector2 axis){
            var lateral=Right(axis);
            int sign=Vector2.Dot(lateral,u.pos-home.pos)>0?1:-1;
            var where=home.pos+lateral*(9*sign)-axis*2;
            group.Clear();group.Add(u);Occupancy(u.side,group,true);
            u.hopper=OpenSlot(where,Kind.Mule,axis,false,true,grid.Parking(home.pos));
            u.shovel=u.hopper;
        }
        void ChooseLane(Troop u,Troop home,Vector2 vein,Vector2 axis,bool fresh=false){
            bool parked=u.dock==home&&u.lane==0&&grid.Free(u.hopper);
            u.dock=home;u.lane=AvailableLane(home,u,axis);u.serviceWait=u.pullAside=0;
            u.laneRevision=grid.Revision;u.reroute=0;u.path.Clear();
            if(u.lane==0){
                if(fresh)u.shovel=u.hopper=u.pos;
                else if(!parked)TruckStandby(u,home,axis);
                return;
            }
            if(TryBay(home,vein,axis,u.lane,out u.shovel,out u.hopper))return;
            if(layout.FreeStart){
                // The free truck may spawn on the obstructed side of a curved
                // bank. Try the opposite approach before joining a queue.
                bool busy=false;
                foreach(var other in units)if(other!=u&&other.kind==Kind.Mule&&other.dock==home&&
                    other.deposit==home.deposit&&other.lane!=0&&AtWork(other)){busy=true;break;}
                if(!busy){
                    u.lane=-u.lane;
                    if(TryBay(home,vein,axis,u.lane,out u.shovel,out u.hopper))return;
                    // Reserve the centre as both bays. A second vehicle waits
                    // outside until a grid change opens a two-way driveway.
                    u.lane=2;u.shovel=grid.Spawn(vein);u.hopper=grid.Spawn(home.pos+axis*5.9f);
                    return;
                }
                u.lane=0;
                if(!parked)TruckStandby(u,home,axis);
                return;
            }
            // An exceptionally narrow player-built lane can still serve one
            // truck. Others wait clear of the approach until a bay is released.
            var middle=grid.Spawn(vein);
            if(u.lane>0||!grid.Free(middle)){
                u.lane=0;TruckStandby(u,home,axis);
                return;
            }
            u.shovel=middle;u.hopper=grid.Spawn(home.pos+axis*5.9f);
        }
        bool TryBay(Troop home,Vector2 vein,Vector2 axis,int lane,out Vector2 shovel,out Vector2 hopper){
            float length=(vein-home.pos).magnitude;
            var lateral=Right(axis)*lane;
            // Leave room for both chassis on the diagonal edge of a square
            // refinery, and shorten the run if it is built next to the vein.
            foreach(float width in laneOffsets){
                var across=lateral*width;
                var excavation=vein+across-axis*Mathf.Min(1.7f,Mathf.Max(.18f,length-8));
                if(!grid.Free(excavation))continue;
                for(float reach=5.94f;reach<=Mathf.Min(8.15f,length-.5f);reach+=.32f){
                    var delivery=home.pos+axis*reach+across;
                    if(!grid.Free(delivery)||!grid.Clear(excavation,delivery))continue;
                    shovel=excavation;hopper=delivery;
                    return true;
                }
            }
            shovel=hopper=default;
            return false;
        }
        // The door drawn on a diagonal smelter can lie inside its square
        // footprint. Start in the actual loading bay on the chosen side.
        Vector2 TruckGate(Troop site,Vector2 axis){
            int lane=AvailableLane(site,null,axis);
            if(lane!=0&&TryBay(site,layout.ore[site.deposit],axis,lane,out _,out var exit))return exit;
            var lateral=Right(axis);
            int side=1;
            foreach(var u in units)if(u.dock==site&&u.lane==0&&AtWork(u))
                side-=Vector2.Dot(u.hopper-site.pos,lateral)>0?2:-2;
            return site.pos+lateral*(side>0?9:-9)-axis*2;
        }
        static readonly float[] laneOffsets={1.95f,1.76f,2.25f};
        // A truck returning to its bay may find that a parked tank was
        // squeezed against the unloading hatch. Move the nearest free
        // ally into a clear berth beside the lane. Keep an explicit hold,
        // patrol, mission, fight or another team's order intact.
        void ClearHaulPath(Troop truck,Vector2 direction,float distance){
            if(!layout.FreeStart||ticks%16!=truck.id%16||distance<.05f)return;
            var lateral=Right(direction);
            float best=Mathf.Min(7,distance+3.7f);
            Troop obstruction=null;
            foreach(var u in units){
                if(!u.alive||u.side!=truck.side||u.building||!u.weapon||u.directed||u.holding||
                   u.engaged||u.patrol!=null||u.target!=null||u.escort!=null)continue;
                var offset=u.pos-truck.pos;
                if(offset.sqrMagnitude>70)continue;
                float ahead=Vector2.Dot(offset,direction);
                if(ahead<-.25f||ahead>best)continue;
                float spread=u.kind.Infantry()?2.18f:3.94f;
                if(Mathf.Abs(Vector2.Dot(offset,lateral))>=spread||!grid.Clear(truck.pos,u.pos))continue;
                best=ahead;obstruction=u;
            }
            if(obstruction==null)return;
            var ally=obstruction;
            var axis=Forward(ally.heading);
            group.Clear();group.Add(ally);
            Occupancy(ally.side,group);
            int bank=grid.Shore(ally.pos);
            float gap=ally.kind.Infantry()?2.8f:4.9f;
            if(Vector2.Dot(ally.pos-truck.pos,lateral)<0)lateral=-lateral;
            var mid=truck.pos+direction*best;
            for(int k=0;k<4;k++){
                var aim=mid+(k<2?Vector2.zero:direction*4)+lateral*(k%2==0?gap:-gap);
                var p=OpenSlot(aim,ally.kind,axis,false,false,bank);
                if((p-ally.pos).sqrMagnitude>11*11||grid.Shore(p)!=bank||
                    Mathf.Abs(Vector2.Dot(p-mid,lateral))<gap-.45f||!grid.Clear(ally.pos,p))continue;
                ally.Go(p,true,null,new MarchSlot(null,axis,default,p,axis,null));
                return;
            }
        }
        // Find the nearer shoulder of a single-file cut without entering
        // a building or reversing across the other truck's path.
        void PullOver(Troop worker,Troop passing){
            if(worker.pullAside>.1f||worker.dock==null||worker.lane==0||ticks<worker.nextShoulderCheck)return;
            // A blocked shoreline may have no shoulder at all. Do not
            // repeat a failed search on every contact and solver pass.
            worker.nextShoulderCheck=ticks+12;
            Vector2 along=Forward(passing.heading),lateral=Right(along);
            var where=worker.pos;
            float best=float.MaxValue;
            float offset=Vector2.Dot(worker.pos-passing.pos,lateral);
            for(int s=-1;s<=1;s+=2){
                for(int n=0;n<=8;n++){
                    float ahead=n%2==0?n:-n-1;
                    for(int gap=6;gap<=10;gap+=2){
                        var delta=lateral*(s*gap-offset)+along*ahead;
                        var p=worker.pos+delta;
                        if(!grid.Clear(worker.pos,p)||grid.Shore(p)!=grid.Shore(worker.pos))continue;
                        if(Vector2.Dot(delta,worker.pos-passing.pos)<-2f)continue;
                        float cost=delta.sqrMagnitude+Mathf.Max(0,4-grid.Room(p))*12;
                        if(cost>=best)continue;
                        foreach(var other in units){
                            if(other==worker||other.building||!other.alive)continue;
                            if((other.pos-p).sqrMagnitude<24)cost+=other.kind.Infantry()?18:58;
                        }
                        if(cost<best){where=p;best=cost;}
                    }
                }
            }
            if(best==float.MaxValue)return;
            worker.shoulder=where;
            worker.pullAside=2.2f+(worker.pos-where).magnitude/worker.spec.speed;
            worker.path.Clear();worker.reroute=0;
        }
        // Once a truck yields, pressure from the outgoing vehicle can
        // push it half a cell around the loading bay corner. The shoulder
        // is still free, but there is no longer a straight line to it.
        // Keep the short reverse manoeuvre on this bank, then resume work.
        bool ShoulderTurn(Troop u,out Vector2 next){
            next=u.shoulder;
            if(grid.Clear(u.pos,next))return true;
            var path=u.path;
            if(path.Count==0||u.reroute<=0||!grid.Clear(u.pos,path[^1])){
                if(path.Count==0&&u.reroute>0)return false;
                grid.Path(u.pos,next,path,1);
                u.reroute=.4f;
                float budget=2*(u.pos-next).magnitude+2;
                var from=u.pos;
                int bank=grid.Shore(from);
                for(int i=path.Count-1;i>=0;i--){
                    budget-=(from-path[i]).magnitude;
                    if(budget<0||grid.Shore(path[i])!=bank){path.Clear();return false;}
                    from=path[i];
                }
            }
            while(path.Count>1&&grid.Clear(u.pos,path[^2]))path.RemoveAt(path.Count-1);
            if(path.Count==0||!grid.Clear(u.pos,path[^1]))return false;
            next=path[^1];return true;
        }
        void Shuttle(Troop u,Troop home,Vector2 vein,float dt){
            var axis=(vein-home.pos).normalized;
            if(u.dock!=home||u.laneRevision!=grid.Revision||
               u.lane==0&&ticks%30==u.id%30&&AvailableLane(home,u,axis)!=0)
                ChooseLane(u,home,vein,axis);
            if(u.lane==0){
                if((u.pos-u.hopper).sqrMagnitude>1.3f)Move(u,u.hopper,dt);else u.motion=0;
                return;
            }
            if(layout.FreeStart&&u.pullAside>0){
                u.pullAside-=dt;
                u.motion=0;
                if((u.shoulder-u.pos).sqrMagnitude>.25f&&ShoulderTurn(u,out var waypoint)){
                    float yaw=Yaw(waypoint-u.pos);
                    bool back=Mathf.Abs(Mathf.DeltaAngle(u.heading,yaw))>90;
                    if(back)yaw+=180;
                    u.heading=Mathf.MoveTowardsAngle(u.heading,yaw,168*dt);
                    u.motion=Mathf.Clamp01(1.15f-Mathf.Abs(Mathf.DeltaAngle(u.heading,yaw))/90);
                    var next=Vector2.MoveTowards(u.pos,waypoint,u.motion*u.spec.speed*dt);
                    u.travel+=(back?-1:1)*(next-u.pos).magnitude;
                    u.pos=next;
                }
                if(u.pullAside<=0){u.path.Clear();u.reroute=0;}
                return;
            }
            bool loaded=u.ore>=340;
            var target=loaded?u.hopper:u.shovel;
            var gap=target-u.pos;
            // A friendly hull can prevent the truck from reaching the last
            // metre of an otherwise open bay. Wait alongside the loading arm
            // before starting service. Never transfer through a blocked cell.
            if(layout.FreeStart){
                u.serviceWait=gap.sqrMagnitude<1.55f*1.55f&&grid.Clear(u.pos,target)?
                    u.serviceWait+dt:0;
            }
            if(gap.sqrMagnitude<.105f||u.serviceWait>=.65f){
                u.motion=0;u.reroute=0;u.path.Clear();
                u.heading=Mathf.MoveTowardsAngle(u.heading,Yaw(axis),dt*128);
                if(loaded){Unload(u,home);u.serviceWait=0;}
                else{Extract(u,dt);if(u.ore>=340)u.serviceWait=0;}
                return;
            }
            if(gap.sqrMagnitude>(layout.FreeStart?4.5f*4.5f:12*12)||!grid.Clear(u.pos,target)){
                Move(u,target,dt);return;
            }
            if(layout.FreeStart&&gap.sqrMagnitude>1.55f*1.55f)
                ClearHaulPath(u,gap.normalized,gap.magnitude);
            float heading=Yaw(axis);
            u.heading=Mathf.MoveTowardsAngle(u.heading,heading,dt*136);
            float align=Mathf.Clamp01(1.18f-Mathf.Abs(Mathf.DeltaAngle(u.heading,heading))/105f);
            float delta=u.spec.speed*dt*align*grid.Speed(u.pos,false)*(loaded?.82f:1);
            var p=Vector2.MoveTowards(u.pos,target,delta);
            u.travel+=(loaded?-1:1)*Vector2.Distance(u.pos,p);
            u.pos=p;u.motion=align;
        }
        void Extract(Troop u,float dt){
            if(u.ore<=0)u.cargoValue=YieldAt(u.deposit);
            u.load+=dt/6.25f;
            u.ore=Mathf.Min(340,(int)(340*u.load));
        }
        void Unload(Troop u,Troop home){
            int income=home.kind==Kind.Bastion?204:u.cargoValue;
            funds[u.side]+=income;u.ore=0;u.load=0;u.reroute=0;u.motion=0;
            if(u.side==player){earned+=income;lastIncome=income;RecordCargo(u.deposit,income);fx?.Invoke(ActionFx.Income,u.pos,home.kind);}
        }
    }
}
