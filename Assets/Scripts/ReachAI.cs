using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        int nextCamp=90;
        // These routes use exactly the public geography shown on the
        // deployment chart. No live buildings, opponent orders or fog data.
        RadioPost[] coastalPriority;
        Vector2? defenceAxis;
        void RankPosts(){
            if(coastalPriority!=null)return;
            coastalPriority=(RadioPost[])points.Clone();
            var scores=new float[points.Length];
            var trail=new System.Collections.Generic.List<Vector2>(64);
            float Distance(Vector2 p,Vector2 goal){
                ShoreGuide.For(layout,true).Plot(trail,p,goal,0);
                float length=0;
                foreach(var corner in trail){length+=(corner-p).magnitude;p=corner;}
                return length;
            }
            for(int i=0;i<points.Length;i++){
                var p=points[i].pos;
                float own=Distance(layout.Base(1),p);
                float rival=Distance(layout.Base(0),p);
                scores[i]=own+Mathf.Clamp((own-rival)*.4f,-31,33);
                // Stable for a tie. Use the same order in the replay.
                for(int j=i;j>0&&scores[j]<scores[j-1];j--){
                    (scores[j],scores[j-1])=(scores[j-1],scores[j]);
                    (coastalPriority[j],coastalPriority[j-1])=(coastalPriority[j-1],coastalPriority[j]);
                }
            }
        }
        void ControlCoast(bool elite){
            RankPosts();
            // A majority scores. Concentrate the opening force on two
            // approaches first and only raid the third with spare troops.
            int held=0;
            foreach(var post in points)if(post.owner==1&&!post.contested)held++;
            int size=5*(plan.extraGroups+1);
            int detachment=Mathf.Max(4,Mathf.RoundToInt(size*(elite?.86f:.70f)));
            for(int j=0;j<coastalPriority.Length;j++){
                var post=coastalPriority[j];
                int ours=0,theirs=0;
                foreach(var u in units){
                    if(!u.alive||u.building||u.kind.Vessel()||!u.weapon)continue;
                    bool near=(u.pos-post.pos).sqrMagnitude<15*15;
                    if(u.side==0){
                        if(near&&u.spotted)theirs++;
                    }else if(near||u.directed&&((u.march?.anchor??u.goal)-post.pos).sqrMagnitude<9*9)ours++;
                }
                int desired=j==2&&held<2?0:detachment;
                if(post.owner==1&&!post.contested&&theirs==0)continue;
                if(post.contested||theirs>0)
                    desired=Mathf.Max(desired,Mathf.Min(theirs+(elite?7:3),detachment+8));
                if(ours>=desired)continue;
                if(Closest(headquarters[1].pos,0,null,26,true)!=null)break;
                var team=SelectDetail(post.pos,desired-ours);
                if(team.Length>=3||theirs==0&&ours==0||post.contested)
                    Strike(team,post.pos);
            }
        }
        // In a veteran tower game, two busy fronts need more supply than a
        // single, fully staffed yard. This is an additional spending decision
        // every three seconds. Use ordinary queues, power, sight and funds.
        void SupplyCoast(){
            int yards=Count(Kind.Foundry,1,true),barracks=Count(Kind.Barracks,1,true);
            var line=production[1];
            int armour=0,foot=0;
            bool truckQueued=false;
            for(int j=0;j<line.Count;j++){
                var kind=line[j].kind;
                if(kind.Infantry())foot++;
                else if(!kind.Vessel())armour++;
                if(kind==Kind.Mule)truckQueued=true;
            }
            int mines=MineCount(1);
            if(ticks>=9*30&&ticks%(6*30)==0){
                bool power=capacity[1]-drain[1] < -Kind.Foundry.Info().power;
                bool expand=time>=15&&funds[1]>1350&&yards>0&&
                            (yards<2||barracks<2||yards<3&&mines>=3);
                if(expand||power&&funds[1]>=Kind.Dynamo.Info().price){
                    var next=power?Kind.Dynamo:yards>=2&&barracks<2?Kind.Barracks:Kind.Foundry;
                    // Finishing work already on the ground can cover this need.
                    if(Count(next,1,true)==Count(next,1))ExtendCoast(next);
                }
            }
            if(Low(1))return;
            if(ticks%(18*30)==0&&mines<=2&&funds[1]>1620&&!truckQueued&&Count(Kind.Mule,1)<2*mines)
                Order(Kind.Mule,1);
            // Leave a reserve for the next plant or mining party. The regular
            // production plan continues to train mixed arms between decisions.
            if(line.Count<6&&armour<=yards&&funds[1]>=(yards==1?1320:880))Order(Kind.Lancer,1);
            if(time>=6&&line.Count<7&&foot<=barracks&&funds[1]>580)Order(Kind.Grenadier,1);
        }

        void ExtendCoast(Kind next){
            var home=layout.Base(1);
            var site=home;
            float best=float.MaxValue;
            foreach(var u in units){
                if(!u.alive||u.side!=1||u.constructing)continue;
                if(u.kind!=Kind.Relay&&!(u.kind==Kind.Smelter&&u.deposit>=2))continue;
                if(Closest(u.pos,0,null,19,true)!=null)continue;
                foreach(var post in points){
                    // Prefer the approach to a held tower. Never inspect the
                    // opponent's planned rally, queue or hidden buildings.
                    float rank=(post.pos-u.pos).magnitude-(post.owner==1?38:0);
                    if(rank>=best)continue;
                    best=rank;site=u.pos;
                }
            }
            bool BuildAt(Vector2 centre){
                for(int r=9;r<=24;r+=3)
                    for(int i=0;i<16;i++){
                        var p=centre+Forward(i*22.5f)*r;
                        if(Place(next,new Vector2(Mathf.Round(p.x),Mathf.Round(p.y)),1))return true;
                    }
                return false;
            }
            // Try power at home first. When the yard is full, build from
            // another supply point, subject to the same ore driveway checks.
            bool power=next==Kind.Dynamo;
            if(!BuildAt(power?home:site)&&site!=home)BuildAt(power?site:home);
        }

        bool CoverApproach(Vector2 depot,bool elite){
            int guns=0;
            foreach(var u in units)if(u.alive&&u.side==1&&u.kind==Kind.Sentry&&
                (u.pos-depot).sqrMagnitude<24*24)guns++;
            if(guns>=(elite?2:1)||capacity[1]-drain[1]<35)return false;
            if(!defenceAxis.HasValue){
                var road=new System.Collections.Generic.List<Vector2>(48);
                ShoreGuide.For(layout,false).Plot(road,depot,layout.Base(0),0);
                foreach(var p in road)if((p-depot).sqrMagnitude>15*15){
                    defenceAxis=(p-depot).normalized;break;
                }
                defenceAxis??=(layout.Base(0)-depot).normalized;
            }
            // Put a gun beside the road, never on top of the ore shuttle.
            var axis=defenceAxis.Value;
            // The central 15 metres are often full of the initial wings.
            // Search outward on both shoulders, then around the nearby
            // flanks, keeping the front of the road open for reinforcements.
            for(int step=1;step<=11;step++){
                float angle=step*9*Mathf.Deg2Rad;
                for(int side=1;side>=-1;side-=2){
                    var direction=axis*Mathf.Cos(angle)+Right(axis)*(side*(guns==0?1:-1)*Mathf.Sin(angle));
                    for(int j=0;j<5;j++){
                        float radius=j switch{0=>15,1=>19,2=>11,3=>23,_=>8};
                        var q=depot+direction*radius;
                        var p=new Vector2(Mathf.Round(q.x),Mathf.Round(q.y));
                        if(Mathf.Abs(Vector2.Dot(p-depot,Right(axis)))<4||Closest(p,1,Kind.Sentry,7)!=null)continue;
                        if(Place(Kind.Sentry,p,1))return true;
                    }
                }
            }
            return false;
        }
        // Derive the front from live headquarters and public geography.
        // Choose new mines by supply distance, yield, exposure and crossings.
        void ReachEconomy(bool elite,bool easy){
            var terrain=layout.terrain;
            int home=terrain.Drop(plan,1);
            var depot=headquarters[1].pos;
            var front=(headquarters[0].pos-depot).normalized;
            if(Missing(Kind.Smelter)){Plot(Kind.Smelter,terrain.Lot(home,0),layout.ore[1]);return;}
            if(Missing(Kind.Dynamo)||Low(1)||capacity[1]-drain[1]<40&&time>10){
                Plot(Kind.Dynamo,terrain.Lot(home,4),depot);return;
            }
            if(Missing(Kind.Barracks)){Plot(Kind.Barracks,terrain.Lot(home,3),depot);return;}
            if(Missing(Kind.Foundry)){Plot(Kind.Foundry,terrain.Lot(home,2),depot);return;}
            if(!easy&&plan.mode==Operation.Assault&&time<69&&funds[1]>1960&&CoverApproach(depot,elite))return;
            if(!plan.Defence&&!easy&&time>nextCamp&&funds[1]>2100&&Count(Kind.Relay,1,true)<(elite?3:2)){
                nextCamp=(int)time+(elite?78:117);
                if(EstablishForward(depot,front,elite))return;
            }
            if(time>52&&funds[1]>1390&&Missing(Kind.Relay)){
                Plot(Kind.Relay,depot+Right(front)*14,depot);return;
            }
            if(time<nextMine||plan.Defence||funds[1]<1100)return;
            int best=-1;
            float value=float.MaxValue;
            int count=MineCount(1);
            if(count<(easy?3:elite?9:6)){
                for(int i=2;i<layout.ore.Length;i++){
                    if(Refinery(i,1)!=null||expeditions[1,i]!=null||Refinery(i,0)?.spotted==true)continue;
                    var p=layout.ore[i];
                    float d=(p-depot).magnitude;
                    foreach(var u in units){
                        if(u.side!=1||!u.alive||u.constructing||u.kind!=Kind.Relay&&u.kind!=Kind.Smelter)continue;
                        d=Mathf.Min(d,(p-u.pos).magnitude);
                    }
                    if(grid.Shore(p)!=grid.Shore(depot))d+=16;
                    if(layout.Rich(i))d-=elite?36:23;
                    if((p-headquarters[0].pos).sqrMagnitude<58*58)d+=easy?112:55;
                    if(Closest(p,0,null,18,true)!=null)d+=62;
                    if(d<value){value=d;best=i;}
                }
            }
            if(best>=0){
                var dest=layout.ore[best];
                var escorts=SelectDetail(dest,elite?6:easy?3:4);
                if(escorts.Length>0&&Execute(new FieldOrder{action=Directive.Expand,point=dest,squad=escorts},1)){
                    nextMine=time+(elite?30:easy?88:49);return;
                }
            }
            nextMine=time+12;
        }
        bool EstablishForward(Vector2 basePoint,Vector2 front,bool elite){
            foreach(var e in outposts)if(e.side==1)return false;
            Vector2 focus=basePoint+front*Mathf.Min((headquarters[0].pos-basePoint).magnitude*.47f,104);
            if(plan.Capture){
                float cost=float.MaxValue;
                foreach(var post in points){
                    float d=(post.pos-basePoint).sqrMagnitude;
                    if(post.owner==1&&d<cost){focus=post.pos;cost=d;}
                }
            }
            for(int radius=9;radius<=33;radius+=4)for(int i=0;i<16;i++){
                var q=focus+Forward(i*22.5f)*radius;
                var p=new Vector2(Mathf.Round(q.x),Mathf.Round(q.y));
                if(!layout.Contains(p)||CampError(p,1)!=null||Closest(p,1,Kind.Relay,38)!=null||
                   Closest(p,0,null,21,true)!=null)continue;
                int[] guard=SelectDetail(p,elite?6:4);
                return guard.Length>=2&&Execute(new FieldOrder{action=Directive.Establish,point=p,squad=guard},1);
            }
            return false;
        }
        // Pick a pass on the river actually separating the two bases.
        // For same-shore starts alternate the direct route and a side road.
        bool Borders(int gate,int bank){
            var span=layout.Passage(gate);
            var forward=layout.Axis(gate)*13;
            return grid.Shore(span+forward)==bank||grid.Shore(span-forward)==bank;
        }
        Vector2? FlankPoint(Vector2 origin,Vector2 goal,int variation){
            if(variation==0)return null;
            int a=grid.Shore(origin),b=grid.Shore(goal);
            var axis=(goal-origin).normalized;
            float length=(goal-origin).magnitude;
            Vector2? choice=null;
            float best=float.MaxValue;
            void Consider(Vector2 p){
                float detour=(origin-p).magnitude+(goal-p).magnitude-length;
                if(detour>Mathf.Min(95,length*.8f))return;
                float side=Vector2.Dot(p-origin,Right(axis))*(variation==1?1:-1);
                float score=detour-side*1.12f;
                if(score<best){best=score;choice=p;}
            }
            if(a!=b){
                int arm=a+b==3?0:a+b==5?1:2;
                for(int i=1;i<=10;i++)if(layout.Naval?Borders(i,a):layout.Family(i)==arm)Consider(layout.Passage(i));
            }else{
                for(int i=2;i<layout.ore.Length;i++){
                    var p=layout.ore[i];
                    float k=Vector2.Dot(p-origin,axis);
                    if(grid.Shore(p)==a&&k>length*.21f&&k<length*.82f)Consider(p);
                }
            }
            return choice;
        }
        void ReachRaid(bool elite,bool easy){
            if(plan.Capture){CoastalRaid(elite,easy);return;}
            var from=headquarters[1].pos;
            var objective=headquarters[0].pos;
            var axis=(objective-from).normalized;
            int variant=(waves-1)%3;
            int[] ids;
            if(plan.Defence){
                int count=Mathf.Min(20,6+waves+(elite?4:easy?-2:1));
                detail.Clear();Occupancy(1,null);
                int bank=grid.Shore(from)|8;
                for(int i=0;i<count&&troops[1]<ArmyLimit;i++){
                    var kind=i%5==0&&waves>=3?Kind.Volley:i%3==0?Kind.Kite:i%3==1?Kind.Grenadier:Kind.Lancer;
                    var aim=from+axis*(21-i/5*6)+Right(axis)*(i%5-2)*4;
                    var p=OpenSlot(aim,kind,axis,false,false,bank);
                    var troop=Spawn(kind,1,p);
                    troop.heading=troop.oldHeading=troop.aim=troop.oldAim=Yaw(axis);
                    Reserve(p,kind,axis);detail.Add(troop.id);
                }
                ids=detail.ToArray();
            }else{
                ids=SelectDetail(objective,(elite?12:easy?5:8)+Mathf.Min(16,waves*2)+plan.extraGroups*2);
            }
            if(ids.Length>0){
                var via=FlankPoint(from,objective,variant);
                if(via.HasValue)Strike(ids,via.Value,Formation.Column);
                Strike(ids,objective,Formation.Wedge,via.HasValue);
                Vector2 approach=via??from;
                int gate=grid.Crossing(approach);
                Alert(gate==0?layout.terrain.Region(ReachTerrain.Cell(approach))+"方向":
                      (layout.GateWidth(gate)>0?"跨河桥 ":"浅滩 ")+gate.ToString("00"));
            }
            if(plan.Defence||easy||waves==1&&!elite)return;
            // Raid only visible mines. Without a positive sighting, flank
            // towards the public base marker using the other approach.
            var target=Closest(from,0,Kind.Smelter,float.MaxValue,true)?.pos??objective;
            var flank=FlankPoint(from,target,variant==1?2:1);
            var team=SelectDetail(flank??target,elite?9:5);
            if(flank.HasValue)Strike(team,flank.Value,Formation.Column);
            Strike(team,target,Formation.Wedge,flank.HasValue);
        }
    }
}
