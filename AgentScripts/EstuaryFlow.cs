using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Strait;

// Edit mode. Run/Whole/Blockades or Full. Sample at 10 Hz, derive per-contingent
// spread once per second. A 50+ unit order may assign its ten-unit teams to different bridges.
public static class EstuaryFlow
{
    static string Cross(int sz,int n,int z,bool funnel=false,bool verbose=false,int side=0,
        Formation shape=Formation.Wedge,int wall=0,int start=-1,ushort heading=91,int gate=2){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,n/10-1),null,side){phase=Phase.Running};
        int sign=side==0?1:-1,block=n==sz&&n>=50?10:sz;
        s.units.RemoveAll(u=>u.side!=side);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        var flag=new Vector2(67,z)*sign;
        var teams=new List<int[]>();
        for(int j=0;j<n;j+=sz)teams.Add(army.Skip(j).Take(sz).Select(u=>u.id).ToArray());
        var timer=Stopwatch.StartNew();
        foreach(var squad in teams){
            if(funnel)
                s.Execute(new FieldOrder{action=Directive.Move,squad=squad,point=gate==2?new Vector2(-33,-25)*sign:DeltaTerrain.Passage(gate)*sign,formation=Formation.Column,direction=heading},side);
            s.Execute(new FieldOrder{action=Directive.Move,squad=squad,point=flag,formation=shape,append=funnel,direction=heading},side);
        }
        var goals=army.Select(u=>u.LastStop).ToArray();
        if(goals.Distinct().Count()!=n)throw new Exception("duplicate targets");
        float cost=(float)timer.Elapsed.TotalMilliseconds;
        int blocked=0,wrong=0,peak=0;
        int[,] route=new int[n,2];
        int[] loads=new int[10],stall=new int[n],longest=new int[n],done=new int[n],cross=new int[n];
        var last=army.Select(u=>u.pos).ToArray();
        var spreads=new List<float>();var tails=new List<float>();var centerline=new List<float>();
        float maxGap=0;
        int worst=0;
        string more="";
        for(int frame=0;frame<5100;frame++){
            if(frame==start){
                // Simulate a closure: place a continuous barrier on the route after departure.
                for(int j=-2;j<=2;j++)s.Spawn(Kind.Dynamo,0,new Vector2(wall,6*j));
                s.Refresh();
            }
            s.Tick(Skirmish.Step);
            if(frame%3!=2)continue;
            int pending=0,waiting=0;
            for(int i=0;i<n;i++){
                var u=army[i];
                if(!s.grid.Free(u.pos))blocked++;
                if(u.directed)pending++;
                else if(done[i]==0)done[i]=frame+1;
                if(u.pos.x*sign>42&&cross[i]==0)cross[i]=frame+1;
                var river=u.pos.x<0?0:1;
                if(route[i,river]==0&&Mathf.Abs(Mathf.Abs(u.pos.x)-DeltaTerrain.Channel(u.pos.y*(river==0?-1:1)))<1){
                    int l=Mathf.Clamp(Mathf.RoundToInt(u.pos.y/25)+2,0,4);
                    route[i,river]=l+1;loads[l+5*river]++;
                    if(funnel&&river==side&&l!=(side==0?gate-1:5-gate))wrong++;
                }
                if(frame%30==29){
                    var dx=(last[i]-u.pos).magnitude;
                    if(!u.directed||(u.pos-u.goal).sqrMagnitude<9||dx>1.2f){last[i]=u.pos;stall[i]=0;}
                    else{
                        waiting++;
                        longest[i]=Math.Max(longest[i],++stall[i]);
                    }
                }
            }
            peak=Math.Max(peak,waiting);
            if(frame%30==29)for(int index=0;index<n;index+=block){
                var part=army.Skip(index).Take(block).ToArray();
                var gap=part.Max(u=>u.pos.x)-part.Min(u=>u.pos.x);
                maxGap=Mathf.Max(maxGap,gap);
                if(part.Count(u=>u.directed)<part.Length*.5f)continue;
                var center=part.Select(u=>u.pos).Aggregate((a,b)=>a+b)/block;
                var radii=part.Select(u=>Vector2.Distance(u.pos,center)).OrderBy(v=>v).ToArray();
                if(frame<150)continue;
                spreads.Add(radii[(block*7-1)/10]);tails.Add(radii[block-1]);
                if(center.x> -43&&center.x<39)centerline.Add(gap);
            }
            if(verbose&&frame%90==89){
                int k=Array.IndexOf(stall,stall.Max());
                more+=" max "+army[k].kind+army[k].id+" "+army[k].pos.ToString("F1")+" to "+army[k].goal.ToString("F1")+" stall "+stall.Max()+"s ";
                more+=$"   {s.time:F0}s remain{pending} stuck{waiting} road {army.Count(u=>u.pos.x<-43)}/{army.Count(u=>u.pos.x>=-43&&u.pos.x< -24)}/{army.Count(u=>u.pos.x>=-24&&u.pos.x<=22)}/{army.Count(u=>u.pos.x>22&&u.pos.x<=42)} "+string.Join(", ",army.Where(u=>u.directed&&u.pos.x*sign<42).Take(8).Select(u=>u.id+"@"+u.pos.ToString("F0")))+"\n";
            }
            if(pending==0)break;
        }
        for(int i=0;i<n;i++)if(done[i]==0||cross[i]==0){
            more+="   #"+army[i].id+"@"+army[i].pos.ToString("F1")+" to"+army[i].goal.ToString("F1")+"\n";
            worst++;
        }
        float drift=0;
        foreach(var goal in goals)drift+=army.Min(u=>(u.pos-goal).magnitude);
        int p90=done.OrderBy(v=>v).ToArray()[n*9/10];
        int split=0;
        for(int i=0;i<2;i++)for(int k=0;k<n;k+=block){
            var paths=Enumerable.Range(k,block).Select(q=>route[q,i]).GroupBy(t=>t).OrderByDescending(r=>r.Count()).ToArray();
            split+=block-paths[0].Count();
        }
        string report=$"wall{wall}@{start} dir{heading} {shape} side{side} {teams.Count}x{sz} z{z} viaFord{funnel} {string.Join("/",loads)} arrived {n-worst}/{n} split {split} past {cross.Max()/30f:F1}s done {p90/30f:F1}/{done.Max()/30f:F1}s stopped {peak}x{longest.Max()}s lag {maxGap:F1} drift {drift/n:F2} invalid {blocked}/{wrong} order {cost:F1}ms\n"+more;
        spreads.Sort();tails.Sort();centerline.Sort();
        float P(List<float> x,int n)=>x.Count>0?x[x.Count*n/100]:0;
        return report+$"Cohesion {teams.Count}x{sz} {z} ford{funnel} 70% spread median{P(spreads,50):F1} p90 {P(spreads,90):F1} tail {P(tails,50):F1}/{P(tails,90):F1} length on island {P(centerline,50):F1}/{P(centerline,90):F1} stall{longest.Max()}s done{done.Max()/30f:F1}s split{split} pending{worst}\n";
    }
    public static string Run()=>Cross(10,40,0)+Cross(10,80,0)+Cross(20,80,0)+Cross(80,80,0)+Cross(10,80,49)+Cross(10,80,-49)+Cross(10,40,-45,true);
    public static string Blockades()=>Cross(10,40,0,wall:32,start:200)+Cross(10,80,0,wall:32,start:200)
        +Cross(10,80,0,wall:32,start:415)+Cross(10,40,0,wall:-32,start:15)+Cross(10,40,0,wall:15,start:100);
    public static string Whole()=>Cross(80,80,0,heading:0)+Cross(80,80,0,side:1,heading:0)
        +Cross(80,80,49,heading:0)+Cross(80,80,-49,heading:0)
        +Cross(80,80,0,shape:Formation.Line,heading:0)+Cross(80,80,0,shape:Formation.Column,heading:0)
        +Cross(60,60,0,heading:0)+Cross(80,80,-45,true,shape:Formation.Column,heading:0);
    public static string Full()=>Run()+Blockades()+Whole();
    public static string Shoals()=>Cross(80,80,-45,true,shape:Formation.Column,heading:0)
        +Cross(80,80,-45,true,side:1,shape:Formation.Column,heading:0)
        +Cross(80,80,45,true,shape:Formation.Column,heading:0,gate:4)
        +Cross(80,80,45,true,side:1,shape:Formation.Column,heading:0,gate:4)
        +Cross(10,80,-45,true)+Cross(10,40,-45,true)+Cross(10,80,45,true,gate:4)
        +Cross(80,80,0,true,heading:0)+Cross(40,40,-45,true,heading:0)+Cross(40,40,45,true,heading:0,gate:4);
    public static string Detail()=>Cross(80,80,-45,true,true,shape:Formation.Column,heading:0);
}
