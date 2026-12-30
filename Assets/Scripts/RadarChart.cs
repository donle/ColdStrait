using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using static Strait.Palette;

namespace Strait
{
    // Survey plates are orthographic renders of each production level. See AgentScripts/ReconPass.
    // Assets are owned by Resources. Only the three UI materials are created per command deck.
    public sealed class FieldCharts : System.IDisposable
    {
        readonly Texture2D[] sheets=new Texture2D[6];
        readonly Material[] glass=new Material[3];
        Texture2D lots;
        byte[] grades;
        int nextSurvey;
        Kind surveySite;
        public void ShowSites(Skirmish battle,bool active,Kind kind=Kind.Relay){
            var material=glass[1];
            if(!material)return;
            material.SetFloat("_Sites",active?1:0);
            if(!active){nextSurvey=0;return;}
            if(!lots){
                int width=Grid.X*2+1,height=Grid.Z*2+1;
                lots=new Texture2D(width,height,TextureFormat.R8,false,true){
                    name="Surveyed outpost sites",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                grades=new byte[width*height];
                material.SetTexture("_Lots",lots);
            }
            if(nextSurvey>battle.ticks&&surveySite==kind)return;
            surveySite=kind;
            nextSurvey=battle.ticks+7;
            battle.BuildMask(kind,grades,true);
            lots.SetPixelData(grades,0);lots.Apply(false,false);
        }
        public void Relief(bool show){
            if(glass[1])glass[1].SetFloat("_Layer",show?1:0);
        }
        public void Bind(RawImage paper,Sector sector,int profile){
            int index=(int)sector;
            if(!sheets[index])sheets[index]=Resources.Load<Texture2D>("Front/Recon"+sector);
            var material=glass[profile];
            if(!material){
                glass[profile]=material=new Material(Resources.Load<Shader>("Front/ReconScope")){name="Chart glass "+profile};
                material.SetFloat("_Profile",profile);
            }
            material.SetFloat("_Gain",sector switch {Sector.Glacier=>.47f,Sector.Harbour=>1.48f,_=>1.06f});
            material.SetFloat("_Large",sector>=Sector.Delta?1:0);
            material.SetFloat("_Reach",sector>=Sector.Reach?1:0);
            material.SetFloat("_Layer",0);material.SetFloat("_Sites",0);
            if(profile==1)nextSurvey=0;
            if(profile==1&&sector>=Sector.Delta)material.SetTexture("_Relief",Resources.Load<Texture2D>("Front/"+sector+"Relief"));
            paper.material=material;
            paper.texture=sheets[index];
        }
        public void Dispose(){if(lots)Object.Destroy(lots);foreach(var m in glass)if(m)Object.Destroy(m);}
    }

