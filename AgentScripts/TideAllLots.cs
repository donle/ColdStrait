using System;
using System.Reflection;
using System.Text;
using UnityEngine;
using Strait;

// Every approved location as player HQ with the nearest legal opposing HQ.
// Place both full armour companies before checking either side. Independent
// connectivity check against the actual collision grid after construction.
public static class TideAllLots {
    static string Validate(int start,int count){
        var terrain=ReachTerrain.Tide;
        int end=Math.Min(terrain.Count,start+count);
        var template=new BattlePlan(Operation.Assault,Sector.Tide,Challenge.Regular,true,7);
        var field=typeof(Strait.Grid).GetField("closed",BindingFlags.NonPublic|BindingFlags.Instance);
        const int W=ReachTerrain.X*2+1,H=ReachTerrain.Z*2+1,N=W*H;
        var bay=typeof(Troop).GetField("lane",BindingFlags.NonPublic|BindingFlags.Instance);
        var dock=typeof(Troop).GetField("hopper",BindingFlags.NonPublic|BindingFlags.Instance);
        var dig=typeof(Troop).GetField("shovel",BindingFlags.NonPublic|BindingFlags.Instance);
        int afloat=0,embarked=0,trucks=0,failed=0;
        var path=new int[N];
        var checkedCells=new int[N];
        int placed=0,isolated=0,collisions=0,wrong=0,blocked=0,widest=0,bad=0,exact=0;
        float distance=0;
        string widestCode="";
        var issues=new StringBuilder();
        int Cell(Vector2 p)=>Mathf.RoundToInt(p.x)+ReachTerrain.X+(Mathf.RoundToInt(p.y)+ReachTerrain.Z)*W;
        int centre=Cell(terrain.gates[3].centre);
        for(int i=start;i<end;i++){
            int address=terrain.Site(i);
            var home=ReachTerrain.Position(address);
            int rival=terrain.Nearest(home,address);
            var plan=template.WithLanding(address,rival,Opening.Armour);
            if(!plan.ValidStart)throw new Exception("Invalid pair "+i);
            float separation=Vector2.Distance(home,ReachTerrain.Position(rival));
            if(separation==ReachTerrain.Separation)exact++;
            distance=Math.Max(distance,separation);
            var s=new Skirmish(plan);
            if(s.units.Count!=190)throw new Exception("Bad company size "+i);
            var closed=(bool[])field.GetValue(s.grid);
            if(closed.Length!=N||closed[centre])throw new Exception("Invalid field "+i);
            int read=0,write=0,stamp=i+1;
            void Push(int id){
                if(checkedCells[id]==stamp||closed[id])return;
                checkedCells[id]=stamp;path[write++]=id;
            }
            Push(centre);
            while(read<write){
                int id=path[read++];
                if(id>=W)Push(id-W);
                if(id<N-W)Push(id+W);
                if(id%W!=0)Push(id-1);
                if(id%W!=W-1)Push(id+1);
            }
            int previous=isolated+blocked+collisions+wrong;
            for(int j=0;j<s.units.Count;j++){
                var u=s.units[j];
                if(!u.alive){
                    if(u.aboard==null||!u.aboard.alive||u.aboard.side!=u.side)throw new Exception($"Lost cargo {i}");
                    embarked++;continue;
                }
                if(u.building)continue;
                if(u.kind.Vessel()){
                    if(!s.lanes.Free(u.pos))throw new Exception($"Aground {i} {u.kind} {u.pos}");
                    if(u.kind==Kind.Ferry&&u.Load!=Troop.Berths)throw new Exception($"Bad manifest {i}");
                    foreach(var other in s.units)if(other!=u&&other.alive&&other.kind.Marine()&&
                        Vector2.Distance(other.pos,u.pos)<u.spec.radius+other.spec.radius-.01f)
                        throw new Exception($"Collision {i} {u.kind} {u.pos} vs {other.kind} {other.pos}");
                    afloat++;continue;
                }
                int before=isolated+blocked+collisions+wrong;
                placed++;
                if(!s.grid.Free(u.pos))blocked++;
                else if(checkedCells[Cell(u.pos)]!=stamp)isolated++;
                var origin=s.layout.Base(u.side);
                if(s.grid.Shore(origin)!=s.grid.Shore(u.pos))wrong++;
                int range=Mathf.CeilToInt((origin-u.pos).magnitude);
                if(range>widest){widest=range;widestCode=LandingCode.Write(plan);}
                int near=0;
                for(int k=0;k<j;k++){
                    var v=s.units[k];
                    if(v.building||!v.alive||v.kind.Marine())continue;
                    float r=u.spec.radius+v.spec.radius-.01f;
                    if((u.pos-v.pos).sqrMagnitude<r*r){collisions++;near=v.id;}
                }
                if(before<isolated+blocked+collisions+wrong&&issues.Length<1450)
                    issues.AppendLine($"  {i} {LandingCode.Write(plan)} #{u.id} {u.kind} at {u.pos} near={near} bank={s.grid.Shore(u.pos)} free={s.grid.Free(u.pos)}");
            }
            s.phase=Phase.Running;
            s.Tick(Skirmish.Step);
            foreach(var u in s.units)if(u.kind==Kind.Mule){
                trucks++;
                var pickup=(Vector2)dig.GetValue(u);
                var drop=(Vector2)dock.GetValue(u);
                if((int)bay.GetValue(u)==0||!s.grid.Clear(pickup,drop)||!s.grid.Clear(u.pos,pickup)){
                    failed++;
                    if(issues.Length<1450)issues.AppendLine($"  blocked lane {i} {LandingCode.Write(plan)} {u.side} {u.pos}->{pickup}->{drop}");
                }
            }
            if(previous!=isolated+blocked+collisions+wrong)bad++;
        }
        return FormattableString.Invariant($"LOTS start={start} count={end-start} mobile={placed} ships={afloat} cargo={embarked} exact={exact} separation={distance:F2} widest={widest} opening={widestCode} isolated={isolated} blocked={blocked} collision={collisions} wrong={wrong} trucks={trucks} failed={failed} bad={bad}\n")+issues;
    }
    public static string Run()=>Validate(0,128);
    public static string Part01()=>Validate(0,1024);
    public static string Part02()=>Validate(1024,1024);
    public static string Part03()=>Validate(2048,1024);
    public static string Part04()=>Validate(3072,1024);
    public static string Part05()=>Validate(4096,1024);
    public static string Part06()=>Validate(5120,1024);
    public static string Part07()=>Validate(6144,1024);
}
