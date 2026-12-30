using UnityEngine;
using UnityEngine.UI;

namespace Strait
{
    public enum Sign {
        Badge, Target, Tower, Plant, Shield, Map, Back, Forward, Squad, Adjust,
        Scan, Medic, March, Stop, Group, Cash, Power, Flag, Pause, Speed, Lock,
        Home, Book, Close, Play, Rival, Star, Clock, Retire, Exit, Volume, Return, Plus, Minus, Save, Ferry, Patrol, Muster, Oil, Anchor
    }

    // Field glyphs in a common 32-unit coordinate space. No dependency on OS symbol fonts.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Insignia : MaskableGraphic
    {
        public Sign symbol;
        VertexHelper mesh;
        float scale;
        Vector2 origin;
        Vector2 P(float x,float y)=>origin+new Vector2(x,32-y)*scale;
        void Stroke(float x,float y,float ex,float ey,float thickness=2.25f){
            Vector2 a=P(x,y),b=P(ex,ey),v=(b-a).normalized;
            float radius=Mathf.Max(.77f,scale*thickness*.48f);
            float length=(b-a).magnitude,extra=radius+1;
            Vector2 d=new Vector2(-v.y,v.x)*extra;
            int i=mesh.currentVertCount;
            var stroke=UIVertex.simpleVert;stroke.color=color;
            for(int corner=0;corner<4;corner++){
                float along=corner<2?-extra:length+extra;
                int side=corner==0||corner==3?-1:1;
                stroke.position=a+v*along+d*side;
                stroke.uv0=new Vector4(along,side*extra,length,radius);mesh.AddVert(stroke);
            }
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }
        void Line(params float[] p){
            for(int j=0;j<p.Length-2;j+=2)Stroke(p[j],p[j+1],p[j+2],p[j+3]);
        }
        void Arc(float x,float y,float r,float from=0,float to=360,float width=2){
            int n=Mathf.CeilToInt((to-from)/15);
            for(int j=0;j<n;j++){
                float a=Mathf.Lerp(from,to,(float)j/n)*Mathf.Deg2Rad,b=Mathf.Lerp(from,to,(j+1f)/n)*Mathf.Deg2Rad;
                Stroke(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r,width);
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            mesh=vh;mesh.Clear();
            Rect r=rectTransform.rect;scale=Mathf.Min(r.width,r.height)/32;origin=r.center-Vector2.one*(scale*16);
            switch(symbol){
                case Sign.Badge:
                    Stroke(2,15,17,5,4.4f);Stroke(15,5,30,15,4.4f);
                    Stroke(2,24,17,14,4.4f);Stroke(15,14,30,24,4.4f);
                    Stroke(13,25,19,25,4.3f);break;
                case Sign.Target:
                    Arc(16,16,10);Arc(16,16,2,0,360,3);
                    Stroke(16,1,16,10);Stroke(16,22,16,31);Stroke(1,16,10,16);Stroke(22,16,31,16);break;
                case Sign.Tower:
                    Arc(16,11,2,0,360,2.5f);
                    for(int j=0;j<2;j++){Arc(16,11,7+j*5,-45,45);Arc(16,11,7+j*5,135,225);}
                    Line(9,30,16,12,23,30);Stroke(11,24,21,24);break;
                case Sign.Plant:
                    Line(3,27,3,14,11,9,11,15,19,10,19,15,22,15,23,4,27,4,29,27,2,27);
                    for(int j=0;j<3;j++)Stroke(8+j*6,19,8+j*6,23,3);break;
                case Sign.Shield:
                    Line(3,7,16,3,29,7,27,20,23,25,16,29,9,25,5,20,3,6);
                    Stroke(10,17,16,11,3);Stroke(16,11,22,17,3);Stroke(16,12,16,23,3);break;
                case Sign.Map:
                    Line(3,7,11,3,21,7,29,3,29,25,21,29,11,25,3,29,3,6);
                    Stroke(11,3,11,25);Stroke(21,7,21,29);break;
                case Sign.Return:Stroke(5,16,29,16,2.7f);goto case Sign.Back;
                case Sign.Back:Stroke(18,5,7,16,3);Stroke(7,16,18,27,3);break;
                case Sign.Forward:Stroke(13,5,24,16,3);Stroke(24,16,13,27,3);break;
                case Sign.Squad:
                    Arc(16,10,5);Arc(16,28,9,180,360,3);
                    Arc(6,13,3,100,295);Arc(26,13,3,-115,80);
                    Arc(7,24,5,180,260);Arc(25,24,5,-80,0);break;
                case Sign.Adjust:
                    for(int j=0;j<3;j++){
                        int y=7+j*9,x=j==0?11:j==1?22:15;
                        Stroke(3,y,x-3,y);Stroke(x+3,y,29,y);Arc(x,y,3);
                    }break;
                case Sign.Scan:
                    Arc(16,16,12);Arc(16,16,7,-25,215);
                    Stroke(16,16,27,5);Arc(16,16,1,0,360,3);Arc(10,12,1,0,360,2);break;
                case Sign.Medic:
                    Stroke(16,5,16,27,7);Stroke(5,16,27,16,7);break;
                case Sign.March:
                    Line(3,27,14,16,6,11,28,4,21,26,16,18,5,29,3,27);Stroke(16,16,28,4);break;
                case Sign.Patrol:
                    Arc(16,16,11,-142,-32);Arc(16,16,11,38,148);
                    Line(17,4,25,10,16,11);Line(15,28,7,22,16,21);break;
                case Sign.Muster:
                    Arc(16,16,3);Line(3,3,10,10);Line(4,10,10,10,10,4);
                    Line(29,29,22,22);Line(28,22,22,22,22,28);
                    Line(29,3,22,10);Line(22,4,22,10,28,10);
                    Line(3,29,10,22);Line(4,22,10,22,10,28);break;
                case Sign.Stop:
                    Line(11,4,21,4,28,11,28,21,21,28,11,28,4,21,4,11,11,4);Stroke(9,16,23,16,4);break;
                case Sign.Group:
                    for(int i=0;i<3;i++){
                        int x=6+i*10,y=i==1?7:17;
                        Line(x-4,y+6,x,y,x+4,y+6,x,y+4,x-4,y+6);Stroke(x,y+5,x,y+9);
                    }break;
                case Sign.Cash:
                    Line(5,10,16,4,28,10,16,16,5,10);Line(5,16,16,22,28,16);Line(5,22,16,28,28,22);break;
                case Sign.Power:
                    Line(17,3,8,18,15,18,12,29,25,12,17,12,21,3,17,3);Stroke(18,7,14,16,3);break;
                case Sign.Flag:
                    Line(6,29,6,4,16,4,20,7,28,7,28,20,19,20,15,17,6,17);Stroke(3,28,16,28);break;
                case Sign.Pause:Stroke(11,6,11,26,5);Stroke(21,6,21,26,5);break;
                case Sign.Speed:Line(4,6,14,16,4,26);Line(15,6,25,16,15,26);break;
                case Sign.Lock:
                    Line(6,13,26,13,26,28,6,28,6,12);Arc(16,13,7,180,360);Stroke(16,18,16,24,3);break;
                case Sign.Home:
                    Line(2,16,16,4,30,16);Line(7,13,7,27,25,27,25,13);Stroke(16,19,16,27,5);break;
                case Sign.Book:
                    Line(3,5,11,5,16,8,21,5,29,5,29,25,21,25,16,28,11,25,3,25,3,4);Stroke(16,8,16,28);
                    Stroke(6,11,13,13);Stroke(6,16,13,18);break;
                case Sign.Close:Stroke(7,7,25,25,3);Stroke(7,25,25,7,3);break;
                case Sign.Play:Line(8,4,26,16,8,28,8,3);Stroke(13,11,13,21,4);break;
                case Sign.Rival:
                    for(int j=0;j<2;j++){
                        int a=j==0?1:-1,x=j==0?0:32;
                        Line(x+4*a,4,x+11*a,6,x+26*a,23,x+23*a,26,x+6*a,11,x+4*a,4);
                        Stroke(x+16*a,26,x+26*a,16,3);Stroke(x+22*a,22,x+29*a,29,3);
                    }break;
                case Sign.Star:
                    Line(16,2,20,11,30,12,23,19,25,29,16,24,7,29,9,19,2,12,12,11,16,2);break;
                case Sign.Oil:
                    Line(16,3,8,14,7,20,10,26,16,29,22,26,25,20,24,14,16,3);
                    Line(11,19,12,22,16,24);break;
                case Sign.Anchor:
                    Arc(16,6,4);Stroke(16,10,16,28,3);Stroke(9,14,23,14,3);
                    Line(4,18,7,24,16,29,25,24,28,18);Line(3,24,4,18,10,20);Line(22,20,28,18,29,24);break;
                case Sign.Ferry:
                    Line(2,18,29,18,23,25,7,25,2,18);
                    Line(8,17,8,11,21,11,24,17);
                    Line(12,11,12,6,17,6,17,11);
                    Stroke(3,29,28,29);break;
                case Sign.Clock:Arc(16,17,11);Line(16,9,16,17,22,19);Stroke(12,2,20,2);break;
                case Sign.Retire:
                    Line(5,8,27,8,24,28,8,28,5,8);Stroke(2,8,30,8);Stroke(12,4,20,4);Stroke(13,13,13,23);Stroke(19,13,19,23);break;
                case Sign.Exit:Line(16,5,5,5,5,27,16,27);Line(21,9,28,16,21,23);Stroke(12,16,28,16);break;
                case Sign.Volume:Line(3,12,9,12,16,6,16,26,9,20,3,20,3,12);Arc(15,16,8,-45,45);Arc(15,16,13,-45,45);break;
                case Sign.Plus:Stroke(16,5,16,27,3);goto case Sign.Minus;
                case Sign.Minus:Stroke(5,16,27,16,3);break;
                case Sign.Save:Line(4,4,24,4,28,8,28,28,4,28,4,3);Line(10,4,10,12,21,12,21,4);Line(9,28,9,18,23,18,23,28);break;
            }
            mesh=null;
        }
    }
}
