using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using Strait;
using Grid=Strait.Grid;

// Compare the same dispatches on an immutable snapshot. Do not replace
// a grid or change any shared data during or after the measurements.
public static class ReachVectors {
    const BindingFlags instance=BindingFlags.Instance|BindingFlags.NonPublic;
    const BindingFlags statics=BindingFlags.Static|BindingFlags.NonPublic;
    sealed class Job {
        public int n,from,to,margin,standard,gates;
        public float distance;
        public int[] demand;
    }
    static object Get(object target,string name)=>target.GetType().GetField(name,instance).GetValue(target);
    public static string Run(){
        var t=ReachTerrain.Shared;
        var plan=new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7).WithLanding(t.hints[0],t.hints[5]);
        var s=new Skirmish(plan){phase=Phase.Running};
        typeof(FieldBenchmark).GetMethod("AssembleReach",statics).Invoke(null,new object[]{s});
        var aim=(Func<Skirmish,int,int,Vector2>)typeof(FieldBenchmark).GetMethod("AimReach",statics).CreateDelegate(typeof(Func<Skirmish,int,int,Vector2>));
        var grid=s.grid;
        var search=Get(grid,"search");
        var type=search.GetType();var field=type.GetField("inspect",instance);
        var cols=(ushort[])Get(search,"columns");
        // Record the original request stream on a disposable map. All
        // variants replay those fixed end points, widths and queues.
        int effective=(int)Get(search,"queueWeight");
        type.GetField("columns",instance).SetValue(search,null);
        var jobs=new List<Job>();
        var demand=(int[])Get(s,"passageDemand");
        int serial=0;
        Action<int,int,int,int,int,int> snapshot=(x,y,m,d,n,c)=>{
            jobs.Add(new Job {n=serial,from=x,to=y,margin=m,demand=d==0?null:(int[])demand.Clone()});
        };
        for(int j=0;j<180;j++)s.Tick(Skirmish.Step);
        for(int i=0;i<20;i++){
            int side=i%2;
            var ids=s.units.Where(u=>u.side==side&&u.weapon&&!u.building&&u.alive).Select(u=>u.id).ToArray();
            var order=new FieldOrder{action=Directive.Attack,point=aim(s,i/2,side),squad=ids};
            serial=i;field.SetValue(search,snapshot);s.Execute(order,side);field.SetValue(search,null);
            for(int tick=0;tick<45;tick++)s.Tick(Skirmish.Step);
        }
        var a=(ushort[])Get(search,"distances");var b=(ushort[])Get(search,"crossings");

        var result=new StringBuilder();
        result.AppendLine("requests "+jobs.Count+" wide "+jobs.Count(j=>j.margin==6)+" queued "+jobs.Count(j=>j.demand!=null));
        var clear=Get(grid,"clearance");var price=Get(grid,"price");var heat=Get(grid,"traffic");var pass=Get(grid,"passage");
        void Compare(string label,int queue){
            const int retries=5;
            int visits=0,last=0;
            Action<int,int,int,int,int,int> inspect=(x,y,m,d,n,c)=>{visits+=n;last=c;};
            object obj=Activator.CreateInstance(type,new object[]{351,281,clear,price,heat,pass,a,b});
            if(queue>=0){
                type.GetField("columns",instance).SetValue(obj,cols);
                type.GetField("queueWeight",instance).SetValue(obj,queue);
            }
            field.SetValue(obj,inspect);
            var find=(Func<int,int,int,bool,int[],int>)type.GetMethod("Find").CreateDelegate(typeof(Func<int,int,int,bool,int[],int>),obj);
            var trace=(Func<int,int>)type.GetMethod("Previous").CreateDelegate(typeof(Func<int,int>),obj);
            long total=0,baseline=0;
            double lengths=0,baseLength=0;
            int changed=0,detours=0;
            int longer=0,shorter=0;
            double[] timings=new double[20];
            int[] empty=new int[11];
            var fingerprint=0;
            foreach(var job in jobs) {
                long start=Stopwatch.GetTimestamp();
                for(int x=0;x<retries;x++){
                    int end=find(job.from,job.to,job.margin,false,job.demand);
                    if(end!=job.to)throw new Exception("Unreached request "+job.n);
                }
                timings[job.n]+=(Stopwatch.GetTimestamp()-start)*1000.0/(Stopwatch.Frequency*retries);
                float length=0;
                int code=0;
                for(int k=job.to;k!=job.from;){
                    int v=trace(k);
                    if(v==k||length>2200)throw new Exception("Bad parent links "+k+" "+v);
                    int gap=Math.Abs(k-v);
                    length+=gap==1||gap==351?1:1.41421356f;
                    int gate=((byte[])pass)[k];if(gate!=0)code|=1<<gate;
                    k=v;
                }
                if(job.standard==0){job.standard=last;job.gates=code;job.distance=length;}
                lengths+=length;baseLength+=job.distance;
                if(code!=job.gates)changed++;
                if(length>job.distance*1.08){
                    detours++;
                    result.AppendLine($"  Order {job.n+1} {(job.from%351-175)},{job.from/351-140}->{job.to%351-175},{job.to/351-140} prior={job.distance:F1} length={length:F1} cost={job.standard}>{last} gates={job.gates}>{code} wait={string.Join("/",job.demand??empty)}");
                }
                baseline+=job.standard;total+=last;
                if(last>job.standard*1.08)longer++;
                if(last<job.standard*.92)shorter++;
                fingerprint=unchecked(fingerprint*31+last);
            }
            result.AppendLine(FormattableString.Invariant($"PATH {label} requests={jobs.Count} queue={queue} mean={timings.Average():F3} peak={timings.Max():F3} visits={visits/retries} cost={total} delta={(100.0*total/baseline-100):F2} longer={longer} shorter={shorter} length={(100*lengths/baseLength-100):F2} detours={detours} gates={changed} trace={fingerprint}"));
        }
        Compare("regular",-1);
        Compare("unadjusted",100);
        Compare("release",effective);
        Compare("warm",-1);
        return result.ToString();
    }
}
