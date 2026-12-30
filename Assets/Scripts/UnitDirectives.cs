using System.Collections.Generic;
using UnityEngine;
using static Strait.Palette;

namespace Strait
{
    public enum OrderAim { None, Attack, Move, Patrol, AllRally, BranchRally, Regroup, Expansion, Outpost, SiteRally, Prospect, Landing, Charter }
    public sealed partial class BattleCommand
    {
        public OrderAim Aim {get;private set;}
        public bool March=>Aim==OrderAim.Attack;
        public bool Ordering=>Aim==OrderAim.Attack||Aim==OrderAim.Move||Aim==OrderAim.Patrol;
        public bool PlacingProducerFlag=>Aim==OrderAim.BranchRally||Aim==OrderAim.SiteRally;
        public bool PlacingFlag=>Aim==OrderAim.AllRally||PlacingProducerFlag||Aim==OrderAim.Regroup;
        public bool ProducerSelected=>Focus!=null&&(Focus.kind==Kind.Barracks||Focus.kind==Kind.Foundry||Focus.kind==Kind.Shipyard);
        public bool Appending=>rightDown||liningUp?rightShift:ClickKeys.shift;
        public float FlagUntil {get;private set;}
        bool chain,musterAll;
        int producerId;
        public string Instruction=>Aim switch {
            OrderAim.Charter=>"左击目标海岸    /    到达后建港并登陆   −760",
            OrderAim.Prospect=>"左击油田，抵达后施工  −650    /    右击取消",
            OrderAim.Landing=>"左击海岸或内陆据点    /    靠岸后自动登陆",
            OrderAim.Outpost=>"左击空地派兵设哨  920    /    再点待建哨站撤单",
            OrderAim.Expansion=>"左击矿脉派兵开矿   /   再点待建矿区撤单",
            OrderAim.Move=>"左击移动    /    Shift 追加路线    /    右击取消",
            OrderAim.Attack=>"左击进攻    /    C 换队形    /    Shift 追加",
            OrderAim.Patrol=>"左击往返巡逻    /    Shift 增设巡逻点",
            OrderAim.AllRally=>"左击设置陆军集结点    /    右击取消",
            OrderAim.SiteRally=>"左击设置本处增援集结点    /    仅限所选建筑",
            OrderAim.BranchRally=>Focus?.kind==Kind.Shipyard?"左击设置舰队集结点    /    右击取消":Focus?.kind==Kind.Barracks?"左击设置步兵集结点    /    右击取消":"左击设置战车集结点    /    右击取消",
            OrderAim.Regroup=>"左击补设集结点并集合，保留已有分路",
            _=>null
        };
        public void CancelPlace(){
            liningUp=false;Blueprint=null;Aim=OrderAim.None;Request=Support.None;chain=false;
            board.Preview(null,default,false);board.Target(Support.None,default);
        }
        void BeginOrder(OrderAim mode){
            CancelPlace();Ui.Fold();Aim=mode;
            Battle.messageUntil=Battle.time;
        }
        void UnitMode(OrderAim order){
            if(!CanAct)return;
            if(Focus==null||Focus.building){Battle.Note("先选中部队   /   F 全选作战单位");return;}
            BeginOrder(order);
        }
        int nextOutpost;
        public void CycleOutpost(){
            if(!CanAct||Ui.MapOpen||!Plan.FreeStart)return;
            int count=0;
            foreach(var u in Battle.units)
                if(u.alive&&u.side==Battle.player&&u.kind==Kind.Relay)count++;
            foreach(var job in Battle.outposts)if(job.side==Battle.player)count++;
            if(count==0){Battle.Note("选中一支小队，按 Shift + O 在远处设哨");return;}
            int slot=nextOutpost%count;
            nextOutpost=(slot+1)%count;
            void InspectPost(Vector2 p,string status){
                LookAt(p);height=Mathf.Clamp(height,15,28);
                board.Mark(p,Aqua);
                Battle.Note("前哨  "+(slot+1)+" / "+count+"    ·    "+status);
            }
            int index=0;
            foreach(var u in Battle.units){
                if(!u.alive||u.side!=Battle.player||u.kind!=Kind.Relay)continue;
                if(index++!=slot)continue;
                InspectPost(u.pos,u.constructing?"施工中  "+Mathf.FloorToInt(u.ready*100)+"%":"按 B 在周边扩建");
                return;
            }
            foreach(var job in Battle.outposts){
                if(job.side!=Battle.player||index++!=slot)continue;
                InspectPost(job.pad,job.contested?"有敌军，等待清场":job.waiting?"等待施工空地":"护送小队在路上");
                return;
            }
        }
        int lastDeposit=-1;
        public void OpenOutpost(){
            if(!CanAct||!Plan.FreeStart)return;
            if(Aim==OrderAim.Outpost){CancelPlace();return;}
            BeginOrder(OrderAim.Outpost);
        }
        public void OpenMine(){
            if(!CanAct)return;
            if(Aim==OrderAim.Expansion){CancelPlace();return;}
            BeginOrder(OrderAim.Expansion);
        }
        public void CycleMine(){
            if(!CanAct||Ui.MapOpen)return;
            for(int i=0;i<Battle.layout.ore.Length;i++){
                lastDeposit=(lastDeposit+1)%Battle.layout.ore.Length;
                if(Battle.Refinery(lastDeposit)==null&&Battle.expeditions[Battle.player,lastDeposit]==null)continue;
                LookAt(Battle.layout.ore[lastDeposit]);
                height=Mathf.Clamp(height,14,27);
                Battle.Note(Battle.DepositName(lastDeposit)+"    /    "+Battle.MineStatus(lastDeposit));return;
            }
            Battle.Note("还没有矿站，选中部队按 O 指定矿脉");
        }
        public void AttackMode()=>UnitMode(OrderAim.Attack);
        public void MoveMode()=>UnitMode(OrderAim.Move);
        public void PatrolMode()=>UnitMode(OrderAim.Patrol);
        int[] SelectedIds(){
            var ids=new int[Selected];int count=0;
            foreach(var u in Battle.units)if(u.selected&&u.side==Battle.player&&!u.building&&u.alive&&count<ids.Length)ids[count++]=u.id;
            if(count!=ids.Length)System.Array.Resize(ref ids,count);
            return ids;
        }
        void AtRest(Directive order){
            if(!CanAct||Focus==null||Focus.building)return;
            Issue(new FieldOrder{action=order,squad=SelectedIds()});CancelPlace();
            Sound.Click();
        }
        public void Halt()=>AtRest(Directive.Halt);
        public void Hold()=>AtRest(Directive.Hold);

