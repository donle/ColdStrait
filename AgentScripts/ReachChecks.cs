using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Edit mode. Survey data is read from the exact Resources asset used by the player.
public static class ReachChecks
{
    static void Check(bool result,string message){
        if(!result)throw new Exception("Reach: "+message);
    }
    static void Step(Skirmish game,int ticks){
        for(int i=0;i<ticks;i++)game.Tick(Skirmish.Step);
    }
    static void Filters(ReachTerrain t){
        var dice=new System.Random(238);
        int At(int x,int z)=>ReachTerrain.Cell(x,z);
        void Test(Approach style,int home,int old,int expected,int count){
            var plan=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,false,7)
                .WithLanding(home,old,Opening.Recon).Against(2);
            var same=t.Opponent(plan,style,null,out int found);
            Check(plan.ValidStart&&found==count&&same.landingA==home&&same.landingB==old,"strategy count "+style);
            for(int i=0;i<8;i++){
                var next=t.Opponent(plan,style,dice,out found);
                Check(found==count&&next.landingA==home&&next.landingB==expected&&next.ValidStart&&
                    next.opening==Opening.Recon&&next.rival==2&&next.extraGroups==7,"locked home "+style);
                Check(t.Roll(plan,style,dice,true).landingB==expected,"alternate site "+style);
            }
        }
        int north=At(-22,84);
        Test(Approach.Across,At(83,-127),north,north,0);
        Test(Approach.Across,At(92,-121),north,At(136,38),1);
        Test(Approach.Across,At(92,-121),At(136,38),At(136,38),1);
        Test(Approach.Across,At(80,-125),At(14,26),At(16,27),2);
        Test(Approach.Across,At(80,-125),At(16,27),At(14,26),2);
        Test(Approach.Distant,At(-3,-108),north,north,0);
        Test(Approach.Distant,At(-4,-109),north,At(130,89),1);
        Test(Approach.Distant,At(-4,-109),At(130,89),At(130,89),1);
        Test(Approach.Distant,At(-3,-109),At(130,89),At(-134,90),2);
        Test(Approach.Distant,At(-3,-109),At(-134,90),At(130,89),2);
    }
    public static string Geography(){
        var field=FieldLayout.Reach;
        var data=field.terrain;
        Filters(data);
        Check(data.Count>=15000&&field.ore.Length==20&&field.Rich(14)&&!field.Rich(13),"map data");
        var plan=new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7);
        var s=new Skirmish(plan){phase=Phase.Running};
        Check(s.units.Count==172&&s.points.Length==3,"opening "+s.units.Count);
        int[] islands=new int[4];
        for(int i=0;i<data.Count;i++){
            int id=data.Site(i),bank=data.Shore(id);
            var hq=ReachTerrain.Position(id);
            Check(bank!=0&&s.grid.Lot(hq,Kind.Bastion.Info().radius),"hq "+hq);
            islands[bank]++;
            for(int j=0;j<5;j++){
                var p=data.Lot(id,j);
                float r=j switch{0=>3.43f,1=>2.69f,2=>3.61f,3=>2.62f,_=>2.5f};
                Check(s.grid.Lot(p,r)&&s.grid.Shore(p)==bank,"lot "+j+" at "+p+" base "+hq);
                Check((p-hq).sqrMagnitude>=81,"stacked lot "+hq+" "+p);
                foreach(var post in s.points)Check((p-post.pos).magnitude>=r+5.9f,"tower "+hq+" "+p);
                for(int m=2;m<field.ore.Length;m++)Check((p-field.ore[m]).magnitude>=r+3.3f,"ore "+m+" "+p);
            }
        }
        int bridges=0,fords=0;
        for(int i=1;i<=10;i++){
            var gate=data.gates[i];var p=gate.centre;
            Check(s.grid.Material(p)==(gate.Ford?Surface.Ford:Surface.Bridge),"gate material "+i);
            Check(s.grid.Clear(p-gate.axis*11,p+gate.axis*11),"gate obstruction "+i);
            int a=s.grid.Shore(p-gate.axis*11),b=s.grid.Shore(p+gate.axis*11);
            Check(a>0&&b>0&&a!=b,"gate "+i+" banks "+a+" "+b);
            if(gate.Ford)fords++;else bridges++;
        }
        Check(!plan.WithLanding(5,100).ValidStart&&!plan.WithLanding(data.hints[0],data.hints[0]).ValidStart,"bad sites");
        var json=JsonUtility.ToJson(plan.WithLanding(data.hints[0],data.hints[4],Opening.Industry));
        var restored=JsonUtility.FromJson<BattlePlan>(json);
        Check(restored.ValidStart&&restored.landingA==data.hints[0]&&restored.landingB==data.hints[4]&&restored.opening==Opening.Industry,"restore");
        return $"PASS {data.Count} sites x 6 lots, islands {string.Join("/",islands)}, {data.crags.Length} rocks, {bridges} bridges and {fords} fords, 10 locked-home cases";
    }
    public static string Deployment(){
        var data=ReachTerrain.Shared;
        var dice=new System.Random(3169);
        int openings=0,troops=0,worst=0,marooned=0;
        string first="";
        var include=new List<BattlePlan>();
        var basic=new BattlePlan(Operation.Control,Sector.Reach,Challenge.Regular,true,7);
        foreach(int a in data.hints)foreach(int b in data.hints)if(data.Pairable(a,b))
            include.Add(basic.WithLanding(a,b));
        for(int i=0;i<112;i++){
            var next=data.Roll(basic,(Approach)(i%4),dice);
            next.opening=(Opening)((i/4)%4);include.Add(next);
        }
        foreach(var plan in include){
            var s=new Skirmish(plan){phase=Phase.Running};
            openings++;
            var reach=new bool[351*281];
            var todo=new Queue<Vector2>();
            void Visit(Vector2 p){
                if(!s.grid.Free(p))return;
                int i=(int)p.x+175+351*((int)p.y+140);
                if(reach[i])return;
                reach[i]=true;todo.Enqueue(p);
            }
            var center=data.gates[3].centre;
            Visit(new Vector2(Mathf.Round(center.x),Mathf.Round(center.y)));
            while(todo.Count>0){
                Vector2 p=todo.Dequeue();
                Visit(p+Vector2.up);Visit(p-Vector2.up);Visit(p+Vector2.right);Visit(p-Vector2.right);
            }
            for(int i=0;i<s.units.Count;i++){
                var u=s.units[i];if(u.building)continue;
                troops++;
                var origin=s.layout.Base(u.side);
                var key=origin+" "+plan.opening+" unit "+u.id+" "+u.kind+" at "+u.pos;
                int index=Mathf.RoundToInt(u.pos.x)+175+351*(Mathf.RoundToInt(u.pos.y)+140);
                if(!reach[index]){
                    if(first=="")first=key;
                    marooned++;
                }
                Check(s.grid.Shore(u.pos)==s.grid.Shore(origin)&&s.grid.Free(u.pos),key);
                worst=Math.Max(worst,Mathf.CeilToInt((origin-u.pos).magnitude));
                for(int j=0;j<i;j++){
                    var v=s.units[j];if(v.building)continue;
                    float gap=(v.pos-u.pos).magnitude;
                    Check(gap>=v.spec.radius+u.spec.radius-.01f,key+" overlaps "+v.id+" "+v.pos+" "+gap);
                }
            }
        }
        Check(marooned==0,marooned+" units unreachable. First "+first);
        return $"PASS {openings} pairs. {troops} mobile spawns, max radius {worst} m, no trapped or overlapping units";
    }
}
