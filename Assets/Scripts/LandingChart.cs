using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Strait.Palette;

namespace Strait
{
    // The map is itself the input surface. Its native aspect ratio matches
    // the one-metre survey, so circles and distances stay true on every screen.
    public sealed class LandingChart : ScopeGraphic,IPointerDownHandler,IDragHandler,IPointerMoveHandler,IPointerExitHandler
    {
        public System.Action<int,int> place;
        public System.Action<int,float> point;
        public int active;
        public int distance {get;private set;}
        // Compress neighbouring candidate cells into strips. Repaint only
        // when the home base or the strategy changes, never on pointer motion.
        readonly List<Vector3> spans=new(1024);
        readonly RangePlate[] links={new(Kind.Bastion),new(Kind.Bastion)};
        int cachedBase;
        Tideway seaRoute;
        FiringChart firing;
        bool OilSelected=>plan.Sea&&objective>=30&&objective<40;
        bool GunSelected=>plan.Sea&&objective>=40;
        public int HomeDistance=>field.Naval?Mathf.RoundToInt((field.Base(0)-field.docks[0].sea).magnitude):0;
        Approach cachedFilter;
        public int Candidates{get;private set;}
        public bool ShowingCandidates{get;private set;}
        public void PreviewRivals(bool visible,Approach filter){
            if(field==null)return;
            int home=field.terrain.Drop(plan,0);
            bool stale=home!=cachedBase||filter!=cachedFilter;
            if(visible==ShowingCandidates&&(!visible||!stale))return;
            ShowingCandidates=visible;
            if(visible&&stale){
                cachedBase=home;cachedFilter=filter;
                var t=field.terrain;
                spans.Clear();Candidates=0;
                int first=0,last=-1;
                void Flush(){
                    if(first==0)return;
                    var p=ReachTerrain.Position(first);
                    spans.Add(new Vector3(p.x,p.y,last-first+1));
                }
                for(int i=0;i<t.Count;i++){
                    int cell=t.Site(i);
                    if(!t.Match(home,cell,filter))continue;
                    if(cell!=last+1){Flush();first=cell;}
                    last=cell;Candidates++;
                }
                Flush();
            }
            SetVerticesDirty();
        }
        void DrawRivals(){
            float metre=r.width/field.ChartWidth;
            var tint=Enemy.Opacity(.47f);
            foreach(var span in spans){
                var p=ToPlate(new Vector2(span.x-.5f,span.y-.5f));
                Band(p,metre*span.z,metre,tint);
                if(Candidates>8)continue;
                var centre=p+new Vector2(metre*span.z*.5f,metre*.5f);
                Ring(centre,12,4,Dark,8);
                Ring(centre,12,2,Enemy,8);
            }
        }
        readonly List<Vector2> route=new(96),fromHome=new(96),fromRival=new(96);
        int objective=-1;
        Vector2 meeting;
        public string Comparison{get;private set;}
        public int FriendlyRoute{get;private set;}
        public int RivalRoute{get;private set;}
        FieldLayout field;
        BattlePlan plan;
        int hover;
        Vector2 cursor;
        bool inside;
        Rect r;
        Vector2 ToPlate(Vector2 p)=>r.center+p*(r.width/(ReachTerrain.X*2));
        public Vector2 Pin(Vector2 p){
            var size=rectTransform.rect.size;
            return new Vector2(size.x*.5f,-size.y*.5f)+p*(size.x/(ReachTerrain.X*2));
        }
        public void Display(BattlePlan current){
            if(plan.sector!=current.sector)cachedBase=0;
            plan=current;
            field=FieldLayout.For(current);
            distance=Measure(route,field.Base(0),field.Base(1));
            int item=inside?ObjectiveAt(cursor):-1;
            SetObjective(item,true);SetVerticesDirty();
        }
        int Measure(List<Vector2> line,Vector2 start,Vector2 end){
            ShoreGuide.For(field,plan.Capture).Plot(line,start,end,0);
            float length=0;
            foreach(var p in line){length+=(p-start).magnitude;start=p;}
            return Mathf.RoundToInt(length);
        }
        int ObjectiveAt(Vector2 p){
            int nearest=-1;
            float best=6*6;
            int n=field.ore.Length;
            for(int i=0;i<n+(plan.Capture?3:1);i++){
                var site=i<n?field.ore[i]:field.Point(i-n);
                float d=(site-p).sqrMagnitude;
                if(d>=best)continue;
                best=d;nearest=i;
            }
            if(plan.Sea){
                int oil=field.terrain.channels.Oil(p,6);
                if(oil>=0)return 30+oil;
                for(int i=0;i<2;i++)if((field.Base(i)-p).sqrMagnitude<=49)return 40+i;
            }
            return nearest;
        }
        // Hover over a mine or tower to compare both approaches. Draw
        // guide routes from terrain only. No troops, fog or rally state.
        int SailingDistance(List<Vector2> line,int side){
            seaRoute??=new Tideway(field.terrain.channels);
            var origin=field.docks[side].launch;
            seaRoute.Route(origin,meeting,line);
            line.Reverse();
            float length=0;
            foreach(var p in line){length+=(p-origin).magnitude;origin=p;}
            return Mathf.RoundToInt(length);
        }
        void SetObjective(int key,bool force=false){
            if(objective==key&&!force)return;
            objective=key;
            if(key<0){Comparison=null;FriendlyRoute=RivalRoute=0;return;}
            if(GunSelected){
                FriendlyRoute=RivalRoute=0;
                firing??=new FiringChart();
                firing.Plan(field,key-40,!plan.Build);
                meeting=firing.nearest;Comparison=firing.Reading;
                return;
            }
            int n=field.ore.Length;
            meeting=OilSelected?field.terrain.channels.fields[key-30]:key<n?field.ore[key]:field.Point(key-n);
            FriendlyRoute=OilSelected?SailingDistance(fromHome,0):Measure(fromHome,field.Base(0),meeting);
            RivalRoute=OilSelected?SailingDistance(fromRival,1):Measure(fromRival,field.Base(1),meeting);
            string name=OilSelected?$"油田 {key-29:00}   航程":key>=n?(plan.Capture?"中继塔  "+"ABC"[key-n]:"中继塔"):key==0?"我方主矿":key==1?"对手主矿":
                $"{key+1:00} 号"+(field.Rich(key)?"富矿":"矿脉");
            int difference=RivalRoute-FriendlyRoute;
            string edge=Mathf.Abs(difference)<=3?"路程接近":
                (difference>0?"我方":"对手")+"近 "+Mathf.Abs(difference)+" 米";
            Comparison=$"{name}    /    我方 {FriendlyRoute} 米     对手 {RivalRoute} 米    /    {edge}";
        }
        protected override void OnDisable(){
            inside=false;hover=0;SetObjective(-1);base.OnDisable();
        }
        public void OnPointerDown(PointerEventData e)=>Read(e,true);
        public void OnDrag(PointerEventData e)=>Read(e,true);
        public void OnPointerMove(PointerEventData e)=>Read(e,false);
        public void OnPointerExit(PointerEventData e){
            inside=false;hover=0;SetObjective(-1);point?.Invoke(0,0);SetVerticesDirty();
        }
        void Read(PointerEventData e,bool set){
            if(field==null||e.button==PointerEventData.InputButton.Middle)return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,null,out var local))return;
            var rect=rectTransform.rect;
            if(!rect.Contains(local))return;
            var aim=(local-rect.center)*(field.ChartWidth/rect.width);
            int subject=set||e.dragging?-1:ObjectiveAt(aim);
            bool changed=!inside||objective!=subject||(aim-cursor).sqrMagnitude>.09f;
            if(changed){
                bool comparing=subject!=objective;
                inside=true;cursor=aim;
                SetObjective(subject);
                int id=field.terrain.Nearest(aim);
                if(id!=hover||comparing){
                    hover=id;
                    point?.Invoke(id,(ReachTerrain.Position(id)-aim).magnitude);
                }
                SetVerticesDirty();
            }
            if(set&&hover!=0)place?.Invoke(e.button==PointerEventData.InputButton.Right?1:active,hover);
        }
        void Post(Vector2 centre,Color color){
            Ring(centre,17,5,Dark,6);
            Ring(centre,17,2.4f,color,6);
            Diamond(centre,14,Dark);
            Diamond(centre,10,color);Diamond(centre,6,Ink);Dot(centre,5,Color.white);
            for(int i=0;i<4;i++){
                var axis=i%2==1?Vector2.up:Vector2.right;
                if(i>1)axis=-axis;
                Stroke(centre+axis*19,centre+axis*26,4,Dark);
                Stroke(centre+axis*19,centre+axis*26,2,color);
            }
        }
        void Road(List<Vector2> line,int source,Color tint,float width,bool dashed=false){
            Vector2 last=ToPlate(OilSelected?field.docks[source].launch:field.Base(source));
            float distance=0;
            foreach(var p in line){
                var next=ToPlate(p);
                var d=next-last;
                float length=d.magnitude;
                if(length<.001f)continue;
                if(!dashed)Stroke(last,next,width,tint);
                else{
                    // Carry the dash phase between bends so a winding route
                    // does not turn into a sequence of almost invisible dots.
                    for(float t=-(distance%11);t<length;t+=11){
                        float lo=Mathf.Max(t,0),hi=Mathf.Min(t+6.5f,length);
                        if(hi>lo)Stroke(last+d*(lo/length),last+d*(hi/length),width,tint);
                    }
                }
                distance+=length;last=next;
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();if(field==null)return;
            pen=vh;r=rectTransform.rect;
            if(ShowingCandidates)DrawRivals();
            Color grad=Aqua.Opacity(.072f);
            for(int i=-7;i<=7;i++)for(int j=-6;j<=6;j++){
                var c=ToPlate(new Vector2(i*22,j*22));
                Stroke(c-Vector2.right*3,c+Vector2.right*3,1.25f,grad);
                Stroke(c-Vector2.up*3,c+Vector2.up*3,1.25f,grad);
            }
            for(int side=0;side<2;side++){
                var hq=field.Base(side);
                links[side].Trace(field.terrain,hq);
                var color=side==0?Aqua:Enemy;
                RangeArea(links[side],ToPlate(hq),Vector2.one*(r.width/field.ChartWidth),
                    color.Opacity(.14f),color.Opacity(.68f));
            }
            if(GunSelected)FiringArea(firing,r,field);
            else if(objective<0){
                Road(route,0,Dark.Opacity(.68f),4.8f);
                Road(route,0,Paper.Opacity(.88f),2,true);
            }else{
                Road(fromHome,0,Dark.Opacity(.82f),6);
                Road(fromRival,1,Dark.Opacity(.82f),6);
                Road(fromHome,0,Aqua,2.8f);
                Road(fromRival,1,Enemy,3.1f,true);
            }
            if(plan.Sea){
                foreach(var oil in field.terrain.channels.fields)OilMark(ToPlate(oil),1.15f);
                for(int i=0;i<2;i++){
                    var yard=field.docks[i];
                    var color=i==0?Aqua:Enemy;
                    var p=ToPlate(yard.sea);
                    Stroke(ToPlate(field.Base(i)),p,1.6f,color.Opacity(.72f));
                    DockMark(p,1.15f,color);
                }
            }
            for(int i=0;i<field.ore.Length;i++){
                var p=ToPlate(field.ore[i]);
                bool rich=field.Rich(i);
                if(rich){Ring(p,10,4,Dark,4);Ring(p,10,1.8f,Gold,4);}
                Diamond(p,7,Dark);Diamond(p,4.9f,Gold);Dot(p,2.9f,Dark);
            }
            for(int i=0;i<(plan.Capture?3:1);i++){
                var p=ToPlate(field.Point(i));
                Ring(p,10,5,Dark,3);Ring(p,10,2.4f,Mint,3);Dot(p,5,Color.white);
            }
            for(int i=0;i<2;i++){
                var centre=ToPlate(field.Base(i));
                var tint=i==0?Aqua:Enemy;
                int site=field.terrain.Drop(plan,i);
                if(!plan.Build){
                    for(int n=0;n<5;n++){
                        if(n==1)continue;
                        var v=ToPlate(field.terrain.Lot(site,n));
                        Dot(v,10,Dark);Dot(v,7,tint);Dot(v,4,Dark);
                        if(n==0)Stroke(v,ToPlate(field.ore[i]),2.6f,Gold);
                    }
                }
                Post(centre,tint);
            }
            if(objective>=0){
                var p=ToPlate(meeting);
                if(GunSelected)FiringDot(firing,p);
                else{Ring(p,16,4,Dark,12);Ring(p,16,2,Paper,12);}
            }else if(inside&&hover!=0){
                var q=ToPlate(ReachTerrain.Position(hover));
                var raw=ToPlate(cursor);
                Stroke(raw,q,1.6f,Paper.Opacity(.55f));
                Ring(q,14,3,Dark,8);Ring(q,14,1.55f,Paper,8);
                Dot(q,4,Paper);
            }
            pen=null;
        }
    }
}
