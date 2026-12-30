using UnityEngine;
using Strait;
using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.IO;

// Diagnostic path trace for reproducing reversals at compound entrances.
public static class ReachTrace{
    static T Get<T>(object value,string field)=>(T)value.GetType().GetField(field,
        BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(value);
    public static string Track(int a,int b,int id,int batch=80,Formation shape=Formation.Wedge,int pass=0,int max=3720,int n=80,int close=0,int mine=-1,bool divide=false){
        var map=ReachTerrain.Shared;
        var options=new BattlePlan(Operation.Assault,Sector.Reach,Challenge.Regular,true,n/10-1)
             .WithLanding(map.hints[a-1],map.hints[b-1]);
        var s=new Skirmish(options){phase=Phase.Running};
        if(n==143)typeof(FieldBenchmark).GetMethod("AssembleReach",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{s});
        s.units.RemoveAll(u=>u.side==1);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        var dest=mine<0?s.layout.Base(1):s.layout.ore[mine];
        for(int i=0;i<n;i+=batch){
            var ids=army.Skip(i).Take(batch).Select(u=>u.id).ToArray();
            if(divide){shape=(Formation)((i/batch)%3);dest=ReachTerrain.Position(map.hints[(i/batch)%8]);}
            if(pass!=0)s.Execute(new FieldOrder{action=Directive.Move,squad=ids,point=s.layout.Passage(pass),formation=Formation.Column},0);
            s.Execute(new FieldOrder{action=Directive.Move,squad=ids,point=dest,formation=shape,append=pass!=0},0);
        }
        var u=army.Single(t=>t.id==id);
        var output=new StringBuilder();
        output.AppendLine($"{a}>{b} #{id} {u.kind} at {u.pos} heading to {u.LastStop}");
        foreach(var site in s.units)if(site.building||site.kind==Kind.Mule)output.AppendLine($"{site.kind} {site.pos}");
        float refresh=0;
        Vector2 prior=u.pos;
        for(int tick=1;tick<max&&(u.directed||mine>=0);tick++){
            if(close!=0&&tick==90){
                var gate=map.gates[close];
                float half=gate.Ford?5.6f:gate.width*.5f-1;
                for(int i=-2;i<=2;i++)s.Spawn(Kind.Dynamo,0,gate.centre+gate.Right*(i*half*.5f));
                s.Refresh();
            }
            s.Tick(Skirmish.Step);
            if(tick%6==0||u.reroute>refresh){
                var road=u.path;
                int trail=Get<int>(u,"trail");
                float delayed=Get<float>(u,"delayed");
                float bypass=Get<float>(u,"bypass");
                int waiting=Get<int>(u,"waiting");
                bool released=u.march==null||Get<bool>(u.march,"released");
                string corners=string.Join(" ",road.AsEnumerable().Reverse().Take(4).Select(v=>v.ToString("F1")));
                var adjacent=army.Where(t=>u!=t&&(u.pos-t.pos).sqrMagnitude<5*5).Select(t=>t.id);
                output.AppendLine($"{s.time:F2} {u.pos:F2} yaw{u.heading:F0} v{u.motion:F1} [{string.Join(",",adjacent)}] tr{trail} r{released} cmd{u.directed} park{Get<byte[]>(s.grid,"parking")[(Mathf.RoundToInt(u.pos.y)+140)*351+Mathf.RoundToInt(u.pos.x)+175]} aim{u.goal:F1} y{Get<int>(u,"shifts")} d{delayed:F1} wait{waiting} b{bypass:F1} re{u.reroute:F1} path{road.Count} {corners}");
                if(tick%30==0&&waiting>1)
                    foreach(var t in s.units.Where(t=>u!=t&&(u.pos-t.pos).sqrMagnitude<9*9))
                        output.AppendLine($"  #{t.id} {t.kind} {t.pos:F2} yaw {t.heading:F0} directed {t.directed} goal {t.goal:F2}");
                prior=u.pos;
            }
            if(tick==30*111&&mine>=0){
                output.AppendLine($"At {u.pos:F3} goal {u.goal:F3} anchor {dest:F3} surface {s.grid.Material(u.pos)} shore {s.grid.Shore(u.pos)} goal shore {s.grid.Shore(u.goal)} shifts {Get<int>(u,"shifts")} pos->goal {s.grid.Clear(u.pos,u.goal)}");
                for(int z=10;z>=-10;z--){
                    int ix=Mathf.RoundToInt(u.pos.x),iz=Mathf.RoundToInt(u.pos.y)+z;
                    output.Append($"{iz,5} ");
                    for(int x=-16;x<=16;x++){
                        var cell=new Vector2(ix+x,iz);int w=s.grid.Room(cell);
                        var hit=s.units.FirstOrDefault(q=>(q.pos-cell).sqrMagnitude<.54f);
                        output.Append(hit==u?"X":hit!=null?(hit.id%10).ToString():(cell-u.goal).sqrMagnitude<.55f?"T":w==0?"#":w==1?"^":w==2?"+":".");
                    }
                    output.AppendLine();
                }
            }
            refresh=u.reroute;
        }
        File.WriteAllText($"Logs/ReachTrace{a}{b}-{id}.txt",output.ToString());
        return $"#{u.id} {u.pos} tick {s.ticks} directed {u.directed}";
    }
    public static string Fork()=>Track(1,6,48,batch:10,max:1860,n:80,divide:true);
    public static string Channel()=>Track(4,7,84,batch:20,n:143,max:6000);
    public static string Coast()=>Track(1,6,185,143,max:5300,n:143,mine:12);
    public static string Rush()=>Track(3,8,84,20,max:5200,n:143,mine:16);
    public static string Elbow()=>Track(3,8,65,20,max:4950,n:143,mine:16);
    public static string Promontory()=>Track(1,6,13,143,max:4800,n:143,mine:12);
    public static string Cape()=>Track(6,1,74,143,max:4800,n:143,mine:12);
    public static string Late()=>Track(1,6,35,143,max:10800,n:143)+" "+Track(6,1,53,143,max:10800,n:143,mine:12);
    public static string Split()=>Track(5,1,15,max:6750);
    public static string Run()=>Track(3,8,67);
    public static string Others()=>Track(3,1,22,40,max:2400,n:40,close:1)+" "+Track(1,6,67,10,Formation.Column,max:2400)+" "+Track(2,7,20,40,Formation.Line,pass:8,max:1800,n:40);
}
