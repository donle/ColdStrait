using System;
using System.Linq;
using UnityEngine;
using Strait;

// Test a crowded charge at A. Count hard intersections of the vehicle chassis
// using the four separating axes of each pair of oriented boxes, excluding guns.
public static class Traffic
{
    static (float halfWidth,float halfLength) Body(Kind kind)=>kind switch{
        Kind.Lancer=>(1.4f,2.2f),Kind.Kite=>(1f,1.85f),
        Kind.Volley=>(1.25f,2.45f),Kind.Mule=>(1.4f,2.85f),_=>(0,0)};
    static Vector2 Fwd(Troop u)=>new(Mathf.Sin(u.heading*Mathf.Deg2Rad),Mathf.Cos(u.heading*Mathf.Deg2Rad));
    static float Overlap(Troop a,Troop b){
        Vector2 d=b.pos-a.pos;
        if(d.sqrMagnitude>42)return 0;
        var (ax,az)=Body(a.kind);var (bx,bz)=Body(b.kind);
        Vector2 f=Fwd(a),h=Fwd(b),g=new(f.y,-f.x),k=new(h.y,-h.x);
        float Project(Vector2 p)=>Mathf.Abs(Vector2.Dot(p,g))*ax+Mathf.Abs(Vector2.Dot(p,f))*az+
            Mathf.Abs(Vector2.Dot(p,k))*bx+Mathf.Abs(Vector2.Dot(p,h))*bz-Mathf.Abs(Vector2.Dot(d,p));
        return Mathf.Min(Mathf.Min(Project(f),Project(g)),Mathf.Min(Project(h),Project(k)));
    }
    public static string Crossing(){
        var log="";
        foreach(var map in new[]{Sector.Basin,Sector.Glacier,Sector.Harbour}){
            foreach(var f in new[]{Formation.Wedge,Formation.Line,Formation.Column}){
                var s=new Skirmish(new BattlePlan(Operation.Control,map,Challenge.Regular,true,2),
                    GameObject.Find("Basin 09").transform){phase=Phase.Running};
                s.units.RemoveAll(u=>u.side==1&&!u.building);
                s.Refresh();
                var wing=s.units.Where(u=>u.side==0&&u.weapon&&!u.building).ToArray();
                var origin=wing.Select(u=>u.pos).ToArray();
                s.Execute(new FieldOrder{action=Directive.Move,squad=wing.Select(u=>u.id).ToArray(),point=new Vector2(9,5),formation=f},0);
                for(int i=0;i<900;i++)s.Tick(Skirmish.Step);
                var stuck=wing.Where((u,j)=>Vector2.Distance(u.pos,origin[j])<7).ToArray();
                if(f==Formation.Column)log+=string.Join(", ",wing.Where(u=>u.directed).Take(7).Select(u=>u.kind+u.pos.ToString("F0")+"->"+u.goal.ToString("F0")+" d"+Vector2.Distance(u.pos,u.goal).ToString("F1")))+"\n";
                log+=$"{map} {f} crossed {wing.Count(u=>u.pos.x> -9)}/30, still trying {wing.Count(u=>u.directed)}, stalled {stuck.Length} {string.Join(",",stuck.Take(3).Select(u=>u.kind+u.pos.ToString("F0")+"=>"+u.goal.ToString("F0")))}\n";
            }
        }
        return log;
    }
    public static string Run(){
        var log="";
        foreach(var map in new[]{Sector.Basin,Sector.Glacier,Sector.Harbour}){
            var s=new Skirmish(new BattlePlan(Operation.Control,map,Challenge.Veteran,false,2),
                GameObject.Find("Basin 09").transform){phase=Phase.Running};
            var wing=s.units.Where(u=>u.side==0&&u.weapon&&!u.building).ToArray();
            var origin=wing.Select(u=>u.pos).ToArray();
            s.Execute(new FieldOrder{action=Directive.Attack,squad=wing.Select(u=>u.id).ToArray(),
                point=new Vector2(5,1),formation=Formation.Line},0);
            int pairs=0,deep=0,all=0,peak=0,advanced=0,count=0;
            for(int i=0;i<540;i++){
                s.Tick(Skirmish.Step);
                if(i%6!=5)continue;
                if(i==179)for(int n=0;n<wing.Length;n++)if((wing[n].pos-origin[n]).sqrMagnitude>25)advanced++;
                var vehicles=s.units.Where(u=>u.alive&&!u.building&&!u.kind.Infantry()).ToArray();
                int intersections=0;count++;
                for(int j=0;j<vehicles.Length;j++)for(int k=0;k<j;k++){
                    var d=Overlap(vehicles[j],vehicles[k]);all++;
                    if(d>.35f){intersections++;pairs++;}
                    if(d>1){if(deep==0)log+=$"deep at {i} {vehicles[j].kind}{vehicles[j].pos} / {vehicles[k].kind}{vehicles[k].pos} d={d}\n";deep++;}
                }
                peak=Math.Max(peak,intersections);
            }
            log+=$"{map} {count} samples, pairs {pairs}/{all}, deep {deep}, peak {peak}, advanced >5 in 6s {advanced}/30, K{s.kills} L{s.losses}\n";
        }
        return log;
    }
}
