using System;
using System.Collections.Generic;
using UnityEngine;
using static Strait.Hydrography;

namespace Strait
{
    // Forecast from public terrain and observed structures only. In particular
    // never read the live navigation grid, which also contains hidden works.
    public sealed class FiringChart
    {
        readonly byte[] mask=new byte[N];
        public readonly List<Vector3> bands=new(64);
        public Vector2 target{get;private set;}
        public Vector2 nearest{get;private set;}
        public float gap{get;private set;}
        public string Reading{get;private set;}
        public void Plan(FieldLayout field,int side,bool built){
            Array.Copy(field.terrain.channels.prices,mask,N);
            if(built)foreach(var yard in field.docks)Tideway.Block(mask,yard.sea,Kind.Shipyard);
            GunApproach(field.Base(side),side==0);
        }
        public void Observe(Skirmish game,int side){
            Array.Copy(game.Sea.prices,mask,N);
            foreach(var unit in game.units)
                if(unit.alive&&unit.visible&&unit.kind.Offshore())Tideway.Block(mask,unit.pos,unit.kind);
            GunApproach(game.layout.Base(side),side==game.player);
        }
        // Target distance is measured to the edge of the headquarters, as in
        // combat. Compress adjacent navigable firing cells into horizontal bands.
        void GunApproach(Vector2 hq,bool home){
            target=hq;
            nearest=Tideway.Nearest(mask,hq);
            float radius=Kind.Bastion.Info().radius;
            gap=(hq-nearest).magnitude-radius;
            float range=Kind.Monitor.Info().reach+radius;
            bands.Clear();
            int low=Mathf.Max(-X,Mathf.CeilToInt(hq.x-range));
            int high=Mathf.Min(X,Mathf.FloorToInt(hq.x+range));
            int end=Mathf.Min(Z,Mathf.FloorToInt(hq.y+range));
            for(int z=Mathf.Max(-Z,Mathf.CeilToInt(hq.y-range));z<=end;z++){
                int start=low;
                for(int x=low;x<=high+1;x++){
                    if(x<=high&&mask[x+X+(z+Z)*W]!=0&&(new Vector2(x,z)-hq).sqrMagnitude<=range*range)continue;
                    if(x>start)bands.Add(new Vector3(start,z,x-start));
                    start=x+1;
                }
            }
            string name=home?"我方基地":"对手基地";
            string status=bands.Count>0?"炮舰可从橙区开火，需有视野":$"超出舰炮 {Kind.Monitor.Info().reach:0} 米射程";
            Reading=$"{name}    /    外缘距航道 {gap:0.0} 米    /    {status}";
        }
    }

    // Separate lane underneath the land graph. A vessel and a tank can occupy
    // the same horizontal position at a bridge without colliding or swapping.
    public sealed class Tideway
    {
        public readonly Hydrography chart;
        readonly RouteSearch search;
        readonly byte[] open=new byte[N];
        public int Revision{get;private set;}
        public Tideway(Hydrography chart){
            this.chart=chart;
            var empty=new byte[N];
            search=new RouteSearch(W,H,open,chart.prices,empty,empty,chart.distances);
            Refresh(null);
        }
        public void Refresh(List<Troop> units){
            Revision++;
            for(int i=0;i<N;i++)open[i]=chart.prices[i]!=0?(byte)1:(byte)0;
            if(units==null)return;
            foreach(var u in units)if(u.alive&&u.kind.Offshore())Block(open,u.pos,u.kind);
        }
        public static float Exclusion(Kind kind)=>kind.Info().radius+1.48f;
        internal static void Block(byte[] open,Vector2 centre,Kind kind){
            float radius=Exclusion(kind);
            int r=Mathf.CeilToInt(radius),cell=Id(centre);
            for(int a=-r;a<=r;a++)for(int b=-r;b<=r;b++){
                if(a*a+b*b>radius*radius)continue;
                int i=cell+a+b*W;
                if((uint)i<N)open[i]=0;
            }
        }
        internal bool FreeCell(int id)=>open[id]!=0;
        public bool Free(Vector2 p)=>Inside(p)&&open[Id(p)]!=0;
        public Vector2 Nearest(Vector2 p)=>Nearest(open,p);
        internal static Vector2 Nearest(byte[] open,Vector2 p){
            p=Grid.Clamp(p);
            if(Inside(p)&&open[Id(p)]!=0)return p;
            int ix=Mathf.RoundToInt(p.x),iz=Mathf.RoundToInt(p.y);
            float best=float.MaxValue;
            Vector2 nearest=p;
            void Try(int x,int z){
                if(Mathf.Abs(x)>X||Mathf.Abs(z)>Z||open[x+X+(z+Z)*W]==0)return;
                var point=new Vector2(x,z);
                float cost=(p-point).sqrMagnitude;
                if(cost>=best)return;
                nearest=point;best=cost;
            }
            for(int r=1;r<=W&&best>=(r-.5f)*(r-.5f);r++){
                for(int d=-r;d<=r;d++){Try(ix+d,iz-r);Try(ix+d,iz+r);}
                for(int d=-r+1;d<r;d++){Try(ix-r,iz+d);Try(ix+r,iz+d);}
            }
            return nearest;
        }

        // Supercover traversal, including fractional ship positions. When
        // crossing a corner both side squares must be navigable.
        public bool Clear(Vector2 a,Vector2 b,int price=255){
            if(!Free(a)||!Free(b))return false;
            int x=Mathf.RoundToInt(a.x),z=Mathf.RoundToInt(a.y);
            int dx=Mathf.RoundToInt(b.x)-x,dz=Mathf.RoundToInt(b.y)-z;
            int sx=dx<0?-1:1,sz=dz<0?-1:1;
            int remainingX=Math.Abs(dx),remainingZ=Math.Abs(dz);
            float w=Mathf.Abs(b.x-a.x),h=Mathf.Abs(b.y-a.y);
            float tx=(.5f+sx*(x-a.x))*h,tz=(.5f+sz*(z-a.y))*w;
            int cell=Id(a);
            while(remainingX+remainingZ>0){
                if(remainingZ==0||remainingX>0&&tx<tz-.00001f){
                    tx+=h;cell+=sx;remainingX--;
                }else if(remainingX==0||tz<tx-.00001f){
                    tz+=w;cell+=sz*W;remainingZ--;
                }else{
                    if(open[cell+sx]==0||open[cell+sz*W]==0)return false;
                    tx+=h;tz+=w;cell+=sx+sz*W;remainingX--;remainingZ--;
                }
                if(open[cell]==0||chart.prices[cell]>price)return false;
            }
            return true;
        }
        // A stack just like the land planner. Resolve buildings here and
        // ships in local steering so a queue never closes a narrow channel.
        public bool Route(Vector2 from,Vector2 to,List<Vector2> path){
            from=Nearest(from);to=Nearest(to);path.Clear();
            if(Clear(from,to,11)){path.Add(to);return true;}
            int start=Id(from),end=Id(to);
            int best=search.Find(start,end,1,false,null);
            if(best==start){if(start==end)path.Add(to);return start==end;}
            var goal=best==end?to:At(best);
            path.Add(goal);
            int cost=chart.prices[best];
            for(int i=search.Previous(best);i!=start;i=search.Previous(i)){
                int prev=search.Previous(i);
                cost=Math.Max(cost,chart.prices[i]);
                if(Clear(goal,prev==start?from:At(prev),Math.Max(cost,chart.prices[prev])))continue;
                goal=At(i);path.Add(goal);cost=chart.prices[i];
            }
            if(!Clear(from,path[^1]))path.Add(At(start));
            return best==end;
        }
    }
}
