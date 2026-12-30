using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    // The route displayed through fog is a navigation estimate on the public
    // shoreline. Only the selected passes and order coordinates are needed.
    // This grid never receives a troop list, either side's buildings or traffic.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class ShoreGuide
    {
        public const int Channel=-1;
        readonly Grid grid=new();
        readonly Tideway lanes;
        readonly List<Vector2> corners=new(96);
        ShoreGuide(FieldLayout map,bool capture){
            if(map.Naval)lanes=new Tideway(map.terrain.channels);
            var points=new RadioPost[capture?3:1];
            for(int i=0;i<points.Length;i++)points[i]=new RadioPost(map.Point(i));
            grid.Configure(null,map,points);
            grid.Update(new List<Troop>());
        }
        static readonly ShoreGuide[] sheets=new ShoreGuide[4];
        public static ShoreGuide For(FieldLayout map,bool capture)
            =>sheets[(map.Naval?2:0)+(capture?1:0)]??=new ShoreGuide(map,capture);

        // Form a new public path through a short ordered list of crossing
        // centres. Append in travel order rather than the solver's stack order.
        public void Plot(List<Vector2> line,Vector2 from,Vector2 to,int gates){
            line.Clear();
            if(gates==Channel&&lanes!=null){
                lanes.Route(from,to,corners);
                for(int i=corners.Count-1;i>=0;i--)line.Add(corners[i]);
                return;
            }
            void Leg(Vector2 goal){
                grid.Path(from,goal,corners,3);
                for(int i=corners.Count-1;i>=0;i--){
                    var p=corners[i];
                    if((from-p).sqrMagnitude<.01f)continue;
                    line.Add(p);from=p;
                }
            }
            for(int bits=gates;bits>0;bits>>=4){
                var next=grid.map.Passage(bits&15);
                if((from-next).sqrMagnitude>3)Leg(next);
            }
            Leg(to);
        }
        internal sealed class Stroke
        {
            readonly List<Vector2> points=new(64);
            Vector2 origin,destination;
            int crossings;
            ShoreGuide guide;
            public List<Vector2> Trace(ShoreGuide chart,Vector2 from,Vector2 to,int gates,ref int remaining){
                if(guide==chart&&crossings==gates&&destination==to&&points.Count>0&&
                   (origin-from).sqrMagnitude<16f&&(gates==Channel&&chart.lanes!=null?
                       chart.lanes.Clear(from,points[0]):chart.grid.Clear(from,points[0])))return points;
                if(remaining<=0)return null;
                remaining--;origin=from;destination=to;crossings=gates;guide=chart;
                chart.Plot(points,from,to,gates);
                return points;
            }
        }
    }
}
