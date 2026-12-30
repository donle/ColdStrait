using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

public static class Confluence
{
    static float Penetration(Troop a,Troop b){
        var d=b.pos-a.pos;
        if(d.sqrMagnitude>32)return 0;
        Vector2 Forward(float yaw)=>new(Mathf.Sin(yaw*Mathf.Deg2Rad),Mathf.Cos(yaw*Mathf.Deg2Rad));
        Vector2 f=Forward(a.heading),h=Forward(b.heading),g=new(f.y,-f.x),k=new(h.y,-h.x);
        (float,float) Hull(Troop u)=>u.kind switch{
            Kind.Lancer=>(1.4f,2.2f),Kind.Volley=>(1.25f,2.45f),Kind.Kite=>(1,1.85f),_=>(.41f,.42f)};
        var (ax,az)=Hull(a);var (bx,bz)=Hull(b);
        float Project(Vector2 p)=>Mathf.Abs(Vector2.Dot(p,g))*ax+Mathf.Abs(Vector2.Dot(p,f))*az+
            Mathf.Abs(Vector2.Dot(p,k))*bx+Mathf.Abs(Vector2.Dot(p,h))*bz-Mathf.Abs(Vector2.Dot(d,p));
        return Mathf.Min(Mathf.Min(Project(f),Project(g)),Mathf.Min(Project(h),Project(k)));
    }
    static string Swap(int count,Formation shape,int z,bool armour=false,int delay=0,bool trace=false){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true)){phase=Phase.Running};
        s.units.RemoveAll(u=>!u.building);
        s.Refresh();
        var armies=new List<Troop>[] {new(),new()};
        var origins=new[]{new Vector2(-65,z),new Vector2(59,z)};
        for(int side=0;side<2;side++){
            for(int j=0;j<count;j++){
                var p=origins[side]+new Vector2((j/5-1.5f)*5.8f,(j%5-2)*3.75f)*(side==0?-1:1);
                Kind k=armour?Kind.Lancer:(j%5) switch {0=>Kind.Rifle,1=>Kind.Lancer,2=>Kind.Kite,3=>Kind.Volley,_=>Kind.Grenadier};
                var u=s.Spawn(k,0,s.grid.Spawn(p));
                u.heading=side==1?-90:90;armies[side].Add(u);
            }
        }
        var teams=armies.SelectMany(a=>a).ToArray();
        int finish=0,contact=0,peak=0,blocked=0;
        int Across(int j)=>s.grid.Shore(teams[j].pos)==s.grid.Shore(origins[j<count?1:0])?1:0;
        float worst=0;
        int[] crossed=new int[10];
        var details="";var assigned=new Vector2[count*2];
        var time=System.Diagnostics.Stopwatch.StartNew();
        var ms=new List<double>();
        for(int i=0;i<3000;i++){
            for(int side=0;side<2;side++)if(i==delay*side)
                s.Execute(new FieldOrder{action=Directive.Move,squad=armies[side].Select(u=>u.id).ToArray(),
                    point=origins[1-side],formation=shape},0);
            if(i==delay)for(int j=0;j<teams.Length;j++)assigned[j]=teams[j].goal;
            long t=time.ElapsedTicks;
            s.Tick(Skirmish.Step);
            ms.Add((time.ElapsedTicks-t)*1000d/System.Diagnostics.Stopwatch.Frequency);
            if(i>delay&&finish==0&&teams.All(u=>!u.directed))finish=i+1;
            foreach(var u in teams)if(!s.grid.Free(u.pos))blocked++;
            if(i%300==299)crossed[i/300]=Enumerable.Range(0,teams.Length).Sum(Across);
            if(trace&&i>=1200&&i%90==89)details+="\n"+(i+1)/30+"s "+string.Join(", ",teams.Where(u=>u.directed).Select(u=>u.id+"@"+u.pos.ToString("F0")+" to"+u.goal.ToString("F0")+" via"+(u.path.Count==0?"-":u.path[^1].ToString("F0"))));
            if(i%6==5){
                int n=0;
                for(int j=0;j<teams.Length;j++)
                    for(int k=0;k<j;k++){
                        float d=Penetration(teams[j],teams[k]);
                        if(d>.35){contact++;n++;}
                        worst=Mathf.Max(worst,d);
                    }
                peak=Math.Max(peak,n);
            }
        }
        ms.Sort();
        for(int j=0;j<teams.Length;j++)if(Across(j)==0)
            details+="\n"+teams[j].id+" "+assigned[j]+" => "+teams[j].pos+" goal "+teams[j].goal;
        return $"{z}: {count}+{count} {(armour?"armour":"mixed")} {shape}, cross {string.Join(",",crossed)} pending {teams.Count(u=>u.directed)} arrive {finish/30f:F1} contacts {contact}/peak{peak} worst {worst:F2} blocked {blocked} tick ms {ms.Average():F2}/{ms[(int)(ms.Count*.99)]:F2}/{ms.Last():F2} "+details+"\n";
    }
    public static string Run()=>Swap(20,Formation.Wedge,0)+Swap(20,Formation.Column,0,true)+Swap(20,Formation.Line,49)+Swap(20,Formation.Wedge,-49,true,90);
    public static string Detail()=>Swap(20,Formation.Wedge,-49,true,90,true);
}
