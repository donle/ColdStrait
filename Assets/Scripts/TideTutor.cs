using UnityEngine;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        enum SeaHint { Oil, Port, Produce, Power, Shipyard, Observe, Finish }
        SeaHint seaHint;
        Troop lessonHull,lessonProducer;
        int lessonField,lessonRevision;
        Mooring lessonPier;
        Kind lessonOrder;
        Vector2 watchPoint;

        void SeaDrill(){
            if(!Guide||s.phase!=Phase.Briefing||page!=Page.Home||game.Link.Busy)return;
            ToggleGuide();
            var chart=ReachTerrain.Tide;
            game.Begin(new BattlePlan(Operation.OilRush,Sector.Tide,Challenge.Recruit,false,3)
                .WithLanding(chart.hints[0],chart.hints[4]));
            game.Speed();game.Speed();
            s.Note("海战演练   /   跟随左上角提示，按 T 恢复常速",7);
            TeachTide();
        }

        // The coach only focuses a boat and sets the normal command cursor.
        // The player chooses where to build, even when using a suggested berth.
        void GuideTide(){
            var shown=seaHint;
            var offer=lessonOrder;
            TeachTide();
            coachRefresh=0;
            if(shown!=seaHint||shown==SeaHint.Produce&&offer!=lessonOrder)return;
            switch(seaHint){
                case SeaHint.Oil:
                    game.InspectFriendly(lessonHull);
                    game.OilMode();
                    game.LookAt(s.Sea.fields[lessonField]);break;
                case SeaHint.Port:
                    game.InspectFriendly(lessonHull);
                    game.HarbourMode();
                    game.LookAt(lessonPier.sea);break;
                case SeaHint.Produce:
                    game.InspectStructure(lessonProducer);Navy(true);
                    game.Choose(lessonOrder);break;
                case SeaHint.Shipyard: game.Port();break;
                case SeaHint.Power:
                    game.Home();game.Choose(Kind.Dynamo);break;
                case SeaHint.Observe: game.LookAt(watchPoint);break;
                default: Visible(coach,false);Recommendation=null;break;
            }
        }

        // Pick a different shore. Use only known installations and public
        // geography. Cache the survey while the player is aiming at a quay.
        void SurveyQuay(Troop ferry){
            if(lessonPier.Valid&&lessonRevision==s.lanes.Revision)return;
            lessonRevision=s.lanes.Revision;
            lessonPier=default;
            var home=s.layout.docks[s.player];
            float best=float.MaxValue;
            foreach(int location in s.layout.terrain.hints){
                var p=ReachTerrain.Position(location);
                int bank=s.grid.Shore(p);
                if(home.coast==bank||bank==0)continue;
                var dock=s.ExpeditionPort(p);
                if(!dock.Valid)continue;
                float d=s.SailingCost(ferry.pos,dock.launch);
                if(d>=best)continue;
                best=d;lessonPier=dock;
            }
        }

        void TeachTide(){
            int side=s.player,ships=0,ports=0,pumps=0,plans=0,committed=0;
            Troop yard=null,ferry=null,ready=null,guard=null,rig=null,enRoute=null,power=null,remote=null;
            lessonField=-1;Recommendation=null;
            foreach(var u in s.units){
                if(!u.alive||u.side!=side)continue;
                if(u.kind==Kind.Dynamo&&u.constructing)power=u;
                if(u.kind==Kind.Shipyard){
                    ports++;
                    if(yard==null||yard.constructing)yard=u;
                    if(u.mooring.coast!=s.layout.docks[side].coast)remote=u;
                }
                if(u.kind==Kind.Derrick){
                    plans++;if(!u.constructing)pumps++;
                    if(rig==null||u.constructing)rig=u;
                }
                if(!u.kind.Vessel())continue;
                if(u.OilOrder>=0){
                    plans++;committed+=Kind.Derrick.Info().price;enRoute=u;
                }
                if(u.HarbourOrder.Valid){
                    ports++;committed+=Kind.Shipyard.Info().price;remote=u;
                }
                if(u.kind==Kind.Ferry){
                    if(!u.Loading&&!u.Landing&&u.OilOrder<0&&!u.HarbourOrder.Valid&&
                        (ferry==null||u.Load>ferry.Load))ferry=u;
                }else{
                    ships++;
                    if(u.kind==Kind.Torpedo)guard=u;
                    if(u.OilOrder<0&&!u.HarbourOrder.Valid&&
                        (ready==null||ready.directed&&!u.directed||ready.directed==u.directed&&u.kind==Kind.Cutter))
                        ready=u;
                }
            }
            int cash=s.funds[side]-committed;
            bool launching=false,escort=guard!=null,transport=false;
            foreach(var k in s.queue){
                if(!k.Vessel())continue;
                if(k==Kind.Ferry)transport=true;
                else{ships++;launching=true;}
                if(k==Kind.Torpedo)escort=true;
            }
            lessonProducer=yard;
            void Prompt(SeaHint hint,string title,string body){
                seaHint=hint;taskTitle.text=title;taskAction.text=body;
            }
            void Observe(Vector2 p,string title,string body){
                watchPoint=p;Prompt(SeaHint.Observe,title,body);
            }
            void Produce(Kind k,string title){
                lessonOrder=k;
                if(cash<k.Info().price)
                    Observe(yard.pos,title,"等待资金，保留在途工程款");
                else Prompt(SeaHint.Produce,title,$"点此生产{k.Info().name}   −{k.Info().price}");
            }
            if(s.Low()){
                if(power!=null)Observe(power.pos,"电站施工中","恢复供电后，采油台会继续交付");
                else Prompt(SeaHint.Power,"缺电    /    采油暂停","点此选电站，左击基地空地   −420");
                return;
            }
            if(yard==null){
                if(remote!=null)Observe(remote.pos,"登陆艇正在建港","等待靠岸，留足 760 资金");
                else Prompt(SeaHint.Shipyard,"重建船坞","按 F7 选船坞，左击近岸蓝格");
                return;
            }
            if(yard.constructing){Observe(yard.pos,"船坞施工中","完工后按 F7 生产舰艇");return;}
            // A pair of wells can tie the recruit opponent. Have the new
            // escort contest another field while the two cutters stay on watch.
            bool third=plans==2&&pumps==2&&ports>=2&&escort;
            if(third&&guard==null){Observe(yard.pos,"鱼雷艇生产中","新舰下水后，争夺第三处油田");return;}
            if(third)ready=guard;
            if(plans<2||third){
                if(!third&&ships<=plans){Produce(Kind.Cutter,ships==0?"补充侦察舰艇":"02    /    增援第二处油田");return;}
                if(ready!=null&&(third||!launching||plans==0)){
                    float best=float.MaxValue;
                    for(int i=0;i<s.Sea.fields.Length;i++){
                        if(s.Platform(i,side)!=null)continue;
                        bool reserved=false;
                        foreach(var other in s.units)
                            if(other.side==side&&other.alive&&other.OilOrder==i){reserved=true;break;}
                        if(reserved)continue;
                        float d=s.SailingCost(ready.pos,s.Sea.fields[i]);
                        if(d>=best)continue;
                        best=d;lessonField=i;
                    }
                    if(lessonField>=0){
                        if(cash<Kind.Derrick.Info().price){
                            Observe(ready.pos,"海上采油台   /   等待资金","每座新台需 650，点此查看舰艇");return;
                        }
                        lessonHull=ready;
                        bool aiming=game.Aim==OrderAim.Prospect;
                        if(aiming)Recommendation=s.Sea.fields[lessonField];
                        Prompt(SeaHint.Oil,$"{(third?"06":plans==0?"01":"03")}    /    抢占 {lessonField+1:00} 号油田",
                            aiming?"左击金色菱形，抵达后建台   −650":
                            third?"点此选鱼雷艇，抢第三处油田":plans==0?"按 9 右击油田，或点此定位":"点此选舰找油田，留足 650 资金");
                        return;
                    }
                }
                if(launching){Observe(yard.pos,"船坞生产中","新舰下水后，派它争夺第二处油田");return;}
            }
            if(ports<2&&remote==null){
                if(ferry==null){
                    if(!transport&&s.Count(Kind.Ferry)==0){Produce(Kind.Ferry,"补充登陆艇");return;}
                }else if(cash>=Kind.Shipyard.Info().price){
                    SurveyQuay(ferry);
                    if(lessonPier.Valid){
                        lessonHull=ferry;
                        bool aiming=game.Aim==OrderAim.Charter;
                        if(aiming)Recommendation=lessonPier.sea;
                        Prompt(SeaHint.Port,"04    /    登陆艇远征建港",
                            aiming?"左击建议泊位或其他海岸   −760":"选登陆艇按 Alt + O，或点此定位");
                        return;
                    }
                }
            }
            if(enRoute!=null){
                Observe(enRoute.pos,"舰艇驶向油田","到达后支付 650，点此查看航程");return;
            }
            if(pumps<3&&rig!=null&&rig.constructing){
                Observe(rig.pos,"采油台施工中","完工后每 5 秒收入 90，交付 1 批");return;
            }
            if(ports<2&&remote==null&&(transport||ferry!=null)){
                Observe(yard.pos,"04    /    备战远征","建港需登陆艇与 760 资金");return;
            }
            if(!escort){Produce(Kind.Torpedo,"05    /    鱼雷艇封锁河口");return;}
            if(remote!=null&&(remote.HarbourOrder.Valid||remote.constructing)){
                Observe(remote.pos,"建立前沿船坞","保留建港款。完工后可在岸上扩建");return;
            }
            if(pumps<3){
                Prompt(SeaHint.Finish,"争夺海上油田","用鱼雷艇清除敌台，再派舰开采");return;
            }
            Prompt(SeaHint.Finish,$"演练完成   /   已交付 {s.score[side]} 批",
                "守好电站与油田，先交 40 批。点此收起");
        }
    }
}
