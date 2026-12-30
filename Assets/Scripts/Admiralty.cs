using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        int navalPurchases,nextKeel,nextLanding,nextPatrolBoat,nextRig,nextCoastGun;
        int landingWaves;
        readonly List<Troop> navalParty=new(8);

        // Distances to public landmarks account for the long detour around
        // the three fords. Orders and target selection never read unseen sites.
        internal float SailingCost(Vector2 a,Vector2 b){
            var d=Sea.distances;
            int i=Hydrography.Id(a),j=Hydrography.Id(b),cost=0;
            for(int k=0;k<16;k++,i+=Hydrography.N,j+=Hydrography.N)
                cost=Mathf.Max(cost,Mathf.Abs(d[i]-d[j]));
            return Mathf.Max(cost*.1f,(b-a).magnitude);
        }
        void SeaCommand(bool elite,bool easy){
            int fleet=0;
            Troop boat=null,scout=null,yard=null;
            foreach(var u in units){
                if(!u.alive||u.side!=1||u.constructing)continue;
                if(u.kind==Kind.Shipyard){yard=u;continue;}
                if(!u.kind.Vessel())continue;
                fleet++;
                if(u.kind==Kind.Ferry){
                    if(!u.HarbourOrder.Valid&&u.passage==null&&!u.directed&&(boat==null||u.Load>boat.Load))boat=u;
                }else if(!u.directed&&!u.engaged&&u.concession<0&&
                    (scout==null||u.kind==Kind.Cutter))scout=u;
            }
            if(yard==null&&Missing(Kind.Shipyard)&&!Low(1)&&funds[1]>=950&&
                (!plan.Build||!Missing(Kind.Dynamo)&&!Missing(Kind.Smelter))){
                var prefer=layout.docks[1];
                if(!Place(Kind.Shipyard,prefer.sea,1)){
                    foreach(var coast in Sea.ports){
                        if((coast.sea-layout.Base(1)).sqrMagnitude>2500||coast.coast!=prefer.coast)continue;
                        if(Place(Kind.Shipyard,coast.sea,1))break;
                    }
                }
            }
            int oil=Count(Kind.Derrick,1,true);
            int quota=plan.Oil?(easy?2:elite?5:4):(easy?1:elite?4:3);
            if(scout!=null&&ticks>=nextRig&&oil<quota&&funds[1]>=740){
                int claim=-1;float best=float.MaxValue;
                for(int i=0;i<Sea.fields.Length;i++){
                    if(Platform(i,1)!=null)continue;
                    bool assigned=false;
                    foreach(var u in ships)if(u.alive&&u.side==1&&u.concession==i){assigned=true;break;}
                    if(assigned)continue;
                    var p=Sea.fields[i];
                    float score=SailingCost(scout.pos,p);
                    if(Closest(p,0,null,20,true)!=null)score+=easy?120:37;
                    if(i>=8&&plan.Capture)score-=18;
                    if(plan.Oil)score+=SailingCost(layout.docks[1].launch,p)*.21f;
                    if(score>=best)continue;
                    best=score;claim=i;
                }
                if(claim>=0){
                    navalParty.Clear();navalParty.Add(scout);
                    if(Prospect(1,claim,navalParty)){
                        nextRig=ticks+30*(plan.Oil?(easy?45:elite?15:26):(easy?75:elite?23:39));
                    }
                }
            }
            if(yard!=null&&!Low(1)&&ticks>=nextKeel&&fleet<(easy?4:elite?14:9)){
                int queued=0;
                foreach(var k in production[1])if(k.Vessel())queued++;
                if(queued==0&&funds[1]>(easy?1160:890)){
                    Kind kind=Count(Kind.Cutter,1)==0?Kind.Cutter:
                        Count(Kind.Ferry,1)==0&&time>32?Kind.Ferry:
                        (navalPurchases%4) switch{
                            0=>Kind.Torpedo,1=>Kind.Cutter,2=>Count(Kind.Relay,1)>0?Kind.Monitor:Kind.Torpedo,_=>Kind.Cutter
                        };
                    if(Order(kind,1,yard.id)){
                        navalPurchases++;
                        nextKeel=ticks+30*(plan.Oil?(easy?25:elite?8:12):(easy?34:elite?10:16));
                    }
                }
            }
            if(yard!=null&&!easy&&oil>0&&ticks>=nextCoastGun&&time>=37&&funds[1]>1450&&
                Count(Kind.Battery,1,true)<(elite?3:plan.Oil?2:1)&&capacity[1]-drain[1]>=20){
                nextCoastGun=ticks+30*22;
                float closest=float.MaxValue;var spot=Vector2.zero;
                var protect=yard.pos;
                if(plan.Oil){
                    foreach(var rig in units){
                        if(!rig.alive||rig.side!=1||rig.kind!=Kind.Derrick||Closest(rig.pos,1,Kind.Battery,20)!=null)continue;
                        protect=rig.pos;break;
                    }
                }
                foreach(var pad in Sea.ports){
                    float gap=(pad.sea-protect).sqrMagnitude;
                    if(gap>=closest||gap>30*30||HarbourError(Kind.Battery,pad.sea,1,true,pad)!=null)continue;
                    closest=gap;spot=pad.sea;
                }
                if(closest<float.MaxValue)Place(Kind.Battery,spot,1);
            }
            if(boat!=null&&ticks>=nextLanding&&time>(plan.Capture?elite?5:13:easy?51:elite?18:29))
                AssaultBoat(boat,elite,easy);
            if(ticks>=nextPatrolBoat&&time>(easy?29:10)){
                nextPatrolBoat=ticks+30*(easy?16:elite?6:10);
                PatrolRiver(elite,easy);
            }
        }

        void AssaultBoat(Troop boat,bool elite,bool easy){
            if(boat.Load>0){
                Vector2 route=layout.Base(0);
                if(plan.Capture){
                    float best=float.MaxValue;
                    foreach(var post in points){
                        var point=Sea.Beach(post.pos);
                        float rank=SailingCost(boat.pos,point.sea)+(post.owner==1?130:post.owner==0?-30:0);
                        if(rank>=best)continue;
                        best=rank;route=post.pos;
                    }
                }else if(landingWaves%2!=0)route=layout.ore[0];
                navalParty.Clear();navalParty.Add(boat);
                bool outpost=landingWaves==1&&!easy&&funds[1]>=1700&&Count(Kind.Shipyard,1,true)<2&&
                    capacity[1]-drain[1]>=20&&Charter(1,route,navalParty,Formation.Wedge);
                if(outpost||Disembark(1,route,navalParty)){
                    landingWaves++;
                    nextLanding=ticks+30*(elite?28:easy?61:39);
                }
            }else{
                navalParty.Clear();
                var hq=layout.Base(1);
                int slots=0;
                foreach(var u in units){
                    if(u.side!=1||!u.alive||u.directed||u.engaged||u.escort!=null||u.rendezvous!=null||
                       u.kind.Seats()==0||u.kind.Seats()+slots>Troop.Berths||(u.pos-hq).sqrMagnitude>44*44)continue;
                    slots+=u.kind.Seats();navalParty.Add(u);
                    if(slots==Troop.Berths)break;
                }
                if(slots>=4&&Embark(1,boat,navalParty))nextLanding=ticks+30*8;
            }
        }
        void PatrolRiver(bool elite,bool easy){
            foreach(var boat in ships){
                if(!boat.alive||boat.side!=1||!boat.weapon||boat.concession>=0||boat.engaged)continue;
                Troop enemy=null;float best=elite?72:easy?28:49;
                foreach(var other in units){
                    if(other.side!=0||!other.alive||!other.spotted||!CanEngage(boat,other))continue;
                    if(!other.kind.Marine()&&boat.kind!=Kind.Monitor)continue;
                    float score=(boat.pos-other.pos).magnitude;
                    if(other.kind==Kind.Ferry||other.kind==Kind.Derrick)score-=14;
                    if(score>=best)continue;
                    best=score;enemy=other;
                }
                if(boat.directed&&(enemy==null||boat.target==enemy))continue;
                var aim=enemy?.pos??layout.docks[0].sea;
                if(enemy==null){
                    if(plan.Oil){
                        // Protect a working platform with part of the fleet, while
                        // the other hulls search the enemy supply approaches.
                        float cost=float.MaxValue;
                        bool cover=boat.kind!=Kind.Torpedo&&boat.id%3==0;
                        for(int i=0;i<Sea.fields.Length;i++){
                            var rig=Platform(i,1);
                            if(cover!=(rig!=null&&rig.side==1))continue;
                            var p=Sea.fields[i];
                            var estimate=SailingCost(boat.pos,p)+(cover?0:SailingCost(layout.docks[0].launch,p)*.78f);
                            if(!cover&&(p-boat.pos).sqrMagnitude<24*24)estimate+=150;
                            if(rig!=null&&rig.side==0)estimate-=190;
                            if(estimate>=cost)continue;
                            cost=estimate;aim=p;
                        }
                        if(cover&&(aim-boat.pos).sqrMagnitude<16*16)continue;
                    }else if(boat.kind==Kind.Monitor)aim=layout.Base(0);
                    else if(boat.kind==Kind.Cutter&&boat.id%3==0)aim=Sea.fields[8+(boat.id&1)];
                    else if(boat.kind==Kind.Cutter&&boat.id%3==1){
                        foreach(var other in ships)if(other.alive&&other.side==1&&other.Landing){aim=other.goal;break;}
                    }
                }
                if(enemy==null&&(aim-boat.pos).sqrMagnitude<7*7)aim=Sea.fields[(boat.id+ticks/600)%Sea.fields.Length];
                var stop=FreeBerth(lanes.Nearest(aim),boat,null,1);
                boat.Go(stop,true,enemy);
            }
        }
    }
}
