using UnityEngine;
using System;
using System.Collections.Generic;

namespace Strait
{
    // All decisions, construction, damage and victory conditions run in simulation time.
    public sealed partial class Skirmish
    {
        public const float Step=1f/30;
        public const int UnitLimit=144, BuildingLimit=72;
        public int ArmyLimit=>layout.Large?UnitLimit:64;
        public int SiteLimit=>layout.Large?BuildingLimit:32;
        public static readonly Vector2[] Fields=FieldLayout.Mine.ore;
        public readonly List<Troop> units=new(100);
        public readonly List<Shot> shots=new(48);
        public readonly BattlePlan plan;
        public readonly FieldLayout layout;
        public readonly RadioPost[] points;
        public readonly int player;
        public int Opponent=>1-player;
        public readonly TrainingLine[] production={new(),new()};
        public readonly float[] score=new float[2];
        public readonly int[] funds={2950,1170},capacity=new int[2],drain=new int[2];
        public readonly int[] troops=new int[2],structures=new int[2];
        public readonly Vector2?[] flags=new Vector2?[2];
        // A branch default survives a producer being destroyed and rebuilt.
        // A per-site override follows only the building that issued it.
        public readonly Vector2?[] infantryFlag=new Vector2?[2],armourFlag=new Vector2?[2];
        public Vector2? RallyFor(Kind producer,int side=-1){
            if(side<0)side=player;
            if(producer==Kind.Shipyard)return navalFlag[side];
            return (producer==Kind.Barracks?infantryFlag[side]:producer==Kind.Foundry?armourFlag[side]:null)??flags[side];
        }
        public Vector2? DestinationFor(Troop unit){
            var source=unit.building?unit:unit.trainedBy;
            if(source!=null&&source.alive&&source.localFlag.HasValue)return source.localFlag;
            return RallyFor(unit.building?unit.kind:Producer(unit.kind),unit.side);
        }
        public readonly float[] scanReady=new float[2],repairReady=new float[2],radarUntil=new float[2];
        public readonly Vector2[] sweep=new Vector2[2];
        public TrainingLine queue=>production[player];
        public float progress=>queue.Count==0?0:queue[0].progress;
        public Vector2? rally=>flags[player];
        public int owner=>points[0].owner;
        public float control=>points[0].control;
        public readonly Grid grid=new();
        public readonly Tideway lanes;
        public Hydrography Sea=>lanes?.chart;
        public readonly Troop[] headquarters=new Troop[2];
        public Phase phase=Phase.Briefing;
        public EndReason result;
        public float time,waveTime,messageUntil,transmission;
        public int ticks,waves,kills,losses,earned,completed;
        public string message;
        public Action<ActionFx,Vector2,Kind> fx;
        public Action<Support,Vector2> supportFx;
        internal Action<Troop> onSinking;
        float visibility;
        int nextUnit;
        public float Remaining=>Mathf.Max(0,plan.Deadline-time);
        public bool Low(int side=-1){if(side<0)side=player;return drain[side]>capacity[side];}
        public void Note(string text,float duration=2.8f){message=text;messageUntil=time+duration;}
        bool Fail(int side,string reason){if(side==player)Note(reason);return false;}
        public float Vision(Troop u)=>u.kind==Kind.Relay&&Low(u.side)?10:u.sight+(!u.kind.Marine()&&grid.High(u.pos)?4:0);
        public bool See(Vector2 p,int side=-1) {
            if(side<0)side=player;
            if(radarUntil[side]>time && (sweep[side]-p).sqrMagnitude<19*19)return true;
            foreach(var post in points)if(post.owner==side && (p-post.pos).sqrMagnitude<18*18)return true;
            foreach(var u in units)if(u.side==side&&u.alive&&!u.constructing){
                float r=Vision(u);
                if((u.pos-p).sqrMagnitude<=r*r)return true;
            }
            return false;
        }
        public Skirmish(Transform scenery=null):this(BattlePlan.Standard,scenery){}
        public Skirmish(BattlePlan options,Transform scenery=null,int local=0,int startingFunds=2950,float firstWave=85) {
            plan=options;player=local;layout=FieldLayout.For(plan);
            expeditions=new Expedition[2,layout.ore.Length];
            points=new RadioPost[plan.Capture?3:1];
            for(int i=0;i<points.Length;i++)points[i]=new RadioPost(layout.Point(i));
            grid.Configure(scenery,layout,points);
            funds[0]=plan.StartingCash(startingFunds);
            funds[1]=(plan.Wide||plan.duel||plan.Build||plan.Capture)?plan.StartingCash(startingFunds):1170;
            if(!plan.duel&&plan.difficulty==Challenge.Veteran)funds[1]+=800;
            waveTime=plan.FirstWave(firstWave);
            if(plan.Sea)lanes=new Tideway(layout.terrain.channels);
            if(layout.FreeStart)DeployReach();
            else if(layout.Large)DeployDelta();
            else DeployClassic();
            if(plan.Sea&&!plan.Build)DeployHarbours();
            Refresh();
            if(!layout.Large&&plan.extraGroups>0)DeployGroups();
            Reveal();
        }
        void DeployDelta(){
            for(int s=0;s<2;s++){
                int mirror=s==0?1:-1;
                Troop Start(Kind k,float x,float z){
                    var u=Spawn(k,s,new Vector2(x,z)*mirror);
                    if(!u.building)u.heading=u.oldHeading=u.aim=u.oldAim=90*mirror;
                    return u;
                }
                headquarters[s]=Start(Kind.Bastion,-90,-6);
                if(!plan.Build)Start(Kind.Smelter,-92,9);
                Start(Kind.Mule,-97,9);
                if(plan.Build)continue;
                Start(Kind.Dynamo,-100,-13);
                Start(Kind.Foundry,-77,22);
                Start(Kind.Barracks,-80,-24);
                if(plan.Defence&&s==0||s==1&&!plan.duel&&!plan.Capture){
                    Start(Kind.Sentry,-66,22);
                    Start(Kind.Sentry,-67,-23);
                }
                // Each ten-unit wing starts in two ranks. The space between wings
                // leaves the ore line and both exits free even with eighty starters.
                int wings=plan.Defence?2:plan.extraGroups+1;
                for(int wing=0;wing<wings;wing++){
                    int bank=wing%2==0?1:-1;
                    float x=-59-((wing/2+1)%4-1)*8;
                    for(int j=0;j<5;j++){
                        Kind k=j==0||j==4?Kind.Kite:j==2&&wing%3==2?Kind.Volley:Kind.Lancer;
                        Start(k,x,bank*(2+3.6f*j));
                    }
                    for(int j=0;j<5;j++)
                        Start(j==0||j==3?Kind.Grenadier:Kind.Rifle,x-3.95f,bank*(3.4f+2.85f*j));
                }
            }
        }
        void DeployClassic(){
            for(int s=0;s<2;s++){
                int m=s==0?-1:1;
                headquarters[s]=Spawn(Kind.Bastion,s,new Vector2(m*32,m*16));
                if(!plan.Build)Spawn(Kind.Smelter,s,new Vector2(m*40,m*14));
                Spawn(Kind.Mule,s,new Vector2(m*40,m*9));
                if(plan.Build)continue;
                Spawn(Kind.Lancer,s,new Vector2(m*24,m*13));
                Spawn(Kind.Kite,s,new Vector2(m*26.22f,m*8.93f));
                Spawn(Kind.Kite,s,new Vector2(m*19.34f,m*15.42f));
                bool fortified=s==1&&!plan.duel&&!plan.Capture;
                if(!fortified){
                    Spawn(Kind.Rifle,s,new Vector2(m*29.4f,m*10.45f));
                    Spawn(Kind.Grenadier,s,new Vector2(m*27.38f,m*11.71f));
                }
                // A second formation up the road gives each commander a usable vanguard.
                // The expansion opening still starts with just a hauler and a headquarters.
                if(plan.mode!=Operation.Signal){
                    if(!plan.Defence||s==1)Spawn(Kind.Lancer,s,new Vector2(m*18.1f,m*9.28f));
                    Spawn(Kind.Rifle,s,new Vector2(m*15.06f,m*11.95f));
                    Spawn(Kind.Rifle,s,new Vector2(m*16.76f,m*12.73f));
                    Spawn(Kind.Grenadier,s,new Vector2(m*17.48f,m*14.07f));
                    if(!plan.Defence)Spawn(Kind.Kite,s,new Vector2(m*14.44f,m*6.41f));
                }
                if(fortified||plan.Capture||plan.Defence||plan.mode==Operation.Breakout){
                    Spawn(Kind.Dynamo,s,new Vector2(m*35,m*24));
                    Spawn(Kind.Foundry,s,new Vector2(m*24,m*20));
                    Spawn(Kind.Barracks,s,new Vector2(m*40,m*22));
                }
                if(fortified){
                    Spawn(Kind.Sentry,s,new Vector2(22,10));
                    Spawn(Kind.Sentry,s,new Vector2(29,25));
                }
                if(plan.mode==Operation.Breakout){
                    Spawn(Kind.Relay,s,new Vector2(m*16,m*19));
                    if(s==1)Spawn(Kind.Sentry,1,new Vector2(16,12));
                }
            }
            if(plan.Defence){
                Spawn(Kind.Sentry,0,new Vector2(-34,-8));
                Spawn(Kind.Sentry,0,new Vector2(-18,-18));
                Spawn(Kind.Grenadier,0,new Vector2(-33,-11));
                Spawn(Kind.Lancer,0,new Vector2(-21,-9));
            }
            if(plan.mode==Operation.Signal){
                Spawn(Kind.Rifle,1,new Vector2(3,2));
                Spawn(Kind.Kite,1,new Vector2(4,4));
                Spawn(Kind.Grenadier,1,new Vector2(6,3));
            }
        }

