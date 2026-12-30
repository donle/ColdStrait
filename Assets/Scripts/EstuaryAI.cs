using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        // Only the defence scenario receives reserve waves. Every other force
        // pays for structures, escorts, vehicles, power and infantry as the player does.
        float nextMine=12,nextPatrol=4;
        int sortie,claim;
        readonly List<int> detail=new(50);
        static readonly int[] targets={7,5,3,9,11,8,10,6};
        bool Plot(Kind k,Vector2 origin,Vector2 fallback){
            if(funds[1]<k.Info().price||Need(k,1)!=null)return false;
            if(Place(k,origin,1))return true;
            for(int r=8;r<=21;r+=3)for(int j=0;j<12;j++){
                Vector2 p=fallback+Forward(j*30+15)*r;
                if(Place(k,new Vector2(Mathf.Round(p.x),Mathf.Round(p.y)),1))return true;
            }
            return false;
        }
        void Develop(bool elite,bool easy){
            if(layout.FreeStart){ReachEconomy(elite,easy);return;}
            var basePos=headquarters[1].pos;
            if(Missing(Kind.Smelter)){Plot(Kind.Smelter,new Vector2(92,-9),basePos);return;}
            if(Missing(Kind.Dynamo)||Low(1)||capacity[1]-drain[1]<35&&time>8){
                Plot(Kind.Dynamo,new Vector2(100,13),basePos);return;
            }
            if(Missing(Kind.Barracks)){Plot(Kind.Barracks,new Vector2(80,16),basePos);return;}
            if(Missing(Kind.Foundry)){Plot(Kind.Foundry,new Vector2(76,-13),basePos);return;}
            if(time>42&&funds[1]>1350&&Missing(Kind.Relay)){Plot(Kind.Relay,new Vector2(104,2),basePos);return;}
            if(time<nextMine||plan.Defence||funds[1]<1050)return;
            int owned=MineCount(1);
            int max=easy?2:elite?7:5;
            if(owned<max){
                for(int j=0;j<targets.Length;j++){
                    int index=targets[(claim+j)%targets.Length];
                    if(Refinery(index,1)!=null||expeditions[1,index]!=null)continue;
                    var dest=layout.ore[index];
                    if(Refinery(index,0)?.spotted==true)continue;
                    var escorts=SelectDetail(dest,elite?7:4);
                    if(escorts.Length==0)break;
                    if(Execute(new FieldOrder{action=Directive.Expand,point=dest,squad=escorts},1)){
                        nextMine=time+(elite?32:easy?82:50);claim=(claim+j+1)%targets.Length;
                        return;
                    }
                }
            }
            nextMine=time+14;
        }
        void Fortify(bool elite,bool easy){
            if(plan.Defence||easy||funds[1]<1650||Low(1))return;
            foreach(var u in units){
                if(u.side!=1||!u.alive||u.constructing||!(u.kind==Kind.Smelter&&u.deposit>=2||layout.FreeStart&&u.kind==Kind.Relay))continue;
                var p=u.pos;var approach=p+(layout.FreeStart?(headquarters[0].pos-p).normalized:Vector2.left)*10;
                if(Closest(p,1,Kind.Sentry,17)==null&&Count(Kind.Sentry,1,true)<(elite?9:5)){
                    if(Plot(Kind.Sentry,approach,p))return;
                }
                if(Closest(p,1,Kind.Foundry,21)==null&&Count(Kind.Foundry,1,true)<(elite?4:3)){
                    if(Plot(Kind.Foundry,p+Vector2.down*10,p))return;
                }
                if(Closest(p,1,Kind.Barracks,18)==null&&Count(Kind.Barracks,1,true)<(elite?4:2))
                    if(Plot(Kind.Barracks,p+Vector2.up*10,p))return;
            }
        }
        void Train(bool elite,bool easy){
            if(plan.Defence)return;
            var line=production[1];
            bool barracks=Count(Kind.Barracks,1)>0,foundry=Count(Kind.Foundry,1)>0;
            int n=Count(Kind.Smelter,1);
            int trucks=n;
            if(layout.FreeStart&&plan.Sized&&!easy&&time<24&&n==1&&funds[1]>1720)trucks=2;
            if(line.Count==0&&Count(Kind.Mule,1)<trucks&&Order(Kind.Mule,1))return;
            if((!foundry||!barracks)&&funds[1]<1450)return;
            if(line.Count>(elite?6:easy?1:4))return;
            int orders=Mathf.Min(elite?4:easy?1:3,Mathf.Max(1,n));
            for(int j=0;j<orders;j++){
                if(funds[1]<(n<3&&time>nextMine-8?1250:380))break;
                Kind kind=(purchases%8) switch{
                    0 or 4=>Kind.Rifle,1 or 7=>Kind.Grenadier,2=>Kind.Kite,
                    5=>Count(Kind.Relay,1)>0?Kind.Volley:Kind.Lancer,_=>Kind.Lancer
                };
                if(!barracks)kind=Kind.Kite;
                if(!foundry)kind=Kind.Grenadier;
                if(!Order(kind,1))break;
                purchases++;
            }
        }
        int[] SelectDetail(Vector2 aim,int wanted,bool redeploy=false){
            detail.Clear();
            for(int i=0;i<wanted;i++){
                Troop best=null;float value=float.MaxValue;
                foreach(var u in units){
                    if(u.side!=1||u.building||u.kind.Vessel()||u.rendezvous!=null||!u.weapon||!u.alive||u.escort!=null||u.engaged||
                       !redeploy&&u.directed||detail.Contains(u.id))continue;
                    // Keep a sentry on owned objectives when mobilising other wings.
                    bool guard=false;
                    if(plan.Capture)foreach(var p in points)
                        if(p.owner==1&&(p.pos-u.pos).sqrMagnitude<36&&(p.pos-aim).sqrMagnitude>49){guard=true;break;}
                    if(guard)continue;
                    float d=(u.pos-aim).sqrMagnitude;
                    if(d>=value)continue;
                    best=u;value=d;
                }
                if(best==null)break;
                detail.Add(best.id);
            }
            return detail.ToArray();
        }
        void Strike(int[] ids,Vector2 aim,Formation shape=Formation.Wedge,bool append=false){
            if(ids.Length==0)return;
            Execute(new FieldOrder{action=Directive.Attack,squad=ids,point=aim,formation=shape,append=append},1);
        }
        void CoverFront(bool elite,bool easy){
            Intercept(elite,easy);
            if(plan.Defence)return;
            foreach(var site in units){
                if(!site.alive||site.side!=1||site.kind!=Kind.Smelter||site.deposit<2)continue;
                var enemy=Closest(site.pos,0,null,18,true);
                if(enemy==null)continue;
                Strike(SelectDetail(site.pos,elite?8:4),enemy.pos);
                break;
            }
        }
        void Seize(bool elite,bool easy){
            if(layout.FreeStart&&!easy){ControlCoast(elite);return;}
            for(int j=0;j<points.Length;j++){
                var post=points[(sortie+j)%points.Length];
                int n=0;
                foreach(var u in units)if(u.side==1&&!u.building&&!u.kind.Vessel()&&u.alive&&u.weapon&&
                    ((u.pos-post.pos).sqrMagnitude<12*12||u.directed&&(u.goal-post.pos).sqrMagnitude<10*10))n++;
                int size=(elite?8:easy?3:5)+plan.extraGroups;
                if(post.owner==1&&!post.contested||n>=size)continue;
                Strike(SelectDetail(post.pos,size-n),post.pos);
            }
            sortie++;
        }
        void CoastalRaid(bool elite,bool easy){
            if(plan.Capture){
                var post=points[waves%points.Length];
                foreach(var p in points)if(p.owner==0){post=p;break;}
                Strike(SelectDetail(post.pos,elite?12:easy?4:8),post.pos);
                return;
            }
            int lane=(waves%3) switch{1=>0,2=>1,_=>-1};
            int strength=(elite?10:easy?5:8)+Mathf.Min(12,waves*2)+plan.extraGroups*2;
            var via=new Vector2(-51,lane*49);
            var ids=SelectDetail(via,strength);
            if(ids.Length>0){
                if(lane!=0)Strike(ids,via,Formation.Column);
                Strike(ids,headquarters[0].pos,Formation.Wedge,lane!=0);
                Alert(lane>0?"北桥":lane<0?"南桥":"中央大桥");
            }
            if(easy||waves==1&&!elite)return;
            // Raiders can only choose a refinery currently observed by a unit or scan.
            var enemy=Closest(Vector2.zero,0,Kind.Smelter,float.MaxValue,true);
            var flankRoute=new Vector2(-45,lane>0?-27:24);
            var wing=SelectDetail(flankRoute,elite?9:5);
            Strike(wing,flankRoute,Formation.Column);
            Strike(wing,enemy?.pos??headquarters[0].pos,Formation.Wedge,true);
        }
        void ShoreReserves(bool elite,bool easy){
            int lane=waves%3==1?1:waves%3==2?-1:0;
            int count=Mathf.Min(20,5+waves+(elite?4:easy?-2:1));
            detail.Clear();
            for(int i=0;i<count&&troops[1]<ArmyLimit;i++){
                var k=i%5==0&&waves>=3?Kind.Volley:i%3==0?Kind.Kite:i%3==1?Kind.Grenadier:Kind.Lancer;
                Occupancy(1,null,true);
                var aim=new Vector2(49+(i/5)*6,lane*49+(i%5-2)*4);
                var u=Spawn(k,1,OpenSlot(aim,k,Vector2.left,false));
                detail.Add(u.id);
            }
            var ids=detail.ToArray();
            if(lane!=0)Strike(ids,new Vector2(-54,lane*49),Formation.Column);
            Strike(ids,headquarters[0].pos,Formation.Wedge,lane!=0);
            Alert(lane>0?"北桥":lane<0?"南桥":"中央大桥");
        }
        void EstuaryEnemy(float dt){
            bool elite=plan.difficulty==Challenge.Veteran,easy=plan.difficulty==Challenge.Recruit;
            construction-=dt;logistics-=dt;counter-=dt;think-=dt;waveTime-=dt;
            if(construction<=0){Develop(elite,easy);construction=elite?3:easy?8:5;}
            if(logistics<=0){Train(elite,easy);logistics=elite?3.5f:easy?12:5.6f;}
            if(counter<=0){CoverFront(elite,easy);counter=elite?2:easy?6:3.5f;}
            if(think<=0){
                float launch=easy?13:elite?1:layout.FreeStart?4:5;
                if(plan.Capture&&(time>launch||layout.FreeStart&&!easy&&time>=launch))Seize(elite,easy);
                think=elite?6:easy?16:9;
                if(layout.FreeStart&&plan.Capture&&!easy&&time<launch)think=launch-time;
            }
            if(time>nextPatrol){Fortify(elite,easy);nextPatrol=time+15;}
            if(waveTime>0)return;
            waves++;
            if(plan.Defence){
                if(waves<=8){if(layout.FreeStart)ReachRaid(elite,easy);else ShoreReserves(elite,easy);}
                waveTime=waves>=8?9999:31*(elite?.91f:easy?1.06f:1);
            }else{
                if(layout.FreeStart)ReachRaid(elite,easy);else CoastalRaid(elite,easy);
                waveTime=(plan.Capture?38:Mathf.Max(28,58-waves*4))*(elite?.78f:easy?1.23f:1);
            }
        }
    }
}
