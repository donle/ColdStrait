using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public enum Kind { Bastion, Dynamo, Smelter, Foundry, Sentry, Relay, Kite, Lancer, Volley, Mule, Barracks, Rifle, Grenadier }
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
            new Spec("拓荒采矿车","自动采集和交矿，每车带回 340。",430,0,355,1.31f,6,4.26f),
            new Spec("前沿兵营","训练步兵。多座兵营可以加快训练。",350,-10,645,2.62f,5),
            new Spec("海岸步兵","适合反步兵作战和占领中继塔。",105,0,88,.51f,2,4.51f,7.45f,10,.39f),
            new Spec("反装甲兵","对战车和建筑有额外伤害，需要掩护。",235,0,105,.55f,4,3.77f,10.1f,39,1.78f)
        };
        public static bool Infantry(this Kind k)=>k==Kind.Rifle||k==Kind.Grenadier;
        public static Spec Info(this Kind k) => Specs[(int)k];
        public static Vector3 Ground(this Vector2 p,float h=0) => new Vector3(p.x,h,p.y);
    }
    public sealed class Troop
    {
        public Kind kind;
        public Spec spec => kind.Info();
        public bool building => spec.speed==0;
        public int side, hp, ore, kills;
        public bool constructing, advance, selected, repair, visible=true, directed;
        public float heading, aim, load, ready, hit, cooldown, reroute, motion, travel;
        public Vector2 pos, goal;
        public Troop target;
        public bool alive => hp>0;
        public bool weapon => spec.damage>0;
        public float sight => kind==Kind.Relay?30:kind==Kind.Kite?21:kind==Kind.Volley?19:building?17:15;
        public readonly List<Vector2> path=new List<Vector2>();
        public void Stop() {
            goal=pos; path.Clear(); target=null; advance=false;directed=false;reroute=0;
        }
        public void Go(Vector2 p,bool fight=false,Troop enemy=null) {
            goal=Grid.Clamp(p);target=enemy;advance=fight;directed=true;reroute=0;path.Clear();
        }
    }
    public sealed class Shot {
        public Troop source,victim;
        public Vector2 start,end;
        public float t, duration;
        public Vector3 Position {
            get {
                float altitude=source.kind==Kind.Volley ? 4.9f : .38f;
                return Vector2.Lerp(start,end,t).Ground(Mathf.Lerp(source.kind==Kind.Volley?2.88f:1.54f,1,t)+altitude*4*t*(1-t));
            }
        }
    }

    // Flood from a unit to the closest reachable cell. The nearest cell also works
    // for a blocked destination, such as the centre of a refinery. Smooth straight runs.
    public sealed class Grid
    {
        public const int X=47, Z=33;
        const int W=X*2+1,H=Z*2+1,N=W*H;
        readonly bool[] closed=new bool[N];
        readonly bool[] props=new bool[N];
        public void AddScenery(Transform basin) {
            // Index objects once. Only trunks obstruct a vehicle under the broad tree canopy.
            if(!basin)return;
            foreach(Transform t in basin) {
                string id=t.name;
                bool pine=id.StartsWith("Pine");
                if(!pine&&!id.StartsWith("Moss")&&!id.StartsWith("Crate")&&id!="Barricade"&&id!="Beacon")continue;
                Vector2 p=new Vector2(t.position.x,t.position.z);
                if(Mathf.Abs(p.x)>X+1||Mathf.Abs(p.y)>Z+1)continue;
                Vector2 radius;
                if(pine)radius=Vector2.one*.94f;
                else if(id=="Barricade")radius=new Vector2(2.12f,1.22f);
                else if(id=="Beacon")radius=Vector2.one*2.26f;
                else radius=Vector2.one*(.73f+.82f*t.localScale.x);
                for(int x=Mathf.CeilToInt(p.x-radius.x);x<=p.x+radius.x;x++)
                    for(int z=Mathf.CeilToInt(p.y-radius.y);z<=p.y+radius.y;z++)
                        if(Mathf.Abs(x)<=X&&Mathf.Abs(z)<=Z)props[Id(new Vector2(x,z))]=true;
            }
        }
        public bool Occupied(Vector2 site,float half){
            for(int x=Mathf.CeilToInt(site.x-half);x<=site.x+half;x++)
                for(int z=Mathf.CeilToInt(site.y-half);z<=site.y+half;z++)
                    if(Mathf.Abs(x)<=X&&Mathf.Abs(z)<=Z&&props[Id(new Vector2(x,z))])return true;
            return false;
        }
        readonly int[] from=new int[N], open=new int[N];
        static int Id(Vector2 p) => Mathf.RoundToInt(p.x)+X+W*(Mathf.RoundToInt(p.y)+Z);
        static Vector2 At(int i) => new Vector2(i%W-X,i/W-Z);
        public static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp(p.x,-X,X),Mathf.Clamp(p.y,-Z,Z));
        public static readonly Vector3[] Bluffs={
            new(-12,8,3.1f),new(-15,9,3.4f),new(-18,11,2.4f),
            new(12,-8,3.1f),new(15,-9,3.4f),new(18,-11,2.4f),
            new(-4,-22,3.2f),new(-7,-23,2.6f),new(4,22,3.2f),new(7,23,2.6f),
            new(-31,6,2.2f),new(31,-6,2.2f),new(37,-22,3),new(-37,22,3)
        };
        public static bool Rock(Vector2 p,float r){
            foreach(var b in Bluffs)if(Vector2.Distance(p,b)<b.z+r)return true;
            return false;
        }
        public void Update(List<Troop> list){
            for(int j=0;j<N;j++){
                var p=At(j);closed[j]=props[j]||Rock(p,1.05f);
                if(closed[j])continue;
                foreach(var u in list) if(u.alive && u.building && Near(p,u.pos,u.spec.radius+.9f)){
                    closed[j]=true;break;
                }
            }
            foreach(var u in list)u.reroute=0;
        }
        public static bool Near(Vector2 a,Vector2 b,float r) => Mathf.Max(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y))<r;
        public bool Free(Vector2 p) => Mathf.Abs(p.x)<=X && Mathf.Abs(p.y)<=Z && !closed[Id(p)];
        public Vector2 Spawn(Vector2 p){
            if(Free(p)) return p;
            int best=0;float dist=float.MaxValue;
            for(int i=0;i<N;i++)if(!closed[i]){
                float d=(At(i)-p).sqrMagnitude;
                if(d<dist){best=i;dist=d;}
            }
            return At(best);
        }
        bool Clear(Vector2 a,Vector2 b){
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*2.4f);
            for(int i=1;i<=steps;i++)if(!Free(Vector2.Lerp(a,b,(float)i/steps)))return false;
            return true;
        }
        public void Route(Troop u,Vector2 p){
            u.path.Clear();
            if(Clear(u.pos,p)){u.path.Add(p);return;}
            int start=Id(Clamp(u.pos)),best=start,head=0,tail=1;
            float score=(At(best)-p).sqrMagnitude;
            Array.Fill(from,-1);from[start]=start;open[0]=start;
            while(head<tail){
                int i=open[head++];var cell=At(i);float s=(cell-p).sqrMagnitude;
                if(s<score){score=s;best=i;if(s<.51f)break;}
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                    int j=i+dy*W+dx;
                    if(Mathf.Abs(cell.x+dx)>X||Mathf.Abs(cell.y+dy)>Z||closed[j]||from[j]!=-1)continue;
                    if(dx*dy!=0 && (closed[i+dy*W]||closed[i+dx]))continue;
                    from[j]=i;open[tail++]=j;
                }
            }
            if(best==start)return;
            Vector2 goal=At(best);
            u.path.Add(goal);
            for(int i=from[best];i!=start;i=from[i]){
                if(!Clear(goal,At(from[i]))){goal=At(i);u.path.Add(goal);}
            }
        }
    }
}
