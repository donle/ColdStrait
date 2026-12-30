using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public enum Kind { Bastion, Dynamo, Smelter, Foundry, Sentry, Relay, Kite, Lancer, Volley, Mule, Barracks, Rifle, Grenadier, Beacon,
        Shipyard, Derrick, Battery, Cutter, Torpedo, Monitor, Ferry }
    public enum Phase { Briefing, Running, Paused, Victory, Defeat }
    public enum ActionFx { Shot, Impact, Destroy, Build, Income, Capture, Move, Alert }
    public sealed class Spec
    {
        public readonly string name, tip;
        public readonly int price, power, hp, damage;
        public readonly float radius, speed, reach, cooldown, seconds;
        public Spec(string name, string tip, int price, int power, int hp, float radius, float seconds,
                    float speed=0, float reach=0, int damage=0, float cooldown=0) {
            this.name=name; this.tip=tip; this.price=price; this.power=power; this.hp=hp;
            this.radius=radius; this.seconds=seconds; this.speed=speed; this.reach=reach;
            this.damage=damage; this.cooldown=cooldown;
        }
    }
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Manual
    {
        public static readonly Spec[] Specs={
            new Spec("海岬指挥部","守住指挥部。每秒获得 3 资金。",0,45,2000,3.78f,0),
            new Spec("涡轮电站","提供 120 电力，解锁战车厂。",420,120,740,2.50f,6),
            new Spec("熔炼厂","附送一辆矿车。靠近金矿更高效。",920,-30,940,3.43f,10),
            new Spec("战车厂","生产装甲车辆，多座工厂加快生产。",800,-55,1100,3.61f,9),
            new Spec("双联炮台","自动拦截来敌，缺电时停火。",540,-35,720,1.85f,7,0,12.5f,52,1.03f),
            new Spec("脉冲雷达","扩大侦察范围，解锁远程火箭车。",670,-40,680,2.69f,8),
            new Spec("风隼侦察车","高速侦察，双机炮适合截击矿车。",310,0,185,1.01f,4,7.6f,8.5f,11,.34f),
            new Spec("枪骑主战坦克","正面攻坚。厚重装甲可掩护火箭车。",590,0,445,1.29f,7,4.72f,10.8f,61,1.46f),
            new Spec("骤雨火箭车","远距范围打击。对建筑伤害增加。",810,0,218,1.32f,9,4.15f,17.6f,103,3.4f),
            new Spec("拓荒采矿车","普通矿每车 340，富矿 510。",430,0,355,1.31f,6,4.26f),
            new Spec("前沿兵营","训练步兵。多座兵营可以加快训练。",350,-10,645,2.62f,5),
            new Spec("海岸步兵","适合反步兵作战和占领中继塔。",105,0,88,.51f,2,4.51f,7.45f,10,.39f),
            new Spec("反装甲兵","对战车和建筑有额外伤害，需要掩护。",235,0,105,.55f,4,3.77f,10.1f,39,1.78f),
            new Spec("中央中继塔","占领后增加收入并揭开中央区域。",0,0,1,2.26f,0),
            new Spec("潮门船坞","在基地同岸或登陆艇附近建造。生产舰艇，并向岸上延伸建设范围。",760,-20,1200,3.62f,9),
            new Spec("海上采油台","派舰艇护送到油田建造。供电时每 5 秒收入 90 资金。",650,-10,730,2.74f,8),
            new Spec("浮式炮台","部署在岸外，自动打击水面目标。停电时停止射击。",520,-20,710,2.12f,7,0,19,77,1.25f),
            new Spec("燕鸥巡逻艇","快速侦察，双联机炮压制步兵和鱼雷艇。",330,0,254,1.44f,5,9.1f,12.6f,17,.36f),
            new Spec("箭鲨鱼雷艇","专攻舰艇和海上建筑，无法攻击岸上目标。",470,0,208,1.42f,6,8.25f,15.4f,154,2.65f),
            new Spec("镇海炮舰","远程炮击岸防和密集部队。航速慢，需要护航。",940,0,575,1.84f,11,4.88f,23,113,3.25f),
            new Spec("海象登陆艇","8 个舱位。步兵占 1 格，战车占 3 格。搭载部队从任意海岸登陆。",420,0,460,1.68f,7,6.72f)
        };
        public static bool Vessel(this Kind k)=>k>=Kind.Cutter&&k<=Kind.Ferry;
        public static bool Offshore(this Kind k)=>k>=Kind.Shipyard&&k<=Kind.Battery;
        public static bool Marine(this Kind k)=>k>=Kind.Shipyard&&k<=Kind.Ferry;
        public static int Seats(this Kind k)=>k.Infantry()?1:k==Kind.Kite||k==Kind.Lancer||k==Kind.Volley?3:0;
        public static bool Infantry(this Kind k)=>k==Kind.Rifle||k==Kind.Grenadier;
        public static Spec Info(this Kind k) => Specs[(int)k];
        public static Vector3 Ground(this Vector2 p,float h=0) => new Vector3(p.x,h,p.y);
    }
    public sealed class Troop
    {
        public Kind kind;
        public Spec spec => kind.Info();
        public bool building => spec.speed==0;
        public int id, side, hp, ore, kills;
        internal int bursts;
        public Vector2 previous;
        internal Vector2 lastPosition;
        internal Vector2? obstruction;
        internal int waiting;
        internal float checkIn,bypass,detour;
        public float oldHeading, oldAim;
        public bool spotted;
        // A finite route can hand off to a looping patrol at its last stop.
        // Appending a normal order to a patrol exits after the current leg.
        public const int RouteLimit=8;
        public readonly Queue<(Vector2 point,bool fight,Troop enemy,MarchSlot formation)> waypoints=new();
        public MarchSlot march {get;private set;}
        internal bool stationed;
        internal float parkTime,parkYaw,giveWay;
        internal int trail;
        internal float routeDistance,bestDistance,delayed;
        internal int shifts;
        internal Vector2 parkPoint,parkAnchor;
        internal Vector2 waypoint;
        public int deposit=-1;
        public Expedition escort;
        internal Troop home,dock;
        // A local rally sticks to this producer for its lifetime. Its own
        // reinforcements can regroup here even after temporary field orders.
        public Vector2? localFlag {get;internal set;}
        public Troop trainedBy {get;internal set;}
        internal int lane,laneRevision;
        internal Vector2 hopper,shovel,shoulder;
        internal float pullAside;
        internal int nextShoulderCheck;
        internal bool truckDue;
        internal bool assigned;
        internal int cargoValue=340;
        internal int jobTick=-1;
        internal float jobProgress,serviceWait;
        public List<Vector2> patrol {get;private set;}
        public int leg {get;private set;}
        public bool holding {get;private set;}
        // A stopped member of this very same gathering can make room
        // for a late arrival. Explicit holds clear stationed in Stop().
        // Use the same rule for route cost, steering and contact response.
        internal bool Joining(Troop parked)=>march!=null&&directed&&target==null&&
            (waiting>=3||delayed>=4.5f)&&parked.stationed&&parked.side==side&&
            !parked.directed&&!parked.engaged&&!parked.holding&&parked.kind!=Kind.Mule&&
            (parked.parkAnchor-march.anchor).sqrMagnitude<.04f;
        public bool Patrolling=>patrol!=null&&leg>=0;
        public Vector2 LastStop {
            get{
                if(patrol!=null)return patrol[^1];
                var p=directed?goal:pos;
                foreach(var mark in waypoints)p=mark.point;
                return p;
            }
        }
        void Travel(Vector2 at,bool fight,Troop enemy=null,MarchSlot station=null){
            dock=null;march=station;stationed=false;trail=shifts=0;giveWay=parkTime=routeDistance=delayed=0;bestDistance=float.MaxValue;
            goal=Grid.Clamp(at);target=enemy;advance=fight;holding=false;directed=true;
            reroute=checkIn=bypass=detour=waiting=0;obstruction=null;path.Clear();
        }
        public bool Append(Vector2 p,bool fight,Troop enemy=null,MarchSlot station=null){
            if(!directed){Go(p,fight,enemy,station);return true;}
            if(waypoints.Count>=RouteLimit)return false;
            patrol=null;
            waypoints.Enqueue((Grid.Clamp(p),fight,enemy,station));
            return true;
        }
        public bool Patrol(Vector2 p,bool append,MarchSlot station=null){
            p=Grid.Clamp(p);
            if(append&&patrol!=null){
                if(patrol.Count>=RouteLimit+1)return false;
                if((patrol[^1]-p).sqrMagnitude>.25f)patrol.Add(p);
                return true;
            }
            var from=append?LastStop:pos;
            if((from-p).sqrMagnitude<.25f)return false;
            if(!append||!directed){
                Stop();leg=1;
                Travel(p,true,null,station);
            }else leg=-1;
            patrol=new List<Vector2>(RouteLimit+1){from,p};
            return true;
        }
        public void Arrive(){
            if(waypoints.Count>0){
                var next=waypoints.Dequeue();
                var enemy=next.enemy;
                Travel(next.point,next.fight,enemy!=null&&enemy.alive&&enemy.spotted?enemy:null,next.formation);
            }else if(patrol!=null){
                leg=leg<0?1:(leg+1)%patrol.Count;
                Travel(patrol[leg],true);
            }else{
                var previous=march;parkPoint=goal;
                var pickup=rendezvous;var run=passage;int field=concession;var pier=HarbourOrder;
                Stop();
                rendezvous=pickup;passage=run;concession=field;HarbourOrder=pier;
                if(previous!=null){
                    stationed=true;parkTime=30f;parkAnchor=previous.anchor;
                    parkYaw=Mathf.Atan2(previous.facing.x,previous.facing.y)*Mathf.Rad2Deg;
                }
            }
        }
        public bool constructing, advance, selected, repair, visible=true, directed, engaged;
        public float heading, aim, load, ready, hit, cooldown, reroute, motion, travel;
        public Vector2 pos, goal;
        public Troop target;
        // Embarked soldiers retain their IDs, health, kills and supply cost.
        // They are unavailable to land combat, vision, mining and selection.
        public bool alive => hp>0&&aboard==null;
        public Troop aboard {get;internal set;}
        internal Troop rendezvous;
        internal PassageRun passage;
        internal int concession=-1;
        internal Troop[] manifest;
        public const int Berths=8;
        public int Passengers {get;internal set;}
        public int Load {get;internal set;}
        public Troop Passenger(int i)=>i>=0&&i<Passengers?manifest[i]:null;
        public Mooring mooring {get;internal set;}
        public bool Landing=>passage!=null&&!passage.pickup;
        public bool Loading=>passage!=null&&passage.pickup;
        public int OilOrder=>concession;
        public Mooring HarbourOrder {get;internal set;}
        public bool Underway=>kind.Vessel()&&directed;
        internal int nextCourse;
        internal Vector2 lastCourse;
        internal float wakeSpeed;
        internal bool moored;
        internal void ReleaseOrders(){rendezvous=null;passage=null;HarbourOrder=default;concession=-1;nextCourse=0;moored=false;}
        public bool weapon => spec.damage>0;
        public float sight => kind==Kind.Cutter?26:kind==Kind.Monitor?24:kind==Kind.Battery?23:kind.Marine()?20:kind==Kind.Relay?30:kind==Kind.Kite?21:kind==Kind.Volley?19:building?17:15;
        public readonly List<Vector2> path=new List<Vector2>();
        public void Hold(){Stop();holding=true;}
        public void Stop() {
            ReleaseOrders();dock=null;patrol=null;leg=-1;holding=false;march=null;stationed=false;parkTime=0;
            goal=pos; path.Clear(); waypoints.Clear(); target=null; advance=false;directed=false;reroute=motion=checkIn=bypass=detour=waiting=0;
            obstruction=null;
        }
        internal void TradeSlot(Troop other){
            (goal,other.goal)=(other.goal,goal);
            (march,other.march)=(other.march,march);
            // This only changes interchangeable berths on the current leg.
            // Patrol endpoints and any queued waypoints stay with the unit.
            reroute=other.reroute=delayed=other.delayed=0;
            bestDistance=other.bestDistance=float.MaxValue;
            path.Clear();other.path.Clear();
        }
        public void Go(Vector2 p,bool fight=false,Troop enemy=null,MarchSlot station=null) {
            ReleaseOrders();escort=null;waypoints.Clear();patrol=null;leg=-1;Travel(p,fight,enemy,station);
        }
    }
    public sealed class Shot {
        public Troop source,victim;
        public Vector2 start,end;
        public float t, duration;
        public Vector3? muzzle;
        public Vector3 exhaust;
    }

}
