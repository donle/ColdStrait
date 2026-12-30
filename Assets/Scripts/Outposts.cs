using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        // A contractor charges 250 to transport a standard radar inland.
        // The facility obeys the same power and building rules once deployed.
        public const int OutpostCost=920;
        public readonly List<Expedition> outposts=new(8);
        public Expedition CampAt(Vector2 p,int side=-1){
            if(side<0)side=player;
            foreach(var e in outposts)if(e.side==side&&(e.pad-p).sqrMagnitude<36)return e;
            return null;
        }
        public string CampError(Vector2 p,int side=-1){
            if(side<0)side=player;
            if(!layout.FreeStart)return "当前战场不支持远程设哨";
            if(CampAt(p,side)!=null)return null;
            float radius=Kind.Relay.Info().radius;
            var reason=TerrainError(p,radius);
            if(reason!=null)return reason;
            foreach(var u in units){
                if(!u.alive||!u.building||u.side!=side&&!u.spotted)continue;
                if(Grid.Near(p,u.pos,radius+u.spec.radius+.59f))return "已有建筑";
                if(u.side==side&&HaulRoad(u,p,radius))return "请留出矿车通道";
            }
            if(funds[side]<OutpostCost)return "设哨需要 920 资金";
            if(structures[side]>=SiteLimit)return "建筑已达上限";
            return null;
        }
        void EndCamp(Expedition job,string reason=null){
            outposts.Remove(job);
            foreach(var u in units)if(u.escort==job){
                u.escort=null;
                if(reason!=null&&u.directed)u.Stop();
            }
            if(reason==null)return;
            funds[job.side]+=OutpostCost;
            if(job.side==player)Note(reason+"   ·   返还 "+OutpostCost);
        }
        bool Establish(FieldOrder order,int side){
            var p=new Vector2(Mathf.Round(order.point.x),Mathf.Round(order.point.y));
            var old=CampAt(p,side);
            if(old!=null){EndCamp(old,"已撤销哨站");return true;}
            var issue=CampError(p,side);
            if(issue!=null)return Fail(side,issue);
            group.RemoveAll(u=>!u.weapon);
            if(group.Count==0)return Fail(side,"请先选中一支作战小队");
            // A building site is only a public intention until construction.
            // Do not reveal units in the fog by rejecting an unseen site.
            var job=new Expedition{side=side,deposit=-1,pad=p,deadline=time+225};
            float score=float.NegativeInfinity;
            var rally=p;
            var ahead=(headquarters[1-side].pos-p).normalized;
            for(int i=0;i<24;i++){
                var d=Forward(i*15);
                var at=p+d*8.6f;
                if(!grid.Linked(p,at)||!grid.Ground(at))continue;
                float fit=Vector2.Dot(ahead,d)+(grid.Ground(at+Right(d)*4)&&grid.Ground(at-Right(d)*4)?.5f:0);
                if(fit<=score)continue;
                score=fit;rally=at;
            }
            protectedMine=job;
            Arrange(rally,order.formation,false,false);
            protectedMine=null;
            order.append=false;order.point=rally;
            Dispatch(order,false,null);
            foreach(var u in group)u.escort=job;
            funds[side]-=OutpostCost;
            outposts.Add(job);
            if(side==player)Note("小队前往哨站   ·   已预付 "+OutpostCost);
            return true;
        }
        // An idle unit may have arrived before the contract was placed.
        // Move it to the nearest clear berth without overriding Hold,
        // harvesting, patrols, active orders, combat or a different escort.
        void ClearWorksite(Expedition job){
            foreach(var u in units){
                if(!u.alive||u.side!=job.side||u.building||u.kind.Vessel()||!u.weapon||u.directed||u.holding||
                    u.engaged||u.patrol!=null||u.target!=null||u.escort!=null&&u.escort!=job||
                    !InsideWorksite(u.pos,job))continue;
                var axis=Forward(u.heading);
                group.Clear();group.Add(u);
                Occupancy(job.side,group);
                var p=OpenSlot(u.pos,u.kind,axis,false,false,grid.Shore(u.pos));
                if((p-u.pos).sqrMagnitude>15*15||InsideWorksite(p,job)||!grid.Clear(u.pos,p))continue;
                var old=u.escort;
                u.Go(p,true,null,new MarchSlot(null,axis,default,p,axis,null));
                u.escort=old;
            }
        }
        void OutpostStep(){
            for(int i=outposts.Count-1;i>=0;i--){
                var job=outposts[i];
                var p=job.pad;
                bool alive=false,onSite=false,blocked=false,enemy=false,friendly=false;
                foreach(var u in units){
                    if(!u.alive)continue;
                    float d=(p-u.pos).sqrMagnitude;
                    if(u.escort==job){
                        alive=true;
                        if(d<=13*13&&grid.Linked(u.pos,p))onSite=true;
                    }
                    if(d>=18*18)continue;
                    if(u.side!=job.side&&(u.weapon&&d<13*13||u.building&&d<10*10))enemy=true;
                    if(u.side==job.side&&u.building&&(Grid.Near(u.pos,p,u.spec.radius+3.28f)||HaulRoad(u,p,2.69f)))friendly=true;
                    if(Grid.Near(u.pos,p,u.spec.radius+3.28f))blocked=true;
                }
                if(!alive||time>=job.deadline||friendly){
                    EndCamp(job,!alive?"失去设哨小队":friendly?"工地已占用":"设哨超时");continue;
                }
                job.contested=onSite&&enemy;
                job.waiting=onSite&&(blocked||structures[job.side]>=SiteLimit);
                if(onSite&&!enemy&&blocked&&structures[job.side]<SiteLimit)ClearWorksite(job);
                if(!onSite||job.contested||job.waiting)continue;
                var post=Spawn(Kind.Relay,job.side,p,true);
                RefreshSite(post.kind);EndCamp(job);
                if(post.visible)fx?.Invoke(ActionFx.Build,p,Kind.Relay);
                if(job.side==player)Note("前哨开工   /   Shift + 空格定位   /   完工后可向外扩建 36 米");
            }
        }
    }
}
