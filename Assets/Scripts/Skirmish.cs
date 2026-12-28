using UnityEngine;
using System;
using System.Collections.Generic;

namespace Strait
{
    // Simulation is independent of the camera and HUD. All durations are game seconds.
    public sealed class Skirmish
    {
        public static readonly Vector2[] Fields = {
            new(-39,-5),new(-17,-26),new(39,5),new(17,26),new(-22,20),new(22,-20)
        };
        public readonly List<Troop> units=new();
        public readonly List<Shot> shots=new();
        public readonly Queue<Kind> queue=new();
        public readonly int[] funds={2950,1170}, capacity=new int[2], drain=new int[2];
        public readonly Grid grid=new();
        public Phase phase=Phase.Briefing;
        public float time, waveTime=85, progress, messageUntil, control;
        public int waves, kills, earned, owner=-1;
        public string message;
        public Vector2? rally;
        public Action<ActionFx,Vector2,Kind> fx;
        public readonly Troop[] headquarters=new Troop[2];
        float economy=1, cpu=13, visibility;
        int aiOrders;
        public bool Low(int side=0)=>drain[side]>capacity[side];
        public void Note(string text, float duration=2.8f){message=text;messageUntil=time+duration;}
        public bool See(Vector2 p) {
            if(owner==0 && p.sqrMagnitude<18*18)return true;
            foreach(var u in units) if(u.side==0 && u.alive && !u.constructing) {
                float r=u.kind==Kind.Relay && Low()?10:u.sight;
                if((u.pos-p).sqrMagnitude<=r*r)return true;
            }
            return false;
        }
        public Skirmish(Transform scenery=null) {
            grid.AddScenery(scenery);
            for(int s=0;s<2;s++){
                int m=s==0?-1:1;
                headquarters[s]=Spawn(Kind.Bastion,s,new Vector2(m*32,m*16));
                Spawn(Kind.Smelter,s,new Vector2(m*40,m*14));
                Spawn(Kind.Mule,s,new Vector2(m*40,m*9));
                Spawn(Kind.Lancer,s,new Vector2(m*24,m*13));
                Spawn(Kind.Kite,s,new Vector2(m*27,m*9));
                Spawn(Kind.Kite,s,new Vector2(m*21,m*14));
            }
            Spawn(Kind.Foundry,1,new Vector2(24,20));
            Spawn(Kind.Barracks,1,new Vector2(40,22));
            Spawn(Kind.Rifle,0,new Vector2(-28,-11));
            Spawn(Kind.Grenadier,0,new Vector2(-27,-12.4f));
            Spawn(Kind.Dynamo,1,new Vector2(35,24));
            Spawn(Kind.Sentry,1,new Vector2(22,10));
            Spawn(Kind.Sentry,1,new Vector2(29,25));
            Refresh();Reveal();
        }
        public Troop Spawn(Kind k,int side,Vector2 pos,bool construction=false){
            var u=new Troop {kind=k,side=side,pos=pos,goal=pos,hp=k.Info().hp,
                heading=k.Info().speed==0?0:side==0?59:239,constructing=construction,
                ready=construction?0:1,visible=side==0||See(pos)};
            if(construction)u.hp=u.spec.hp/5;
            u.aim=u.heading; units.Add(u);return u;
        }
        public void Refresh() {
            grid.Update(units);
            for(int s=0;s<2;s++){
                capacity[s]=drain[s]=0;
                foreach(var u in units)if(u.side==s && u.alive && u.building && !u.constructing){
                    capacity[s]+=Mathf.Max(0,u.spec.power);
                    drain[s]+=Mathf.Max(0,-u.spec.power);
                }
            }
        }
        public int Count(Kind k,int side=0) {
            int n=0;foreach(var u in units)if(u.side==side && u.kind==k && u.alive && !u.constructing)n++;
            return n;
        }
        public Troop Closest(Vector2 pos,int side,Kind? type=null,float max=float.MaxValue) {
            Troop best=null;
            foreach(var u in units)if(u.side==side && u.alive && (!type.HasValue || (type==u.kind&&!u.constructing))){
                float d=Vector2.Distance(pos,u.pos)-u.spec.radius;
                if(d<max){best=u;max=d;}
            }
            return best;
        }
        public string Need(Kind k) {
            if(k==Kind.Foundry && Count(Kind.Dynamo)==0)return "需要涡轮电站";
            if(k.Infantry())return Count(Kind.Barracks)==0?"需要前沿兵营":null;
            if(k.Info().speed>0 && k!=Kind.Mule && Count(Kind.Foundry)==0)return "需要战车厂";
            if(k==Kind.Volley && Count(Kind.Relay)==0)return "需要脉冲雷达";
            if(k==Kind.Mule && Count(Kind.Smelter)==0)return "需要熔炼厂";
            return null;
        }
        public string Invalid(Kind k, Vector2 p) {
            float r=k.Info().radius;
            if(Mathf.Abs(p.x)>Grid.X-r || Mathf.Abs(p.y)>Grid.Z-r || Grid.Rock(p,r+.65f) || grid.Occupied(p,r-.26f) || p.magnitude<r+4)return "地形阻挡";
            foreach(var v in Fields)if(Vector2.Distance(p,v)<r+3.3f)return "保留矿区通道";
            bool linked=false;
            foreach(var u in units) {
                if(u.side==0 && u.building && !u.constructing && Vector2.Distance(u.pos,p)<u.spec.radius+13)linked=true;
                if(Grid.Near(u.pos,p,r+u.spec.radius+.59f))return "位置被占用";
            }
            if(!linked)return "请靠近己方建筑";
            if(k==Kind.Foundry && p.y< -26)return "请给出厂车辆留出空间";
            return Need(k);
        }
        public bool Place(Kind k,Vector2 p){
            if(phase!=Phase.Running||k==Kind.Bastion||k.Info().speed>0)return false;
            string reason=Invalid(k,p);
            if(reason!=null){Note(reason);return false;}
            if(funds[0]<k.Info().price){Note("资金不足，等待矿车回厂");return false;}
            funds[0]-=k.Info().price;
            Spawn(k,0,p,true); Refresh();
            fx?.Invoke(ActionFx.Build,p,k);Note(k.Info().name+"开工");return true;
        }
        public void Order(Kind k){
            if(phase!=Phase.Running||k.Info().speed==0)return;
            if(Need(k)!=null){Note(Need(k));return;}
            if(queue.Count>=10){Note("生产队列已满");return;}
            if(funds[0]<k.Info().price){Note("资金不足，等待矿车回厂");return;}
            funds[0]-=k.Info().price;queue.Enqueue(k);Note(k.Info().name+"已排产");
        }
        public void Cancel(){
            if(queue.Count==0)return;
            var k=queue.Dequeue();funds[0]+=k.Info().price;progress=0;Note("已取消生产，返还 "+k.Info().price);
        }
        public void Salvage(Troop u){
            if(u==null||!u.alive||!u.building||u.side!=0||u.kind==Kind.Bastion)return;
            int refund=(int)(u.spec.price*(u.constructing?.9f:.55f)*Mathf.Min(1f,u.constructing?1f:(float)u.hp/u.spec.hp));
            u.hp=0;funds[0]+=refund;Refresh();Note("已回收建筑   +"+refund);
        }
        void Reveal(){
            foreach(var u in units)u.visible=u.side==0||See(u.pos);
        }
        public void Tick(float dt){
            if(phase!=Phase.Running)return;
            time+=dt;economy-=dt;visibility-=dt;
            if(visibility<=0){Reveal();visibility=.12f;}
            int allies=0,foes=0;
            for(int i=units.Count-1;i>=0;i--){
                var u=units[i];if(!u.alive){units.RemoveAt(i);continue;}
                if(u.constructing) {
                    float d=dt/u.spec.seconds*(Low(u.side)&&u.kind!=Kind.Dynamo?.4f:1);
                    u.ready+=d;
                    u.hp=Math.Min(u.spec.hp,u.hp+Mathf.RoundToInt(u.spec.hp*.8f*u.ready)-Mathf.RoundToInt(u.spec.hp*.8f*(u.ready-d)));
                    if(u.ready>=1){
                        u.constructing=false;Refresh();
                        if(u.kind==Kind.Smelter)Deploy(Kind.Mule,u);
                        fx?.Invoke(ActionFx.Build,u.pos,u.kind); Note(u.spec.name+"就绪");
                    }
                    continue;
                }
                if(u.weapon && !u.building && u.pos.sqrMagnitude<=36){
                    if(u.side==0)allies++;else foes++;
                }
                u.cooldown-=dt;u.reroute-=dt;u.hit=Mathf.Max(0,u.hit-dt);
                if(u.kind==Kind.Mule) Harvest(u,dt);
                else if(u.weapon) Combat(u,dt);
            }
            if(allies>0 && foes==0)control=Mathf.Min(1,control+dt*.2f);
            if(foes>0 && allies==0)control=Mathf.Max(-1,control-dt*.2f);
            if(Mathf.Abs(control)>=1 && owner!=(control>0?0:1)){
                owner=control>0?0:1;
                fx?.Invoke(ActionFx.Capture,Vector2.zero,Kind.Relay);
                Note(owner==0?"中继塔已占领   每秒 +15":"中继塔已被敌军占领");
            }
            if(economy<=0){
                economy+=1;
                for(int s=0;s<2;s++)funds[s]+=3+(owner==s?15:0);
                foreach(var u in units)if(u.repair && u.alive && funds[0]>=10){
                    funds[0]-=10;u.hp=Math.Min(u.hp+28,u.spec.hp);u.repair=u.hp<u.spec.hp;
                }
            }
            if(queue.Count>0){
                var k=queue.Peek();
                var producer=k.Infantry()?Kind.Barracks:k==Kind.Mule?Kind.Smelter:Kind.Foundry;
                var site=Closest(Vector2.zero,0,producer);
                if(site!=null && Need(k)==null){
                    progress+=dt*(Low()?.3f:1)*(1+.26f*Mathf.Clamp(Count(producer)-1,0,3))/k.Info().seconds;
                    if(progress>=1){Deploy(queue.Dequeue(),site);progress=0;Note(k.Info().name+(k.Infantry()?"已就绪":"已出厂"));}
                }
            }
            Enemy(dt);Separate(dt);Projectiles(dt);
            if(!headquarters[0].alive)phase=Phase.Defeat;
            else if(!headquarters[1].alive)phase=Phase.Victory;
        }
        void Deploy(Kind k,Troop site){
            Vector2 p=grid.Spawn(site.pos+Vector2.down*(site.spec.radius+(k.Infantry()?1.13f:1.75f)));
            if(site.side==0 && p.y<-26 && !grid.Free(p+Vector2.right*2))
                p=grid.Spawn(site.pos+Vector2.right*(site.spec.radius+1.85f));
            var t=Spawn(k,site.side,p);t.heading=t.aim=180;
            if(k!=Kind.Mule)t.Go(site.side==0?(rally??(p+new Vector2(5,-3))):new Vector2(17,9),true);
            if(site.side==0 || t.visible)fx?.Invoke(ActionFx.Build,p,k);
        }
        void Enemy(float dt){
            cpu-=dt;waveTime-=dt;
            if(cpu<=0){
                cpu=15;
                var factory=Closest(Vector2.zero,1,Kind.Foundry);
                var mine=Closest(Vector2.zero,1,Kind.Smelter);
                if(mine!=null && Count(Kind.Mule,1)==0 && funds[1]>=430){Deploy(Kind.Mule,mine);funds[1]-=430;}
                Kind k=(waves>=1&&aiOrders%5==4)?Kind.Volley:(aiOrders%3==0?Kind.Kite:Kind.Lancer);
                var post=Closest(Vector2.zero,1,Kind.Barracks);
                if(post!=null && (factory==null || aiOrders%6==5)){
                    factory=post;k=waves==0?Kind.Rifle:Kind.Grenadier;
                }
                if(factory!=null && !Low(1) && funds[1]>=k.Info().price){
                    funds[1]-=k.Info().price;Deploy(k,factory);aiOrders++;cpu=waves>=2?10:13;
                }
            }
            if(waveTime>0)return;
            waveTime=Mathf.Max(43,71-5*waves);waves++;
            int sent=0;
            foreach(var u in units){
                if(u.side==0 || !u.weapon || u.building || u.pos.x<8)continue;
                u.Go(headquarters[0].pos+new Vector2(1.8f*(sent%3-1),0),true);
                if(++sent>=2+waves)break;
            }
            if(sent>0){Note("警报   敌军装甲纵队正在逼近",5);fx?.Invoke(ActionFx.Alert,Vector2.zero,Kind.Bastion);}
        }
        void Harvest(Troop u,float dt){
            if(u.directed){Move(u,u.goal,dt);return;}
            var home=Closest(u.pos,u.side,Kind.Smelter);
            if(home==null){u.motion=0;return;}
            if(u.ore>=340){
                var dock=home.pos;
                if(Vector2.Distance(u.pos,dock)<home.spec.radius+2.98f){
                    funds[u.side]+=u.ore;u.ore=0;u.load=0;u.reroute=0;
                    if(u.side==0){earned+=340;fx?.Invoke(ActionFx.Income,u.pos,u.kind);}
                }else Move(u,dock,dt);
                return;
            }
            Vector2 p=Fields[0];float best=float.MaxValue;
            foreach(Vector2 v in Fields){
                float rank=Vector2.Distance(v,home.pos)+Vector2.Distance(u.pos,v)*.55f;
                if(rank<best){best=rank;p=v;}
            }
            if(Vector2.Distance(u.pos,p)<3.11f){
                u.motion=0;u.load+=dt/6.25f;u.ore=Mathf.Min(340,(int)(340*u.load));
                u.reroute=0;
            }else Move(u,p,dt);
        }
        static float Yaw(Vector2 v)=>Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg;
        void Combat(Troop u,float dt){
            u.motion=0;
            if(u.building && Low(u.side))return;
            if(u.target!=null && (!u.target.alive || (u.side==0 && !u.target.visible))){
                u.target=null;u.reroute=0;
            }
            var t=u.target;
            if(t==null && (!u.directed || u.advance))t=Closest(u.pos,1-u.side,null,u.spec.reach);
            bool inRange=t!=null && Vector2.Distance(u.pos,t.pos)<=u.spec.reach+t.spec.radius;
            if(!u.building && !inRange && u.directed)Move(u,t==null?u.goal:t.pos,dt);
            float desired=t!=null?Yaw(t.pos-u.pos):u.heading;
            u.aim=Mathf.MoveTowardsAngle(u.aim,desired,dt*(u.kind==Kind.Kite?246:138));
            if(!inRange || u.cooldown>0 || Mathf.Abs(Mathf.DeltaAngle(u.aim,desired))>10)return;
            u.cooldown=u.spec.cooldown;
            Vector2 start=u.pos+(t.pos-u.pos).normalized*(u.kind==Kind.Lancer?3.28f:u.kind==Kind.Sentry?2.63f:1.28f);
            shots.Add(new Shot{start=start,end=t.pos,source=u,victim=t,duration=Mathf.Max(.115f,Vector2.Distance(start,t.pos)/(u.kind==Kind.Volley?23:45))});
            if(u.visible||t.visible)fx?.Invoke(ActionFx.Shot,start,u.kind);
        }
        void Projectiles(float dt){
            for(int j=shots.Count-1;j>=0;j--){
                var s=shots[j];
                s.t+=dt/s.duration;
                s.end=Vector2.Lerp(s.end,s.victim.pos,.33f);
                if(s.t<1)continue;
                shots.RemoveAt(j);
                if(s.victim.visible||s.source.visible)fx?.Invoke(ActionFx.Impact,s.end,s.source.kind);
                foreach(var v in units){
                    if(v.side==s.source.side||!v.alive)continue;
                    if(v!=s.victim && (s.source.kind!=Kind.Volley || Vector2.Distance(s.end,v.pos)>3.95f))continue;
                    int d=s.source.spec.damage;
                    if(s.source.kind==Kind.Rifle && !v.kind.Infantry())d/=3;
                    if(s.source.kind==Kind.Grenadier)d=v.kind.Infantry()?d/2:d*3/2;
                    if(v!=s.victim)d/=2;
                    if(v.building && s.source.kind==Kind.Volley)d+=d/2;
                    v.hp-=d;v.hit=.13f;
                    if(!v.alive){
                        if(v.side==1){kills++;s.source.kills++;}
                        if(v.visible)fx?.Invoke(ActionFx.Destroy,v.pos,v.kind);
                        if(v.building)Refresh();
                    }
                }
            }
        }
        void Move(Troop u,Vector2 p,float dt){
            if(u.reroute<=0){
                grid.Route(u,p);u.reroute=u.target!=null?.65f:1.66f;
            }
            while(u.path.Count>0 && Vector2.Distance(u.pos,u.path[^1])<.42f)u.path.RemoveAt(u.path.Count-1);
            if(u.path.Count==0){
                if(u.target==null)u.Stop();u.motion=0;return;
            }
            Vector2 v=u.path[^1]-u.pos;
            float yaw=Yaw(v);
            u.heading=Mathf.MoveTowardsAngle(u.heading,yaw,dt*169);
            float pace=Mathf.Clamp01(1.19f-Mathf.Abs(Mathf.DeltaAngle(yaw,u.heading))/95);
            var dest=Vector2.MoveTowards(u.pos,u.path[^1],u.spec.speed*dt*pace);
            if(!grid.Free(dest)&&grid.Free(u.pos)){u.reroute=0;u.motion=0;return;}
            u.travel+=Vector2.Distance(u.pos,dest);u.pos=dest;u.motion=pace;
        }
        void Separate(float dt){
            for(int i=0;i<units.Count;i++){
                var a=units[i];if(a.building)continue;
                for(int j=0;j<i;j++){
                    var b=units[j];if(b.building)continue;
                    var v=a.pos-b.pos;float r=(a.spec.radius+b.spec.radius)*1.02f;
                    if(v.sqrMagnitude>=r*r)continue;
                    Vector2 kick=v.sqrMagnitude<.0001f?new Vector2(.12f,.085f):v.normalized*(r-v.magnitude)*Mathf.Min(.48f,dt*5);
                    if(grid.Free(a.pos+kick))a.pos+=kick;
                    if(grid.Free(b.pos-kick))b.pos-=kick;
                }
            }
        }
    }
}
