using UnityEngine;
using UnityEngine.UI;
using static Strait.Palette;

namespace Strait
{
    // Keep frequent selection, movement and health changes on their own small canvas.
    public sealed class FieldMarks : ScopeGraphic
    {
        public BattleCommand game;
        Rect frame;
        float factor;
        Vector2 OnScreen(Vector2 point,float altitude=0)=>Convert(game.Project(point,altitude));
        Vector2 Buoy(Vector2 p,float h=.18f)=>Convert(game.ProjectSea(p,h));
        Vector2 Convert(Vector2 screen)=>frame.min+screen*factor;
        void Trail(Vector2 a,Vector2 b,Color c){
            var delta=b-a;
            float len=delta.magnitude;
            if(len<1)return;
            var axis=delta/len;
            for(float d=FieldTime.Now*18%19;d<len;d+=19){
                var start=a+axis*d;
                if(!frame.Contains(start))continue;
                var end=start+axis*Mathf.Min(11,len-d);
                Stroke(start,end,3.7f,Dark.Opacity(.72f));
                Stroke(start,end,1.85f,c);
            }
        }
        readonly System.Collections.Generic.List<Vector2> slots=new(Skirmish.UnitLimit),course=new(64);
        float nextProjection;
        Vector2 lastAim;
        Formation lastFormation;
        ushort lastDirection;
        bool lastAppend;
        Skirmish projection;
        void Preview(Skirmish s){
            bool turning=game.SettingFront;
            if(!turning&&!game.Ordering||!game.Aiming||game.Ui.Blocked||game.March&&game.Hover?.side==s.Opponent)return;
            ushort direction=game.FrontCode;
            var aim=turning?game.FormationAnchor:s.layout.Clamp(game.Ground(game.Cursor));
            if(projection!=s||slots.Count!=game.Selected||game.Shape!=lastFormation||lastAppend!=game.Appending||
                FieldTime.Now>=nextProjection||game.Selected<=36&&((lastAim-aim).sqrMagnitude>1.3f||direction!=lastDirection)){
                lastAppend=game.Appending;
                lastDirection=direction;
                s.ShowFormation(aim,game.Shape,slots,lastAppend,direction);
                projection=s;lastFormation=game.Shape;lastAim=aim;nextProjection=FieldTime.Now+(game.Selected>36?.055f:.078f);
            }
            var offset=OnScreen(aim)-OnScreen(lastAim);
            float r=Mathf.Clamp(162/game.Zoom,3.7f,9.8f);
            Color colour=game.March?Gold:game.Aim==OrderAim.Patrol?Mint:Aqua;
            // Orient the ghost footprint exactly as the order will face.
            // Double chevrons denote hulls. Infantry get a smaller round pin.
            var forward=(OnScreen(aim+s.PreviewHeading)-OnScreen(aim)).normalized;
            var across=new Vector2(forward.y,-forward.x);
            for(int i=0;i<slots.Count;i++){
                var p=(i<s.PreviewShips?Buoy(slots[i]):OnScreen(slots[i],.1f))+offset;
                if(!frame.Contains(p))continue;
                if(i<s.PreviewArmour)Hull(p,forward,across,r,colour);
                else{
                    Ring(p,r,4.1f,Dark.Opacity(.85f),8);
                    Ring(p,r,1.9f,colour,8);
                    Dot(p,r*.67f,Paper);
                }
            }
            if(turning){
                Vector2 anchor=OnScreen(aim,.2f),tip=Convert(game.Cursor),d=(tip-anchor).normalized;
                var right=new Vector2(d.y,-d.x);
                tip=anchor+d*Mathf.Clamp((tip-anchor).magnitude,38,153);
                Ring(anchor,9,4.8f,Dark);Ring(anchor,9,2,colour);
                Stroke(anchor+d*9,tip-d*7,7,Dark.Opacity(.83f));
                Stroke(anchor+d*9,tip-d*7,3,colour);
                Quad(tip,tip-d*22+right*12,tip-d*16,tip-d*22-right*12,Dark);
                Quad(tip-d*3,tip-d*19+right*8,tip-d*13,tip-d*19-right*8,colour);
                for(int i=0;i<2;i++){
                    var centre=anchor+right*(i==0?1:-1)*16;
                    Stroke(centre,centre+right*(i==0?1:-1)*19,4,Dark);
                    Stroke(centre,centre+right*(i==0?1:-1)*19,1.6f,colour);
                }
            }
        }
        void Hull(Vector2 p,Vector2 forward,Vector2 across,float r,Color colour){
            var front=forward*(r*2.26f);
            var right=across*(r*1.44f);
            Quad(p+front-right,p+front+right,p-front+right,p-front-right,Dark.Opacity(.7f));
            Quad(p+front*.89f-right*.86f,p+front*.89f+right*.86f,p-front*.89f+right*.86f,p-front*.89f-right*.86f,colour.Opacity(.27f));
            for(int i=-1;i<=1;i+=2){
                var flank=p+right*(.91f*i);
                Stroke(flank+front*.92f,flank-front*.95f,1.55f,colour);
                Stroke(flank-front*.88f,flank-front*.88f-right*(.48f*i),1.85f,colour);
                var wing=right*(.83f*i);
                Stroke(p+front*.86f,p+front*.25f+wing,2.7f,colour);
                Stroke(p+front*.2f,p-front*.34f+wing*.76f,2.3f,Paper);
            }
        }
        void Banner(Vector2 flag,Color tone,bool preview=false,bool nautical=false){
            var p=nautical?Buoy(flag):OnScreen(flag,.13f);
            if(!frame.Contains(p))return;
            float size=preview?34:29;
            Ring(p,9,3.5f,Dark);Ring(p,9,1.6f,tone);
            var mast=p+Vector2.up*size;
            Stroke(p,mast,4.5f,Dark);Stroke(p,mast,2,Paper);
            float wave=game.Video.Reduced?0:Mathf.Sin(FieldTime.Now*6)*1.15f;
            Quad(mast,mast+new Vector2(22,wave-3),mast+new Vector2(17,wave-13),mast-Vector2.up*14,Dark);
            var tip=mast+new Vector2(1,-1);
            Quad(tip,tip+new Vector2(19,wave-3),tip+new Vector2(15,wave-10),tip-Vector2.up*11,tone);
        }
        void Rally(Skirmish map,Troop focus){
            bool sea=focus?.kind==Kind.Shipyard;
            if(game.Ui.ShowFlags){
                if(game.Ui.SiteFlag is Vector2 local)Banner(local,Mint,false,sea);
                else if(game.Ui.ShowCommon&&map.rally is Vector2 flag)Banner(flag,Mint);
                if(map.infantryFlag[map.player] is Vector2 foot)Banner(foot,Aqua);
                if(map.armourFlag[map.player] is Vector2 vehicle)Banner(vehicle,Gold);
                if(map.navalFlag[map.player] is Vector2 navy)Banner(navy,Mint,false,true);
            }
            if(game.ProducerSelected&&map.DestinationFor(focus) is Vector2 point)
                Trail(Convert(game.ProjectUnit(focus,1.5f)),sea?Buoy(point):OnScreen(point,.13f),Mint.Opacity(.76f));
            if(game.PlacingFlag&&game.Aiming&&!game.Ui.Blocked){
                var projected=game.FlagGround(game.Ground(game.Cursor));
                if(game.PlacingProducerFlag&&focus!=null)
                    Trail(Convert(game.ProjectUnit(focus,1.5f)),sea?Buoy(projected):OnScreen(projected,.13f),Paper.Opacity(.72f));
                Banner(projected,game.Aim!=OrderAim.BranchRally?Mint:focus?.kind==Kind.Barracks?Aqua:Gold,true,sea||game.FleetSelected&&game.Aim==OrderAim.Regroup);
            }
        }
        void Patrol(Troop unit){
            var marks=unit.patrol;
            bool sea=unit.kind.Vessel();
            var previous=sea?Buoy(marks[0]):OnScreen(marks[0],.2f);
            int count=marks.Count;
            for(int i=1;i<=count;i++){
                int mark=i%count;
                var p=sea?Buoy(marks[mark]):OnScreen(marks[mark],.2f);
                if(count!=2||i!=2)Trail(previous,p,Mint.Opacity(.79f));
                Ring(p,7,3,Dark,6);Ring(p,7,1.6f,Mint,6);
                if(unit.leg==mark)Diamond(p,3.3f,Paper);
                previous=p;
            }
        }
        void NavalMarks(Skirmish s){
            Vector2 destination=game.Aiming?game.Ground(game.Cursor):Vector2.positiveInfinity;
            int hovered=s.Sea.Oil(destination,6);
            bool highlight=game.Aim==OrderAim.Prospect||game.Blueprint==Kind.Derrick;
            for(int i=0;i<s.Sea.fields.Length;i++){
                var at=s.Sea.fields[i];
                var p=Buoy(at,.77f);
                if(!frame.Contains(p))continue;
                var rig=s.Platform(i,s.player);
                bool focus=hovered==i||highlight;
                if(rig==null){
                    if(game.Zoom>25||focus||game.FleetSelected)OilMark(p,focus?1.35f:.92f);
                    if(focus)Ring(p,15+(game.Video.Reduced?0:Mathf.Sin(FieldTime.Now*5)),1.6f,Gold,24);
                }else if(focus||game.Zoom>48)Ring(p,10,2,rig.side==s.player?Aqua:Enemy,12);
            }
            if(game.Aim==OrderAim.Charter&&game.Aiming&&game.HarbourPreview.Valid){
                var quay=game.HarbourPreview;
                var centre=Buoy(quay.sea);
                var from=Convert(game.Cursor);
                var direction=(centre-from).normalized;
                var side=new Vector2(direction.y,-direction.x);
                var tip=from+direction*34;
                if((centre-from).sqrMagnitude>56*56){
                    Trail(tip,centre,Mint);
                    Quad(tip,tip-direction*13+side*7,tip-direction*10,tip-direction*13-side*7,Mint);
                }
                if(frame.Contains(centre)){
                    var land=OnScreen(quay.land,.3f);
                    var entry=Buoy(quay.launch);
                    Trail(land,centre,Mint);Trail(centre,entry,Aqua);
                    Ring(land,9,3,Dark,6);Ring(land,9,1.65f,Mint,6);
                    Ring(entry,8,3,Dark,6);Ring(entry,8,1.65f,Aqua,6);
                }
            }
            if(game.Aim==OrderAim.Landing&&game.Aiming&&!game.Ui.Blocked){
                // Project only the surveyed shoreline, independent of fogged facilities.
                var c=s.layout.Clamp(destination);
                var site=s.Sea.Beach(c,s.grid.Shore(c));
                if(site.Valid){
                    var landing=OnScreen(site.land,.3f);
                    var berth=Buoy(site.sea);
                    Ring(berth,10,3,Dark);Ring(berth,10,1.65f,Aqua);
                    Ring(landing,9,3,Dark,6);Ring(landing,9,1.65f,Mint,6);
                    Trail(berth,landing,Aqua);Trail(landing,Convert(game.Cursor),Mint);
                }
            }
            foreach(var u in s.units){
                if(!u.alive||u.side!=s.player||!u.selected)continue;
                if(u.HarbourOrder.Valid){
                    var quay=Buoy(u.HarbourOrder.sea);
                    Ring(quay,14,4,Dark,6);Ring(quay,14,2,Mint,6);
                    Trail(Buoy(u.HarbourOrder.launch),quay,Aqua);
                }
                if(u.passage==null)continue;
                var run=u.passage;
                var spot=OnScreen(run.beach.land,.28f);
                var bow=Buoy(run.beach.sea);
                Ring(spot,9,3,Dark,6);Ring(spot,9,1.65f,Mint,6);
                Trail(bow,spot,Aqua);
                if(!run.pickup)Trail(spot,OnScreen(run.inland,.28f),Mint);
                if(pen.currentVertCount>35000)break;
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();if(!game||game.Battle==null)return;
            pen=vh;frame=rectTransform.rect;factor=frame.height/Screen.height;
            var map=game.Battle;
            Preview(map);
            if(map.plan.Sea)NavalMarks(map);
            if(game.Aim==OrderAim.Expansion||map.layout.Large){
                bool claiming=game.Aim==OrderAim.Expansion;
                int hover=game.Aiming?map.NearestMine(game.Ground(game.Cursor)):-1;
                for(int i=0;i<map.layout.ore.Length;i++){
                    var p=OnScreen(map.layout.ore[i],1.6f);
                    if(!frame.Contains(p))continue;
                    var job=map.expeditions[map.player,i];
                    if(!claiming&&job==null&&i!=hover&&game.Zoom<45)continue;
                    var tint=job!=null?job.contested?Enemy:Aqua:map.Refinery(i)!=null?Mint:Gold;
                    float marker=i==hover?14:game.Zoom<45?10:6.5f;
                    Ring(p,marker,4,Dark.Opacity(.88f),4);Ring(p,marker,1.9f,tint,4);
                    if(map.layout.Rich(i))Ring(p,marker*.57f,1.4f,tint,4);
                    if(job!=null){
                        Ring(p,marker+4,1.55f,tint.Opacity(.76f),10);
                        if(job.pad!=Vector2.zero)Trail(p,OnScreen(job.pad,.17f),tint.Opacity(.8f));
                    }
                }
            }
            foreach(var job in map.outposts)if(job.side==map.player){
                var at=OnScreen(job.pad,.39f);
                if(!frame.Contains(at))continue;
                var c=job.contested?Enemy:job.waiting?Gold:Aqua;
                float radius=game.Zoom<45?14:9;
                Ring(at,radius,4.6f,Dark,6);Ring(at,radius,2.2f,c,6);
                Stroke(at+Vector2.up*7,at+Vector2.down*7,2,c);
                Stroke(at+Vector2.left*6,at+Vector2.right*6,2,c);
            }
            if(game.Ui.Recommendation is Vector2 suggestion){
                var p=map.plan.Sea&&map.Sea.Water(suggestion)?Buoy(suggestion):OnScreen(suggestion,.135f);
                if(frame.Contains(p)){
                    float r=18+(game.Video.Reduced?0:3*Mathf.Cos(FieldTime.Now*4));
                    Ring(p,r,4,Dark,4);Ring(p,r,2.2f,Gold,4);
                    Diamond(p,6,Dark);Diamond(p,4,Gold);
                    Stroke(p+Vector2.up*(r+16),p+Vector2.up*(r+5),3,Gold);
                }
            }
            var focus=game.Focus;
            Rally(map,focus);
            if(focus?.patrol!=null)Patrol(focus);
            if(focus!=null&&focus.alive&&!focus.building&&focus.directed&&!focus.Patrolling){
                bool sailing=focus.kind.Vessel();
                var p=Convert(game.ProjectUnit(focus,.35f));var end=sailing?Buoy(focus.goal):OnScreen(focus.goal,.2f);
                map.RouteLine(focus,course);
                for(int i=1;i<course.Count;i++){
                    var next=sailing?Buoy(course[i]):OnScreen(course[i],.2f);
                    Trail(p,next,(focus.advance?Gold:Aqua).Opacity(.79f));
                    p=next;
                }
                Ring(end,6,1.6f,focus.advance?Gold:Aqua,5);
                foreach(var mark in focus.waypoints){
                    bool live=mark.enemy!=null&&mark.enemy.alive&&mark.enemy.visible;
                    var next=live?Convert(game.ProjectUnit(mark.enemy,.2f)):sailing?Buoy(mark.point):OnScreen(mark.point,.2f);
                    Trail(end,next,(mark.fight?Gold:Aqua).Opacity(.79f));end=next;
                    Ring(end,6,1.6f,mark.fight?Gold:Aqua,5);
                }
            }
            foreach(var u in map.units){
                if(!u.alive||!u.visible)continue;
                var mine=u.side==map.player;
                if(u.holding&&u.selected){
                    var home=Convert(game.ProjectUnit(u,.15f));
                    if(frame.Contains(home)){
                        var peg=home-Vector2.up*13;
                        Ring(peg,5,4,Dark,6);Ring(peg,5,2,Mint,6);Band(peg-Vector2.one*1.5f,3,3,Paper);
                    }
                }
                if(!u.selected&&!u.constructing&&u!=game.Hover&&u.hit<=0&&(u.hp==u.spec.hp||!mine))continue;
                float altitude=u.building?(u.kind==Kind.Sentry?3.6f:u.kind==Kind.Bastion?6:5.4f):
                    u.kind.Infantry()?2.3f:2.65f;
                var pos=Convert(game.ProjectUnit(u,altitude))+Vector2.up*8;
                if(!frame.Contains(pos))continue;
                bool compact=!u.building&&u!=game.Hover&&u!=focus&&
                    (game.Zoom>29||game.Zoom>20&&game.Selected>17);
                if(compact&&u.hp==u.spec.hp&&!u.constructing&&u.kind!=Kind.Ferry)continue;
                float width=(u.building?82:u.kind.Infantry()?31:48)*Mathf.Clamp(15/game.Zoom,.71f,1.32f);
                if(compact)width=u.kind.Infantry()?12:19;
                var start=new Vector2(Mathf.Round(pos.x-width/2),Mathf.Round(pos.y));
                width=Mathf.Round(width);
                float pct=(float)u.hp/u.spec.hp;
                float border=compact?1.1f:1.6f;
                float height=compact?2.4f:4;
                Band(start-Vector2.one*border,width+border*2,height+border*2,Dark.Opacity(.89f));
                var tone=!mine?Enemy:pct<.29f?Fire:pct<.56f?Gold:Mint;
                Band(start,width*pct,height,tone);
                if(u.kind==Kind.Ferry&&mine&&u.Load>0){
                    Band(start+new Vector2(-1,-6),width+2,5,Dark);
                    for(int j=0;j<u.Load;j++)Band(start+new Vector2(j*(width/8),-5),width/8-.6f,3,Aqua);
                }
                if(u.constructing)Band(start-Vector2.up*4,width*u.ready,2.2f,Aqua);
                if(u.repair){
                    Band(start+new Vector2(-11,1),7,2,Mint);Band(start+new Vector2(-8.5f,-1.5f),2,7,Mint);
                }
                if(u.selected&&game.Zoom<18){
                    Band(start+new Vector2(-4,0),1.5f,4,Aqua);Band(start+new Vector2(width+2.5f,0),1.5f,4,Aqua);
                }
            }
            if(game.Dragging){
                var a=Convert(game.Anchor);var b=Convert(game.Cursor);
                var c=new Vector2(a.x,b.y);var d=new Vector2(b.x,a.y);
                Quad(a,c,b,d,Aqua.Opacity(.103f));
                Stroke(a,c,1.45f,Aqua);Stroke(c,b,1.45f,Aqua);Stroke(b,d,1.45f,Aqua);Stroke(d,a,1.45f,Aqua);
            }
            pen=null;
        }
    }
}
