using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        float think=1, logistics=3, construction=2, counter=1;
        int purchases, flank;
        static readonly Vector2[] sites={
            new(35,24),new(24,20),new(40,22),new(40,14),new(31,8),new(21,10),new(16,19),
            new(14,8),new(40,29),new(26,28),new(13,26),new(34,30),new(32,4),new(41,-3)
        };
        bool Missing(Kind kind)=>Count(kind,1,true)==0;
        bool TrySite(Kind kind){
            if(funds[1]<kind.Info().price||Need(kind,1)!=null)return false;
            Vector2 ideal=kind switch{
                Kind.Smelter=>sites[3],Kind.Dynamo=>sites[0],Kind.Foundry=>sites[1],
                Kind.Barracks=>sites[2],Kind.Sentry=>sites[5],_=>sites[6]};
            if(Place(kind,ideal,1))return true;
            foreach(var v in sites)if(v!=ideal&&Place(kind,v,1))return true;
            // A wreck, troop or mine can occupy a preferred site. Sample actual legal lots.
            for(int y=26;y>=5;y-=3)for(int x=41;x>=14;x-=3)
                if(Place(kind,new Vector2(x,y),1))return true;
            return false;
        }
        void Rebuild(){
            if(Missing(Kind.Smelter)){TrySite(Kind.Smelter);return;}
            if(Missing(Kind.Dynamo)||Low(1)){TrySite(Kind.Dynamo);return;}
            if(Missing(Kind.Barracks)){TrySite(Kind.Barracks);return;}
            if(Missing(Kind.Foundry)){TrySite(Kind.Foundry);return;}
            if(time<(plan.difficulty==Challenge.Veteran&&!plan.Defence?24:52))return;
            int stations=Count(Kind.Dynamo,1,true);
            if(capacity[1]-drain[1]<40&&stations<2){TrySite(Kind.Dynamo);return;}
            if(Missing(Kind.Relay)&&funds[1]>1000){TrySite(Kind.Relay);return;}
            if(Count(Kind.Sentry,1,true)<2&&funds[1]>1300)TrySite(Kind.Sentry);
        }
        void Recruit(){
            var line=production[1];
            if(line.Count>0){
                if(Need(line.Peek(),1)!=null)Cancel(1);
                return;
            }
            if(Count(Kind.Mule,1)==0){Order(Kind.Mule,1);return;}
            if(plan.Build&&(Missing(Kind.Foundry)||Missing(Kind.Dynamo))&&funds[1]<1300)return;
            bool armour=Count(Kind.Foundry,1)>0;
            bool gear=Count(Kind.Relay,1)>0;
            Kind buy=(purchases%7) switch{
                0=>Kind.Kite,2=>Kind.Grenadier,4=>gear?Kind.Volley:Kind.Lancer,
                5=>Kind.Rifle,_=>Kind.Lancer};
            if(!armour&&!buy.Infantry())buy=purchases%2==0?Kind.Grenadier:Kind.Rifle;
            if(buy.Infantry()&&Missing(Kind.Barracks))buy=Kind.Kite;
            if(Order(buy,1)||(funds[1]<buy.Info().price&&Order(Kind.Rifle,1)))purchases++;
        }
        // Dispatch mobile squads by objective and committed force, without consulting
        // unrevealed enemy positions. Keep the last guard on each captured post.
        readonly int[] assigned=new int[3];
        void Contest(bool elite,bool easy){
            System.Array.Clear(assigned,0,assigned.Length);
            foreach(var u in units)if(u.side==1&&u.weapon&&!u.building&&u.alive){
                for(int i=0;i<points.Length;i++){
                    var p=points[i].pos;
                    if((u.pos-p).sqrMagnitude<=36||u.directed&&(u.goal-p).sqrMagnitude<=16)assigned[i]++;
                }
            }
            int sent=0,limit=(easy?2:elite?8:5)+plan.extraGroups*(easy?2:elite?8:5);
            foreach(var u in units){
                if(u.side!=1||!u.alive||!u.weapon||u.building||u.engaged||u.directed)continue;
                int here=-1,choice=-1;
                float best=float.MinValue;
                for(int i=0;i<points.Length;i++){
                    var post=points[i];
                    float distance=(post.pos-u.pos).magnitude;
                    if(distance<=6){here=i;continue;}
                    if(post.owner==1&&!post.contested&&assigned[i]>0)continue;
                    float value=(post.contested?16:post.owner==0?12:post.owner<0?8:0)
                        -distance*.22f-assigned[i]*5.5f;
                    if(value>best){best=value;choice=i;}
                }
                if(choice<0)continue;
                if(here>=0){
                    if(points[here].owner!=1||points[here].contested||assigned[here]<=1)continue;
                    assigned[here]--;
                }
                assigned[choice]++;
                u.Go(points[choice].pos,true);
                if(++sent>=limit)break;
            }
        }

        // Field repairs use the player's 8 metre radius, 35% cap and 85 second cooldown.
        void Rescue(bool elite){
            if(time<repairReady[1])return;
            float threshold=elite?155:290;
            Troop best=null;
            foreach(var u in units)if(u.side==1&&u.alive&&!u.constructing&&u.hp<u.spec.hp){
                float gain=0;
                foreach(var v in units)if(v.side==1&&v.alive&&!v.constructing&&(u.pos-v.pos).sqrMagnitude<=64)
                    gain+=Mathf.Min(v.spec.hp-v.hp,v.spec.hp*.35f);
                if(gain>threshold){best=u;threshold=gain;}
            }
            if(best!=null)Execute(new FieldOrder{action=Directive.Repair,point=best.pos},1);
        }
        void Intercept(bool elite,bool easy){
            var home=headquarters[1];
            if(!easy&&home.hp<home.spec.hp*.76f&&funds[1]>=150)home.repair=true;
            if(!easy&&!plan.Defence)Rescue(elite);
            var threat=Closest(home.pos,0,null,elite?23:easy?16:19,true);
            if(threat==null)return;
            if(elite)foreach(var u in units){
                if(u.side==1&&u.alive&&u.building&&!u.constructing&&u.hp<u.spec.hp*.75f&&funds[1]>=350)u.repair=true;
            }
            int defenders=0;
            foreach(var u in units)if(u.alive&&u.side==1&&u.weapon&&!u.building&&!u.kind.Vessel()&&!u.engaged&&u.escort==null&&u.rendezvous==null&&
                (u.pos-home.pos).sqrMagnitude<(elite?32*32:26*26)){
                if(elite){
                    // Intercept along the route without tunnel vision on a distant unit.
                    if(!u.directed||(u.goal-threat.pos).sqrMagnitude>16)u.Go(threat.pos,true);
                }else if(u.target!=threat)u.Go(threat.pos,true,threat);
                if(++defenders>=(elite?8:easy?3:4)+4*plan.extraGroups)break;
            }
        }
        void Enemy(float dt){
            if(layout.Large){
                if(plan.Sea&&ticks%90==42)SeaCommand(plan.difficulty==Challenge.Veteran,plan.difficulty==Challenge.Recruit);
                EstuaryEnemy(dt);
                if(layout.FreeStart&&plan.Capture&&plan.difficulty==Challenge.Veteran&&ticks%90==0)
                    SupplyCoast();
                return;
            }
            bool elite=plan.difficulty==Challenge.Veteran, easy=plan.difficulty==Challenge.Recruit;
            construction-=dt;logistics-=dt;counter-=dt;think-=dt;waveTime-=dt;
            if(construction<=0){Rebuild();construction=elite?4:easy?10:6;}
            if(logistics<=0){
                Recruit();
                logistics=elite&&!plan.Defence?2.2f:elite?5.8f:easy?16:plan.Capture?8.6f:11.4f;
            }
            if(counter<=0){
                counter=elite?1.2f:2f;Intercept(elite,easy);
            }
            if(think<=0&&plan.Capture){
                think=elite?4:easy?14:7;
                if(time>(elite?0:easy?11:4))Contest(elite,easy);
            }
            if(waveTime>0)return;
            waves++;
            int count=Mathf.Min(11,2+waves+(elite?2:easy?-1:0))+3*plan.extraGroups;
            if(plan.Defence){
                int total=plan.mode==Operation.Siege?8:6;
                // Reserve columns are part of the defence scenario only.
                if(waves<=total){
                    count=Mathf.Min(10,2+(waves+1)/2+(elite?2:easy?-1:0));
                    flank=waves%3;
                    for(int i=0;i<count&&troops[1]<ArmyLimit;i++){
                        var k=i==0&&waves>=5?Kind.Volley:i%3==0?Kind.Lancer:i%3==1?Kind.Kite:Kind.Grenadier;
                        var entry=flank==1?new Vector2(1+i*2.65f,31):flank==2?new Vector2(33,-30+i*2.65f):new Vector2(22+i*2.65f,3);
                        Spawn(k,1,grid.Spawn(entry)).Go(headquarters[0].pos,true);
                    }
                    waveTime=waves==total?9999:(plan.mode==Operation.Siege?34:29)*(easy?1.05f:elite?.91f:1);
                    Alert(flank==1?"北侧山口":flank==2?"南侧海岸":"东侧公路");
                }
                return;
            }
            waveTime=(plan.Capture?31:Mathf.Max(39,71-5*(waves-1)))*(elite?.77f:easy?1.25f:1);
            int sent=0;
            foreach(var u in units){
                if(!u.alive||u.side!=1||!u.weapon||u.building||u.engaged)continue;
                if(u.pos.x<7&&!plan.Capture)continue;
                if(plan.Capture&&u.pos.x<7&&u.directed)continue;
                Vector2 dest=headquarters[0].pos+new Vector2(1.8f*(sent%3-1),0);
                if(plan.Capture){
                    var post=points[(waves+sent/2)%points.Length];
                    foreach(var p in points)if(p.owner==0){post=p;break;}
                    dest=post.pos;
                }else if(plan.mode==Operation.Signal||waves%3==2){
                    dest=points[0].pos;
                }else if(elite&&waves%3==0){
                    var mine=Closest(u.pos,0,Kind.Smelter,float.MaxValue,true);
                    if(mine!=null)dest=mine.pos;
                }
                u.Go(dest,true);
                if(!plan.Capture&&plan.mode!=Operation.Signal&&waves%3==2)u.Append(headquarters[0].pos,true);
                if(++sent>=count)break;
            }
            if(sent>0)Alert(plan.Capture||plan.mode==Operation.Signal?"中继防区":"东侧公路");
        }
        void Alert(string direction){
            Note("第 "+waves+" 波敌军正在逼近    /    "+direction,4);
            fx?.Invoke(ActionFx.Alert,Vector2.zero,Kind.Bastion);
        }
    }
}
