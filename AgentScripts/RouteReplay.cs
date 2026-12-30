// Run in Edit Mode after changing navigation or map geometry. Record the same
// orders as ThreeFronts/EstuaryFlow in a battle without enemy interference.
// The guide only interpolates the positions emitted by the real 30 Hz simulation.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

public static class RouteReplay
{
    const string Folder="docs/Estuary";
    const int Stride=6;
    [Serializable] public sealed class RunData {
        public string key,tracks;
        public int frames,barrierTick=-1;
        public int[] kinds,goals,passes,settled;
    }
    [Serializable] public sealed class Bank {
        public int fps=30/Stride;
        public int[] deposits,relays;
        [NonSerialized] public RunData[] runs;
    }
    static int[] Points(params Vector2[] places)=>places.SelectMany(p=>new[]{
        Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y)}).ToArray();

    static RunData Record(string key){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,7)){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=0);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        if(army.Length!=80)throw new Exception("army");
        bool towers=key=="relays",ford=key=="ford",detour=key=="blocked";
        if(towers)for(int i=0;i<60;i++)s.Tick(Skirmish.Step);
        var data=new RunData{key=key,kinds=army.Select(u=>(int)u.kind).ToArray(),
            passes=new int[160],settled=new int[80],barrierTick=detour?415:-1};
        var dest=new Vector2(67,ford?-45:0);
        data.goals=towers?Points(s.points.Select(p=>p.pos).ToArray()):Points(dest);
        int batch=towers||detour?10:80;
        for(int j=0;j<80;j+=batch){
            var ids=army.Skip(j).Take(batch).Select(u=>u.id).ToArray();
            if(ford&&!s.Execute(new FieldOrder{action=Directive.Move,squad=ids,
               point=new Vector2(-33,-25),formation=Formation.Column},0))throw new Exception("ford");
            var order=new FieldOrder{action=towers?Directive.Attack:Directive.Move,
                squad=ids,point=towers?s.points[j/10%3].pos:dest,direction=(ushort)(detour?91:0),
                formation=ford?Formation.Column:Formation.Wedge,append=ford};
            if(!s.Execute(order,0))throw new Exception("dispatch");
        }
        using(var tracks=new MemoryStream()){
            using var writer=new BinaryWriter(tracks);
            for(int tick=0;tick<=4200;tick++){
                if(tick==data.barrierTick){
                    for(int j=-2;j<=2;j++)s.Spawn(Kind.Dynamo,0,new Vector2(32,j*6));
                    s.Refresh();
                }
                for(int i=0;i<army.Length;i++){
                    var u=army[i];
                    if(!s.grid.Free(u.pos))throw new Exception($"obstacle at {u.pos}");
                    if(!u.directed&&data.settled[i]==0)data.settled[i]=tick;
                    int side=u.pos.x<0?0:1;
                    int pass=i*2+side;
                    if(data.passes[pass]==0&&Mathf.Abs(Mathf.Abs(u.pos.x)-DeltaTerrain.Channel(u.pos.y*(side==0?-1:1)))<1){
                        int crossing=Mathf.RoundToInt(u.pos.y/25)+3;
                        data.passes[pass]=tick*10+crossing;
                    }
                    if(tick%Stride!=0)continue;
                    // Signed little-endian centimetres, 256 bearings. Up is +Z.
                    writer.Write((short)Mathf.RoundToInt(u.pos.x*100));
                    writer.Write((short)Mathf.RoundToInt(u.pos.y*100));
                    writer.Write((byte)(Mathf.RoundToInt(u.heading*256/360)&255));
                }
                if(tick%Stride==0){
                    data.frames++;
                    if(army.All(u=>!u.directed))break;
                }
                s.Tick(Skirmish.Step);
            }
            if(army.Any(u=>u.directed)||data.passes.Count(p=>p>0)!=(towers?80:160))
                throw new Exception($"Unfinished {key} at {s.time}");
            writer.Flush();data.tracks=Convert.ToBase64String(tracks.ToArray());
        }
        return data;
    }
    static void Terrain(){
        const int w=896,h=616;
        var g=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true)).grid;
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            var p=new Vector2((x+.5f)/4-112,(y+.5f)/4-77);
            bool ridge=g.BlockedByRock(p,1.05f);
            float height=DeltaTerrain.Height(p);
            pixels[x+w*y]=ridge?new Color32(177,193,201,(byte)((x+y)%9<3?197:78)):
                height>1.72f?new Color32(255,187,75,151):DeltaTerrain.At(p) switch{
                    Surface.Marsh=>new Color32(74,218,146,150),
                    Surface.Ford=>new Color32(82,210,255,200),
                    _=>default
                };
        }
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
        t.SetPixels32(pixels);t.Apply();
        File.WriteAllBytes(Path.Combine(Folder,"Relief.png"),t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
    }
    public static string Run(){
        Directory.CreateDirectory(Folder);
        var m=FieldLayout.Delta;
        var bank=new Bank{deposits=Points(m.ore),relays=Points(m.Point(0),m.Point(1),m.Point(2)),
            runs=new[]{"relays","whole","blocked","ford"}.Select(Record).ToArray()};
        Terrain();
        // The command runner compiles into a temporary assembly. JsonUtility
        // serialises its top-level fields but skips arrays of nested classes.
        string records=string.Join(",",bank.runs.Select(r=>JsonUtility.ToJson(r)));
        if(records.Length<bank.runs.Sum(r=>r.tracks.Length))throw new Exception("missing tracks");
        string output=JsonUtility.ToJson(bank).TrimEnd('}')+",\"runs\":["+records+"]}";
        File.WriteAllText(Path.Combine(Folder,"routes.js"),"// Generated by AgentScripts/RouteReplay.cs\nwindow.riverTrials="+output+";\n",new UTF8Encoding(false));
        return string.Join(" / ",bank.runs.Select(t=>$"{t.key} {(t.frames-1)/(float)bank.fps:F1}s, {t.tracks.Length} characters"));
    }
}
