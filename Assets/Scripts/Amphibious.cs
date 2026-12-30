using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // The water berth and the walkable beach are a surveyed pair. An order
    // never teleports a vehicle over a peninsula or a second river.
    internal sealed class PassageRun
    {
        public Mooring beach;
        public bool pickup;
        public Vector2 inland;
        public int expires;
        public int touching;
    }

    public sealed partial class Skirmish
    {
        public Mooring Beachhead(Vector2 destination,int shore=0,bool separate=false,int side=-1){
            if(Sea==null)return default;
            if(shore==0)shore=grid.Shore(destination);
            float cost=float.MaxValue;Mooring best=default;
            foreach(var pair in Sea.beaches){
                if(shore!=0&&pair.coast!=shore)continue;
                float d=(pair.land-destination).sqrMagnitude;
                if(d>=cost||!lanes.Free(pair.sea)||!grid.Free(pair.land))continue;
                if(separate){
                    foreach(var boat in ships){
                        if(boat.side!=side||!boat.alive||boat.passage==null)continue;
                        float gap=(boat.passage.beach.sea-pair.sea).sqrMagnitude;
                        if(gap<6*6)d+=2000;
                    }
                }
                if(grid.Room(pair.land)<2)d+=10;
                if(d>=cost)continue;
                cost=d;best=pair;
            }
            return best;
        }
        void LoadUnit(Troop boat,Troop u){
            boat.manifest??=new Troop[Troop.Berths];
            boat.manifest[boat.Passengers++]=u;boat.Load+=u.kind.Seats();
            u.Stop();u.escort=null;u.selected=false;
            u.spotted=u.visible=false;u.engaged=false;u.aboard=boat;u.pos=u.previous=boat.pos;
        }
        void LoseCargo(Troop boat){
            for(int i=0;i<boat.Passengers;i++){
                var u=boat.Passenger(i);
                u.hp=0;u.aboard=null;boat.manifest[i]=null;
                if(boat.side==player)losses++;else kills++;
            }
            if(boat.side==player&&boat.Passengers!=0)Note($"登陆艇沉没    /    损失 {boat.Passengers} 个搭载单位");
            boat.Load=boat.Passengers=0;boat.passage=null;
        }
        // One explicit Alt-click may enlist nearby idle ferries. Distance is
        // along navigable water, so boats behind a spit are not conscripted.
        // A normal right-click continues to address just the chosen hull.
        readonly List<Vector2> pickupRoute=new(16);
        readonly List<Troop> carriers=new(12),awaitingPickup=new(UnitLimit);
        bool BoardFleet(int side,Troop primary,List<Troop> party){
            if(primary==null||primary.kind!=Kind.Ferry||primary.side!=side||!primary.alive)
                return Fail(side,"请对己方登陆艇下令");
            carriers.Clear();awaitingPickup.Clear();
            if(primary.Load<Troop.Berths)carriers.Add(primary);
            foreach(var candidate in ships){
                if(!candidate.alive||candidate==primary||candidate.side!=side||candidate.kind!=Kind.Ferry||
                   candidate.directed||candidate.holding||candidate.passage!=null||candidate.HarbourOrder.Valid||
                   candidate.Load!=0||candidate.concession>=0||(candidate.pos-primary.pos).sqrMagnitude>42*42)continue;
                if(!lanes.Route(primary.pos,candidate.pos,pickupRoute))continue;
                float distance=0;var prev=primary.pos;
                for(int i=pickupRoute.Count-1;i>=0;i--){
                    distance+=Vector2.Distance(prev,pickupRoute[i]);prev=pickupRoute[i];
                }
                if(distance<=42)carriers.Add(candidate);
            }
            if(carriers.Count==0)return Fail(side,"附近没有空闲登陆艇");
            // Fill vehicles first, then use spare individual seats. Preserve
            // ID order inside each class so replay and both peers agree.
            foreach(var u in party)if(u.kind.Seats()==3)awaitingPickup.Add(u);
            foreach(var u in party)if(u.kind.Seats()==1)awaitingPickup.Add(u);
            int total=awaitingPickup.Count,assigned=0,seats=0,used=0;
            foreach(var boat in carriers){
                if(awaitingPickup.Count==0)break;
                if(!Embark(side,boat,awaitingPickup,true))continue;
                used++;
                for(int i=awaitingPickup.Count-1;i>=0;i--){
                    var u=awaitingPickup[i];
                    if(u.rendezvous!=boat)continue;
                    assigned++;seats+=u.kind.Seats();awaitingPickup.RemoveAt(i);
                }
            }
            if(used==0)return Fail(side,"选择岸上的步兵或战车，并确认登陆艇有空位");
            if(side==player)Note($"分艇登船    /    {used} 艘    /    {assigned} 个单位    /    预留 {seats} 格"+
                (total>assigned?$"    /    {total-assigned} 个单位留岸":""),3.3f);
            return true;
        }
        bool Embark(int side,Troop boat,List<Troop> party,bool batch=false){
            if(boat==null||boat.kind!=Kind.Ferry||boat.side!=side)return Fail(side,"请右击己方登陆艇登船");
            if(boat.Load>=Troop.Berths)return Fail(side,"该艇已满载，请先让部队登陆");
            int bank=0;float best=float.MaxValue;
            Vector2 pickup=Vector2.zero;
            foreach(var u in party){
                int shore=grid.Shore(u.pos);
                float d=(u.pos-boat.pos).sqrMagnitude;
                if(d>=best||u.kind.Seats()==0||shore==0||u.kind.Seats()+boat.Load>Troop.Berths)continue;
                bank=shore;pickup=u.pos;best=d;
            }
            if(bank==0)return !batch&&Fail(side,"选取岸上步兵或装甲车辆，步兵占 1 格，战车占 3 格");
            var beach=Beachhead(pickup+(boat.pos-pickup)*.29f,bank,true,side);
            if(!beach.Valid)return !batch&&Fail(side,"这段海岸无法靠泊");
            boat.Go(beach.sea);
            boat.passage=new PassageRun{beach=beach,pickup=true,expires=ticks+30*180};
            int reserved=boat.Load,called=0;
            foreach(var u in units)if(u.rendezvous==boat)u.Stop();
            foreach(var u in party){
                int seats=u.kind.Seats();
                if(seats==0||grid.Shore(u.pos)!=bank||reserved+seats>Troop.Berths)continue;
                reserved+=seats;called++;
                u.Go(beach.land);u.rendezvous=boat;
            }
            if(side==player&&!batch)Note($"登船集结    /    {called} 个单位正在前往岸边    /    预计 {reserved} 格");
            return called!=0;
        }
        bool Disembark(int side,Vector2 target,List<Troop> fleet,Formation shape=Formation.Wedge){
            var landing=Beachhead(target,0,true,side);
            if(!landing.Valid)return Fail(side,"附近没有可登陆的海岸");
            int n=0;
            foreach(var boat in fleet){
                if(boat.kind!=Kind.Ferry||boat.Passengers==0)continue;
                var beach=n==0?landing:Beachhead(landing.land+Right(landing.Facing)*((n+1)/2*(n%2==0?-9:9)),landing.coast,true,side);
                if(!beach.Valid)continue;
                boat.Go(beach.sea);
                boat.passage=new PassageRun{beach=beach,inland=target,expires=ticks+30*180};
                n++;
            }
            if(n==0)return Fail(side,"登陆艇空载    /    选中岸上部队，右击登陆艇登船");
            CoverFlotilla(fleet,landing.sea+landing.Facing*7,null,shape);
            if(side==player)Note($"{n} 艘登陆艇前往{layout.terrain.Region(ReachTerrain.Cell(landing.land))}    /    靠岸后自动卸载");
            return true;
        }
        // A rock or a finger of water can be closer to a vehicle than a
        // space reachable from the ramp. Check access while choosing, before
        // releasing the troop. On a full beach stay aboard and try nearby.
        bool RampSlot(Mooring at,Kind kind,Vector2 facing,out Vector2 place){
            var centre=at.land+facing*2.1f;
            place=default;
            float score=float.MaxValue;
            for(int ring=0;ring<=12&&ring*ring<score;ring++){
                for(int i=-ring;i<=ring;i++)for(int j=-ring;j<=ring;j++){
                    if(Mathf.Abs(i)!=ring&&Mathf.Abs(j)!=ring)continue;
                    float along=i*facing.x+j*facing.y;
                    float cost=i*i+j*j+.35f*Mathf.Abs(along)+Mathf.Max(0,-along);
                    if(cost>=score)continue;
                    var p=centre+new Vector2(i,j);
                    if((p-at.land).sqrMagnitude>12*12||!grid.Free(p)||
                       !Space(p,kind,facing,false,true,at.coast)||!grid.Linked(at.land,p))continue;
                    score=cost;place=p;
                }
            }
            return score!=float.MaxValue;
        }
        readonly List<Troop> ashore=new(8);
        void Transfer(Troop boat){
            var run=boat.passage;var at=run.beach;
            if(ticks>=run.expires){
                boat.passage=null;
                if(boat.side==player)Note("靠泊超时    /    请重新选择集结海岸");
                return;
            }
            if(!lanes.Free(at.sea)||!grid.Free(at.land)){
                var next=Beachhead(at.land,at.coast);
                if(!next.Valid)return;
                boat.Go(next.sea);boat.passage=run;run.beach=next;run.touching=0;
                if(run.pickup)foreach(var u in units)if(u.alive&&u.rendezvous==boat){
                    u.Go(next.land);u.rendezvous=boat;
                }
                return;
            }
            if((boat.pos-at.sea).sqrMagnitude>3.85f*3.85f){
                if(!boat.directed){boat.Go(at.sea);boat.passage=run;}
                return;
            }
            float gap=(boat.pos-at.sea).sqrMagnitude;
            if(gap>1.65f&&boat.directed&&boat.delayed<3)return;
            // Bring the bow to the beach and lower the ramp before changing
            // the manifest. Returning to deep water closes the ramp.
            if(boat.directed){boat.Stop();boat.passage=run;}
            float heading=Yaw(-at.Facing);
            boat.heading=Mathf.MoveTowardsAngle(boat.heading,heading,13.25f);
            if(Mathf.Abs(Mathf.DeltaAngle(heading,boat.heading))>4)return;
            if(run.touching==0)run.touching=ticks;
            if(ticks-run.touching<24)return;
            if(run.pickup){
                bool waiting=false;
                foreach(var u in units){
                    if(!u.alive||u.rendezvous!=boat)continue;
                    if((u.pos-at.land).sqrMagnitude<=6.8f*6.8f&&grid.Shore(u.pos)==at.coast&&
                        grid.Linked(u.pos,at.land)&&boat.Load+u.kind.Seats()<=Troop.Berths)LoadUnit(boat,u);
                    else{
                        waiting=true;
                        if(!u.directed&&ticks%30==0){u.Go(at.land);u.rendezvous=boat;}
                    }
                }
                if(waiting&&boat.Load<Troop.Berths)return;
                boat.Stop();
                if(boat.side==player)Note($"装载结束    /    {boat.Passengers} 个单位    /    右击目标海岸登陆");
                return;
            }
            ashore.Clear();
            Occupancy(boat.side,null,true);
            var facing=-at.Facing;
            int left=0,loaded=boat.Passengers;
            for(int i=0;i<loaded;i++){
                var troop=boat.manifest[i];
                if(!RampSlot(at,troop.kind,facing,out var p)){
                    boat.manifest[left++]=troop;continue;
                }
                Reserve(p,troop.kind,facing);
                troop.aboard=null;boat.Load-=troop.kind.Seats();
                troop.pos=troop.previous=p;troop.Stop();
                troop.heading=troop.oldHeading=troop.aim=troop.oldAim=Yaw(facing);
                troop.spotted=See(p,1-boat.side);troop.visible=boat.side==player||troop.spotted;
                ashore.Add(troop);
            }
            for(int j=left;j<loaded;j++)boat.manifest[j]=null;
            boat.Passengers=left;
            if(left==0)boat.Stop();
            if(ashore.Count>0){
                // Orders can point to an inland objective. Released troops form
                // up and march from their own beach using the normal land graph.
                if(grid.Shore(run.inland)==at.coast&&(run.inland-at.land).sqrMagnitude>6*6){
                    var ids=new int[ashore.Count];
                    for(int i=0;i<ids.Length;i++)ids[i]=ashore[i].id;
                    Execute(new FieldOrder{action=Directive.Attack,point=run.inland,squad=ids},boat.side);
                }
                if(boat.side==player)Note($"{ashore.Count} 个单位已登陆    /    可就近建立前哨或船坞");
                if(boat.visible)fx?.Invoke(ActionFx.Move,at.land,Kind.Ferry);
            }
            if(left>0&&ticks%30==0){
                var alt=Beachhead(at.land+Right(at.Facing)*9,at.coast);
                if(alt.Valid){run.beach=alt;run.touching=0;boat.Go(alt.sea);boat.passage=run;}
            }
        }
    }
}
