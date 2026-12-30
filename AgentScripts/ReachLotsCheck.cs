using System;
using System.Linq;
using System.Text;
using System.Reflection;
using UnityEngine;
using Strait;
using Grid=Strait.Grid;
public static class ReachLotsCheck{
    public static string Run(){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7));
        var seats=new byte[(Grid.X*2+1)*(Grid.Z*2+1)];
        var t=s.layout.terrain;
        var output=new StringBuilder();
        var field=typeof(Skirmish).GetField("survey",BindingFlags.Instance|BindingFlags.NonPublic);
        var capacity=(byte[])typeof(ReachTerrain).GetField("capacity",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(t);
        int compared=0,total=0;
        foreach(var k in new[]{Kind.Sentry,Kind.Dynamo,Kind.Foundry,Kind.Smelter,Kind.Barracks,Kind.Relay}){
            int n=0;s.BuildMask(k,seats);
            var raw=((byte[][])field.GetValue(s))[(int)k];
            float r=k.Info().radius;
            for(int z=-Grid.Z;z<=Grid.Z;z++)
            for(int x=-Grid.X;x<=Grid.X;x++){
                var p=new Vector2(x,z);
                int cell=(z+Grid.Z)*(Grid.X*2+1)+x+Grid.X;
                bool pass=s.grid.Lot(p,r)&&!s.points.Any(a=>(a.pos-p).sqrMagnitude<(r+5.9f)*(r+5.9f))&&!s.layout.ore.Any(a=>(a-p).sqrMagnitude<(r+3.3f)*(r+3.3f));
                bool valid=s.Invalid(k,p,preview:true)==null;
                if((seats[cell]>0)!=valid){
                    if(n<2)output.AppendLine($"Visible {k} at {p} preview={seats[cell]} verdict={s.Invalid(k,p,preview:true)}");
                    n++;
                }
                compared++;
                if((raw[cell]>0)!=pass){
                    if(n<2)output.AppendLine($"{k} at {p} {raw[cell]} grade={capacity[ReachTerrain.Cell(p)]}/{r*40} lvl={t.Level(p,r)} lot={s.grid.Lot(p,r)} prop={s.grid.Occupied(p,r-.26f)}");
                    n++;
                }
            }
            total+=n;
            output.AppendLine($"{k} {n} issues");
        }
        s.BuildMask(Kind.Relay,seats,true);
        for(int z=-Grid.Z;z<=Grid.Z;z++)
        for(int x=-Grid.X;x<=Grid.X;x++){
            int cell=(z+Grid.Z)*(Grid.X*2+1)+x+Grid.X;
            var p=new Vector2(x,z);
            if((seats[cell]>0)!=(s.CampError(p)==null)){
                if(total<3)output.AppendLine($"Camp at {p} preview={seats[cell]} verdict={s.CampError(p)}");
                total++;
            }
            compared++;
        }
        if(total>0)throw new Exception(output.ToString()+"Errors "+total);
        return $"PASS {compared} live placement previews across all six structures and remote outposts";
    }
}
