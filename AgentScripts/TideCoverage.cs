using System;
using System.Collections.Generic;
using UnityEngine;
using Strait;

public static class TideCoverage {
    public static string Run(){
        var t=ReachTerrain.Tide;
        var preview=new FiringChart();
        var live=new FiringChart();
        var bands=preview.bands;
        int obscured=0;
        var seen=new HashSet<Vector2>();
        float range=Kind.Bastion.Info().radius+Kind.Monitor.Info().reach;
        int cases=0,shots=0,deep=0,build=0;
        var examples=new List<string>();
        void Inspect(BattlePlan plan,int expected=0){
            if(!plan.ValidStart)throw new Exception("unsafe deployment");
            var s=new Skirmish(plan);
            for(int side=0;side<2;side++){
                cases++;
                if(plan.Build)build++;
                var hq=s.layout.Base(side);
                preview.Plan(s.layout,side,!plan.Build);
                var nearest=preview.nearest;
                float gap=preview.gap;
                void Sight(bool all){
                    foreach(var u in s.units)if(u.kind.Offshore())u.visible=all;
                    live.Observe(s,side);
                    if(live.nearest!=preview.nearest||live.Reading!=preview.Reading||
                       live.bands.Count!=bands.Count)throw new Exception("visibility dependent readings");
                    for(int j=0;j<bands.Count;j++)
                        if(bands[j]!=live.bands[j])throw new Exception("visibility mismatch");
                }
                Sight(true);
                if(!s.lanes.Free(nearest))throw new Exception("invalid nearest");
                seen.Clear();
                foreach(var row in bands)for(int n=0;n<row.z;n++){
                    var aim=new Vector2(row.x+n,row.y);
                    if(!seen.Add(aim))throw new Exception("duplicate span");
                }
                int count=0;
                float closest=float.MaxValue;
                for(int z=-ReachTerrain.Z;z<=ReachTerrain.Z;z++)for(int x=-ReachTerrain.X;x<=ReachTerrain.X;x++){
                    var p=new Vector2(x,z);
                    if(!s.lanes.Free(p))continue;
                    float d=Vector2.Distance(p,hq);
                    closest=Mathf.Min(d,closest);
                    if(d>range)continue;
                    if(!seen.Contains(p))throw new Exception("missing position "+p);
                    count++;
                }
                if(Mathf.Abs(closest-Kind.Bastion.Info().radius-gap)>.001f||seen.Count!=count)throw new Exception("coverage mismatch");
                if(count>0)shots++;else deep++;
                // A hidden yard must not punch a telltale hole in the forecast.
                preview.Plan(s.layout,side,false);
                Sight(false);
                int publicCount=0;
                foreach(var row in live.bands)publicCount+=(int)row.z;
                if(publicCount>count)obscured++;
                if(expected!=0&&side==1){
                    if((expected>0)!=(count>0))throw new Exception("near / far test");
                    examples.Add($"HQ {hq:F0} nearest {nearest:F0} edge {gap:F2}m shots {count}");
                }
            }
        }
        for(int a=0;a<t.hints.Length;a++)for(int b=0;b<t.hints.Length;b++){
            if(!t.Pairable(t.hints[a],t.hints[b]))continue;
            Inspect(BattlePlan.OilFields.WithLanding(t.hints[a],t.hints[b]));
            Inspect(new BattlePlan(Operation.Frontier,Sector.Tide,Challenge.Regular).WithLanding(t.hints[a],t.hints[b]));
        }
        foreach(string key in new[]{"T51/-117,72/-31,85/1241","T51/-117,72/20,89/1241"}){
            if(!LandingCode.Read(key,false,out var plan))throw new Exception("deployment code");
            Inspect(plan,key.Contains("-31,85")?1:-1);
        }
        if(cases!=196||shots!=167||deep!=29||build!=96||obscured<1)throw new Exception("sample size");
        return $"PASS {cases} HQs (frontier {build}), in range {shots}, inland {deep}, every navigable square compared. Visible/hidden shipyard checks passed, {obscured} distinct masks. "+string.Join(" / ",examples);
    }
}
