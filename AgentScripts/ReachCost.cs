using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Linq;
using System.Text;
using Strait;
using UnityEngine;
public static class ReachCost {
    struct Leg{public Vector2 a,b;public int r;public int[] delay;}
    static Leg[] Legs(Skirmish s){
        var rng=new System.Random(9001);
        var list=new Leg[1360];
        var t=s.layout.terrain;
        Vector2 Site(){
            Vector2 p;
            do{p=ReachTerrain.Position(t.Site(rng.Next(t.Count)));}while(s.grid.Room(p)<2);
            return p;
        }
        for(int i=0;i<list.Length;i++){
            Vector2 start=Site(),end=Site();
            if(i%3==0){
                do{end=Site();}while((end-start).sqrMagnitude<130*130);
            }
            int[] penalty=null;
            if(i%5==2){
                penalty=new int[11];
                for(int j=1;j<11;j++)penalty[j]=rng.Next(4)==0?63:0;
            }
            list[i]=new Leg{a=start,b=end,r=i%2==0?6:2,delay=penalty};
        }
        return list;
    }
    static void Bench(Skirmish s,Leg[] sample,StringBuilder notes,string label,float[] target){
        var path=new List<Vector2>(64);
        var ms=new double[sample.Length];
        float distance=0,baseLength=0;
        int blocked=0,near=0,far=0,longer=0,shorter=0,corners=0;
        double nearCost=0,farCost=0;
        for(int j=-20;j<sample.Length;j++){
            var leg=sample[Math.Max(0,j)];
            long a=Stopwatch.GetTimestamp();
            s.grid.Path(leg.a,leg.b,path,leg.r,false,leg.delay);
            double dt=(Stopwatch.GetTimestamp()-a)*1000d/Stopwatch.Frequency;
            if(j<0)continue;
            ms[j]=dt;
            if((leg.a-leg.b).sqrMagnitude<80*80){near++;nearCost+=dt;}else{far++;farCost+=dt;}
            var p=leg.a;
            float d=0;
            for(int i=path.Count-1;i>=0;i--){
                float len=(p-path[i]).magnitude;
                if(!s.grid.Clear(p,path[i]))blocked++;
                d+=len;p=path[i];corners++;
            }
            if((p-leg.b).sqrMagnitude>.01f)throw new Exception($"unreached {j} {p} vs {leg.b}");
            if(target[j]==0)target[j]=d;
            if(d>target[j]*1.12f)longer++;
            if(d<target[j]*.88f)shorter++;
            distance+=d;baseLength+=target[j];
        }
        Array.Sort(ms);
        notes.AppendLine($"NAV {label} count={ms.Length} corners={corners} blocked={blocked} near={nearCost/near:F3} far={farCost/far:F3} ms={ms.Average():F3} p95={ms[(int)(ms.Length*.95)]:F3} max={ms.Last():F3} length={distance:F0} delta={(distance/baseLength-1)*100:F2}% longer12={longer} shorter12={shorter}");
    }
    public static string Run(){
        var s=new Skirmish(BattlePlan.OpenField);
        var sample=Legs(s);float[] target=new float[sample.Length];
        var output=new StringBuilder();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var search=typeof(Strait.Grid).GetField("search",flags).GetValue(s.grid);
        var prop=search.GetType().GetField("estimateWeight",flags);
        if(prop==null){Bench(s,sample,output,"base",target);return output.ToString();}
        foreach(int weight in new[]{0,100,111,118,125,135}){
            prop.SetValue(search,weight);
            Bench(s,sample,output,"w"+weight,target);
        }
        return output.ToString();
    }
}
