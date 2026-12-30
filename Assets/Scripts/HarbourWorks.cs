using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        public const int OilYield=90;
        public readonly int[] offshoreIncome=new int[2];
        public readonly Vector2?[] navalFlag=new Vector2?[2];
        readonly List<Troop> ships=new(36);
        public static readonly Kind[] ShipTypes={Kind.Cutter,Kind.Torpedo,Kind.Monitor,Kind.Ferry};
        public static readonly Kind[] SeaSites={Kind.Shipyard,Kind.Derrick,Kind.Battery};

        void DeployHarbours(){
            // Reserve both slips before spawning the initial combat groups.
            var first=Spawn(Kind.Shipyard,0,layout.docks[0].sea);
            var second=Spawn(Kind.Shipyard,1,layout.docks[1].sea);
            RefreshLanes();
            for(int side=0;side<2;side++){
                var yard=side==0?first:second;
                Launch(Kind.Cutter,yard);
                var boat=Launch(Kind.Ferry,yard);
                for(int j=0;j<6;j++){
                    var kind=j==5?Kind.Lancer:j==1||j==4?Kind.Grenadier:Kind.Rifle;
                    LoadUnit(boat,Spawn(kind,side,boat.pos));
                }
            }
        }

        internal void RefreshLanes(){
            lanes.Refresh(units);
            // Spawn appends and MaritimeStep retires hulls. Never rebuild the
            // list inside that loop when a ship starts an offshore project.
            foreach(var ship in ships){
                if(!ship.alive)continue;
                bool changed=false;
                if(!lanes.Free(ship.pos)){
                    changed=true;
                    var p=FreeBerth(lanes.Nearest(ship.pos),ship,null,ship.side);
                    ship.previous=ship.pos=p;
                    if(!ship.directed)ship.goal=p;
                }
                if(ship.directed&&!lanes.Free(ship.goal)){
                    ship.goal=lanes.Nearest(ship.goal);changed=true;
                }
                var from=ship.pos;
                for(int j=ship.path.Count-1;j>=0&&!changed;j--){
                    changed=!lanes.Clear(from,ship.path[j]);
                    from=ship.path[j];
                }
                if(changed){ship.path.Clear();ship.nextCourse=0;}
            }
        }

        Troop Launch(Kind kind,Troop site){
            var pier=site.mooring;
            Vector2 forward=pier.Valid?pier.Facing:Vector2.up;
            var entry=pier.Valid?pier.launch:lanes.Nearest(site.pos+forward*8);
            var start=FreeBerth(entry,null,null,site.side);
            var boat=Spawn(kind,site.side,start);
            boat.trainedBy=site;
            boat.heading=boat.aim=boat.oldAim=boat.oldHeading=Yaw(forward);
            if(DestinationFor(boat) is Vector2 p)boat.Go(FreeBerth(lanes.Nearest(p),boat,null,site.side),true);
            if(boat.visible)fx?.Invoke(ActionFx.Build,start,kind);
            return boat;
        }

        public Troop Platform(int field,int observer=-1){
            if(field<0)return null;
            foreach(var site in units)if(site.kind==Kind.Derrick&&site.alive&&site.deposit==field&&
                (observer<0||site.side==observer||site.spotted))return site;
            return null;
        }
        public Vector2 SnapHarbour(Kind kind,Vector2 p){
            if(!plan.Sea)return p;
            if(kind==Kind.Derrick){
                int id=Sea.Oil(p,12);
                return id<0?p:Sea.fields[id];
            }
            var dock=Sea.Port(p,0,12);
            return dock.Valid?dock.sea:p;
        }
        bool PortSupply(Troop supply,Mooring dock,Kind type){
            if(!supply.alive||supply.constructing)return false;
            float d=(supply.pos-dock.sea).sqrMagnitude;
            if(supply.kind==Kind.Ferry)return d<=18*18;
            if(type==Kind.Battery){
                if(supply.kind==Kind.Derrick||supply.kind==Kind.Shipyard)return d<=32*32;
                if(supply.kind.Vessel()&&d<=14*14)return true;
            }
            if(supply.kind==Kind.Bastion||supply.kind==Kind.Relay||supply.kind==Kind.Smelter){
                float r=supply.kind==Kind.Bastion?Hydrography.PortRange:34;
                return d<=r*r&&grid.Shore(supply.pos)==dock.coast;
            }
            return false;
        }
        string HarbourError(Kind kind,Vector2 p,int side,bool preview,Mooring dock=default,bool remote=false){
            if(!plan.Sea)return "此战场没有可通航水域";
            bool oil=kind==Kind.Derrick;
            if(oil){
                if(Sea.Oil(p,.1f)<0)return "请对准海图上的金色油田圆环";
            }else{
                if(!dock.Valid)dock=Sea.Port(p,0,.1f);
                if(!dock.Valid)return "请选择有深水通道的海岸";
            }
            bool link=remote&&kind==Kind.Shipyard;
            foreach(var u in units){
                if(!u.alive||!u.kind.Marine()&&!u.building)continue;
                if(u.side==side&&!link)
                    link=oil?u.kind.Vessel()&&(u.pos-p).sqrMagnitude<=14*14:PortSupply(u,dock,kind);
                if(u.side!=side&&preview&&!u.spotted)continue;
                if(!u.kind.Offshore())continue;
                float room=kind.Info().radius+u.spec.radius+4.35f;
                if((p-u.pos).sqrMagnitude<room*room)return "与现有平台太近，需留出航道";
                if(u.kind==Kind.Shipyard&&(p-u.mooring.launch).sqrMagnitude<49||
                   kind==Kind.Shipyard&&(dock.launch-u.pos).sqrMagnitude<49)
                    return "请留出船坞的下水通道";
            }
            if(!link)return oil?"需有己方舰艇在油田 14 米内":kind==Kind.Shipyard?
                "靠近同岸基地、分矿或登陆艇":"需要近岸基地、平台或舰艇支援";
            return null;
        }
        void HarbourMask(Kind kind,byte[] cells,bool remote){
            if(!plan.Sea)return;
            if(kind==Kind.Derrick){
                foreach(var p in Sea.fields)if(HarbourError(kind,p,player,true)==null)cells[Hydrography.Id(p)]=255;
            }else foreach(var dock in Sea.ports){
                if(HarbourError(kind,dock.sea,player,true,dock,remote)==null)cells[Hydrography.Id(dock.sea)]=255;
            }
        }

        // Give the other selected hulls a screen around the objective.
        // Reserve the tender's or the landing craft's destination before
        // sampling berths. An unselected fleet keeps its own orders.
        void CoverFlotilla(List<Troop> fleet,Vector2 at,Troop leader,Formation shape){
            if(fleet.Count<2)return;
            if(fleet!=flotilla){flotilla.Clear();flotilla.AddRange(fleet);}
            for(int i=flotilla.Count-1;i>=0;i--){
                var hull=flotilla[i];
                if(hull==leader||leader==null&&hull.kind==Kind.Ferry)flotilla.RemoveAt(i);
            }
            if(flotilla.Count>0)SailOrder(new FieldOrder{action=Directive.Attack,point=at,formation=shape},false,null,true);
        }
        bool Prospect(int side,int index,List<Troop> flotilla,Formation shape=Formation.Wedge){
            if((uint)index>=Sea.fields.Length)return Fail(side,"请选择金色圆环标记的海上油田");
            var target=Sea.fields[index];
            if(Platform(index,side)!=null)return Fail(side,"此油田已有采油台");
            if(funds[side]<Kind.Derrick.Info().price)return Fail(side,"开采油田需要 650 资金");
            Troop tender=null;float timeToSite=float.MaxValue;
            foreach(var ship in flotilla){
                float eta=(ship.pos-target).magnitude/ship.spec.speed+(ship.Load>0?180:0);
                if(eta<timeToSite){tender=ship;timeToSite=eta;}
            }
            if(tender==null)return Fail(side,"选择舰艇后再右击油田");
            foreach(var u in ships)if(u.side==side&&u.concession==index)u.concession=-1;
            var approach=lanes.Nearest(target+(tender.pos-target).normalized*6.25f);
            tender.Go(approach,true);
            tender.concession=index;
            CoverFlotilla(flotilla,target,tender,shape);
            if(side==player)Note($"驶向 {index+1:00} 号油田    /    抵达后自动建造采油台  −650");
            return true;
        }
        // Plan against public geography and known structures only. A shallow
        // cove may admit a ramp but be unsuitable for a permanent 7 m quay.
        // Prefer the chosen bank and never snap across it to a rival region.
        public Mooring ExpeditionPort(Vector2 point,int side=-1){
            if(!plan.Sea)return default;
            if(side<0)side=player;
            if(structures[side]>=SiteLimit)return default;
            int bank=grid.Shore(point);
            float max=bank==0?34:62,best=max*max;
            Mooring pier=default;
            foreach(var p in Sea.ports){
                if(bank!=0&&bank!=p.coast)continue;
                float d=(p.sea-point).sqrMagnitude;
                if(d>=best||HarbourError(Kind.Shipyard,p.sea,side,true,p,true)!=null)continue;
                pier=p;best=d;
            }
            return pier;
        }
        bool Charter(int side,Vector2 point,List<Troop> selected,Formation shape){
            var pier=ExpeditionPort(point,side);
            if(!pier.Valid)return Fail(side,structures[side]>=SiteLimit?"建筑已达上限":"附近没有深水泊位，请另选海岸");
            if(funds[side]<Kind.Shipyard.Info().price)return Fail(side,"远征建港需要 760 资金");
            Troop tender=null;
            float best=float.MaxValue;
            foreach(var ship in selected){
                if(ship.kind!=Kind.Ferry)continue;
                float d=(ship.pos-pier.launch).sqrMagnitude;
                if(d>=best)continue;
                best=d;tender=ship;
            }
            if(tender==null)return Fail(side,"请选中登陆艇前往建港");
            foreach(var ship in ships)if(ship.alive&&ship!=tender&&ship.side==side&&ship.HarbourOrder.Valid&&
                (ship.HarbourOrder.sea-pier.sea).sqrMagnitude<12*12)
                return Fail(side,"附近已有建港计划");
            tender.Go(pier.launch);tender.HarbourOrder=pier;
            CoverFlotilla(selected,pier.launch,tender,shape);
            if(side==player)Note(tender.Load>0?"远征建港    /    到达后建造船坞并登陆   −760":"远征建港    /    到达后建造船坞   −760");
            return true;
        }
        // A site may have been occupied since departure. Only consider
        // alternate slips on this bank, inside support range of the boat.
        // Never spend money on a different island or sail away unasked.
        Mooring NearbySlip(Troop tender,Mooring wanted){
            float best=17*17;
            Mooring candidate=default;
            foreach(var p in Sea.ports){
                if(p.coast!=wanted.coast||(p.sea-tender.pos).sqrMagnitude>18*18||
                   (p.sea-tender.pos).sqrMagnitude<6*6)continue;
                float d=(p.sea-wanted.sea).sqrMagnitude;
                if(d>=best||!grid.Linked(wanted.land,p.land)||
                   HarbourError(Kind.Shipyard,p.sea,tender.side,true,p)!=null)continue;
                best=d;candidate=p;
            }
            return candidate;
        }
        void EstablishHarbour(Troop tender){
            var pier=tender.HarbourOrder;
            if((tender.pos-pier.sea).sqrMagnitude>14*14)return;
            if(funds[tender.side]<Kind.Shipyard.Info().price){
                if(tender.side==player&&ticks%180==0)Note("登陆艇已就位，等待 760 资金建港");
                return;
            }
            var requested=pier;
            if(HarbourError(Kind.Shipyard,pier.sea,tender.side,false,pier)!=null){
                if((tender.pos-pier.sea).sqrMagnitude>8*8&&tender.directed)return;
                pier=NearbySlip(tender,pier);
                if(!pier.Valid){
                    tender.HarbourOrder=default;
                    if(tender.side==player)Note("港址受阻，未扣款    /    改选海岸或派兵登陆清场");
                    return;
                }
            }
            tender.HarbourOrder=default;
            if(!Place(Kind.Shipyard,pier.sea,tender.side))return;
            bool moved=requested.sea!=pier.sea;
            if(moved&&tender.side==player)Note("原址受阻    /    已在同岸相邻泊位开工");
            if(tender.Passengers==0){if(tender.waypoints.Count==0)tender.Stop();return;}
            var beach=Beachhead(pier.land,pier.coast,true,tender.side);
            if(!beach.Valid){
                if(tender.side==player)Note("船坞开工    /    泊位附近无法登陆，请另选海岸");
                return;
            }
            tender.Go(beach.sea);
            tender.passage=new PassageRun{beach=beach,inland=pier.land,expires=ticks+30*180};
            if(tender.side==player)Note(moved?"原址受阻，船坞移至同岸相邻泊位    /    开始登陆":"船坞开工    /    驻防部队正在登陆");
        }
        void Pump(Troop u){
            if(Low(u.side))return;
            funds[u.side]+=OilYield;offshoreIncome[u.side]+=OilYield;
            if(plan.Oil)score[u.side]+=1;
            if(u.side==player){
                earned+=OilYield;fx?.Invoke(ActionFx.Income,u.pos,u.kind);
            }
        }
        void MaritimeStep(){
            SeparateFleet();
            for(int i=ships.Count-1;i>=0;i--){
                var ship=ships[i];
                if(!ship.alive){ships.RemoveAt(i);continue;}
                if(ship.kind==Kind.Ferry&&ship.passage!=null&&ticks%3==0)Transfer(ship);
                if(ticks%9!=0)continue;
                if(ship.HarbourOrder.Valid){EstablishHarbour(ship);continue;}
                if(ship.concession<0)continue;
                var p=Sea.fields[ship.concession];
                if((ship.pos-p).sqrMagnitude>13*13)continue;
                if(Platform(ship.concession)!=null){
                    ship.concession=-1;
                    if(ship.side==player)Note("油田已被占据");
                    continue;
                }
                // No reservation of remote resources. Either side may win the race.
                if(funds[ship.side]<Kind.Derrick.Info().price){
                    if(ship.side==player&&ticks%180==0)Note("舰艇已就位，等待 650 资金开采油田");
                    continue;
                }
                ship.concession=-1;
                if(Place(Kind.Derrick,p,ship.side)&&ship.waypoints.Count==0)ship.Stop();
            }
            if(ticks%150==0)foreach(var u in units)
                if(u.alive&&u.kind==Kind.Derrick&&!u.constructing)Pump(u);
        }
    }
}
