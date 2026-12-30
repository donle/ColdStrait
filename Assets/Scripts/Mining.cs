using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // Expansion orders spend the normal refinery price up front. The outpost is
    // placed by a surviving escort at the mine, and only then enters construction.
    public sealed class Expedition
    {
        public int side,deposit;
        public float deadline;
        public Vector2 pad;
        public bool contested,waiting;
    }

    public sealed partial class Skirmish
    {
        public readonly Expedition[,] expeditions;
        public int lastIncome {get;private set;}
        readonly Queue<(int tick,int deposit,int amount)> receipts=new(100);
        void RecordCargo(int deposit,int amount){
            if(!layout.Large)return;
            RemoveOldReceipts();
            receipts.Enqueue((ticks,deposit,amount));
        }
        void RemoveOldReceipts(){
            while(receipts.Count>0&&receipts.Peek().tick<=ticks-1800)receipts.Dequeue();
        }
        public int RecentCargo(int deposit){
            RemoveOldReceipts();
            int total=0;
            foreach(var item in receipts)if(item.deposit==deposit)total+=item.amount;
            return total;
        }
        public int Staffed(int deposit){
            int active=0;
            foreach(var u in units)if(u.side==player&&u.deposit==deposit&&u.dock!=null&&
                u.dock.alive&&u.lane!=0&&AtWork(u))active++;
            return active;
        }
        public int NearestMine(Vector2 point,float radius=7){
            int best=-1;float score=radius*radius;
            for(int i=0;i<layout.ore.Length;i++){
                float d=(point-layout.ore[i]).sqrMagnitude;
                if(d>=score)continue;
                best=i;score=d;
            }
            return best;
        }
        public Troop Refinery(int deposit,int side=-1){
            if(side<0)side=player;
            foreach(var u in units)
                if(u.kind==Kind.Smelter&&u.alive&&u.side==side&&u.deposit==deposit)return u;
            return null;
        }
        public int MineCount(int side=-1){
            int n=0;
            for(int i=0;i<layout.ore.Length;i++)if(Refinery(i,side)!=null)n++;
            return n;
        }
        public int YieldAt(int deposit)=>layout.Rich(deposit)?510:340;
        public int Workers(int side,int deposit,bool working=false){
            int n=0;
            foreach(var u in units)
                if(u.kind==Kind.Mule&&u.alive&&u.side==side&&u.deposit==deposit&&
                   (!working||!u.holding&&!u.directed))n++;
            return n;
        }
        public string DepositName(int deposit)=>deposit<0?"矿区":(layout.Rich(deposit)?"富矿 ":"矿区 ")+(deposit+1).ToString("00");
        public string MineStatus(int i){
            if(i<0||i>=layout.ore.Length)return "";
            var u=Refinery(i);
            if(u!=null){
                if(u.constructing)return "熔炼厂施工中  "+Mathf.FloorToInt(u.ready*100)+"%";
                if(!layout.Large)return "在采矿车  "+Workers(player,i,true)+"   ·   每车 "+YieldAt(i);
                int active=Staffed(i),idle=Workers(player,i,true)-active;
                string extra=idle>0?"  候补 "+idle:"";
                return "在采 "+active+" / 2"+extra+"   ·   每车 "+YieldAt(i)+"   ·   近 60 秒 +"+RecentCargo(i).ToString("N0");
            }
            var job=expeditions[player,i];
            if(job!=null)return (job.contested?"有敌军，等待清场":job.waiting?"等待腾出工地":"护送队行进中")+"   ·   O 再点撤销";
            if(Refinery(i,Opponent)?.visible==true)return "敌军矿区   /   摧毁熔炼厂夺回";
            return "每车  "+YieldAt(i)+"   /   派兵开矿  "+Kind.Smelter.Info().price;
        }
        bool Assign(int side,Vector2 p){
            int i=NearestMine(p);
            if(i<0)return Fail(side,"请点击矿脉");
            int n=0;
            foreach(var u in group)if(u.kind==Kind.Mule){
                u.Stop();u.deposit=i;u.assigned=true;u.home=null;n++;
            }
            if(n==0)return Fail(side,"请选择采矿车");
            if(side==player)Note(n+" 辆采矿车转往"+DepositName(i));
            return true;
        }
        void Release(Expedition job,string reason=null){
            expeditions[job.side,job.deposit]=null;
            foreach(var u in units)if(u.escort==job){
                u.escort=null;
                if(reason!=null&&u.directed)u.Stop();
            }
            if(reason==null)return;
            int price=Kind.Smelter.Info().price;
            funds[job.side]+=price;
            if(job.side==player)Note(DepositName(job.deposit)+"   "+reason+"，返还 "+price);
        }
        // A nearby factory can rule out all of the shortest haul roads.
        // Search a wider ring on the free-placement map, using only known
        // blockers for the first estimate, then validate on actual arrival.
        int MineRadius=>layout.FreeStart?18:13;
        int MineSpokes=>layout.FreeStart?48:24;
        bool Siting(Vector2 p,Vector2 vein,bool survey){
            if(!grid.Lot(p,Kind.Smelter.Info().radius)||!SameBank(p,vein))return false;
            if(survey)return layout.FreeStart?grid.SurveyLane(vein,p):grid.Ground((p+vein)*.5f);
            return grid.Clear(vein,p,2);
        }
        bool Expand(FieldOrder order,int side){
            int i=NearestMine(order.point);
            if(i<0)return Fail(side,"请在矿脉上指定分矿位置");
            var active=expeditions[side,i];
            if(active!=null){Release(active,"取消开矿");return true;}
            if(Refinery(i,side)!=null)return Fail(side,"这里已有己方熔炼厂");
            if(Refinery(i,1-side)?.spotted==true)return Fail(side,"请先摧毁敌方熔炼厂");
            int cost=Kind.Smelter.Info().price;
            if(funds[side]<cost)return Fail(side,"开分矿需要 "+cost+" 资金");
            if(structures[side]>=SiteLimit||troops[side]>=ArmyLimit)return Fail(side,"请给熔炼厂和矿车留出容量");
            group.RemoveAll(u=>!u.weapon);
            if(group.Count==0)return Fail(side,"请选择作战单位护送施工队");
            var aim=layout.ore[i];
            var job=new Expedition{side=side,deposit=i,deadline=time+(layout.FreeStart?225:layout.Large?155:90)};
            // Pick a buildable pad from public geography only. Hidden opponents
            // never affect an order, and existing buildings are checked on arrival.
            float nearest=float.MaxValue;
            if(layout.FreeStart)grid.Observe(units,side);
            for(int r=10;r<=MineRadius;r++)for(int j=0;j<MineSpokes;j++){
                var p=aim+Forward(j*(360f/MineSpokes))*r*(side==0?1:-1);
                p=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
                if(!Siting(p,aim,true))continue;
                bool clear=true;
                foreach(var post in points)if((p-post.pos).sqrMagnitude<100)clear=false;
                foreach(var v in layout.ore)if((p-v).sqrMagnitude<49)clear=false;
                foreach(var u in units)if(u.alive&&u.building&&u.side==side&&Grid.Near(u.pos,p,u.spec.radius+4.2f))clear=false;
                if(!clear)continue;
                float risk=layout.Large?Mathf.Max(0,-layout.Road(p)+3):0;
                float score=r+1.7f*risk+.038f*(headquarters[side].pos-p).magnitude;
                if(score<nearest){job.pad=p;nearest=score;}
            }
            if(layout.FreeStart&&nearest==float.MaxValue)return Fail(side,"矿区周边没有通往熔炼厂的空地");
            expeditions[side,i]=job;funds[side]-=cost;
            // Occupy the approaches facing the opposing base, leaving the vein
            // itself free for the mine truck to shuttle between its two stops.
            float best=float.MinValue;
            Vector2 rally=aim;
            for(int j=0;j<16;j++){
                var d=Forward(j*22.5f)*(side==0?1:-1);
                var p=aim+d*7.7f;
                if(!SameBank(p,aim)||!grid.Ground(p))continue;
                float weight=Vector2.Dot(d,(headquarters[1-side].pos-aim).normalized);
                if(grid.Ground(p+Right(d)*4)&&grid.Ground(p-Right(d)*4))weight+=.6f;
                if(weight>best){best=weight;rally=p;}
            }
            order.append=false;order.point=rally;
            protectedMine=job;
            Arrange(rally,order.formation,false,false);
            protectedMine=null;
            Dispatch(order,false,null);
            foreach(var u in group)u.escort=job;
            if(side==player)Note("护送队前往"+DepositName(i)+"   ·   已预付 "+cost);
            return true;
        }
        bool BuildMine(Expedition job){
            var ore=layout.ore[job.deposit];
            int side=job.side;
            if(structures[side]>=SiteLimit||troops[side]>=ArmyLimit)return false;
            var r=Kind.Smelter.Info().radius;
            Vector2 best=default;
            float score=float.MaxValue;
            for(int ring=10;ring<=MineRadius;ring++){
                for(int j=0;j<MineSpokes;j++){
                    var direction=Forward(j*(360f/MineSpokes))*(side==0?1:-1);
                    var p=ore+direction*ring;
                    p=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
                    if(!Siting(p,ore,false))continue;
                    bool valid=true;
                    foreach(var u in units)if(u.alive&&Grid.Near(u.pos,p,r+u.spec.radius+.69f)){valid=false;break;}
                    if(!valid)continue;
                    foreach(var u in units)if(u.alive&&!u.building&&u.side==side){
                        var v=u.directed?u.goal:u.pos;
                        float t=Mathf.Clamp(Vector2.Dot(v-ore,direction),0,ring-3);
                        if((ore+direction*t-v).sqrMagnitude<4.15f*4.15f){valid=false;break;}
                    }
                    if(!valid)continue;
                    foreach(var post in points)if((p-post.pos).sqrMagnitude<100)valid=false;
                    foreach(var field in layout.ore)if((p-field).sqrMagnitude<49)valid=false;
                    if(!valid)continue;
                    float risk=layout.Large?Mathf.Max(0,-layout.Road(p)+3):0;
                    float weight=ring+1.7f*risk+.038f*(headquarters[side].pos-p).magnitude-(job.pad==p?20:0);
                    if(weight<score){best=p;score=weight;}
                }
                if(score<0)break;
            }
            if(score==float.MaxValue)return false;
            var works=Spawn(Kind.Smelter,side,best,true);
            works.deposit=job.deposit;
            RefreshSite(works.kind);Release(job);
            if(works.visible)fx?.Invoke(ActionFx.Build,best,Kind.Smelter);
            if(side==player)Note(DepositName(job.deposit)+"开工   ·   完工后自动派出矿车");
            return true;
        }
        void ExpansionStep(){
            for(int side=0;side<2;side++)for(int i=0;i<layout.ore.Length;i++){
                var job=expeditions[side,i];
                if(job==null)continue;
                if(Refinery(i,side)!=null){Release(job,"已有熔炼厂");continue;}
                var ore=layout.ore[i];bool alive=false,near=false,busy=false,contact=false;
                foreach(var u in units){
                    if(!u.alive)continue;
                    if(u.escort==job){
                        alive=true;
                        if(layout.FreeStart?(u.pos-ore).sqrMagnitude<=13*13&&grid.Linked(u.pos,ore):
                            (u.pos-ore).sqrMagnitude<=11*11&&SameBank(u.pos,ore))near=true;
                        if(u.engaged&&(u.pos-ore).sqrMagnitude<=29*29)contact=true;
                    }
                    if(u.side!=side&&u.weapon&&(u.pos-ore).sqrMagnitude<12*12)busy=true;
                }
                if(!alive||time>=job.deadline){Release(job,!alive?"失去护送队":"施工超时");continue;}
                job.contested=busy&&contact;job.waiting=false;
                if(!near)continue;
                if(Refinery(i,1-side)!=null||busy){job.contested=true;continue;}
                if(!BuildMine(job)){
                    job.waiting=true;
                    if(layout.FreeStart&&structures[side]<SiteLimit&&troops[side]<ArmyLimit)ClearWorksite(job);
                }
            }
        }

        void Harvest(Troop u,float dt){
            if(u.holding){u.motion=0;return;}
            if(u.directed){Move(u,u.goal,dt);return;}
            var home=u.home;
            if(home==null||!home.alive||home.kind==Kind.Bastion&&Count(Kind.Smelter,u.side)>0){
                var origin=u.assigned&&u.deposit>=0?layout.ore[u.deposit]:u.pos;
                home=Closest(origin,u.side,Kind.Smelter)??headquarters[u.side];
                u.home=home;u.reroute=0;
                if(!u.assigned)u.deposit=home.deposit>=0?home.deposit:NearestMine(home.pos,float.MaxValue);
            }
            if(!home.alive||u.deposit<0){u.motion=0;return;}
            if(layout.Large){
                if(u.assigned&&u.deposit!=home.deposit&&Refinery(u.deposit,u.side) is Troop local&&!local.constructing)
                    u.home=home=local;
                if(home.kind==Kind.Smelter&&home.deposit==u.deposit){
                    Shuttle(u,home,layout.ore[u.deposit],dt);
                    return;
                }
            }
            u.dock=null;
            if(u.ore>=340){
                var dock=home.pos;
                if((u.pos-dock).sqrMagnitude<Mathf.Pow(home.spec.radius+2.98f,2)){
                    Unload(u,home);
                }else Move(u,dock,dt);
                return;
            }
            Vector2 p=layout.ore[u.deposit];
            if((u.pos-p).sqrMagnitude<3.15f*3.15f){
                u.motion=0;
                float efficiency=2f/Mathf.Max(2,Workers(u.side,u.deposit,true));
                Extract(u,dt*efficiency);u.reroute=0;
            }else Move(u,p,dt);
        }
    }
}
