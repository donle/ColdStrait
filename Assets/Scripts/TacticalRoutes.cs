using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        Button reliefSwitch;
        bool reliefPinned;
        RectTransform mapKey,reliefKey,mapOil;
        bool ReliefShown=>s.plan.Wide&&(reliefPinned||game.Inspecting);
        void BuildRelief(RectTransform frame){
            mapKey=Box(frame,"Navigation key",39,704,548,32);
            reliefKey=Box(frame,"Relief key",39,704,548,32);
            mapOil=Legend(mapKey,0,0);
            for(int i=0;i<4;i++){
                var caption=i switch{0=>"高地",1=>"湿地",2=>"浅滩",_=>"岩脊"};
                var tint=i switch{0=>Gold,1=>Mint,2=>Aqua,_=>Silver};
                var swatch=Plate(reliefKey,i*130,10,16,11,tint);
                Plate(swatch.transform,3,1,1,9,Dark.Opacity(.55f));
                Plate(swatch.transform,9,1,1,9,Dark.Opacity(.55f));
                Text(reliefKey,caption,i*130+23,0,103,31,15,Silver);
            }
            reliefSwitch=ActionKey(frame,Sign.Map,"地形   Alt",568,702,144,39,()=>{
                reliefPinned=!reliefPinned;RefreshRelief();game.Sound.Click();refresh=0;
            },false,15);
        }
        void RefreshRelief(){
            bool show=ReliefShown;
            charts.Relief(show);
            Visible(mapKey,!show);Visible(mapOil,s.plan.Sea);Visible(reliefKey,show);
            ActiveKey(reliefSwitch,show);
        }
        string GroundTip(Vector2 ground){
            string groundInfo=s.grid.Material(ground) switch{
                Surface.Road=>"公路   /   行军速度 +18%",
                Surface.Bridge=>s.plan.Sea?"跨河大桥   /   陆军走桥面，舰艇走桥下":"桥梁   /   行军速度 +9%    ·    过桥后恢复队形",
                Surface.Ford=>"浅滩   /   战车速度 54%    ·    步兵速度 74%    ·    用 Shift 追加渡口路点",
                Surface.Rock=>"岩脊   /   阻挡通行和直射火力    ·    火箭车可以越障射击",
                Surface.Marsh=>"湿地   /   步兵所受直射伤害降低 20%    ·    战车速度 68%    ·    步兵速度 90%",
                Surface.River=>s.plan.Sea?(s.Sea.Water(ground)?"航道   /   可通航    ·    陆军右击登陆艇登船":"岸线   /   船只自动寻找最近的航道"):"深水   /   无法通行    ·    沿桥梁或浅滩过河",
                _=>"开阔地   /   正常行军速度"
            };
            return s.grid.High(ground)?"高地   /   视野 +4     ·     "+groundInfo:groundInfo;
        }
        readonly RectTransform[] mapWing=new RectTransform[BattleCommand.GroupCount];
        readonly Label[] mapNumber=new Label[BattleCommand.GroupCount],mapSize=new Label[BattleCommand.GroupCount];
        readonly Image[] mapStrength=new Image[BattleCommand.GroupCount];
        void BuildMapWings(RectTransform frame){
            for(int i=0;i<mapWing.Length;i++){
                int n=i;
                var slot=mapWing[i]=Box(frame,"Task force "+BattleCommand.GroupKey(i),322+41*i,17,39,46);
                var hit=Plate(slot,0,0,39,46,Color.clear,true,"Switch task force");
                PanelFace(slot,1,1,37,43,Carbon).cut=6;
                mapNumber[i]=Text(slot,BattleCommand.GroupKey(i),0,1,39,22,16,Gold,Centred,true);
                mapSize[i]=Text(slot,"",0,21,39,19,13,Silver,Centred,true);
                mapStrength[i]=Plate(slot,4,40,31,2,Aqua);
                Hook(hit,EventTriggerType.PointerClick,e=>{
                    if(!Primary(e)||game.Replaying)return;
                    game.Team(n,false,false,false);
                    game.SuppressPointer();refresh=0;
                });
                Hook(hit,EventTriggerType.PointerEnter,_=>hit.color=Aqua.Opacity(.34f));
                Hook(hit,EventTriggerType.PointerExit,_=>hit.color=Color.clear);
            }
        }
        readonly RectTransform[] pennant=new RectTransform[BattleCommand.GroupCount];
        readonly DeckSurface[] pennantCase=new DeckSurface[BattleCommand.GroupCount];
        readonly Label[] pennantNumber=new Label[BattleCommand.GroupCount];
        readonly Image[] pennantLine=new Image[BattleCommand.GroupCount];
        readonly Vector2[] painted=new Vector2[BattleCommand.GroupCount];
        int shownPlans;
        void BuildPlanMarkers(){
            for(int i=0;i<pennant.Length;i++){
                var mark=pennant[i]=Box(largeMap.transform,"Order "+BattleCommand.GroupKey(i),0,0,0,0);
                var line=pennantLine[i]=Plate(mark,0,0,12,1.6f,Aqua);
                line.rectTransform.pivot=new Vector2(0,.5f);
                var edge=pennantCase[i]=PanelFace(mark,-12,-11,24,22,Ink);
                edge.cut=5;edge.rim=1.6f;
                pennantNumber[i]=Text(mark,BattleCommand.GroupKey(i),-12,-11,24,22,15,Paper,Centred,true);
                Visible(mark,false);
            }
        }
        bool ClearLabel(Vector2 pixel){
            var bounds=largeMap.rectTransform.rect;
            if(pixel.x<17||pixel.y> -15||pixel.x>bounds.width-17||pixel.y<15-bounds.height)return false;
            for(int j=0;j<shownPlans;j++){
                var gap=pixel-painted[j];
                if(Mathf.Abs(gap.x)<27&&Mathf.Abs(gap.y)<25)return false;
            }
            if(s.plan.Sea)foreach(var p in s.Sea.fields){
                if((pixel-largeMap.At(p)).sqrMagnitude<29*29)return false;
            }
            foreach(var p in s.layout.ore){
                var gap=pixel-largeMap.At(p);
                if(Mathf.Abs(gap.x)<25&&Mathf.Abs(gap.y)<21)return false;
                if(s.plan.Wide&&gap.y< -4&&gap.y> -49&&Mathf.Abs(gap.x)<43)return false;
            }
            for(int side=0;side<2;side++)
                if((pixel-largeMap.At(s.layout.Base(side))).sqrMagnitude<38*38)return false;
            foreach(var tower in s.points){
                var gap=pixel-largeMap.At(tower.pos);
                if(gap.x> -25&&gap.x<50&&gap.y> -20&&gap.y<31)return false;
            }
            return true;
        }
        void LabelPlan(int index,bool selected){
            var flag=pennant[index];
            if(!game.OrdersHeld||!game.TeamDestination(index,out var point)){Visible(flag,false);return;}
            var start=largeMap.At(point);
            // Find a vacant place near the order without obscuring its target
            // or a mine number. Hide an ambiguous marker if the area is full.
            for(int k=0;k<36;k++){
                float angle=2.3561945f+k*2.3999632f;
                var arm=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(31+(k/12)*14);
                var end=start+arm;
                if(!ClearLabel(end))continue;
                painted[shownPlans++]=end;
                var tint=selected?Aqua:Gold;
                flag.anchoredPosition=end;
                var bar=pennantLine[index];
                bar.color=tint;bar.rectTransform.anchoredPosition=-arm+10*arm.normalized;
                Resize(bar.rectTransform,arm.magnitude-11,1.6f);
                bar.rectTransform.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
                pennantCase[index].edge=tint;
                pennantCase[index].color=selected?Team:Carbon;
                pennantCase[index].SetVerticesDirty();
                pennantNumber[index].color=selected?Paper:Gold;
                Visible(flag,true);
                return;
            }
            Visible(flag,false);
        }
        void RefreshMapWings(){
            int left=732;shownPlans=0;
            for(int i=mapWing.Length-1;i>=0;i--){
                var team=game.TeamStatus(i);
                bool filled=team.count>0&&!game.Replaying;
                Visible(mapWing[i],filled);
                if(!filled){Visible(pennant[i],false);continue;}
                LabelPlan(i,team.active);
                left-=41;
                mapWing[i].anchoredPosition=new Vector2(left,-17);
                mapNumber[i].color=team.active?Aqua:Gold;
                mapSize[i].color=team.active?Chalk:Silver;
                mapSize[i].text=team.count.ToString();
                mapStrength[i].color=team.health<.35f?Enemy:team.active?Aqua:Mint;
                Resize(mapStrength[i].rectTransform,31*team.health,team.active?4:2);
            }
        }
    }

    public sealed partial class RadarChart
    {
        readonly Vector2[] plotted=new Vector2[10];
        void DrawCapacity(Skirmish battle,int i,Vector2 p,Troop plant){
            var job=battle.expeditions[battle.player,i];
            if(plant==null&&job==null)return;
            if(plant==null||plant.constructing){
                float fraction=plant!=null?plant.ready:.08f;
                Band(p+new Vector2(-14,18),28,5,Dark);
                Band(p+new Vector2(-13,19),26*fraction,3,job?.contested==true?Enemy:Gold);
                return;
            }
            int crews=battle.Staffed(i);
            for(int j=0;j<2;j++){
                var origin=p+new Vector2(-14+j*15,18);
                Band(origin,13,5,Dark);
                Band(origin+Vector2.one,11,3,crews>j?Aqua:crews==0?Enemy:Silver.Opacity(.51f));
            }
        }
        void Segment(Vector2 a,Vector2 b,Color c,bool queued,bool endPoint=true){
            float d=(b-a).magnitude;
            if(d<6)return;
            var heading=(b-a)/d;
            Stroke(a,b,3.8f,Dark.Opacity(.52f));
            // Always bounded, even for a long queue across the entire map.
            float pitch=Mathf.Max(16,d/16);
            if(queued)for(float i=1;i<d;i+=pitch)
                Stroke(a+heading*i,a+heading*Mathf.Min(i+pitch*.59f,d),1.6f,c);
            else Stroke(a,b,1.7f,c);
            if(!endPoint){
                Dot(b,4.6f,Dark);Dot(b,2.9f,c);
                return;
            }
            var right=new Vector2(heading.y,-heading.x);
            var end=b-heading*6;
            Stroke(end,end-heading*7+right*4,2,c);Stroke(end,end-heading*7-right*4,2,c);
            Ring(b,6,2,Dark,6);Ring(b,5,1.6f,c,6);
        }
        readonly int[] plottedGates=new int[10];
        readonly ShoreGuide.Stroke[] estimates=new ShoreGuide.Stroke[10*(Troop.RouteLimit+1)];
        int legIndex,traceBudget;
        void CoastLine(Vector2 from,Vector2 to,int gates,Color ink,bool queued){
            if(legIndex>=estimates.Length||pen.currentVertCount>41000)return;
            var item=estimates[legIndex++]??=new ShoreGuide.Stroke();
            var points=item.Trace(ShoreGuide.For(Map,plan.Capture),from,to,gates,ref traceBudget);
            var current=Place(from);
            // Queues can contain 90 individual legs. Spread new solves
            // over refreshes. Keep their destinations marked meanwhile.
            if(points==null){Ring(Place(to),5,1.3f,ink,6);return;}
            for(int i=0;i<points.Count;i++){
                var p=Place(points[i]);
                if(i+1==points.Count)Segment(current,p,ink,queued);
                else if(queued)Segment(current,p,ink,true,false);
                else{
                    Stroke(current,p,3.75f,Dark.Opacity(.55f));
                    Stroke(current,p,1.9f,ink);
                }
                current=p;
                if(pen.currentVertCount>41000)break;
            }
        }
        void CrossingLine(Vector2 from,Vector2 to,int gates,Color ink,bool queued){
            if(Map.FreeStart){CoastLine(from,to,gates,ink,queued);return;}
            var p=Place(from);
            var travel=Mathf.Sign(to.x-from.x);
            while(gates>0){
                int code=gates&15;gates>>=4;
                var span=Map.Passage(code);
                var axis=Map.Axis(code);
                float half=Map.GateWidth(code)>0?9:7.4f;
                if(Map.FreeStart)travel=Mathf.Sign(Vector2.Dot(axis,span-from));
                for(int dir=-1;dir<=1;dir+=2){
                    var ramp=span+axis*(dir*half*travel);
                    if(Map.FreeStart?Vector2.Dot(ramp-from,axis)*travel<1:
                       (ramp.x-from.x)*travel<1||(to.x-ramp.x)*travel<1)continue;
                    var q=Place(ramp);
                    Segment(p,q,ink,queued,false);p=q;
                }
                if(Map.FreeStart)from=span;
            }
            Segment(p,Place(to),ink,queued);
        }
        // Plot command intent, including unseen waypoints, without drawing a
        // computed path through unseen structures. One line per destination.
        void DrawRoutes(Skirmish battle){
            int n=0;legIndex=0;traceBudget=10;
            // Reserve the route budget for the current selection, then show
            // other friendly orders while time is held for planning.
            for(int pass=0;pass<(command.OrdersHeld?2:1);pass++)foreach(var u in battle.units){
                if(!u.alive||u.selected!=(pass==0)||u.side!=battle.player||u.building||pass>0&&!u.weapon&&u.kind!=Kind.Ferry)continue;
                bool mine=u.kind==Kind.Mule&&u.deposit>=0&&!u.directed&&!u.holding;
                if(u.HarbourOrder.Valid){
                    var target=Place(u.HarbourOrder.sea);
                    Segment(Place(u.HarbourOrder.launch),target,Mint,true,false);
                    Ring(target,10,3.6f,Dark,6);Ring(target,10,2,Mint,6);
                }
                if(!mine&&!u.directed)continue;
                var goal=mine?battle.layout.ore[u.deposit]:u.escort!=null?
                    (u.escort.deposit<0?u.escort.pad:battle.layout.ore[u.escort.deposit]):u.march?.anchor??u.goal;
                int gates=u.kind.Vessel()?ShoreGuide.Channel:mine||u.march==null||u.march.released?0:u.march.route?.Gates(u.trail)??0;
                bool exists=false;
                for(int j=0;j<n;j++)if(plottedGates[j]==gates&&(plotted[j]-goal).sqrMagnitude<4){exists=true;break;}
                if(exists)continue;
                plottedGates[n]=gates;plotted[n++]=goal;
                var p=goal;
                var ink=command.OrdersHeld?(pass==0?Aqua:Gold.Opacity(.83f)):
                    u.Patrolling?Mint:u.advance||mine?Gold:Aqua;
                CrossingLine(u.pos,p,gates,ink,false);
                if(u.passage is PassageRun run){
                    var sea=Place(run.beach.sea);var marker=Place(run.beach.land);
                    Segment(sea,marker,Mint,true);Ring(marker,9.5f,2,Mint,8);
                    if(!run.pickup&&(run.inland-run.beach.land).sqrMagnitude>16)
                        CrossingLine(run.beach.land,run.inland,0,Mint,true);
                }
                foreach(var wp in u.waypoints){
                    var next=wp.formation?.anchor??wp.point;
                    CrossingLine(p,next,u.kind.Vessel()?ShoreGuide.Channel:wp.formation?.route?.Gates()??0,wp.fight?Gold:Aqua,true);
                    p=next;
                }
                if(n==plotted.Length)return;
            }
        }
    }
}
