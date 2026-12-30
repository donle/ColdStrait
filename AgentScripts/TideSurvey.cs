using System;
using System.Collections.Generic;
using UnityEngine;
using Strait;

public static class TideSurvey
{
    static void Verify(bool ok,string error){
        if(!ok)throw new Exception("Tide chart: "+error);
    }
    public static string Run(){
        var t=ReachTerrain.Tide;
        var plan=BattlePlan.Seaway;
        var sea=t.channels;
        var water=new Tideway(sea);
        var ports=new Mooring[t.Count];var bases=new Vector2[t.Count];
        var unique=new HashSet<Vector2>();
        var corners=new List<Vector2>();
        int pairs=0,conflicts=0,failed=0;
        float far=0;
        for(int i=0;i<t.Count;i++){
            int cell=t.Site(i);
            var p=bases[i]=ReachTerrain.Position(cell);
            var m=ports[i]=sea.Port(p,t.Shore(cell));
            Verify(m.Valid&&water.Free(m.launch)&&water.Free(m.sea)&&water.Clear(m.sea,m.launch),"dock "+p);
            Verify(t.Shore(ReachTerrain.Cell(m.land))==t.Shore(cell),"wrong coast "+p);
            unique.Add(m.sea);far=Mathf.Max(far,(m.sea-p).magnitude);
        }
        // The first-choice construction must never leave the second shore stranded.
        var known=new Dictionary<(Vector2,int),bool>();
        for(int i=0;i<ports.Length;i++){
            var a=ports[i];
            for(int j=0;j<ports.Length;j++){
                if((bases[i]-bases[j]).sqrMagnitude<76*76)continue;
                pairs++;
                var b=ports[j];
                if((b.sea-a.sea).sqrMagnitude>=324&&(b.launch-a.launch).sqrMagnitude>=121&&
                    (a.launch-b.sea).sqrMagnitude>=81&&(a.sea-b.launch).sqrMagnitude>=81)continue;
                conflicts++;
                if(!known.TryGetValue((a.sea,j),out bool good))
                    known[(a.sea,j)]=good=sea.Port(bases[j],b.coast,Hydrography.PortRange,a).Valid;
                if(!good){
                    if(failed<5)Debug.Log("conflict "+bases[i]+" / "+bases[j]);
                    failed++;
                }
            }
        }
        Verify(failed==0,"invalid pairs "+failed);
        int bridges=0,fords=0;
        for(int i=1;i<t.gates.Length;i++){
            var g=t.gates[i];
            if(!g.Ford){
                Verify(water.Clear(g.centre-g.Right*(g.width*.5f),g.centre+g.Right*(g.width*.5f)),"pass under bridge "+i);
                Verify(t.Height(g.centre)>2.7f,"span "+i);
                bridges++;
            }else{
                Verify(!water.Free(g.centre),"ford "+i);
                fords++;
            }
        }
        int routes=0;
        foreach(var from in sea.fields)foreach(var to in sea.fields){
            Verify(water.Route(from,to,corners),"isolated "+from+to);
            var p=from;
            for(int k=corners.Count-1;k>=0;k--){
                Verify(water.Clear(p,corners[k]),"cut corner "+p+corners[k]);
                p=corners[k];
            }
            Verify((p-to).sqrMagnitude<.1f,"wrong endpoint");
            routes++;
        }
        var dice=new System.Random(7051);
        for(int j=0;j<400;j++){
            plan=t.Roll(plan,(Approach)(j%4),dice);
            string text=LandingCode.Write(plan);
            Verify(text.StartsWith("T51")&&LandingCode.Read(text,false,out var copy)&&text==LandingCode.Write(copy),"invalid code "+text);
            var layout=FieldLayout.For(plan);
            Verify(layout.Naval&&layout.docks[1].Valid,"no launch");
        }
        return $"Sites {t.Count} / {pairs:N0} ordered starts / {conflicts} adjusted / {unique.Count} distinct yards / farthest {far:0.00} / {bridges} bridges {fords} shoals / {routes} oil routes / 400 T51 codes";
    }
}
