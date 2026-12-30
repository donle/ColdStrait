using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        void Objectives(float dt){
            foreach(var point in points){
                int present=0;
                foreach(var u in units)if(u.weapon&&!u.building&&!u.kind.Vessel()&&u.alive&&(u.pos-point.pos).sqrMagnitude<=36){
                    present|=1<<u.side;
                    if(present==3)break;
                }
                int previous=point.owner;point.Step(present,dt);
                if(previous!=point.owner){
                    fx?.Invoke(ActionFx.Capture,point.pos,Kind.Relay);
                    Note(point.owner==player?(plan.Capture?"控制中继塔   +1 分 / 秒":"中继塔已占领   每秒 +15"):"中继塔已被敌军占领");
                }
                if(plan.Capture&&point.owner>=0&&!point.contested)score[point.owner]+=dt;
                if(plan.mode==Operation.Signal)
                    transmission=point.owner==0&&present==1?transmission+dt:0;
            }
        }
        void Resolve(){
            if(!headquarters[0].alive||!headquarters[1].alive){
                int winner=headquarters[0].alive?0:headquarters[1].alive?1:-1;
                Finish(winner,EndReason.Command);
            }else if(plan.Defence&&Remaining<=0)Finish(0,EndReason.Evacuated);
            else if(plan.mode==Operation.Signal&&transmission>=20)Finish(0,EndReason.Signal);
            else if(plan.Oil&&(score[0]>=plan.Target||score[1]>=plan.Target)){
                // Pay both sides for the same sweep before testing the quota.
                if(score[0]!=score[1])Finish(score[0]>score[1]?0:1,EndReason.Petroleum);
            }
            else if(plan.Capture&&(score[0]>=plan.Target||score[1]>=plan.Target)){
                // A tie plays on until one side has a clear lead.
                if(Mathf.Abs(score[0]-score[1])>.001f)Finish(score[0]>score[1]?0:1,EndReason.Score);
            }
            else if(plan.Deadline>0&&Remaining<=0)Finish(1,EndReason.Deadline);
        }
        public void Finish(int winner,EndReason reason){
            if(phase!=Phase.Running)return;
            phase=winner==player?Phase.Victory:Phase.Defeat;result=reason;
        }
        public string Report{
            get {
                bool won=phase==Phase.Victory;
                if(result==EndReason.Surrender)return won?"对方已撤离战区。":"你已撤出战区。";
                if(won&&plan.Story)return plan.Dispatch;
                if(result==EndReason.Deadline)return plan.mode==Operation.Signal?"信号窗口已关闭，白鸥号无法靠岸。":"航道已冻结，船队未能突破封锁。";
                if(result==EndReason.Evacuated)return "援军已抵达，海峡防线依然完整。";
                if(result==EndReason.Petroleum)return $"我方交付 {(int)score[player]} 批，对手交付 {(int)score[Opponent]} 批。"+(won?"已取得油田控制权。":"对手赢得了油田争夺。");
                if(result==EndReason.Score)return won?"已掌握海峡通信网。":"敌方抢先控制了通信网。";
                return won?"敌方指挥部已被摧毁。":"我方指挥部失守，前线部队已撤离。";
            }
        }
        static float Yaw(Vector2 v)=>Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg;
        // Retain the simulation's stable unit order (important for replays)
        // but skip allies, unseen targets and repeated spec lookups inside
        // every weapon search. Positions still follow movement within this tick.
        struct Contact {
            public Troop unit;
            public float radius;
        }
        readonly Contact[][] contacts={new Contact[UnitLimit+BuildingLimit],new Contact[UnitLimit+BuildingLimit]};
        readonly int[] spottedCount=new int[2];
        bool scanning;
        void Register(Troop u){
            int side=u.side;
            if(spottedCount[side]==contacts[side].Length)System.Array.Resize(ref contacts[side],contacts[side].Length*2);
            contacts[side][spottedCount[side]++]=new Contact{unit=u,radius=u.spec.radius};
        }
        void PrepareTargets(){
            if(!layout.Large)return;
            scanning=true;
            for(int i=0;i<2;i++)System.Array.Clear(contacts[i],0,spottedCount[i]);
            spottedCount[0]=spottedCount[1]=0;
            foreach(var v in units)if(v.spotted&&v.alive)Register(v);
        }
        static bool CanEngage(Troop u,Troop enemy)=>
            u.kind!=Kind.Torpedo&&u.kind!=Kind.Battery||enemy.kind.Marine();
        bool LineOfFire(Troop u,Vector2 p){
            if(u.kind==Kind.Monitor||u.kind==Kind.Volley)return true;
            if(u.kind!=Kind.Torpedo)return grid.Direct(u.pos,p);
            int steps=Mathf.CeilToInt((p-u.pos).magnitude*1.4f);
            for(int i=1;i<steps;i++)if(!Sea.Water(Vector2.LerpUnclamped(u.pos,p,(float)i/steps)))return false;
            return true;
        }
        Troop Target(Troop u){
            if(!layout.Large)return Closest(u.pos,1-u.side,null,u.spec.reach,true);
            Troop best=null;
            float reach=u.spec.reach,x=u.pos.x,z=u.pos.y;
            int side=1-u.side,count=spottedCount[side];
            var targets=contacts[side];
            bool indirect=u.kind==Kind.Volley||u.kind==Kind.Monitor;
            for(int i=0;i<count;i++){
                ref var contact=ref targets[i];
                var p=contact.unit.pos;
                float r=reach+contact.radius,dx=p.x-x,dz=p.y-z;
                float d=dx*dx+dz*dz;
                if(d>=r*r||!CanEngage(u,contact.unit))continue;
                float distance=Mathf.Sqrt(d)-contact.radius;
                if(indirect?distance>=reach:!LineOfFire(u,p))continue;
                reach=distance;best=contact.unit;
            }
            return best;
        }
        void Combat(Troop u,float dt){
            u.motion=0;u.engaged=false;
            if(u.building && Low(u.side))return;
            if(u.parkTime>0&&!u.directed&&!u.holding){
                u.parkTime=Mathf.Max(0,u.parkTime-dt);
                u.heading=Mathf.MoveTowardsAngle(u.heading,u.parkYaw,dt*146);
                // A passing column may nudge a parked hull. Recover the assigned
                // patch gently while the rank is forming, without issuing orders.
                var gap=u.parkPoint-u.pos;
                if(u.giveWay>0)u.giveWay-=dt;
                else if(gap.sqrMagnitude>.04f&&gap.sqrMagnitude<100&&grid.Clear(u.pos,u.parkPoint))
                    u.pos=Vector2.MoveTowards(u.pos,u.parkPoint,dt*1.1f);
            }
            if(u.target!=null && (!u.target.alive || !u.target.spotted)){
                u.target=null;u.reroute=0;
                if(u.waypoints.Count>0||u.patrol!=null)u.Arrive();
            }
            var t=u.target;
            if(t==null && (!u.directed || u.advance))t=Target(u);
            bool inRange=t!=null&&Vector2.Distance(u.pos,t.pos)<=u.spec.reach+t.spec.radius&&
                (u.target==null||LineOfFire(u,t.pos));
            u.engaged=inRange;
            if(!u.building&&!inRange&&u.directed){
                if(u.kind.Vessel())Sail(u,t==null?u.goal:t.pos,dt);
                else if(t!=null&&t.kind.Marine()){
                    // Do not chase a departing vessel into a permanent water tile.
                    var beach=Sea.Beach(t.pos,grid.Shore(u.pos),true);
                    if((beach.land-u.pos).sqrMagnitude<4){u.target=null;u.Arrive();}
                    else Move(u,beach.land,dt);
                }else Move(u,t==null?u.goal:t.pos,dt);
            }
            float desired=t!=null?Yaw(t.pos-u.pos):u.heading;
            u.aim=Mathf.MoveTowardsAngle(u.aim,desired,dt*(u.kind==Kind.Kite?246:138));
            if(!inRange || u.cooldown>0 || Mathf.Abs(Mathf.DeltaAngle(u.aim,desired))>10)return;
            u.cooldown=u.spec.cooldown;u.bursts++;
            Vector2 start=u.pos+(t.pos-u.pos).normalized*(u.kind==Kind.Lancer?3.28f:u.kind==Kind.Sentry?2.63f:1.28f);
            shots.Add(new Shot{start=start,end=t.pos,source=u,victim=t,duration=Mathf.Max(.115f,Vector2.Distance(start,t.pos)/(u.kind==Kind.Torpedo?16:u.kind==Kind.Monitor?25:u.kind==Kind.Volley?23:45))});
            if(u.visible||t.visible)fx?.Invoke(ActionFx.Shot,start,u.kind);
        }
        // Locally observed damage only. An alarm must never reveal who fired
        // from beyond the player's current line of sight.
        Troop victim;
        float lastRaid=-100;
        public Troop Distress=>time-lastRaid<7?victim:null;
        void HitReport(Troop unit){
            if(unit.side!=player||(!unit.building&&unit.kind!=Kind.Mule))return;
            // Keep the command post in focus when splash damage hits a whole base.
            if(unit.kind!=Kind.Bastion&&victim?.kind==Kind.Bastion&&time-lastRaid<2.5f)return;
            if(time-lastRaid>=7)fx?.Invoke(ActionFx.Alert,unit.pos,unit.kind);
            victim=unit;lastRaid=time;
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
                    if(v!=s.victim&&(s.source.kind!=Kind.Volley&&s.source.kind!=Kind.Monitor||
                        Vector2.Distance(s.end,v.pos)>(s.source.kind==Kind.Monitor?3.5f:3.95f)))continue;
                    int d=s.source.spec.damage;
                    if(s.source.kind==Kind.Rifle && !v.kind.Infantry())d/=3;
                    if(s.source.kind==Kind.Grenadier)d=v.kind.Infantry()?d/2:d*3/2;
                    if(s.source.kind==Kind.Monitor&&v.building)d=d*13/10;
                    if(s.source.kind==Kind.Cutter&&v.kind==Kind.Torpedo)d=d*3/2;
                    if(s.source.kind==Kind.Cutter&&v.building)d=d*2/3;
                    if(v!=s.victim)d/=2;
                    if(v.building && s.source.kind==Kind.Volley)d+=d/2;
                    if(v.kind.Infantry()&&grid.Material(v.pos)==Surface.Marsh&&s.source.kind!=Kind.Volley)d=Mathf.Max(1,d*4/5);
                    v.hp-=d;v.hit=.13f;HitReport(v);
                    if(!v.alive){
                        s.source.kills++;if(v.side!=player)kills++;else losses++;
                        if(v.visible&&fx!=null){
                            if(v.kind.Vessel())onSinking?.Invoke(v);
                            fx(ActionFx.Destroy,v.pos,v.kind);
                        }
                        if(v.kind==Kind.Ferry)LoseCargo(v);
                        if(v.building)RefreshSite(v.kind);
                    }
                }
            }
        }
        void Move(Troop u,Vector2 p,float dt){
            u.checkIn-=dt;u.bypass-=dt;u.detour-=dt;
            if(u.detour<=0)u.obstruction=null;
            bool transit=false;
            if(layout.FreeStart&&u.waypoints.Count>0&&u.march!=null&&u.target==null){
                var leg=u.march;
                transit=GateLane(u,ref p);
                if(u.march!=leg)return;
            }
            if(!transit&&u.waypoints.Count>0&&u.march?.pass is Vector2 through&&u.target==null){
                u.goal=p=through;
                int id=grid.Crossing(through);
                var heading=layout.FreeStart&&id!=0?layout.Axis(id):Vector2.right;
                float offset=Vector2.Dot(u.pos-through,heading);
                float across=Vector2.Dot(u.pos-through,Right(heading));
                if(Mathf.Abs(offset)<2.49f&&Mathf.Abs(across)<12&&
                   (layout.FreeStart?id!=0&&grid.Crossing(u.pos)==id:
                     grid.Material(u.pos)==Surface.Bridge||grid.Material(u.pos)==Surface.Ford)){
                    u.Arrive();return;
                }
                if(Mathf.Abs(offset)>6.1f&&Mathf.Abs(offset)<19f&&Mathf.Abs(across)<13&&
                    !grid.Clear(u.pos,through)){
                    var entry=through+heading*Mathf.Sign(offset)*6.45f;
                    if((u.pos-entry).sqrMagnitude>4&&grid.Clear(entry,through))p=entry;
                }
            }
            float remaining=(u.pos-p).sqrMagnitude;
            if(u.directed&&u.target==null&&u.march!=null){
                u.delayed+=dt;
                float d=Mathf.Sqrt(remaining);
                if(d<u.bestDistance-.9f){
                    u.delayed=0;u.bestDistance=d;
                }
                if(u.delayed>=4.3f&&u.shifts<2&&Arriving(u)){
                    // If the assigned pocket is behind settled ranks, relocate
                    // along the outside of that block, on our own approach.
                    if(Settle(u)){
                        u.shifts++;u.march.released=true;u.bestDistance=float.MaxValue;
                        p=u.goal;remaining=(u.pos-p).sqrMagnitude;
                        u.reroute=u.bypass=0;u.path.Clear();
                    }
                    else if(d<5||(u.pos-u.march.anchor).sqrMagnitude<(layout.Large?23*23:11*11)){
                        u.goal=u.pos;u.Arrive();u.motion=0;return;
                    }
                    u.delayed=0;
                }
                if(u.delayed>2.75f&&u.bypass<=0){
                    u.bypass=layout.Large?5.9f:2.7f;u.march.released=true;u.reroute=0;
                }
                if(u.delayed>=6&&u.shifts>=1&&Arriving(u)){u.goal=u.pos;u.Arrive();u.motion=0;return;}
            }
            if(u.checkIn<=0){
                bool firstCheck=u.waiting==0;
                u.waiting=firstCheck||(u.lastPosition-u.pos).sqrMagnitude>1.06f?1:u.waiting+1;
                // A single command can mobilise 143 units. Stagger only their
                // first progress sample so blocked ranks do not all retry
                // a long trip on the very same tick. Independent of frame rate.
                u.lastPosition=u.pos;
                u.checkIn=layout.FreeStart&&firstCheck?.89f+((u.id*7)%17)*Step:.96f;
                if(u.waiting>1){
                    // A full rank can enclose the last few metres of a
                    // reserved berth. Once at least one alternative has also
                    // failed, settle next to the rank on dry ground.
                    if(layout.Large&&u.waiting>=5&&u.shifts>0&&u.march!=null&&u.target==null&&
                       u.waypoints.Count==0&&u.patrol==null&&remaining<81&&grid.Parking(u.pos)>=8&&
                       grid.Parking(u.pos)==grid.Parking(u.march.anchor)&&Arriving(u)){
                        u.goal=u.pos;u.Arrive();return;
                    }
                    if(u.directed&&u.target==null&&p==u.goal&&remaining<(u.waiting>=8?25:u.waiting>=4?6.25f:1.3f)){
                        u.Arrive();u.motion=0;return;
                    }
                    // Turning the same way every second can pin a tank
                    // against a bend between two parked vehicles. Prefer
                    // backing out and approaching from the other side.
                    if(layout.FreeStart&&u.directed&&u.target==null&&u.path.Count>0&&
                       u.waiting>=6&&(u.obstruction==null||u.waiting%9==0))
                        u.obstruction=u.pos+(u.path[^1]-u.pos).normalized*2.6f;
                    u.bypass=2.25f;u.reroute=0;
                }
            }
            // A turn away from the destination can be necessary to
            // escape a pocket. Keep the unconstrained path for long enough
            // to get past the loading bays before adopting a gate again.
            if(layout.FreeStart&&u.directed&&u.target==null&&u.detour<=0&&
               (u.waiting>=3||u.march!=null&&u.delayed>5.7f)){
                u.detour=13.5f;u.reroute=0;u.bypass=5.8f;
                if(u.march!=null)u.march.released=true;
            }
            float cruise=1;
            var waypoint=p;
            bool hauling=u.kind==Kind.Mule&&!u.directed&&remaining<15*15;
            // A distant focus-fire order uses the same column and crossing
            // choices as an attack move. Switch to pursuit at engagement range
            // or if a moving target has left the original objective.
            bool column=u.target==null||layout.Large&&u.march!=null&&
                remaining>22*22&&(u.target.pos-u.march.anchor).sqrMagnitude<16*16;
            bool convoy=!transit&&column&&u.march?.route!=null&&u.bypass<=0&&
                u.march.route.Guide(u,time,out waypoint,out cruise);
            if(!convoy)waypoint=p;
            if(transit||convoy&&grid.Clear(u.pos,waypoint)){
                u.path.Clear();u.reroute=0;
            }else{
                if(convoy&&u.reroute<=0&&u.path.Count>0&&grid.Clear(u.pos,u.path[^1]))
                    u.reroute=.34f;
                if(u.reroute<=0||u.path.Count==0||!convoy&&(p-u.waypoint).sqrMagnitude>3){
                    u.waypoint=waypoint;
                    bool haulRoute=layout.FreeStart&&u.kind==Kind.Mule;
                    grid.Route(u,waypoint,haulRoute||(u.bypass>0||u.detour>0)&&!hauling?units:null,column);
                    u.reroute=convoy?.62f:u.target!=null?(layout.Large&&u.target.building?3.6f:.72f):u.bypass>0?layout.Large?5.5f:2.5f:12;
                }
                while(u.path.Count>0&&(u.pos-u.path[^1]).sqrMagnitude<(u.path.Count==1?.105f:.43f)){
                    if(u.path.Count>1&&!grid.Clear(u.pos,u.path[^2])&&(u.pos-u.path[^1]).sqrMagnitude>.018f)break;
                    u.path.RemoveAt(u.path.Count-1);
                }
                if(u.path.Count==0){
                    if(!convoy&&u.target==null&&u.directed&&p==u.goal)u.Arrive();
                    u.motion=0;u.reroute=0;return;
                }
                waypoint=u.path[^1];
            }
            Vector2 v=waypoint-u.pos;
            float dist=v.magnitude;
            if(dist<.005f){u.reroute=0;u.motion=0;return;}
            Vector2 direction=v/dist;
            if(u.kind==Kind.Mule)ClearHaulPath(u,direction,dist);
            if(!(layout.FreeStart&&u.kind==Kind.Mule)&&!hauling&&dist>1.05f&&remaining>3.24f&&(u.bypass<=0||u.delayed>4))
            {
                var avoid=Yield(u,direction,ref cruise);
                if(!transit)direction=avoid;
            }
            float yaw=Yaw(direction);
            u.heading=Mathf.MoveTowardsAngle(u.heading,yaw,dt*(u.kind.Infantry()?308:169));
            float pace=Mathf.Clamp01(1.19f-Mathf.Abs(Mathf.DeltaAngle(yaw,u.heading))/95)*cruise;
            float speed=grid.Speed(u.pos,u.kind.Infantry())*u.spec.speed;
            float step=Mathf.Min(dist,speed*dt*pace);
            var dest=u.pos+direction*step;
            if(!grid.Clear(u.pos,dest)){
                dest=u.pos+v*(step/dist);
                if(!grid.Clear(u.pos,dest)&&grid.Free(u.pos)){u.reroute=0;u.motion=0;return;}
            }
            u.travel+=Vector2.Distance(u.pos,dest);u.pos=dest;u.motion=pace;
        }

        const int TrafficSize=9,TrafficCols=Grid.X*2/TrafficSize+3,TrafficRows=Grid.Z*2/TrafficSize+3;
        readonly int[] roadHeads=new int[TrafficCols*TrafficRows];
        int[] roadNext=new int[UnitLimit*2];
        static int Tile(Vector2 p)=>(int)(p.x+Grid.X)/TrafficSize+1+((int)(p.y+Grid.Z)/TrafficSize+1)*TrafficCols;
        // A queued mark on a crossing means "go through". Two friendly
        // columns can approach from opposite banks in the same tick. Read
        // both approaches before moving either, with separate bits per side
        // so an enemy manoeuvre in fog never influences this decision.
        int incoming,outgoing;
        void RegisterGate(Troop u){
            if(u.waypoints.Count==0||u.march?.pass is not Vector2 through||u.target!=null)return;
            if((through-u.pos).sqrMagnitude>52*52)return;
            var leg=u.march;
            if(leg.transit==0){
                int id=grid.Crossing(through);
                if(id==0)return;
                var gate=layout.terrain.gates[id];
                int from=grid.Shore(u.pos),to=grid.Shore(u.waypoints.Peek().point);
                if(from==0||to==0||from==to)return;
                int start=grid.Shore(gate.centre-gate.axis*11);
                int end=grid.Shore(gate.centre+gate.axis*11);
                if(from==start&&to==end)leg.transit=id;
                else if(from==end&&to==start)leg.transit=-id;
                else return;
            }
            int bit=1<<(Mathf.Abs(leg.transit)+10*u.side);
            if(leg.transit>0)incoming|=bit;
            else outgoing|=bit;
        }
        // Join the right half on approach and keep it through the exit.
        // Taking the next turn at mid-span cuts straight across the other
        // file. A one-way move keeps the original full-width formation.
        bool GateLane(Troop u,ref Vector2 aim){
            var leg=u.march;
            int id=Mathf.Abs(leg.transit);
            if(id==0)return false;
            if((incoming&outgoing&(1<<(id+10*u.side)))==0){
                // The last vehicles sometimes reach the side of a curved
                // inlet after oncoming traffic is already gone. Give the full
                // approach back if they need to retreat around the abutment.
                if(!leg.crossed&&u.waiting>=3)leg.keepRight=false;
                if(!leg.keepRight)return false;
            }
            var gate=layout.terrain.gates[id];
            var delta=u.pos-gate.centre;
            if(delta.sqrMagnitude>32*32)return false;
            var heading=leg.transit>0?gate.axis:-gate.axis;
            var right=Right(heading);
            float along=Vector2.Dot(delta,heading);
            float across=Vector2.Dot(delta,right);
            float half=gate.Ford?6.1f:gate.width*.5f;
            if(Mathf.Abs(along)<2.49f&&grid.Crossing(u.pos)==id)leg.crossed=true;
            if(along>9.4f&&leg.crossed&&Mathf.Abs(across)<half+3){u.Arrive();return true;}
            if(along>9.4f||!leg.crossed&&along>2.49f||Mathf.Abs(across)>half+14)return false;
            bool foot=u.kind.Infantry();
            float min=foot?.76f:1.96f,max=half-(foot?1.16f:2.19f);
            float lane=Mathf.Clamp(across,min,max);
            if(along< -8)lane=Mathf.Clamp(min+(leg.file+8)*(max-min)/16,min,max);
            var axis=gate.centre+right*lane;
            var exit=axis+heading*12.5f;
            float ahead=u.waiting>=2||u.delayed>1.2f?2.3f:6.2f;
            var waypoint=along< -11.8f?axis-heading*9.8f:axis+heading*Mathf.Min(12.5f,along+ahead);
            if(!grid.Clear(u.pos,waypoint)||!grid.Free(exit))return false;
            leg.keepRight=true;
            u.goal=exit;aim=waypoint;
            return true;
        }
        void Traffic(){
            incoming=outgoing=0;
            GatherHulls(true);
        }
        int GatherHulls(bool index){
            int bodyCount=0;
            if(index)System.Array.Clear(roadHeads,0,roadHeads.Length);
            foreach(var u in units)if(!u.building&&!u.kind.Vessel()&&u.alive){
                int i=bodyCount++;
                if(i==bodies.Length){System.Array.Resize(ref bodies,i*2);System.Array.Resize(ref roadNext,i*2);}
                bodies[i].Set(u,layout.FreeStart&&!index);
                if(!index)continue;
                if(layout.FreeStart&&u.directed)RegisterGate(u);
                int tile=Tile(u.pos);
                roadNext[i]=roadHeads[tile];roadHeads[tile]=i+1;
            }
            return bodyCount;
        }
        Vector2 Yield(Troop u,Vector2 direction,ref float pace){
            int center=Tile(u.pos);
            Vector2 right=Right(direction);
            float steer=0,nearest=9;
            bool foot=u.kind.Infantry();
            float half=foot?.5f:u.kind==Kind.Kite?1.07f:1.52f;
            for(int row=center-TrafficCols;row<=center+TrafficCols;row+=TrafficCols)
                for(int col=row-1;col<=row+1;col++)
                    for(int i=roadHeads[col]-1;i>=0;i=roadNext[i]-1){
                        ref var b=ref bodies[i];
                        if(b.troop==u)continue;
                        var delta=b.troop.pos-u.pos;
                        if(delta.sqrMagnitude>64||layout.FreeStart&&u.Joining(b.troop))continue;
                        float ahead=Vector2.Dot(delta,direction);
                        if(ahead<=.08f||ahead>nearest)continue;
                        float across=Vector2.Dot(delta,right);
                        float along=Vector2.Dot(b.front,direction);
                        float width=half+.35f+Mathf.Abs(along)*b.width+Mathf.Abs(Vector2.Dot(b.front,right))*b.length;
                        if(Mathf.Abs(across)>=width)continue;
                        float safe=(foot?.55f:2.15f)+b.length+.65f;
                        bool moving=b.troop.directed||b.troop.motion>.1f;
                        if(moving&&along<-.58f&&b.troop.side==u.side&&u.march?.route!=b.troop.march?.route){
                            u.march?.route?.Oncoming(time);
                            b.troop.march?.route?.Oncoming(time);
                        }
                        if(moving&&along>.76f&&u.waiting<2){
                            if(ahead<safe&&Mathf.Abs(across)<width*.83f)
                                pace=Mathf.Min(pace,Mathf.Lerp(.32f,1f,Mathf.InverseLerp(safe*.6f,safe+.2f,ahead)));
                            continue;
                        }
                        if(ahead>safe+2.7f)continue;
                        nearest=ahead;
                        float sign=moving&&along<-.55f&&Mathf.Abs(across)<width*.63f?1:across>.03f?-1:1;
                        float weight=(1-Mathf.Abs(across)/width)*Mathf.Clamp01((safe+2.7f-ahead)*.35f);
                        steer=sign*weight*(moving?1.15f:1.8f);
                    }
            if(Mathf.Abs(steer)<.05f)return direction;
            var path=(direction+right*steer).normalized;
            if(grid.Clear(u.pos,u.pos+path*1.75f))return path;
            path=(direction-right*steer*.85f).normalized;
            return grid.Clear(u.pos,u.pos+path*1.75f)?path:direction;
        }
        // The tank is much longer than it is wide. A circle around its centre lets
        // two sets of tracks occupy the same ground. Compute the four box axes once
        // for each hull, then resolve only nearby pairs in deterministic unit order.
        struct Footprint
        {
            public Troop troop;
            public Vector2 front,side;
            public float width,length,radius,mobility;
            public bool pressed;
            public void Set(Troop u,bool settle){
                troop=u;pressed=false;
                (width,length)=u.kind switch{
                    Kind.Lancer=>(1.52f,2.26f),Kind.Kite=>(1.06f,1.91f),
                    Kind.Volley=>(1.33f,2.51f),Kind.Mule=>(1.47f,2.84f),_=>(.44f,.47f)};
                // Give halted infantry a little elbow room, without widening a file
                // that's still working through a crossing.
                if(settle&&u.stationed&&!u.directed&&u.kind.Infantry()){width+=.09f;length+=.09f;}
                radius=Mathf.Sqrt(width*width+length*length);
                float angle=u.heading*Mathf.Deg2Rad;
                front=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                side=new Vector2(front.y,-front.x);
            }
            // Only right of way and position can change between solver passes.
            public void Prioritise(){
                var u=troop;
                mobility=(u.parkTime>0&&u.giveWay<=0?.095f:u.directed?1:.65f)*(u.kind.Infantry()?2.5f:u.kind==Kind.Mule&&!u.directed?.012f:1);
                // If an explicit waypoint funnels several wings into one
                // ford, let the front of the queue merge before later files.
                // A hull sitting against a rock must be able to get back in.
                if(u.waypoints.Count>0&&u.march?.pass is Vector2 span&&!u.engaged){
                    float d=(u.pos-span).sqrMagnitude;
                    if(d<22*22){
                        float wait=Mathf.Min(5,u.waiting);
                        mobility*=Mathf.Lerp(.4f,1,d/(22*22))/Mathf.Max(1,wait*wait);
                    }
                }
                if(u.directed&&u.march?.route!=null&&!u.march.released&&u.march.route.CrossingTraffic(u.pos)){
                    // Relinquish priority if the lateral manoeuvre itself stalls.
                    mobility*=u.waiting>=3?.24f:.035f;
                }
            }
        }
        Footprint[] bodies=new Footprint[UnitLimit*2];

        static bool AxisOverlap(Vector2 delta,Vector2 axis,float sum,ref float least,ref Vector2 exit){
            var signed=Vector2.Dot(delta,axis);
            float d=sum-Mathf.Abs(signed);
            if(d<=0)return false;
            if(d<least){least=d;exit=signed<0?-axis:axis;}
            return true;
        }
        Vector2 Slide(Vector2 position,Vector2 push){
            if(grid.Free(position+push))return position+push;
            var alongX=new Vector2(position.x+push.x,position.y);
            var alongY=new Vector2(position.x,position.y+push.y);
            if(Mathf.Abs(push.x)>Mathf.Abs(push.y)&&grid.Free(alongX))return alongX;
            if(grid.Free(alongY))return alongY;
            if(grid.Free(alongX))return alongX;
            return position;
        }
        // A parked ally can be backed against the wall of a factory. If
        // its share of an oblique push points into the wall, accept the
        // tangential part instead of reflecting the full push onto the
        // arriving unit on every tick. Keep holds and haul lanes intact.
        bool SlipPast(Troop parked,Troop mover,Vector2 share,Vector2 total,bool compressed){
            if(!layout.FreeStart||parked.side!=mover.side||parked.kind==Kind.Mule)return false;
            if(!compressed&&(mover.waiting<3||!mover.directed||mover.engaged||
               parked.directed||parked.engaged))return false;
            Vector2 through=Slide(parked.pos,share)-parked.pos;
            if(Vector2.Dot(through,share)<.08f*share.sqrMagnitude)return false;
            var next=mover.pos+through-total;
            if(!grid.Clear(mover.pos,next))return false;
            parked.pos+=through;mover.pos=next;
            return true;
        }
        // Keep the part of the small parking correction that runs along
        // the rank. Returning to a berth already occupied by another
        // stationary ally would transmit pressure down to the shoreline.
        static void EaseRank(Troop u,Vector2 away){
            if(u.parkTime<=0||u.parkTime>29||u.giveWay>0)return;
            float towards=Vector2.Dot(u.parkPoint-u.pos,away);
            if(towards<0)u.parkPoint-=away*towards;
        }
        static float Penetration(ref Footprint a,ref Footprint b,Vector2 delta,out Vector2 exit){
            float c=Mathf.Abs(Vector2.Dot(a.front,b.front)),s=Mathf.Abs(Vector2.Dot(a.side,b.front));
            float least=float.MaxValue;
            exit=default;
            if(!AxisOverlap(delta,a.side,a.width+c*b.width+s*b.length,ref least,ref exit)||
               !AxisOverlap(delta,a.front,a.length+c*b.length+s*b.width,ref least,ref exit)||
               !AxisOverlap(delta,b.side,b.width+c*a.width+s*a.length,ref least,ref exit)||
               !AxisOverlap(delta,b.front,b.length+c*a.length+s*a.width,ref least,ref exit))return 0;
            return least;
        }
        // Only a few pairs still carry pressure after the final traffic
        // pass. At a hairpin, resolving the last pair can put a neighbour
        // back against the wall. Minimise the worst overlap with *all*
        // nearby hulls, with no changes to a hold or a truck at its bay.
        float Pressure(int i,Vector2 p,out Vector2 direction){
            ref var a=ref bodies[i];
            int tile=Tile(a.troop.pos);
            float peak=0,energy=0;
            direction=default;
            for(int row=tile-TrafficCols;row<=tile+TrafficCols;row+=TrafficCols)
            for(int col=row-1;col<=row+1;col++)
            for(int j=roadHeads[col]-1;j>=0;j=roadNext[j]-1){
                if(i==j)continue;
                ref var b=ref bodies[j];
                var delta=p-b.troop.pos;
                float contact=a.radius+b.radius;
                if(delta.sqrMagnitude>=contact*contact)continue;
                float depth=Penetration(ref a,ref b,delta,out var exit);
                if(depth>peak){peak=depth;direction=exit;}
                energy+=depth*depth;
            }
            return peak+.55f*energy;
        }
        void EaseCorner(int i){
            var u=bodies[i].troop;
            if(u.holding||u.kind==Kind.Mule&&!u.directed)return;
            float depth=Pressure(i,u.pos,out var axis);
            if(depth<=.135f)return;
            Vector2 best=u.pos,side=Right(axis);
            float cost=depth;
            // A clipped diagonal step can reach open ground even when the
            // normal of the contact points directly into a closed cell.
            for(int k=0;k<22;k++){
                float width=k<3?0:k<9?.14f:k<15?.32f:.5f;
                float step=Mathf.Min(depth,.51f)*(k%3==0?.9f:k%3==1?.47f:.18f);
                var trial=k==21?u.previous:u.pos+axis*step+side*(k/3%2==1?width:-width);
                if((trial-u.previous).sqrMagnitude>.59f*.59f||(trial-u.pos).sqrMagnitude>.6f*.6f||!grid.Clear(u.pos,trial))continue;
                float measure=Pressure(i,trial,out _)+.15f*(trial-u.pos).sqrMagnitude;
                if(measure>=cost)continue;
                cost=measure;best=trial;
                if(cost<.05f)break;
            }
            u.pos=best;
        }
        void Separate(float dt){
            int n=GatherHulls(false);
            float damping=Mathf.Min(.96f,dt*28);
            int limit=layout.Large?5:3;
            for(int pass=0;pass<limit;pass++){
                bool crowded=false,compressed=false;
                // Pairs are resolved in insertion order against earlier hulls.
                // Index each at its original tile for the duration of this pass:
                // later hulls therefore see exactly the same neighbours and
                // visit order, without ever testing an already visited pair.
                System.Array.Clear(roadHeads,0,roadHeads.Length);
                for(int i=0;i<n;i++){
                    ref var a=ref bodies[i];
                    int center=Tile(a.troop.pos);
                    a.Prioritise();
                    for(int row=center-TrafficCols;row<=center+TrafficCols;row+=TrafficCols)
                    for(int col=row-1;col<=row+1;col++)
                    for(int j=roadHeads[col]-1;j>=0;j=roadNext[j]-1){
                        ref var b=ref bodies[j];
                        Vector2 delta=a.troop.pos-b.troop.pos;
                        float contact=a.radius+b.radius;
                        if(delta.sqrMagnitude>=contact*contact)continue;
                        float least=Penetration(ref a,ref b,delta,out var exit);
                        if(least<=0)continue;
                        if(a.troop.holding&&b.troop.holding)continue;
                        // Reopen a parked rank for a delayed ally, then let
                        // it ease back into its berth. Explicit Hold is absolute.
                        if(a.troop.side==b.troop.side){
                            if(a.troop.parkTime>0&&b.troop.directed&&b.troop.waiting>=2&&!b.troop.engaged)a.troop.giveWay=2.6f;
                            if(b.troop.parkTime>0&&a.troop.directed&&a.troop.waiting>=2&&!a.troop.engaged)b.troop.giveWay=2.6f;
                        }
                        // While two parked rows ease back into formation the
                        // steering springs can keep a shallow contact under
                        // the normal traffic tolerance. Finish separating their
                        // tracks before the solver goes to sleep.
                        bool parked=layout.FreeStart&&a.troop.stationed&&b.troop.stationed;
                        if(least>(parked?.035f:.13f))crowded=true;
                        if(least>.185f){
                            compressed=true;
                            if(pass==10)a.pressed=b.pressed=true;
                        }
                        if(parked&&least>.02f&&a.troop.side==b.troop.side){
                            EaseRank(a.troop,exit);
                            EaseRank(b.troop,-exit);
                        }
                        var shift=exit*Mathf.Min(.85f,least*damping);
                        // Holders can turn their turret but never drift out of a choke.
                        if(a.troop.holding){b.troop.pos=Slide(b.troop.pos,-shift);continue;}
                        if(b.troop.holding){a.troop.pos=Slide(a.troop.pos,shift);continue;}
                        float mobilityA=a.mobility,mobilityB=b.mobility;
                        if(layout.FreeStart&&a.troop.kind==Kind.Mule&&b.troop.kind==Kind.Mule&&a.troop.side==b.troop.side){
                            // One loading bay can open onto the only exit of
                            // its neighbour. The worker on duty yields to the
                            // departing vehicle and a returning truck taking
                            // the outside bay. Resume work after it passes.
                            var x=a.troop;var y=b.troop;
                            if(x.directed!=y.directed){
                                var stopped=x.directed?y:x;
                                if(stopped.dock!=null){
                                    PullOver(stopped,x.directed?x:y);
                                    mobilityA=x.directed?.12f:1;
                                    mobilityB=y.directed?.12f:1;
                                }
                            }else if(!x.directed&&x.dock!=null&&x.dock==y.dock&&x.lane*y.lane==-1){
                                var cross=(x.shovel-y.shovel).normalized;
                                if(Vector2.Dot(x.pos-y.pos,cross)<-.1f){
                                    (x.hopper,y.hopper)=(y.hopper,x.hopper);
                                    (x.shovel,y.shovel)=(y.shovel,x.shovel);
                                    (x.lane,y.lane)=(y.lane,x.lane);
                                    x.reroute=y.reroute=x.serviceWait=y.serviceWait=0;
                                }
                            }
                        }
                        if(layout.FreeStart){
                            if(a.troop.Joining(b.troop)){
                                b.troop.giveWay=2.6f;mobilityB=Mathf.Max(mobilityB,2);
                            }else if(b.troop.Joining(a.troop)){
                                a.troop.giveWay=2.6f;mobilityA=Mathf.Max(mobilityA,2);
                            }
                        }
                        float ratio=mobilityA/(mobilityA+mobilityB);
                        // Preserve order while the rank can move. If pressure
                        // survives the normal passes, spread it across both
                        // neighbours. A working truck keeps priority, but it can
                        // give a little room to an ally trapped against a wall.
                        if(layout.FreeStart&&pass>=4){
                            if(a.troop.kind!=Kind.Mule&&b.troop.kind!=Kind.Mule){
                                if(least>.17f)ratio=pass>=6?.5f:Mathf.Clamp(ratio,.28f,.72f);
                            }else if(pass>=5&&least>.08f&&a.troop.side==b.troop.side&&
                                     (a.troop.kind==Kind.Mule)!=(b.troop.kind==Kind.Mule))
                                ratio=Mathf.Clamp(ratio,.24f,.76f);
                        }
                        Vector2 part=shift*ratio;
                        Vector2 nextA=a.troop.pos+part,nextB=b.troop.pos-(shift-part);
                        if(!grid.Free(nextA)){
                            if(SlipPast(a.troop,b.troop,part,shift,pass>=3&&least>.16f))continue;
                            nextA=a.troop.pos;nextB=b.troop.pos-shift;
                        }
                        if(!grid.Free(nextB)){
                            if(SlipPast(b.troop,a.troop,part-shift,-shift,pass>=3&&least>.16f))continue;
                            nextB=b.troop.pos;
                            Vector2 full=a.troop.pos+shift;
                            if(grid.Free(full))nextA=full;
                            else if(nextA==a.troop.pos){
                                // Both directions of the shortest separating axis are
                                // blocked by terrain. Slide the pair along the ridge.
                                Vector2 radial=delta.normalized*(.5f*shift.magnitude);
                                nextA=Slide(a.troop.pos,radial);nextB=Slide(b.troop.pos,-radial);
                            }
                        }
                        a.troop.pos=nextA;b.troop.pos=nextB;
                    }
                    roadNext[i]=roadHeads[center];roadHeads[center]=i+1;
                }
                if(!crowded)break;
                if(pass==10&&compressed){
                    for(int k=n-1;k>=0;k--)if(bodies[k].pressed)EaseCorner(k);
                    for(int k=0;k<n;k++)if(bodies[k].pressed)EaseCorner(k);
                }
                // Extend by just two passes at a time for a tight turn.
                // Normal movement and a settled formation exit earlier.
                if(compressed&&layout.FreeStart&&pass==limit-1&&limit<11)limit+=2;
            }
        }
    }
}
