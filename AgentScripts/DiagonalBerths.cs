using System;
using UnityEngine;
using Strait;

// Place two orders on opposite sides of the old six-metre spatial bins.
// Two trucks turning obliquely can span more than a single bin.
public static class DiagonalBerths
{
    static string Pair(float gap,int yaw){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true)){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side==1||!u.building);s.Refresh();
        var a=s.Spawn(Kind.Mule,0,new Vector2(-71,3));
        var b=s.Spawn(Kind.Mule,0,new Vector2(-71,-4));
        var right=new Vector2(-52,0);var left=right-Vector2.right*gap;
        void Park(Troop unit,Vector2 flag){
            if(s.grid.Room(flag)<2)throw new Exception("obstructed parking test");
            var order=new FieldOrder{action=Directive.Move,direction=(ushort)(yaw+1),squad=new[]{unit.id},point=flag};
            if(!s.Execute(order,0))throw new Exception("order rejected");
        }
        Park(a,left);Park(b,right);
        if((a.goal-left).sqrMagnitude>.01f)throw new Exception("first slot unavailable");
        var along=a.march.facing;
        var across=new Vector2(along.y,-along.x);
        var delta=a.goal-b.goal;
        float x=Mathf.Abs(Vector2.Dot(delta,across)),z=Mathf.Abs(Vector2.Dot(delta,along));
        bool hull=x<2*1.47f&&z<2*2.84f;
        bool parking=x<2*1.72f&&z<2*2.94f;
        return $"{gap:F2} yaw {yaw} centres {a.goal:F2}, {b.goal:F2} hullOverlap={hull} marginOverlap={parking}";
    }
    public static string Run(){
        var results=new[]{Pair(6.08f,63),Pair(6.75f,60),Pair(7.02f,60)};
        return string.Join("\n",results);
    }
    public static string Verify(){
        var result=Run();
        if(result.Contains("Overlap=True"))throw new Exception(result);
        return "PASS "+result;
    }
}
