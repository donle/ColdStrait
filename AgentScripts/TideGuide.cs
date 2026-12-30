using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Strait;

// Bake the deployment desk from the same fixed point choices and pathfinder
// as the Unity deployment menu. Do not include saved matches or local settings.
public static class TideGuide {
    static int Round(float v)=>Mathf.RoundToInt(v);
    static string Pair(Vector2 p)=>Round(p.x)+","+Round(p.y);
    static string ListOf(IEnumerable<Vector2> a){
        var fields=new List<string>();
        foreach(var p in a)fields.Add("["+Pair(p)+"]");
        return "["+string.Join(",",fields)+"]";
    }
    public static string Run(){
        var map=ReachTerrain.Tide;
        var sea=map.channels;
        var lanes=new Tideway(sea);
        var sites=new Vector2[map.Count];
        var ids=new int[map.Count];
        var yards=new List<Mooring>();
        var lookup=new Dictionary<Vector2,int>();
        int Register(Mooring m){
            if(!m.Valid)throw new Exception("missing port");
            if(lookup.TryGetValue(m.sea,out int id))return id;
            lookup[m.sea]=id=yards.Count;
            yards.Add(m);return id;
        }
        var text=new StringBuilder(500000);
        text.Append("// Generated from the playable map by AgentScripts/TideGuide.cs\nwindow.TideAtlas={\"sites\":[");
        for(int i=0;i<map.Count;i++){
            int cell=map.Site(i),shore=map.Shore(cell);
            var p=sites[i]=ReachTerrain.Position(cell);
            int port=ids[i]=Register(sea.Port(p,shore));
            if(i!=0)text.Append(',');
            text.Append($"[{Pair(p)},{shore},{port},{Pair(map.Lot(cell,1))}]");
        }
        text.Append("],\"reserve\":{");
        int options=0,pairs=0;
        var alternatives=new HashSet<(int,int)>();
        for(int i=0;i<sites.Length;i++){
            var a=yards[ids[i]];
            for(int j=0;j<sites.Length;j++){
                if((sites[i]-sites[j]).sqrMagnitude<76*76)continue;
                pairs++;
                var b=yards[ids[j]];
                if((a.sea-b.sea).sqrMagnitude>=324&&(a.launch-b.launch).sqrMagnitude>=121&&
                   (a.launch-b.sea).sqrMagnitude>=81&&(b.launch-a.sea).sqrMagnitude>=81)continue;
                if(!alternatives.Add((ids[i],j)))continue;
                int choice=Register(sea.Port(sites[j],b.coast,Hydrography.PortRange,a));
                if(options++>0)text.Append(',');
                text.Append($"\"{ids[i]}-{j}\":{choice}");
            }
        }
        text.Append("},\"ports\":[");
        var path=new List<Vector2>();
        int routes=0;
        for(int i=0;i<yards.Count;i++){
            var p=yards[i];
            if(i!=0)text.Append(',');
            text.Append($"[{Pair(p.sea)},{Pair(p.launch)},[");
            for(int j=0;j<sea.fields.Length;j++){
                if(!lanes.Route(p.launch,sea.fields[j],path))throw new Exception("isolated pier");
                path.Reverse();
                float distance=0;var before=p.launch;
                foreach(var q in path){
                    if(!lanes.Clear(before,q))throw new Exception("blocked section "+before+q);
                    distance+=(q-before).magnitude;before=q;
                }
                if(j!=0)text.Append(',');
                text.Append("["+Round(distance)+","+ListOf(path)+"]");routes++;
            }
            text.Append("]]");
        }
        var hints=new List<Vector2>();
        foreach(int id in map.hints)hints.Add(ReachTerrain.Position(id));
        text.Append("],\"hints\":"+ListOf(hints)+",\"oil\":"+ListOf(sea.fields));
        text.Append(",\"mines\":"+ListOf(map.seams)+",\"relays\":"+ListOf(map.towers));
        text.Append(",\"gates\":[");
        for(int j=1;j<map.gates.Length;j++){
            var g=map.gates[j];
            if(j>1)text.Append(',');
            text.Append($"[{Pair(g.centre)},{g.width}]");
        }
        text.Append("],\"pads\":[");
        for(int i=0;i<sea.ports.Length;i++){
            var m=sea.ports[i];
            if(i!=0)text.Append(',');
            text.Append($"[{Pair(m.sea)},{Pair(m.land)},{m.coast}]");
        }
        text.Append("],\"beaches\":[");
        for(int i=0;i<sea.beaches.Length;i++){
            var m=sea.beaches[i];
            if(i!=0)text.Append(',');
            text.Append($"[{Pair(m.land)},{Pair(m.sea)},{m.coast}]");
        }
        // One-metre water spans also let the offline map estimate exposure
        // without drawing through the known starting docks.
        string Number(float v)=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
        text.Append("],\"monitor\":"+Number(Kind.Monitor.Info().reach)+",\"hqRadius\":"+Number(Kind.Bastion.Info().radius)+
                    ",\"yardRadius\":"+Number(Tideway.Exclusion(Kind.Shipyard))+",\"lanes\":[");
        int bands=0,free=0;
        for(int z=-ReachTerrain.Z;z<=ReachTerrain.Z;z++){
            int start=-ReachTerrain.X;
            for(int x=-ReachTerrain.X;x<=ReachTerrain.X+1;x++){
                if(x<=ReachTerrain.X&&sea.Water(new Vector2(x,z)))continue;
                if(x>start){
                    if(bands++!=0)text.Append(',');
                    text.Append($"[{start},{z},{x-start}]");
                    free+=x-start;
                }
                start=x+1;
            }
        }
        text.Append("]};\n");
        if(pairs!=33471240||sites.Length!=6592)throw new Exception("check landing constraints");
        string docs=Path.GetFullPath(Path.Combine(Application.dataPath,"..","docs","Tide"));
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs,"survey.js"),text.ToString(),new UTF8Encoding(false));
        File.Copy(Path.Combine(Application.dataPath,"Resources","Front","ReconTide.jpg"),Path.Combine(docs,"ReconTide.jpg"),true);
        return $"{sites.Length} sites, {pairs:N0} starts, {options} reserve choices, {yards.Count} piers, {routes} courses, {bands} bands, {free} water cells, {text.Length} bytes.";
    }
}
