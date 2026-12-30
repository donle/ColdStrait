using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using Strait;

// Regression fingerprint of marching corridor vertices and both lane widths.
// Exercises dynamic edge samples and all 3 sector sizes without a rendered frame.
public static class TideCorridor {
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static string Tracks(BattlePlan plan,int expected){
        var scene=new Skirmish(plan);
        var random=new System.Random(424191);
        var grid=scene.grid;
        var type=typeof(MarchSlot).Assembly.GetType("Strait.March");
        var constructor=type.GetConstructors()[0];
        var track=type.GetField("track",Flags);
        var section=type.GetNestedType("Section",BindingFlags.NonPublic);
        var point=section.GetField("point");var normal=section.GetField("normal");
        var d=section.GetField("distance");var left=section.GetField("left");var right=section.GetField("right");
        int n=0,total=0,hash=31;
        void Stamp(float x)=>hash=unchecked(hash*397+BitConverter.SingleToInt32Bits(x));
        var layout=scene.layout;
        Vector2 Sample(){
            for(int i=0;i<2000;i++){
                var p=new Vector2(random.Next(-layout.X,layout.X+1),random.Next(-layout.Z,layout.Z+1));
                p+=new Vector2(random.Next(-50,51),random.Next(-50,51))*.01f;
                if(grid.Free(p))return p;
            }
            throw new Exception("missing sector");
        }
        for(int i=0;i<160;i++){
            var a=Sample();
            var b=i%13==0?a:Sample();
            var route=constructor.Invoke(new object[]{grid,a,b,4.52f,random.Next(2,58)*.61f,null,null,12,false});
            n++;
            foreach(var step in (IEnumerable)track.GetValue(route)){
                var p=(Vector2)point.GetValue(step);var v=(Vector2)normal.GetValue(step);
                Stamp(p.x);Stamp(p.y);Stamp(v.x);Stamp(v.y);
                Stamp((float)d.GetValue(step));Stamp((float)left.GetValue(step));Stamp((float)right.GetValue(step));
                total++;
            }
        }
        if(expected!=0&&hash!=expected)throw new Exception($"{plan.sector} expected {expected}, actual={hash} ({total})");
        return $"{plan.sector} routes={n} steps={total} signature={hash}";
    }
    public static string Run()=>Tracks(BattlePlan.Seaway,1586705830)+" | "+Tracks(BattlePlan.OpenField,-1163245875)+" | "+Tracks(BattlePlan.Quick,35403816);
}
