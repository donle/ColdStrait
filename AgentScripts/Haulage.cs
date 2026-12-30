using UnityEngine;
using Strait;
using System;
using System.Linq;

public static class Haulage
{
    static string Report(int i,int size,int side=0,bool frontier=false,bool trace=false){
        var mode=frontier?Operation.Frontier:Operation.Assault;
        var s=new Skirmish(new BattlePlan(mode,Sector.Delta,Challenge.Regular,true),null,side){phase=Phase.Running};
        s.funds[side]=12000;
        s.units.RemoveAll(u=>u.side!=side);s.Refresh();
        var ore=s.layout.ore[i];
        if(frontier){
            if(!s.Place(Kind.Smelter,new Vector2(-91,11)*(side==0?1:-1)))throw new Exception("placement");
            for(int a=0;a<315;a++)s.Tick(Skirmish.Step);
        }else if(i!=side){
            var party=s.units.Where(u=>u.weapon&&!u.building).Take(4).Select(u=>u.id).ToArray();
            s.Execute(new FieldOrder{action=Directive.Expand,squad=party,point=ore},side);
            for(int a=0;a<3850&&s.Refinery(i)?.constructing!=false;a++)s.Tick(Skirmish.Step);
            foreach(var u in s.units)if(u.kind==Kind.Mule&&u.deposit!=i)u.Hold();
        }
        for(int a=0;a<2;a++)s.Tick(Skirmish.Step);
        var plant=s.Refinery(i);
        if(plant==null)return "FAIL "+i+" no mine\n";
        for(int j=s.Workers(side,i);j<size;j++)
            if(!s.Order(Kind.Mule,side,plant.id))throw new Exception("order "+i+" / "+size);
        int at=0,last=0,gap=0,trips=0,t=0;
        object Value(Troop u,string key)=>typeof(Troop).GetField(key,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(u);
        var report="";
        for(int j=0;j<3600;j++){
            s.Tick(Skirmish.Step);
            if(j==600){at=s.earned;last=at;}
            if(j>600){
                if(s.earned!=last){
                    trips+=(s.earned-last)/s.YieldAt(i);
                    last=s.earned;t=0;
                }
                t++;gap=Math.Max(gap,t);
            }
            if(trace&&j%90==0&&j<1650)
                report+=$"T{s.time:F0} {s.earned} "+string.Join("; ",s.units.Where(u=>u.kind==Kind.Mule&&u.deposit==i)
                    .Select(u=>$"{u.id}@{u.pos:F1} lane{Value(u,"lane")} mine{Value(u,"shovel")} dock{Value(u,"hopper")} h{u.heading:F0} ore {u.ore} motion {u.motion:F2} dist {Vector2.Distance(ore,u.pos):F1} / {Vector2.Distance(plant.pos,u.pos):F1} wp {(u.path.Count==0?"-":u.path[^1].ToString("F1"))}"))+"\n";
        }
        return $"{(frontier?"build":"outpost")} M{i}x{size} trips {trips} gap {gap/30f:F1}s deposit {ore:F0} plant {plant.pos:F0} {(gap>600||trips<(size==1?10:24)?"FAIL":"ok")}\n"+report;
    }
    public static string North()=>Report(10,4,0,false,true);
    public static string South()=>Report(4,2,0,false,true);
    public static string Detail()=>Report(0,2,0,true,true);
    public static string Run(){
        string log=Report(0,2,0,true)+Report(1,2,1,true);
        for(int i=0;i<12;i++)log+=Report(i,2,i%2);
        return log;
    }
    public static string Full(){
        string log="";
        foreach(int n in new[]{1,2,3,4})for(int i=0;i<12;i++)log+=Report(i,n,i%2);
        return log;
    }
}
