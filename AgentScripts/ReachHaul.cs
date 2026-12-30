using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Every headland which needed a wider drive during development. Leave the
// entire starting army parked and order one truck through it in both directions.
public static class ReachHaul {
    static readonly int[] headlands={
        356,357,397,398,399,438,439,473,507,549,588,589,
        590,627,628,629,630,631,672,771,772,819,820,917,
        918,919,974,975,976,977,978,1033,1034,1035,1036,1037,
        1038,1093,1094,1095,1096,1097,1098,1158,1159,3394,4243,4278,
        4296,4303,4340,4356,4357,4363,4405,4406,4449,4450,4451,8344,
        8459,8468,8472,8474,8593,10361,10391,10392,10480,10502,10503,10527,
        10528,10783,10784,10820,10821,10861,11760,11840,11926,12023,12219,12220,
        12221,14741,15598,15599,15600,15660,15669,15674,15675,15728,15750,15752,
        15814,15815,15849,15895,15920,16001,16002,16080,16081,16082,16162,16239,
        16651,
    };
    static Vector2 Away(Skirmish s,Vector2 home,Vector2 from){
        float best=float.MaxValue;
        var aim=home;
        for(int i=0;i<64;i++){
            float a=i*Mathf.PI/32;
            var p=home+new Vector2(Mathf.Round(Mathf.Sin(a)*38),Mathf.Round(Mathf.Cos(a)*38));
            if(!s.layout.Contains(p)||s.grid.Room(p)<4||!s.grid.Linked(home,p)||s.grid.Shore(p)==0)continue;
            float cost=p.sqrMagnitude*.001f+Mathf.Abs((from-p).magnitude-38)-s.grid.Room(p)*.4f;
            if(cost<best){aim=p;best=cost;}
        }
        if(aim==home)throw new Exception("No destination for "+home);
        return aim;
    }
    static string Test(int index,Opening kind,int outLane=1){
        var t=ReachTerrain.Shared;
        int a=t.Site(index);
        var home=ReachTerrain.Position(a);
        int b=t.Nearest(-home,a);
        var plan=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,7).WithLanding(a,b,kind);
        var s=new Skirmish(plan){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=0);s.Refresh();
        var pair=s.units.Where(u=>u.kind==Kind.Mule).ToArray();
        var truck=pair[outLane-1];
        var partner=pair.Length==2?pair[2-outLane]:null;
        for(int i=0;i<30*9;i++)s.Tick(Skirmish.Step);
        var aim=Away(s,home,truck.pos);
        float distance=(aim-truck.pos).magnitude;
        if(!s.Execute(new FieldOrder{action=Directive.Move,point=aim,squad=new[]{truck.id}},0))throw new Exception("Order "+index);
        var goal=truck.goal;
        int n=0;
        while(truck.directed&&n<30*90){n++;s.Tick(Skirmish.Step);}
        bool arrived=!truck.directed&&(truck.pos-goal).sqrMagnitude<6*6;
        var end=truck.pos;
        int returned=0,paid=0,income=s.earned,other=0;
        for(int i=1;i<=30*90&&arrived;i++){
            int before=truck.ore,previous=partner?.ore??0;
            s.Tick(Skirmish.Step);
            if(partner!=null&&partner.ore<previous)other++;
            if(truck.ore<before){
                if(paid==0)returned=i;
                paid++;
            }
            if(paid>=3&&(partner==null||other>=2))break;
        }
        string note=arrived&&paid>=3&&(partner==null||other>=2)?"":$" aim={aim} goal={goal} end={end} last={truck.pos} waiting={truck.directed}";
        return FormattableString.Invariant($"HAUL yard={index} code={LandingCode.Write(plan)} kind={kind} lane={outLane} metres={distance:F1} exit={n/30f:F1} arrived={arrived} return={returned/30f:F1} trips={paid} other={other} income={s.earned-income}{note}\n");
    }
    static string Set(int first,int count){
        var result=new StringBuilder();
        foreach(int i in headlands.Skip(first).Take(count)){
            result.Append(Test(i,Opening.Armour));
            result.Append(Test(i,Opening.Industry));
            result.Append(Test(i,Opening.Industry,2));
        }
        return result.ToString();
    }
    public static string First()=>Set(0,22);
    public static string Second()=>Set(22,22);
    public static string Third()=>Set(44,22);
    public static string Fourth()=>Set(66,22);
    public static string Fifth()=>Set(88,21);
    public static string West()=>Set(103,4);
    public static string Run()=>Set(0,3);
}
