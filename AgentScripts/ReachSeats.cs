using System;
using UnityEngine;
using Strait;
using System.IO;
using System.Linq;
using System.Reflection;

public static class ReachSeats{
    public static string Before()=>Record(true);
    public static string After()=>Record(false);
    static string Record(bool save){
        var scores=new MemoryStream();
        int count=0,commands=0;
        using(var log=new BinaryWriter(scores,System.Text.Encoding.UTF8,true)){
            void Write(Vector2 p){log.Write(p.x);log.Write(p.y);count++;}
            var data=ReachTerrain.Shared;
            for(int i=0;i<9;i++){
                var plan=new BattlePlan(Operation.Assault,i==8?Sector.Delta:Sector.Reach,Challenge.Regular,true,7);
                if(i<8)plan=plan.WithLanding(data.hints[i],data.hints[new[]{5,3,7,6,0,0,3,2}[i]],(Opening)(i/2));
                var s=new Skirmish(plan){phase=Phase.Running};
                if(i==0)typeof(FieldBenchmark).GetMethod("AssembleReach",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s});
                foreach(var u in s.units)Write(u.pos);
                var army=s.units.Where(t=>t.side==0&&!t.building&&t.weapon).ToArray();
                int[] ids=army.Select(u=>u.id).ToArray();
                foreach(var dest in s.layout.ore){
                    foreach(var shape in new[]{Formation.Wedge,Formation.Line,Formation.Column}){
                        if(!s.Execute(new FieldOrder{action=Directive.Move,squad=ids,point=dest,formation=shape},0))throw new Exception("rejected");
                        foreach(var u in army)Write(u.LastStop);
                        commands++;
                    }
                }
            }
        }
        var bytes=scores.ToArray();
        const string path="Logs/ReachRanksBefore.bin";
        if(save)File.WriteAllBytes(path,bytes);
        else{
            var other=File.ReadAllBytes(path);
            if(other.Length!=bytes.Length)throw new Exception("sample mismatch");
            int changed=0,first=-1;
            for(int i=0;i<bytes.Length;i++)if(bytes[i]!=other[i]){
                changed++;if(first<0)first=i;
            }
            if(changed!=0)return $"Difference at {first}, {changed} bytes changed";
        }
        return $"PASS {(save?"stored reference":"bit-exact comparison")} {count} positions across {commands} orders";
    }
}