    public sealed partial class RadarChart : ScopeGraphic, IPointerDownHandler, IDragHandler
    {
        public BattleCommand command;
        public bool preview,large;
        public BattlePlan plan;
        public RawImage paper;
        Rect r;
        FieldLayout Map=FieldLayout.Mine;
        Vector2 Offset(Vector2 world)=>new(.5f+world.x/Map.ChartWidth,.5f+world.y/Map.ChartDepth);
        public Vector2 At(Vector2 world){
            var o=Offset(world);var size=rectTransform.rect.size;
            return new Vector2(o.x*size.x,(o.y-1)*size.y);
        }
        Vector2 Place(Vector2 world)=>r.min+r.size*Offset(world);
        public void Bind(BattlePlan setup,FieldCharts charts){
            plan=setup;showGuns=false;
            Map=preview?FieldLayout.For(plan):command.Battle.layout;
            charts.Bind(paper,plan.sector,preview?2:large?1:0);
            var layer=(RectTransform)paper.transform.parent;
            layer.localScale=new Vector3(plan.FreeStart?1.25f*layer.rect.height/layer.rect.width:1,1,1);
            SetVerticesDirty();
        }
        public bool GroundUnder(Vector2 cursor,out Vector2 at){
            at=default;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,cursor,null,out var pos))return false;
            var area=rectTransform.rect;if(!area.Contains(pos))return false;
            at=Map.Clamp(new Vector2((pos.x-area.center.x)/area.width*Map.ChartWidth,
                (pos.y-area.center.y)/area.height*Map.ChartDepth));
            return true;
        }
        public int MineUnder(Vector2 cursor){
            return GroundUnder(cursor,out var p)?command.Battle.NearestMine(p):-1;
        }
        public void OnPointerDown(PointerEventData e)=>Touch(e,false);
        public void OnDrag(PointerEventData e)=>Touch(e,true);
        bool tracking;
        void Touch(PointerEventData e,bool drag){
            if(preview||!command||command.Ui.Guide)return;
            if(drag&&!tracking)return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,null,out var pos))return;
            var rect=rectTransform.rect;
            var target=Map.Clamp(new Vector2(((pos.x-rect.xMin)/rect.width-.5f)*Map.ChartWidth,((pos.y-rect.yMin)/rect.height-.5f)*Map.ChartDepth));
            if(!drag)tracking=false;
            bool chaining=large&&command.KeepChart&&(command.Pointing||
                e.button==PointerEventData.InputButton.Right&&command.Selected>0);
            if(e.button==PointerEventData.InputButton.Left){
                if(command.Request!=Support.None)command.CallSupport(target);
                else if(command.Aim!=OrderAim.None)command.Destination(target);
                else {command.LookAt(target);tracking=true;if(!large)return;}
            }else if(e.button==PointerEventData.InputButton.Right&&!drag){
                if(command.Pointing)command.CancelPlace();
                else if(!command.NavalContext(target))command.Send(target,command.Focus!=null&&!command.Focus.building);
            }else return;
            if(large&&command.Ui.MapOpen){
                if(!chaining&&command.Aim!=OrderAim.Expansion&&command.Aim!=OrderAim.Outpost&&command.Aim!=OrderAim.Landing&&command.Aim!=OrderAim.Prospect&&command.Aim!=OrderAim.Charter)command.Ui.ToggleMap();
                else SetVerticesDirty();
            }
        }
        FiringChart firing;
        bool showGuns;
        internal string SurveyGuns(int side){
            showGuns=side>=0;
            if(!showGuns)return null;
            firing??=new FiringChart();
            firing.Observe(command.Battle,side);
            return firing.Reading;
        }
        RangePlate harbourRange;
        void SurveyHarbour(Skirmish s){
            if(!GroundUnder(command.Cursor,out var target))return;
            var dock=s.ExpeditionPort(target);
            if(!dock.Valid){
                for(int i=-1;i<=1;i+=2){
                    var a=Place(target);var d=new Vector2(i*7,7);
                    Stroke(a-d,a+d,4,Dark);Stroke(a-d,a+d,2,Enemy);
                }
                return;
            }
            var origin=Place(dock.sea);
            harbourRange??=new RangePlate(Kind.Shipyard);
            harbourRange.Trace(Map.terrain,dock.sea);
            RangeArea(harbourRange,origin,new Vector2(r.width/Map.ChartWidth,r.height/Map.ChartDepth),
                Mint.Opacity(.17f),Mint.Opacity(.94f));
            Segment(Place(target),origin,Paper,true,false);
            Segment(Place(dock.launch),origin,Aqua,false,false);
            Ring(origin,11,4,Dark,6);Ring(origin,11,2,Mint,6);Dot(origin,5,Aqua);
        }
        RangePlate campRange;
        void SurveyCamp(Skirmish s){
            if(!GroundUnder(command.Cursor,out var aim))return;
            var p=new Vector2(Mathf.Round(aim.x),Mathf.Round(aim.y));
            var origin=Place(p);
            var job=s.CampAt(p);
            if(job!=null){p=job.pad;origin=Place(p);}
            else if(s.CampError(p)!=null){
                for(int i=-1;i<=1;i+=2){
                    var d=new Vector2(i*7,7);
                    Stroke(origin-d,origin+d,4,Dark);Stroke(origin-d,origin+d,2,Enemy);
                }
                return;
            }
            campRange??=new RangePlate(Kind.Relay);
            campRange.Trace(Map.terrain,p);
            RangeArea(campRange,origin,new Vector2(r.width/Map.ChartWidth,r.height/Map.ChartDepth),
                Mint.Opacity(.12f),Mint.Opacity(.93f));
            if(job!=null)return;
            Ring(origin,10,3.6f,Dark,6);Ring(origin,10,1.8f,Paper,6);Dot(origin,5,Aqua);
        }
        void Headquarters(Vector2 p,Color c,float width){
            p=Place(p);
            Ring(p,width*1.04f,width*.18f,Dark,6);
            Ring(p,width,width*.11f,c,6);
            Diamond(p,width*.73f,Dark);Diamond(p,width*.56f,c);
            Dot(p,width*.37f,Dark);
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();pen=vh;
            if(!command||(!preview&&command.Battle==null))return;
            r=rectTransform.rect;
            var map=Map;var battle=command.Battle;
            float zoom=plan.FreeStart?(large?1.65f:.82f):large?2:1;
            if(!preview&&large){
                if(showGuns)FiringArea(firing,r,map);
                if(plan.FreeStart&&command.Aim==OrderAim.Outpost)SurveyCamp(battle);
                if(plan.Sea&&command.Aim==OrderAim.Charter)SurveyHarbour(battle);
                DrawRoutes(battle);
            }
            if(map.Naval){
                var oil=map.terrain.channels.fields;
                for(int i=0;i<oil.Length;i++){
                    var p=Place(oil[i]);
                    var rig=preview?null:battle.Platform(i,battle.player);
                    float scale=large?1.26f:.54f;
                    OilMark(p,scale);
                    if(rig!=null)Ring(p,9.3f*scale,2.4f*scale,rig.side==battle.player?Aqua:Enemy,14);
                }
                if(preview&&!plan.Build)for(int i=0;i<2;i++)DockMark(Place(map.docks[i].sea),large?1.22f:.61f,i==0?Aqua:Enemy);
            }
            for(int i=0;i<map.ore.Length;i++){
                var p=Place(map.ore[i]);
                if(map.Rich(i)){
                    Ring(p,6.3f*zoom,3*zoom,Dark,4);
                    Ring(p,6.3f*zoom,1.1f*zoom,Gold,4);
                }
                if(!preview){
                    var refinery=battle.Refinery(i);
                    bool working=refinery!=null;
                    if(large&&map.Large)DrawCapacity(battle,i,p,refinery);
                    var crew=battle.expeditions[battle.player,i];
                    if(working||crew!=null)Ring(p,8*zoom,1.35f*zoom,working?Aqua:crew.contested?Enemy:Gold,8);
                }
                Diamond(p,4.7f*zoom,Dark);Diamond(p,3.5f*zoom,Gold);
                Dot(p,2*zoom,Dark);
            }
            if(!preview){
                int my=battle.player;
                foreach(var job in battle.outposts)if(job.side==my){
                    var at=Place(job.pad);
                    var c=job.contested?Enemy:job.waiting?Gold:Aqua;
                    Ring(at,8*zoom,3*zoom,Dark,6);Ring(at,8*zoom,1.5f*zoom,c,6);
                    Dot(at,4*zoom,c);
                }
                float pulse=.5f+.5f*Mathf.Sin(FieldTime.Now*4.6f);
                if(battle.radarUntil[my]>battle.time)Ring(Place(battle.sweep[my]),19*r.width/map.ChartWidth,1.2f,Aqua.Opacity(.64f));
                foreach(var unit in battle.units){
                    if(!unit.visible||!unit.alive||unit.kind==Kind.Bastion)continue;
                    var p=Place(unit.pos);var c=unit.side==my?Aqua:Enemy;
                    if(unit.kind==Kind.Shipyard){
                        if(large)DockMark(p,1.15f,c);
                        else {Ring(p,3.4f,2,Dark,5);Ring(p,3.4f,1.5f,c,5);}
                    }else if(unit.kind.Vessel()){
                        float scale=large?5.7f:2.4f;
                        float yaw=unit.heading*Mathf.Deg2Rad;
                        var bow=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw))*scale;
                        var side=new Vector2(bow.y,-bow.x)*.62f;
                        Quad(p+bow,p+side-bow*.64f,p-bow*.35f,p-side-bow*.64f,unit.selected?Color.white:c);
                    }else if(unit.building){
                        Dot(p,7*zoom,Dark);Dot(p,5.5f*zoom,c);Dot(p,2*zoom,Ink);
                    }else{
                        float width=(unit.kind.Infantry()?2.7f:3.6f)*zoom;
                        Dot(p,width+1.4f,Dark);Dot(p,width,unit.selected?Color.white:c);
                    }
                    if(unit.hit>.02f&&unit.side==my)Ring(p,(7+pulse*4)*zoom,1.6f,Fire);
                }
                if(battle.Distress is Troop victim){
                    var p=Place(victim.pos);
                    float radius=(command.Video.Reduced?11:8+6*pulse)*zoom;
                    Ring(p,radius,4,Dark.Opacity(.78f),8);
                    Ring(p,radius,2.3f,Fire,8);
                    Ring(p,5*zoom,1.8f,Gold,4);
                }
                if(command.Ui.SiteFlag is Vector2 local){
                    Ring(Place(local),7*zoom,3,Dark,6);
                    Ring(Place(local),7*zoom,1.8f,Mint,6);
                    Dot(Place(local),3*zoom,Mint);
                }else if(command.Ui.ShowCommon&&battle.rally is Vector2 flag)Ring(Place(flag),5*zoom,1.7f,Mint,4);
                if(battle.infantryFlag[my] is Vector2 foot)Ring(Place(foot),5*zoom,1.8f,Aqua,3);
                if(battle.armourFlag[my] is Vector2 armour)Ring(Place(armour),5*zoom,1.8f,Gold,4);
                if(battle.navalFlag[my] is Vector2 naval)DockMark(Place(naval),large?1.03f:.65f,Mint);
                var lens=command;
                var sw=Place(lens.Ground(Vector2.zero));var ne=Place(lens.Ground(new Vector2(Screen.width,Screen.height)));
                var nw=Place(lens.Ground(new Vector2(0,Screen.height)));var se=Place(lens.Ground(new Vector2(Screen.width,0)));
                Quad(sw,nw,ne,se,Paper.Opacity(large?.029f:.051f));
                var line=Paper.Opacity(large?.75f:.91f);
                Stroke(sw,nw,1.25f,line);Stroke(nw,ne,1.25f,line);
                Stroke(ne,se,1.25f,line);Stroke(se,sw,1.25f,line);
            }
            for(int i=0;i<2;i++){
                if(large){
                    var basePos=Place(map.Base(i));
                    var tint=preview?i==0?Aqua:Enemy:i==battle.player?Aqua:Enemy;
                    Ring(basePos,28,1.2f,tint.Opacity(.66f),32);
                    Ring(basePos,30,3,tint.Opacity(.12f),32);
                }
                bool local=preview?i==0:i==battle.player;
                var basePoint=map.Base(i);
                Headquarters(basePoint,local?Aqua:Enemy,9*zoom);
            }
            for(int i=0;i<(plan.Capture?3:1);i++){
                var p=Place(map.Point(i));
                var post=preview?null:battle.points[i];
                var c=post==null||post.owner<0?ChalkColour:post.owner==battle.player?Aqua:Enemy;
                if(post!=null&&post.contested)c=Gold;
                Diamond(p,7*zoom,Dark);Diamond(p,5.7f*zoom,c);Diamond(p,3.9f*zoom,Ink);
                Dot(p,3.2f*zoom,c);
            }
            if(showGuns)FiringDot(firing,Place(firing.nearest));
            pen=null;
        }
        static readonly Color ChalkColour=new(.89f,.96f,.89f);
    }

    public sealed partial class CommandPanel
    {
        readonly FieldCharts charts=new();
        RadarChart Chart(RectTransform owner,float x,float y,float w,float h,bool large=false,bool preview=false){
            var t=Box(owner,"Terrain chart",x+w*.5f,y+h*.5f,w,h);
            t.pivot=new Vector2(.5f,.5f);
            var paper=Photo(t,0,0,w,h,null);
            var layer=Layer(t,"Radar returns");
            layer.gameObject.AddComponent<RectMask2D>();
            var scope=Layer(layer,"Contacts").gameObject.AddComponent<RadarChart>();
            scope.paper=paper;scope.command=game;scope.preview=preview;scope.raycastTarget=!preview;scope.large=large;
            Frame(t,Edge.Opacity(.75f),1.6f);
            return scope;
        }
    }
}