        // Y is the common rally for future reinforcements. R with a producer
        // selected overrides just that queue. J moves already deployed troops.
        public void SiteRallyMode(bool clear=false){
            if(!CanAct||!ProducerSelected)return;
            producerId=Focus.id;
            if(clear){CancelPlace();SetRally(default,producerId,true,local:true);return;}
            BeginOrder(OrderAim.SiteRally);
        }
        public void RallyMode(bool branch=false,bool clear=false){
            if(!CanAct||branch&&!ProducerSelected)return;
            producerId=branch?Focus.id:0;
            if(clear){CancelPlace();SetRally(default,producerId,true);return;}
            BeginOrder(branch?OrderAim.BranchRally:OrderAim.AllRally);
        }
        public Vector2 FlagGround(Vector2 requested){
            // Construction in the fog must not affect the local preview.
            var p=Battle.layout.Clamp(requested);
            if(Plan.Sea&&Aim!=OrderAim.AllRally&&(Focus?.kind==Kind.Shipyard||FleetSelected&&!musterAll&&Aim==OrderAim.Regroup))return Battle.layout.terrain.channels.Water(p)?
                p:Battle.Sea.Beach(p).sea;
            return Battle.See(p)?Battle.grid.Spawn(p):p;
        }
        bool SetRally(Vector2 where,int id,bool clear=false,bool fillMissing=false,bool local=false){
            if(!clear)where=FlagGround(where);
            var directive=local?(clear?Directive.ClearSiteRally:Directive.SiteRally):(clear?Directive.ClearRally:Directive.Rally);
            if(!Issue(new FieldOrder{action=directive,target=id,point=Battle.layout.Clamp(where),append=fillMissing}))return false;
            FlagUntil=Battle.time+4.4f;
            if(!clear)board.Mark(where,Mint);
            Sound.Play(ActionFx.Move,where);
            return true;
        }
        bool Member(Troop unit,bool all)=>unit.alive&&unit.side==Battle.player&&!unit.building&&(all?unit.weapon&&!unit.kind.Vessel():unit.selected&&(unit.weapon||unit.kind==Kind.Ferry));
        public void Regroup(bool all=false){
            if(!CanAct)return;
            all|=Focus==null||Focus.building;
            bool any=false,unset=false;
            foreach(var u in Battle.units)if(Member(u,all)){
                any=true;
                if(!Battle.DestinationFor(u).HasValue)unset=true;
            }
            if(!any){Battle.Note("没有可以集结的作战单位");return;}
            if(unset){
                musterAll=all;BeginOrder(OrderAim.Regroup);return;
            }
            CancelPlace();Gather(all,null);
        }
        void Gather(bool all,Vector2? fallback){
            // Group by destination, so distinct branches retain their own flag
            // while a mixed army uses one formation at a shared point.
            var wings=new Dictionary<Vector2,List<int>>();
            foreach(var u in Battle.units)if(Member(u,all)){
                var where=Battle.DestinationFor(u)??fallback;
                if(!where.HasValue)continue;
                if(!wings.TryGetValue(where.Value,out var ids))wings.Add(where.Value,ids=new List<int>());
                ids.Add(u.id);
            }
            int total=0;
            foreach(var wing in wings){
                if(!Issue(new FieldOrder{action=Directive.Move,formation=Shape,point=wing.Key,squad=wing.Value.ToArray()}))continue;
                total+=wing.Value.Count;board.Mark(wing.Key,Mint);
            }
            if(total==0)return;
            Ui.DrillGathered();
            FlagUntil=Battle.time+4.4f;
            Battle.Note((all?"全军":"选中部队")+"集结   /   "+total+" 个单位");
            Sound.Play(ActionFx.Move,default);
        }
        public void Destination(Vector2 where,Troop target=null){
            if(!CanAct)return;
            where=Battle.layout.Clamp(where);
            if(Aim==OrderAim.Charter){MaritimeOrder(Directive.Charter,where);return;}
            if(Aim==OrderAim.Prospect||Aim==OrderAim.Landing){
                MaritimeOrder(Aim==OrderAim.Prospect?Directive.Prospect:Directive.Unload,where);return;
            }
            if(Aim==OrderAim.Outpost){
                var p=new Vector2(Mathf.Round(where.x),Mathf.Round(where.y));
                if(Battle.CampError(p) is string reason){Battle.Note(reason);return;}
                if(Issue(new FieldOrder{action=Directive.Establish,formation=Shape,point=p,squad=SelectedIds()})){
                    board.Mark(p,Aqua);Sound.Click();CancelPlace();
                }
                return;
            }
            if(Aim==OrderAim.Expansion){
                int i=Battle.NearestMine(where);
                if(i<0){Battle.Note("请点击金色矿脉，可按 Tab 查看全图");return;}
                var at=Battle.layout.ore[i];
                if(Issue(new FieldOrder{action=Directive.Expand,formation=Shape,point=at,squad=SelectedIds()})){
                    board.Mark(at,Gold);Sound.Click();CancelPlace();
                }
                return;
            }
            if(PlacingFlag){
                where=FlagGround(where);
                if(Aim==OrderAim.Regroup&&!musterAll&&FleetSelected){
                    var site=Battle.Closest(where,Battle.player,Kind.Shipyard);
                    if(site!=null)SetRally(where,site.id);
                    Gather(false,where);CancelPlace();return;
                }
                if(!SetRally(where,PlacingProducerFlag?producerId:0,fillMissing:Aim==OrderAim.Regroup,local:Aim==OrderAim.SiteRally))return;
                if(Aim==OrderAim.Regroup)Gather(musterAll,where);
                CancelPlace();return;
            }
            if(!Ordering)return;
            if(Aim==OrderAim.Patrol)Route(where,Directive.Patrol,null);
            else Send(where,March,March?target:null);
        }
        public void Send(Vector2 where,bool attack,Troop target=null){
            if(!CanAct||Focus==null)return;
            where=Battle.layout.Clamp(where);
            if(Focus.building){
                if(ProducerSelected)SetRally(where,Focus.id,local:(rightDown?rightAlt:ClickKeys.alt)||Focus.localFlag.HasValue);
                else Battle.Note("选中生产设施设置分路，Y 设置陆军集结点");
                return;
            }
            if(Focus.kind==Kind.Mule&&target==null&&Battle.NearestMine(where)>=0){
                bool mining=true;
                foreach(var u in Battle.units)if(u.selected&&u.kind!=Kind.Mule){mining=false;break;}
                if(mining){
                    if(Issue(new FieldOrder{action=Directive.AssignMine,point=where,squad=SelectedIds()}))board.Mark(where,Gold);
                    Aim=OrderAim.None;return;
                }
            }
            Route(where,attack?Directive.Attack:Directive.Move,target);
        }
        void Route(Vector2 where,Directive order,Troop target,ushort direction=0){
            if(Focus==null||Focus.building)return;
            bool append=Appending;
            if(!Issue(new FieldOrder{action=order,point=where,squad=SelectedIds(),
                formation=Shape,append=append,target=target?.id??0,direction=direction}))return;
            board.Mark(where,target!=null?Enemy:order==Directive.Attack?Gold:order==Directive.Patrol?Mint:Aqua);
            Sound.Play(ActionFx.Move,where);
            if(append&&shift&&Ordering){chain=true;return;}
            Aim=OrderAim.None;chain=false;
        }
    }
}
