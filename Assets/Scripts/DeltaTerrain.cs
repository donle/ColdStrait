using UnityEngine;

namespace Strait
{
    public enum Surface : byte { Ground, Road, Marsh, River, Bridge, Ford, Rock }

    // Shared geometry for the height material, bridge piers, minimap, navigation and build tests.
    // The east bank is a half-turn of the west bank. River width includes both shallow shelves.
    public static class DeltaTerrain
    {
        public const float Span=18;
        public static float Lane(int i)=>i*49;
        public static float Width(int i)=>i==0?22:15;
        public static float Pier(int side,int lane)=>side*(32+2*side*lane);
        // Codes 1–5 run south to north along the west river. Codes
        // 6–10 follow the same convention on the east river.
        public static Vector2 Passage(int code){
            int river=code<=5?-1:1,gate=(code-1)%5-2;
            if((gate&1)==0)return new Vector2(Pier(river,gate/2),Lane(gate/2));
            float depth=gate*river>0?25:-26;
            return new Vector2(Channel(depth),depth)*river;
        }
        public static float Channel(float z){
            float a=Mathf.Abs(z);
            float t=Mathf.Clamp01((a-12)/28);
            float sweep=Mathf.SmoothStep(0,1,t);
            float ripple=Mathf.Max(0,1-Mathf.Abs(a-26)*.07143f);
            return 32+(z<0?-1:1)*(2*sweep+2.8f*ripple)
                   +Mathf.Clamp((a-58)*.32f,0,6)*Mathf.Sin(z*.09f);
        }
        public static float Bank(Vector2 p) {
            int side=p.x<0?-1:1;
            float z=p.y*side;
            float r=Mathf.Min(Mathf.Abs(z),Mathf.Abs(Mathf.Abs(z)-49));
            float edge=Mathf.Clamp01((r-8)*.22f);
            return Mathf.Abs(Mathf.Abs(p.x)-Channel(z))-5.65f-
                edge*(.85f*Mathf.Sin(z*.52f)+.44f*Mathf.Sin(z*1.11f));
        }
        // Two approaches control the outer bridges. B and C are on a second,
        // smaller pair of plateaus. The riverbeds and all crossings remain level.
        public static float Height(Vector2 p){
            if(p.y<0)p=-p;
            if(p.y<29||p.y>67)return 0;
            static float Bluff(float x,float y,float radius){
                x=Mathf.Max(x,0);y=Mathf.Max(y,0);
                float d=x*x+y*y;
                if(d>=radius*radius)return 0;
                if(d<.0001f)return 1;
                float t=Mathf.Sqrt(d)/radius;
                return 1-t*t*(3-2*t);
            }
            float approach=Bluff(Mathf.Abs(p.x+65)-6,Mathf.Abs(p.y-48)-5.5f,12);
            float relay=Bluff(Mathf.Abs(p.x+4)-5.5f,Mathf.Abs(p.y-49)-5.5f,9);
            return approach*2.72f+relay*2.21f;
        }
        public static Vector3 Normal(Vector2 p){
            if(Mathf.Abs(p.y)<28||Mathf.Abs(p.y)>68)return Vector3.up;
            return new Vector3(Height(p-Vector2.right)-Height(p+Vector2.right),2,
                Height(p-Vector2.up)-Height(p+Vector2.up)).normalized;
        }
        public static bool Level(Vector2 p,float r){
            if(Mathf.Abs(p.y)<24||Mathf.Abs(p.y)>72)return true;
            float h=Height(p);
            for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)
                if(Mathf.Abs(Height(p+new Vector2(x*r,z*r))-h)>.26f)return false;
            return true;
        }
        public static float Coast(Vector2 p){
            var a=p.x<0?-p:p;
            float north=83.5f-Mathf.Abs(p.y)+Mathf.Sin(a.x*.137f)*2.18f+
                Mathf.Sin(a.x*.473f)*.87f+Mathf.Sin(a.x*.812f)*.63f;
            float west=118.5f-Mathf.Abs(p.x)+Mathf.Sin(a.y*.145f)*2.21f+
                Mathf.Sin(a.y*.319f)*.78f+Mathf.Sin(a.y*.682f)*.73f;
            float edge=Mathf.Min(north,west);
            float corner=Mathf.Max(0,10-Mathf.Abs(north-west));
            return Mathf.Min(Bank(p),edge-corner*corner*.029f);
        }
        public static float Deck(Vector2 p) {
            int lane=Mathf.Clamp(Mathf.RoundToInt(p.y/49),-1,1);
            int side=p.x<0?-1:1;
            return Mathf.Max(Mathf.Abs(p.x-Pier(side,lane))-Span*.5f,
                             Mathf.Abs(p.y-Lane(lane))-Width(lane)*.5f);
        }
        public static float Shallows(Vector2 p){
            float z=p.y*(p.x<0?-1:1);
            return Mathf.Min(Mathf.Abs(z-25),Mathf.Abs(z+26))-5.75f;
        }
        static float Segment(Vector2 p,float ax,float az,float bx,float bz) {
            float dx=bx-ax,dz=bz-az,x=p.x-ax,z=p.y-az;
            float t=Mathf.Clamp01((x*dx+z*dz)/(dx*dx+dz*dz));
            x-=dx*t;z-=dz*t;
            return Mathf.Sqrt(x*x+z*z);
        }
        public static float Road(Vector2 p){
            if(p.x>0)p=-p;
            float d=Mathf.Min(Segment(p,-95,-5,-58,0)-3.8f,Segment(p,-58,0,0,0)-3.8f);
            d=Mathf.Min(d,Mathf.Min(Segment(p,-89,49,0,49)-3.1f,Segment(p,-88,-49,0,-49)-3.1f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,-80,49,-78,13)-2.55f,Segment(p,-78,13,-67,1)-2.55f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,-84,-49,-83,-26)-2.5f,Segment(p,-83,-26,-70,-1)-2.5f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,-58,0,-49,18)-2.1f,Segment(p,-49,18,-51,49)-2.1f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,-58,-49,-57,-20)-2.3f,Segment(p,-57,-20,-61,0)-2.3f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,0,0,-2,20)-2.3f,Segment(p,-2,20,-9,42)-2.3f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,-9,42,0,49)-2.3f,Segment(p,0,0,2,-20)-2.3f));
            d=Mathf.Min(d,Mathf.Min(Segment(p,2,-20,9,-42)-2.3f,Segment(p,9,-42,0,-49)-2.3f));
            // A bellmouth carries paved surface speed out to every usable
            // lane on the span. Mirror automatically on the eastern approach.
            int lane=Mathf.Clamp(Mathf.RoundToInt(p.y/49),-1,1);
            float distance=Mathf.Abs(p.x-Pier(-1,lane))-Span*.5f;
            if(distance<13){
                float outer=Width(lane)*.5f-.42f;
                float edge=Mathf.SmoothStep(outer,lane==0?3.8f:3.1f,distance/(lane==0?13:10));
                d=Mathf.Min(d,Mathf.Abs(p.y-Lane(lane))-edge);
            }
            return d;
        }
        public static float Wetland(Vector2 p) {
            if(p.x>0)p=-p;
            float r=Mathf.Min(Segment(p,-75,59,-60,56)-6.5f,Segment(p,-21,-18,-10,-23)-5);
            r=Mathf.Min(r,Mathf.Min(Segment(p,-68,-16,-52,-25)-5.2f,Segment(p,-95,19,-88,24)-4.5f));
            r=Mathf.Min(r,Mathf.Min(Segment(p,-16,40,-12,43)-4,Segment(p,-44,-60,-40,-69)-5));
            return r+1.1f*Mathf.Sin(p.y*.64f+p.x*.2f)+.6f*Mathf.Cos(p.x*.82f);
        }
        public static Surface At(Vector2 p) {
            float bank=Bank(p);
            if(Deck(p)<=0){
                int lane=Mathf.RoundToInt(p.y/49);
                return Mathf.Abs(p.y-Lane(lane))>Width(lane)*.5f-.9f?Surface.River:Surface.Bridge;
            }
            if(bank<.95f)return Shallows(p)<=-.65f?Surface.Ford:Surface.River;
            if(Road(p)<=0)return Surface.Road;
            if(Wetland(p)<0||bank<2.1f)return Surface.Marsh;
            return Surface.Ground;
        }
        public static bool CanBuild(Vector2 p,float radius) =>
            Bank(p)>radius+1.4f && Deck(p)>radius+.4f && Wetland(p)>radius*.5f;
    }
}