        // Both factions get the same two optional ten-unit wings. Look for a lot
        // that is free on both sides, even when map props obstruct one approach.
        void DeployGroups(){
            bool Clear(Vector2 p,float radius){
                if(!grid.Free(p)||grid.Occupied(p,radius+.46f)||grid.BlockedByRock(p,radius+.65f))return false;
                float clearance=2.93f+radius;
                foreach(var v in layout.ore)if((p-v).sqrMagnitude<clearance*clearance)return false;
                foreach(var u in units){
                    float gap=u.spec.radius+radius+(u.building?.88f:u.kind.Infantry()&&radius<.7f?.6f:1.01f);
                    if((p-u.pos).sqrMagnitude<gap*gap)return false;
                }
                return true;
            }
            Vector2 Slot(Vector2 origin,float r){
                for(int ring=0;ring<32;ring++)for(int x=-ring;x<=ring;x++)for(int z=-ring;z<=ring;z++){
                    if(Mathf.Abs(x)!=ring&&Mathf.Abs(z)!=ring)continue;
                    var p=origin+new Vector2(x,z)*.85f;
                    if(p.x<12.3f||p.x>36||p.y< -3||p.y>27||!Clear(p,r)||!Clear(-p,r))continue;
                    return p;
                }
                throw new InvalidOperationException("No space for the opening formations");
            }
            for(int group=0;group<plan.extraGroups;group++)for(int i=0;i<10;i++){
                Kind kind=i switch{
                    0 or 2=>Kind.Lancer,1 or 3=>Kind.Kite,4=>group==0?Kind.Kite:Kind.Lancer,
                    5 or 8=>Kind.Grenadier,_=>Kind.Rifle};
                int j=i%5;
                var aim=group==0?
                    new Vector2(17f+4.19f*j,i<5?2.41f:-.66f):
                    new Vector2(i<5?14.14f:18.34f,16.89f+(i<5?3.55f:1.91f)*j);
                var slot=Slot(aim,kind.Info().radius);
                Spawn(kind,0,-slot);
                Spawn(kind,1,slot);
            }
        }
        public Troop Spawn(Kind k,int side,Vector2 pos,bool construction=false){
            var u=new Troop{id=++nextUnit,kind=k,side=side,pos=pos,goal=pos,previous=pos,hp=k.Info().hp,
                heading=k.Info().speed==0?0:side==0?59:239,constructing=construction,ready=construction?0:1};
            if(k==Kind.Smelter)u.deposit=NearestMine(pos,14);
            if(k.Offshore()&&plan.Sea){
                if(k==Kind.Derrick)u.deposit=Sea.Oil(pos);
                else{u.mooring=Sea.Port(pos,0,1);u.heading=Yaw(u.mooring.Facing);}
            }
            if(construction)u.hp=u.spec.hp/5;
            u.aim=u.oldHeading=u.oldAim=u.heading;
            u.spotted=See(pos,1-side);u.visible=side==player||u.spotted;
            units.Add(u);
            if(k.Vessel())ships.Add(u);
            if(scanning&&u.spotted)Register(u);
            if(u.building)structures[side]++;else troops[side]++;
            return u;
        }
        public void Refresh()=>RefreshArea(true,plan.Sea);

