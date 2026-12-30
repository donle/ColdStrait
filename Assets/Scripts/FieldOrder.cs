using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public enum Directive : byte { Build, Buy, Cancel, Recycle, Maintain, Rally, Halt, Move, Attack, Scan, Repair, Withdraw, Patrol, Hold, ClearRally, Expand, AssignMine, Establish, SiteRally, ClearSiteRally,
        Board, Unload, Prospect, Charter, BoardFleet }

    // Selection and camera state are local. Only explicit unit IDs cross the simulation boundary.
    [Serializable]
    public struct FieldOrder
    {
        public Directive action;
        public Kind kind;
        public Vector2 point;
        public int target;
        public int[] squad;
        public Formation formation;
        // Degrees clockwise from north plus one. Zero keeps automatic facing.
        public ushort direction;
        public bool append;
        public bool Valid(){
            return action<=Directive.BoardFleet && (uint)kind<(uint)Manual.Specs.Length &&
                formation<=Formation.Column && direction<=360 && Mathf.Abs(point.x)<=Grid.X && Mathf.Abs(point.y)<=Grid.Z &&
                (squad==null||squad.Length<=Skirmish.UnitLimit) && target>=0;
        }
    }

    public sealed partial class Skirmish
    {
        readonly List<Troop> group=new(UnitLimit);
        // Scratch lookup only. All iteration and tie breaks still use the
        // ordered list, including after a filtered mining escort.
        readonly Dictionary<Troop,int> pendingMembers=new(UnitLimit);
        void IndexMembers(List<Troop> members){
            pendingMembers.Clear();
            for(int i=0;i<members.Count;i++)pendingMembers.Add(members[i],i);
        }
        static bool IsVessel(Troop unit)=>unit.kind.Vessel();
        public bool Execute(FieldOrder order,int side){
            if(phase!=Phase.Running||(uint)side>1||!order.Valid()||!layout.Contains(order.point))return false;
            var target=order.target>0?Find(order.target):null;
            bool owned=target!=null&&target.side==side;
            switch(order.action){
                case Directive.Build:return Place(order.kind,order.point,side);
                case Directive.Buy:return Order(order.kind,side,order.target,order.append);
                case Directive.Cancel:return Cancel(side,order.target);
                case Directive.Recycle:return Salvage(target,side);
                case Directive.Maintain:
                    if(!owned||!target.building||target.constructing||target.hp==target.spec.hp)return false;
                    target.repair=!target.repair;
                    if(side==player)Note(target.repair?"维修中   每秒消耗 10 资金":"维修已停止");
                    return true;
                case Directive.SiteRally:
                case Directive.ClearSiteRally:
                    if(!owned||!target.alive||target.kind!=Kind.Foundry&&target.kind!=Kind.Barracks&&target.kind!=Kind.Shipyard)return false;
                    target.localFlag=order.action==Directive.ClearSiteRally?null:
                        target.kind==Kind.Shipyard?lanes.Nearest(order.point):order.point;
                    if(side==player)Note(target.localFlag.HasValue?"只为这座"+target.spec.name+"设置集结点    /    Alt + Shift + R 还原":"本处增援已恢复兵种集结路线");
                    return true;
                case Directive.Rally:
                case Directive.ClearRally:
                    bool clear=order.action==Directive.ClearRally;
                    Vector2? flag=clear?null:order.point;
                    if(order.target==0){
                        // Y replaces land routes. J fills an unset destination without
                        // invalidating an existing factory or infantry override.
                        flags[side]=flag;
                        if(clear||!order.append){
                            infantryFlag[side]=armourFlag[side]=null;
                            foreach(var u in units)if(u.side==side&&u.building&&u.kind!=Kind.Shipyard)u.localFlag=null;
                        }
                        if(side==player)Note(clear?"已清除陆军集结点":order.append?"已补设集结点，保留已有分路":"步兵与战车将前往新集结点    /    J 集合");
                    }else{
                        if(!owned||!target.alive||(target.kind!=Kind.Foundry&&target.kind!=Kind.Barracks&&target.kind!=Kind.Shipyard))return false;
                        if(target.kind==Kind.Shipyard){
                            navalFlag[side]=clear?null:lanes.Nearest(order.point);
                            if(side==player)Note(clear?"已清除舰队集结点":"舰队集结点已设置");
                            return true;
                        }
                        bool foot=target.kind==Kind.Barracks;
                        (foot?infantryFlag:armourFlag)[side]=flag;
                        if(side==player)Note((foot?"步兵":"战车")+(clear?"已恢复默认集结路线":"集结点已设置")+
                            (target.localFlag.HasValue?"   /   本处仍用独立旗":""));
                    }
                    return true;
                case Directive.Withdraw:Finish(1-side,EndReason.Surrender);return true;
                case Directive.Scan:
                    if(scanReady[side]>time)return Fail(side,"侦察机正在返航");
                    sweep[side]=order.point;radarUntil[side]=time+10;
                    scanReady[side]=time+(Count(Kind.Relay,side)>0&&!Low(side)?32:55);
                    Reveal();
                    if(side==player){Note("空中侦察   视野保持 10 秒");supportFx?.Invoke(Support.Sweep,order.point);}
                    return true;
                case Directive.Repair:
                    if(repairReady[side]>time)return Fail(side,"抢修队尚未就绪");
                    bool restored=false;
                    foreach(var u in units)if(u.alive&&u.side==side&&!u.constructing&&
                        u.hp<u.spec.hp&&(u.pos-order.point).sqrMagnitude<=8*8){
                        u.hp=Math.Min(u.spec.hp,u.hp+Mathf.CeilToInt(u.spec.hp*.35f));restored=true;
                    }
                    if(!restored)return Fail(side,"此处没有受损的友军");
                    repairReady[side]=time+85;
                    if(side==player){Note("抢修完成   已恢复 35% 耐久");supportFx?.Invoke(Support.Restore,order.point);}
                    else if(See(order.point,player))Note("敌方正在战地抢修",2);
                    return true;
            }
            if(order.squad==null&&order.action!=Directive.Expand&&order.action!=Directive.Establish)return false;
            group.Clear();pendingMembers.Clear();
            foreach(int id in order.squad??Array.Empty<int>()){
                var u=Find(id);
                if(u!=null&&u.alive&&!u.building&&u.side==side&&pendingMembers.TryAdd(u,group.Count))group.Add(u);
            }
            flotilla.Clear();
            if(plan.Sea&&order.action!=Directive.Halt&&order.action!=Directive.Hold){
                for(int j=0;j<group.Count;j++)if(group[j].kind.Vessel())flotilla.Add(group[j]);
                if(flotilla.Count!=0){
                    group.RemoveAll(IsVessel);
                    IndexMembers(group);
                }
                if(order.action==Directive.Charter)return Charter(side,order.point,flotilla,order.formation);
                if(order.action==Directive.Prospect)return Prospect(side,Sea.Oil(order.point,10),flotilla,order.formation);
                if(order.action==Directive.BoardFleet)return BoardFleet(side,owned?target:null,group);
                if(order.action==Directive.Board)return Embark(side,owned?target:null,group);
                if(order.action==Directive.Unload)return Disembark(side,order.point,flotilla,order.formation);
            }
            if(order.action==Directive.Expand)return Expand(order,side);
            if(order.action==Directive.Establish)return Establish(order,side);
            if(group.Count+flotilla.Count==0)return false;
            if(order.action==Directive.AssignMine)return Assign(side,order.point);
            if(order.action==Directive.Halt||order.action==Directive.Hold){
                bool anchor=order.action==Directive.Hold;
                foreach(var u in group){
                    u.escort=null;
                    if(anchor)u.Hold();else u.Stop();
                }
                if(side==player)Note(anchor?"原地坚守   /   仅攻击射程内目标":"已停止行动，取消后续指令");
                return true;
            }
            bool cycle=order.action==Directive.Patrol;
            if(!cycle&&order.action!=Directive.Move&&order.action!=Directive.Attack)return false;
            if(target!=null&&(cycle||owned||!target.alive||!target.spotted))target=null;
            int accepted=SailOrder(order,cycle,target);
            if(group.Count>0){
                if(plan.Sea&&Sea.Water(order.point)){
                    order.point=Sea.Beach(order.point,0,true).land;
                }
                Arrange(order.point,order.formation,order.append,false,order.direction);
                accepted+=Dispatch(order,cycle,target);
            }
            if(side==player){
                if(accepted<group.Count+flotilla.Count)Note(accepted==0?"路线已满或目标太近，未追加":"部分单位已达到路线节点上限");
                else if(cycle)Note(order.append?"巡逻路线已延长":"已开始往返巡逻");
                else if(order.append)Note("已追加行进路线",1.3f);
            }
            return accepted>0;
        }
    }
}
