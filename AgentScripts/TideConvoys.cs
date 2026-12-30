using System;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using UnityEngine;
using Strait;

public static class TideConvoys
{
    static void Verify(bool test,string what){
        if(!test)throw new Exception(what);
    }
    static Skirmish Game(){
        var g=new Skirmish(new BattlePlan(Operation.Frontier,Sector.Tide,Challenge.Regular,true));
        g.phase=Phase.Running;
        return g;
    }
    static List<Troop> Fleet(Skirmish g,Vector2 origin,int size){
        var list=new List<Troop>();
        for(int r=0;r<120;r++){
            for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++){
                if(Math.Max(Math.Abs(i),Math.Abs(j))!=r)continue;
                var p=origin+new Vector2(i,j)*5.55f;
                if(!g.lanes.Free(p))continue;
                var u=g.Spawn(Skirmish.ShipTypes[list.Count%4],0,p);
                list.Add(u);if(list.Count==size)return list;
            }
        }
        throw new Exception("fleet size");
    }
    static void Order(Skirmish g,List<Troop> list,Vector2 p,Formation shape=Formation.Wedge,bool queue=false){
        Verify(g.Execute(new FieldOrder{action=Directive.Move,point=p,formation=shape,
                append=queue,squad=list.ConvertAll(u=>u.id).ToArray()},0),"order not accepted");
    }
    static string Monitor(Skirmish g,int seconds,bool dump=false){
        float gaps=float.MaxValue,greatest=0;
        int missing=0,far=0,at=0,under=0;
        var ships=g.units.FindAll(u=>u.kind.Vessel());
        var watch=Stopwatch.StartNew();
        double peak=0;
        for(int i=0;i<seconds*30;i++){
            long start=watch.ElapsedTicks;
            g.Tick(Skirmish.Step);
            peak=Math.Max(peak,(watch.ElapsedTicks-start)*1000d/Stopwatch.Frequency);
            int still=0;
            foreach(var u in ships){
                Verify(g.Sea.Water(u.pos)&&g.lanes.Free(u.pos),"stranded at "+u.pos);
                Verify((u.previous-u.pos).sqrMagnitude<2.5f,"jumped "+(u.previous-u.pos)+" at "+u.pos);
                if(u.directed)still++;
                if(g.layout.terrain.GateAt(ReachTerrain.Cell(u.pos))!=0)under++;
            }
            if(still==0&&i>10){at=i/30;break;}
        }
        // Let the last passing ships clear the turning area before measuring berth recovery.
        for(int i=0;i<150;i++)g.Tick(Skirmish.Step);
        var log=new StringBuilder();
        foreach(var u in ships){
            if(u.directed){
                missing++;
                if((u.pos-u.goal).sqrMagnitude>11*11)far++;
                if(dump&&missing<10)log.Append($" {u.id} {u.pos} -> {u.goal} path {u.path.Count} next {(u.path.Count>0?u.path[u.path.Count-1]:u.goal)};");
            }
            greatest=Math.Max(greatest,(u.pos-u.goal).magnitude);
            foreach(var v in ships)if(v!=u)gaps=Mathf.Min(gaps,(v.pos-u.pos).magnitude);
        }
        Verify(missing==0&&gaps>=2.8f,"fleet stalled "+missing+" spacing "+gaps+log);
        return $"n={ships.Count} at={at} under={under} moving={missing} far={far} worst={greatest:0.0} spacing={gaps:0.0} cpu={watch.ElapsedMilliseconds}ms peak={peak:0.00}ms"+log;
    }
    public static string Run(){
        var log=new StringBuilder();
        var g=Game();var sea=g.Sea;
        var line=Fleet(g,sea.fields[1],14);
        Order(g,line,sea.fields[8],Formation.Column);
        log.AppendLine("river "+Monitor(g,155,true));
        Order(g,line,sea.fields[9],Formation.Line);
        log.AppendLine("line "+Monitor(g,60,true));
        Order(g,line,sea.fields[1],Formation.Wedge);
        log.AppendLine("return "+Monitor(g,150,true));
        g=Game();
        var a=Fleet(g,new Vector2(1,0),12);
        var b=Fleet(g,new Vector2(153,-23),12);
        Order(g,a,new Vector2(150,-27));
        Order(g,b,new Vector2(-5,-6));
        log.AppendLine("opposed "+Monitor(g,170,true));
        return log.ToString();
    }
    public static string Gathering(){
        var g=Game();var sea=g.Sea;
        var a=Fleet(g,new Vector2(-152,65),12);
        var b=Fleet(g,new Vector2(150,-30),12);
        var c=Fleet(g,new Vector2(-30,124),12);
        var d=Fleet(g,new Vector2(152,62),12);
        Order(g,a,new Vector2(-8,0));
        Order(g,b,new Vector2(-8,0));
        Order(g,c,new Vector2(-8,0));
        Order(g,d,new Vector2(-8,0));
        return Monitor(g,225,true);
    }
    public static string Oil(){
        var g=Game();var sea=g.Sea;
        foreach(var p in sea.fields)g.Spawn(Kind.Derrick,0,p);
        g.Refresh();
        int bad=0,shortest=100000;
        var path=new List<Vector2>();
        foreach(var a in sea.fields)foreach(var b in sea.fields){
            if(!g.lanes.Route(a,b,path))bad++;
            if(a!=b&&path.Count<shortest)shortest=path.Count;
        }
        var line=Fleet(g,new Vector2(0,-2),8);
        Order(g,line,new Vector2(-52,119));
        return $"oil broken={bad} shortest={shortest} "+Monitor(g,160,true);
    }
}
