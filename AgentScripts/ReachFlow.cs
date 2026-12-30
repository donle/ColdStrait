using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Start from actual deployment. The empty destination contains no enemy
// to distract, stun or kill a unit and mask a navigation failure.
public static class ReachFlow
{
    public static string Line(int a,int b,int n=80,int batch=80,Formation formation=Formation.Wedge,int pass=0,bool close=false,bool verbose=false,int deposit=-1){
        var map=ReachTerrain.Shared;
        var options=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,n/10-1)
            .WithLanding(map.hints[a-1],map.hints[b-1]);
        if(!options.ValidStart)return "";
        var s=new Skirmish(options){phase=Phase.Running};
        if(n==143)typeof(FieldBenchmark).GetMethod("AssembleReach",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
            .Invoke(null,new object[]{s});
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        var dest=deposit<0?s.layout.Base(1):s.layout.ore[deposit];
        int bank=s.grid.Shore(dest);
        var route=new List<Vector2>();
        s.grid.Path(s.layout.Base(0),dest,route,4);
        var teams=new List<int[]>();
        for(int i=0;i<n;i+=batch)teams.Add(army.Skip(i).Take(batch).Select(u=>u.id).ToArray());
        long start=Stopwatch.GetTimestamp();
        foreach(var ids in teams){
            if(pass!=0&&!close)
                if(!s.Execute(new FieldOrder{action=Directive.Move,squad=ids,point=s.layout.Passage(pass),formation=Formation.Column},0))
                    throw new Exception("order to gate");
            if(!s.Execute(new FieldOrder{action=Directive.Move,squad=ids,point=dest,formation=formation,append=pass!=0&&!close},0))
                throw new Exception("march");
        }
        double latency=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
        var ends=army.Select(u=>u.LastStop).ToArray();
        if(ends.Distinct().Count()!=n)throw new Exception("duplicate berths");
        int missBank=ends.Count(p=>s.grid.Shore(p)!=bank);
        var time=new int[n];
        var last=army.Select(u=>u.pos).ToArray();
        int peak=0,worst=0,invalid=0,overlap=0;
        var waited=new int[n];
        var used=new bool[n,11];
        var flows=new int[11];
        var notes=new StringBuilder();
        int quiet=0;
        for(int tick=1;tick<=(n>80?10800:6750);tick++){
            if(close&&tick==90){
                var gate=map.gates[pass];
                float half=gate.Ford?5.6f:gate.width*.5f-1;
                for(int i=-2;i<=2;i++)s.Spawn(Kind.Dynamo,0,gate.centre+gate.Right*(i*half*.5f));
                s.Refresh();
            }
            s.Tick(Skirmish.Step);
            if(tick%6!=0)continue;
            int pending=0,stalls=0;
            for(int i=0;i<n;i++){
                var u=army[i];
                if(!s.grid.Free(u.pos))invalid++;
                int key=map.GateAt(ReachTerrain.Cell(u.pos));
                if(key>0&&!used[i,key]){used[i,key]=true;flows[key]++;}
                if(u.directed)pending++;
                else if(time[i]==0)time[i]=tick;
                if(u.directed)time[i]=0;
                if(tick%30!=0)continue;
                if(u.directed&&(u.pos-last[i]).sqrMagnitude<.35f*.35f&&(u.pos-dest).sqrMagnitude>22*22)
                    waited[i]++;
                else waited[i]=0;
                if(waited[i]>5)stalls++;
                worst=Math.Max(worst,waited[i]);last[i]=u.pos;
            }
            peak=Math.Max(peak,stalls);
            if(verbose&&tick%600==0){
                notes.Append($"\n{s.time:0}s {pending} moving, {stalls} blocked, {army.Count(u=>s.grid.Shore(u.pos)==bank)} on target bank");
                foreach(var t in army.Where(x=>x.directed).Take(3))notes.Append($" #{t.id}{t.pos:F1} to {t.goal:F1}");
            }
            quiet=pending==0?quiet+6:0;
            if(quiet>=180)break;
        }
        float transit=s.time-quiet*Skirmish.Step;
        int missing=0,wrong=0,unmoved=0;
        for(int i=0;i<n;i++){
            var u=army[i];
            for(int j=0;j<i;j++){
                var v=army[j];if((u.pos-v.pos).magnitude<(u.spec.radius+v.spec.radius)*.82f){
                    overlap++;
                    notes.Append($"\n overlap {v.id}/{u.id} {v.kind}/{u.kind} {v.pos:F2} / {u.pos:F2}, heading {v.heading} / {u.heading}");
                }
            }
            if(u.directed)missing++;
            if(s.grid.Shore(u.pos)!=bank)wrong++;
            if((u.pos-s.layout.Base(0)).sqrMagnitude<30*30)unmoved++;
            if((u.directed||s.grid.Shore(u.pos)!=bank)&&notes.Length<1400)
                notes.Append($"\n#{u.id} {u.kind} {u.pos:F1} goal {u.goal:F1} {u.directed} march {u.march!=null} legs {u.waypoints.Count}");
        }
        if(n>80&&transit>160){
            foreach(int i in Enumerable.Range(0,n).OrderByDescending(i=>time[i]).Take(4)){
                var a1=army[i];
                notes.Append($"\nLate {time[i]/30f:F1} #{a1.id} {a1.kind} via {string.Join("/",Enumerable.Range(1,10).Where(g=>used[i,g]))} end {a1.pos:F1} aimed {ends[i]:F1}");
            }
        }
        Array.Sort(time);
        int via=pass==0?0:flows[pass];
        return FormattableString.Invariant($"RTE {a}>{b} n={n}/{batch} shape={formation} gate={pass} hit={via} closed={close} sec={transit:F1} p50={time[n/2]/30f:F1} p90={time[n*9/10]/30f:F1} pending={missing} wrong={wrong} invalid={invalid} overlap={overlap} stalled={peak} longest={worst} cmd={latency:F2} missBank={missBank} deposit={deposit} flow={string.Join("/",flows.Skip(1))}")+notes;
    }
    // Every recommended landing against every public expansion. Alternate
    // wing sizes, including individual company orders and ten-unit squads.
    static string Deposits(int landing){
        int[] rival={6,7,8,7,1,1,4,3};
        var output=new StringBuilder();
        for(int deposit=2;deposit<20;deposit++){
            int batch=new[]{143,40,20,10}[(landing+deposit-1)%4];
            var shape=(Formation)((landing+deposit-1)%3);
            string line=Line(landing,rival[landing-1],143,batch,shape,deposit:deposit);
            if(line.Length==0)throw new Exception("Invalid candidate pair");
            output.AppendLine(line.Replace("RTE ","RIDGE "));
        }
        return output.ToString();
    }
    public static string Ridge1()=>Deposits(1);
    public static string Ridge2()=>Deposits(2);
    public static string Ridge3()=>Deposits(3);
    public static string Ridge4()=>Deposits(4);
    public static string Ridge5()=>Deposits(5);
    public static string Ridge6()=>Deposits(6);
    public static string Ridge7()=>Deposits(7);
    public static string Ridge8()=>Deposits(8);
    public static string Peninsulas(){
        var output=new StringBuilder();
        int[,] flights={{1,6,9},{4,7,3},{2,4,5},{6,1,7},{4,7,12},{2,7,13},{1,6,16},{5,1,4},{4,2,19},{7,2,10}};
        for(int i=0;i<flights.GetLength(0);i++)
            output.AppendLine(Line(flights[i,0],flights[i,1],143,new[]{143,40,20,10}[i%4],(Formation)(i%3),deposit:flights[i,2]));
        return output.ToString();
    }
    public static string Jetties()=>Line(1,6,143,143,deposit:12)+"\n"+
        Line(3,8,143,20,Formation.Column,deposit:12)+"\n"+Line(3,8,143,20,Formation.Wedge,deposit:16);
    public static string Cape()=>Line(1,6,143,143,deposit:12)+"\n"+Line(6,1,143,143,deposit:12);
    public static string Regiments()=>Line(1,6,143,143)+"\n"+Line(6,1,143,40,Formation.Line)+"\n"+
        Line(4,7,143,20,Formation.Wedge)+"\n"+Line(2,7,143,10,Formation.Column);
    public static string Sample()=>Line(3,8,80,80,verbose:true)+"\n"+Line(1,6,80,10)+"\n"+Line(7,4,40,20);
    public static string Crowded()=>Line(2,1,80,20,Formation.Line);
    public static string All(){
        int[,] cases={{3,8},{8,3},{1,6},{6,1},{4,7},{7,4},{5,1},{1,5},{4,3},{3,4},
                       {8,5},{5,8},{2,4},{4,2},{2,7},{7,2},{2,1},{1,2}};
        var output=new StringBuilder();
        for(int i=0;i<cases.GetLength(0);i++)
            output.AppendLine(Line(cases[i,0],cases[i,1],80,new[]{80,20,10}[i%3],(Formation)(i%3)));
        return output.ToString();
    }
    public static string Gates(){
        int[,] cases={{1,3},{2,3},{2,4},{3,7},{4,5},{4,6},{2,6},{2,7},{2,8},{2,8}};
        var output=new StringBuilder();
        for(int i=0;i<10;i++)output.AppendLine(Line(cases[i,0],cases[i,1],40,40,Formation.Line,i+1));
        return output.ToString();
    }
    public static string Closures()=>Line(3,8,60,60,Formation.Wedge,4,true)+"\n"+
        Line(3,1,40,40,Formation.Wedge,1,true)+"\n"+Line(2,7,60,60,Formation.Wedge,7,true);
}