        // A pier cannot block a tank on a bridge, nor does a new shore
        // building close a shipping lane. Reconnect power for both cases.
        void RefreshSite(Kind kind)=>RefreshArea(!kind.Offshore(),plan.Sea&&kind.Offshore());
        void RefreshArea(bool land,bool water){
            if(water)RefreshLanes();
            if(land)RefreshRoads();
            capacity[0]=capacity[1]=drain[0]=drain[1]=0;
            foreach(var u in units)if(u.alive&&u.building&&!u.constructing)Connect(u);
        }
        void RefreshRoads(){
            grid.Update(units);
            // A newly closed grid cell cannot be a pathfinding origin. Construction
            // normally keeps a safety margin, but map edits and scenario spawns
            // can cover a moving file. Free the footprint without losing its orders.
            bool evicting=false;
            foreach(var u in units){
                if(u.building||u.kind.Vessel()||!u.alive||grid.Free(u.pos))continue;
                if(!evicting){Occupancy(u.side,null,true);evicting=true;}
                var axis=Forward(u.heading);
                var p=OpenSlot(u.pos,u.kind,axis,false,true,grid.Shore(u.pos));
                u.previous=u.pos=p;
                u.path.Clear();
                u.waiting=0;u.delayed=u.checkIn=u.bypass=u.motion=0;
                u.bestDistance=float.MaxValue;
                if(!u.directed)u.goal=p;
                Reserve(p,u.kind,axis);
            }
        }
        void Connect(Troop u){
            int power=u.spec.power;
            if(power>=0)capacity[u.side]+=power;
            else drain[u.side]-=power;
        }
        public int Count(Kind k,int side=-1,bool building=false) {
            if(side<0)side=player;
            int n=0;foreach(var u in units)if(u.side==side&&u.kind==k&&u.alive&&(building||!u.constructing))n++;
            return n;
        }
        public Troop Find(int id)=>Find(id,false);
        internal Troop Find(int id,bool includePassengers){
            // Spawn appends strictly increasing IDs. Removing casualties
            // preserves that order, even when it leaves gaps in the sequence.
            int low=0,high=units.Count-1;
            while(low<=high){
                int mid=(low+high)>>1;
                var u=units[mid];
                if(u.id==id)return u.alive||includePassengers&&u.hp>0&&u.aboard!=null?u:null;
                if(u.id<id)low=mid+1;else high=mid-1;
            }
            return null;
        }
        public Troop Closest(Vector2 pos,int side,Kind? type=null,float max=float.MaxValue,bool requireSight=false) {
            Troop best=null;
            foreach(var u in units)if(u.side==side&&u.alive&&(!requireSight||u.spotted)&&
                (!type.HasValue||(type==u.kind&&!u.constructing))){
                var delta=pos-u.pos;float r=max+u.spec.radius;
                if(delta.sqrMagnitude>=r*r)continue;
                float d=delta.magnitude-u.spec.radius;
                if(d<max){best=u;max=d;}
            }
            return best;
        }
        public string Need(Kind k,int side=-1) {
            if(k.Marine()){
                if(!plan.Sea)return "仅限海陆联战";
                if(k.Vessel()&&Count(Kind.Shipyard,side)==0)return "需要潮门船坞";
                if(k==Kind.Monitor&&Count(Kind.Relay,side)==0)return "需要脉冲雷达";
                return null;
            }
            if(k==Kind.Foundry&&Count(Kind.Dynamo,side)==0)return "需要涡轮电站";
            if(k.Infantry())return Count(Kind.Barracks,side)==0?"需要前沿兵营":null;
            if(k.Info().speed>0&&k!=Kind.Mule&&Count(Kind.Foundry,side)==0)return "需要战车厂";
            if(k==Kind.Volley&&Count(Kind.Relay,side)==0)return "需要脉冲雷达";
            if(k==Kind.Mule&&Count(Kind.Smelter,side)==0)return "需要熔炼厂";
            return null;
        }
        string TerrainError(Vector2 p,float radius){
            if(!grid.Lot(p,radius))return "地形阻挡";
            foreach(var point in points)if((p-point.pos).sqrMagnitude<(radius+5.9f)*(radius+5.9f))return "保留据点通道";
            foreach(var v in layout.ore)if((p-v).sqrMagnitude<(radius+3.3f)*(radius+3.3f))return "保留矿区通道";
            return null;
        }
        public static int SupplyRange(Kind kind)=>kind switch{
            Kind.Bastion=>34,Kind.Relay=>36,Kind.Smelter=>29,Kind.Sentry=>14,Kind.Shipyard=>26,Kind.Derrick or Kind.Battery=>0,_=>20
        };
        internal float Zone(Troop u)=>layout.FreeStart?SupplyRange(u.kind):u.spec.radius+(layout.Large&&(u.kind==Kind.Smelter||u.kind==Kind.Bastion)?21:13);
        bool AllowsBuild(Troop u,Vector2 p){
            var r=Zone(u);
            if(u.kind==Kind.Shipyard)return u.mooring.Valid&&(u.pos-p).sqrMagnitude<r*r&&
                grid.Shore(p)==u.mooring.coast&&grid.Linked(u.mooring.land,p);
            return (u.pos-p).sqrMagnitude<r*r&&(!layout.Large||(layout.FreeStart?grid.Linked(u.pos,p):grid.Shore(p)==grid.Shore(u.pos)));
        }
        bool HaulRoad(Troop u,Vector2 p,float r){
            if(!layout.Large||u.kind!=Kind.Smelter||u.deposit<0)return false;
            var a=layout.ore[u.deposit];var d=u.pos-a;
            float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(1,d.sqrMagnitude));
            return Grid.Near(a+d*t,p,r+2.38f);
        }
        public string Invalid(Kind k,Vector2 p,int side=-1,bool preview=false) {
            if(side<0)side=player;
            if(k==Kind.Beacon||k==Kind.Bastion||k.Info().speed>0)return "不能建造";
            if(structures[side]>=SiteLimit)return "建筑已达上限";
            if(k.Offshore())return HarbourError(k,p,side,preview);
            float r=k.Info().radius;
            var terrain=TerrainError(p,r);
            if(terrain!=null)return terrain;
            bool linked=false;
            foreach(var u in units)if(u.alive){
                if(u.side==side&&u.building){
                    if(!u.constructing&&AllowsBuild(u,p))linked=true;
                    if(HaulRoad(u,p,r))return "请留出矿车通道";
                }
                if(preview&&u.side!=side&&!u.spotted)continue;
                if(Grid.Near(u.pos,p,r+u.spec.radius+.59f))return "位置被占用";
            }
            if(!linked)return "请靠近己方建筑";
            if(!layout.Large&&k==Kind.Foundry&&p.y*(side==0?1:-1)< -26)return "请给出厂车辆留出空间";
            return Need(k,side);
        }
        public bool Place(Kind k,Vector2 p,int side=-1){
            if(side<0)side=player;
            if(phase!=Phase.Running)return false;
            if(k.Offshore())p=SnapHarbour(k,p);
            string reason=Invalid(k,p,side);
            if(reason!=null)return Fail(side,reason);
            if(funds[side]<k.Info().price)return Fail(side,"资金不足，等待矿车回厂");
            funds[side]-=k.Info().price;
            var site=Spawn(k,side,p,true);RefreshSite(k);
            if(site.visible)fx?.Invoke(ActionFx.Build,p,k);
            if(side==player)Note(k.Info().name+"开工");
            return true;
        }
        public bool Salvage(Troop u,int side=-1){
            if(side<0)side=player;
            if(phase!=Phase.Running||u==null||!u.alive||!u.building||u.side!=side||u.kind==Kind.Bastion)return false;
            int refund=(int)(u.spec.price*(u.constructing?.9f:.55f)*Mathf.Min(1f,u.constructing?1f:(float)u.hp/u.spec.hp));
            u.hp=0;funds[side]+=refund;RefreshSite(u.kind);if(side==player)Note("已回收建筑   +"+refund);
            return true;
        }
        // Collect sources once per fog update instead of recalculating
        // high-ground bonuses and power for every pair of units.
        struct Observer {
            public float x,z,squared;
            public Observer(Vector2 p,float r){x=p.x;z=p.y;squared=r*r;}
        }
        Observer[] vision=new Observer[(UnitLimit+BuildingLimit)*2+4];
        public void Reveal(){
            if(units.Count+4>vision.Length)Array.Resize(ref vision,units.Count+32);
            for(int side=0;side<2;side++){
                int count=0;
                if(radarUntil[side]>time)vision[count++]=new Observer(sweep[side],19);
                foreach(var post in points)if(post.owner==side)vision[count++]=new Observer(post.pos,18);
                foreach(var u in units)if(u.side==side&&u.alive&&!u.constructing)
                    vision[count++]=new Observer(u.pos,Vision(u));
                foreach(var u in units){
                    if(u.side==side)continue;
                    if(u.aboard!=null){u.visible=u.spotted=false;continue;}
                    bool known=false;
                    float x=u.pos.x,z=u.pos.y;
                    for(int i=0;i<count;i++){
                        ref var eye=ref vision[i];
                        float dx=x-eye.x,dz=z-eye.z;
                        if(dx*dx+dz*dz<=eye.squared){known=true;break;}
                    }
                    u.spotted=known;u.visible=u.side==player||known;
                }
            }
        }
        public void Tick(float dt){
            if(phase!=Phase.Running)return;
            long measured=FieldBenchmark.Stamp();
            ticks++;time=ticks/30f;visibility-=dt;
            if(visibility<=0){Reveal();visibility=.12f;}
            Traffic();PrepareTargets();
            if(layout.Large)RepairMarches();
            if(ticks%15==5)ReviseRanks();
            for(int i=units.Count-1;i>=0;i--){
                var u=units[i];
                if(u.aboard!=null&&u.hp>0){
                    if(u.aboard.alive){u.previous=u.pos=u.aboard.pos;continue;}
                    u.hp=0;
                }
                if(!u.alive){
                    if(u.building)structures[u.side]--;else troops[u.side]--;
                    units.RemoveAt(i);continue;
                }
                if(u.rendezvous!=null&&(!u.rendezvous.alive||!u.rendezvous.Loading))u.Stop();
                u.previous=u.pos;u.oldHeading=u.heading;u.oldAim=u.aim;
                if(u.constructing){
                    float d=dt/u.spec.seconds*(Low(u.side)&&u.kind!=Kind.Dynamo?.4f:1);
                    float before=u.ready;u.ready=Mathf.Min(1,before+d);
                    u.hp=Math.Min(u.spec.hp,u.hp+Mathf.RoundToInt(u.spec.hp*.8f*u.ready)-Mathf.RoundToInt(u.spec.hp*.8f*before));
                    if(u.ready>=1){
                        // The construction footprint has blocked the grid since
                        // placement. Finishing only connects the building to power.
                        // Do not invalidate every march and truck lane a second time.
                        u.constructing=false;
                        Connect(u);
                        if(u.kind==Kind.Smelter){
                            OpenBays(u);
                            if(troops[u.side]<ArmyLimit)Deploy(Kind.Mule,u);
                            else u.truckDue=true;
                        }
                        if(u.visible)fx?.Invoke(ActionFx.Build,u.pos,u.kind);
                        if(u.side==player)Note(u.spec.name+"就绪");
                    }
                    continue;
                }
                if(u.truckDue&&troops[u.side]<ArmyLimit){u.truckDue=false;Deploy(Kind.Mule,u);}
                u.cooldown-=dt;u.reroute-=dt;u.hit=Mathf.Max(0,u.hit-dt);
                if(u.kind==Kind.Mule)Harvest(u,dt);
                else if(u.weapon)Combat(u,dt);
                else if(u.kind==Kind.Ferry){
                    u.motion=0;
                    if(u.directed)Sail(u,u.goal,dt);
                    u.aim=u.heading;
                }
            }
            scanning=false;
            if(plan.Sea)MaritimeStep();
            if(ticks%15==0){ExpansionStep();if(outposts.Count!=0)OutpostStep();}
            Objectives(dt);
            if(ticks%30==0){
                for(int s=0;s<2;s++)funds[s]+=3;
                foreach(var post in points)if(post.owner>=0)funds[post.owner]+=plan.Capture?6:15;
                foreach(var u in units)if(u.repair&&u.alive&&!u.constructing&&u.hp<u.spec.hp&&funds[u.side]>=10){
                    funds[u.side]-=10;u.hp=Math.Min(u.hp+28,u.spec.hp);u.repair=u.hp<u.spec.hp;
                }
            }
            for(int side=0;side<2;side++)Produce(side,dt);
            if(!plan.duel)Enemy(dt);
            Separate(dt);Projectiles(dt);Resolve();
            FieldBenchmark.Simulation(measured);
        }
        public static Kind Producer(Kind k)=>k.Vessel()?Kind.Shipyard:k.Infantry()?Kind.Barracks:k==Kind.Mule?Kind.Smelter:Kind.Foundry;
        void Deploy(Kind k,Troop site){
            if(k.Vessel()){Launch(k,site);return;}
            int direction=site.side==0?1:-1;
            var gate=Vector2.down*direction;
            if(layout.FreeStart){
                var destination=DestinationFor(site)??layout.Base(1-site.side);
                if((destination-site.pos).sqrMagnitude>1)gate=(destination-site.pos).normalized;
            }
            var exit=site.pos+gate*(site.spec.radius+(k.Infantry()?1.13f:1.75f));
            if(k==Kind.Mule&&site.deposit>=0){
                gate=(layout.ore[site.deposit]-site.pos).normalized;
                exit=layout.Large?TruckGate(site,gate):site.pos+gate*(site.spec.radius+2.2f);
            }
            bool localTruck=k==Kind.Mule&&layout.Large&&site.deposit>=0;
            if(!layout.FreeStart&&!localTruck&&(!grid.Free(exit)||!layout.Large&&exit.y*direction<-28))
                exit=site.pos+Vector2.right*(direction*(site.spec.radius+1.85f));
            Occupancy(site.side,null,true);
            if(layout.FreeStart&&!localTruck)deploymentArea=grid.Mainland();
            var p=OpenSlot(exit,k,gate,false,true,localTruck||layout.FreeStart?grid.Parking(site.pos):0);
            deploymentArea=null;
            var t=Spawn(k,site.side,p);
            t.heading=t.aim=t.oldAim=t.oldHeading=Yaw(gate);
            if(k==Kind.Mule){
                t.home=site;t.deposit=site.deposit>=0?site.deposit:NearestMine(site.pos,float.MaxValue);
                if(localTruck)ChooseLane(t,site,layout.ore[t.deposit],gate,true);
            }else{
                t.trainedBy=site;
                var flag=DestinationFor(site);
                var destination=layout.Clamp(flag??(layout.FreeStart?p+gate*6:p+new Vector2(5,-3)*direction));
                Reinforce(t,destination,flag.HasValue);
            }
            if(t.visible)fx?.Invoke(ActionFx.Build,p,k);
        }
    }
}
