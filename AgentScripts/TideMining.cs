using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Public expansion order, regular prices and mining. The second player in
// the test does not issue orders. No refineries, lanes or credits injected.
public static class TideMining {
    static string Test(bool fixedPair){
        var map=ReachTerrain.Tide;
        var text=new StringBuilder();
        int opened=0,delivered=0,rich=0,missed=0,hq=0,blocked=0;
        float worst=0;
        for(int i=2;i<20;i++){
            var p=FieldLayout.Tide.ore[i];
            var starts=map.hints.OrderByDescending(n=>(ReachTerrain.Position(n)-p).sqrMagnitude).ToArray();
            int b=fixedPair?map.hints[4]:starts[0];
            int a=fixedPair?map.hints[0]:starts.First(n=>map.Pairable(n,b));
            var plan=new BattlePlan(Operation.Assault,Sector.Tide,Challenge.Regular,true).WithLanding(a,b);
            if(!plan.ValidStart)throw new Exception("unusable fixed pair "+i);
            var s=new Skirmish(plan){phase=Phase.Running};
            if(s.layout.ore[i]!=p)throw new Exception("changed seam "+i);
            var escort=s.units.Where(t=>t.alive&&t.weapon&&!t.building&&t.side==0&&!t.kind.Vessel()).ToArray();
            if(escort.Length!=10)throw new Exception("starting escort");
            int money=s.funds[0];
            var o=new FieldOrder{action=Directive.Expand,squad=escort.Select(t=>t.id).ToArray(),point=p,formation=Formation.Wedge};
            if(!s.Execute(o,0)){
                text.Append($" rejected {i+1} {s.message}, ");missed++;continue;
            }
            if(s.funds[0]!=money-Kind.Smelter.Info().price)throw new Exception("price "+i);
            int waiting=0,contested=0;
            for(int n=0;n<235*30&&s.phase==Phase.Running;n++){
                s.Tick(Skirmish.Step);
                if(s.ticks%30!=0)continue;
                if(s.expeditions[0,i]?.waiting==true)waiting++;
                if(s.expeditions[0,i]?.contested==true)contested++;
                if(s.RecentCargo(i)>0||s.expeditions[0,i]==null&&s.Refinery(i)==null)break;
            }
            var mine=s.Refinery(i);
            if(s.RecentCargo(0)>0)hq++;
            if(mine!=null&&!mine.constructing)opened++;
            if(mine!=null&&!mine.constructing&&s.RecentCargo(i)>=s.YieldAt(i)&&s.Workers(0,i)>0){
                delivered++;
                if(s.YieldAt(i)==510)rich++;
                worst=Math.Max(worst,s.time);
            }else{
                missed++;if(contested>0)blocked++;
                text.Append($" mine={i+1} {p} {s.time:F0}s posted={mine!=null} waiting={waiting} contested={contested} {s.message}");
            }
        }
        if(missed>0||rich!=6||opened!=18||delivered!=18||hq!=18)throw new Exception("mining "+text);
        return $"fixed={fixedPair} opened={opened} paid={delivered} rich={rich} hq={hq} longest={worst:F0}s missing={missed} contested={blocked} {text}";
    }
    public static string Run()=>Test(false);
    public static string Home()=>Test(true);
}
