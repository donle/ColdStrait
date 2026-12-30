using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Read the published examples instead of keeping private copies of them.
// The same versioned input must work in the front-end, simulation and guide.
public static class TideBriefs {
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    public static string Run(){
        var lines=File.ReadAllLines(Path.Combine(Application.dataPath,"..","docs","Tide","快速开始.txt"))
            .Where(x=>x.StartsWith("T51/")).ToArray();
        Check(lines.Distinct().Count()==7,"review example count");
        var report=new List<string>();
        int tests=0;
        foreach(string text in lines){
            Check(LandingCode.Read(text,false,out var plan)&&plan.ValidStart&&LandingCode.Write(plan)==text,text);
            var s=new Skirmish(plan){phase=Phase.Running};
            Check(s.layout.Naval&&s.plan.Sea&&s.Sea.fields.Length==10,text+" lacks fields");
            var path=new List<Vector2>();
            var water=new Tideway(s.Sea);
            int Distance(int side,int well){
                var from=s.layout.docks[side].launch;
                Check(water.Route(from,s.Sea.fields[well],path),"no path");
                float metres=0;
                for(int i=path.Count-1;i>=0;i--){metres+=Vector2.Distance(path[i],from);from=path[i];}
                return Mathf.RoundToInt(metres);
            }
            if(text==lines[0])Check(Distance(0,0)==83&&Distance(1,0)==426,"west cape distances");
            if(text==lines[1])Check(Distance(0,1)==111&&Distance(1,1)==106,"north distances");
            for(int side=0;side<2;side++){
                Check(s.Count(Kind.Shipyard,side)==(plan.Build?0:1),"yard");
                var cutter=s.Closest(default,side,Kind.Cutter);
                var boat=s.Closest(default,side,Kind.Ferry);
                Check(plan.Build?cutter==null&&boat==null:cutter!=null&&boat!=null&&boat.Load==8&&boat.Passengers==6,"initial fleet");
                for(int i=0;i<10;i++)Check(Distance(side,i)>0,"invalid course");
                if(plan.Build)continue;
                var queue=s.units.Where(u=>u.alive&&u.side==side&&!u.building&&!u.kind.Vessel()&&u.kind!=Kind.Mule);
                int extra=plan.Force(side)==Opening.Industry?2:0;
                Check(queue.Count()==(plan.Defence?2:plan.extraGroups+1)*10-extra,"wing size");
            }
            if(plan.Oil){
                int index=text==lines[0]?0:1;
                var unit=s.Closest(default,0,Kind.Cutter);
                Check(s.Execute(new FieldOrder{action=Directive.Prospect,point=s.Sea.fields[index],squad=new[]{unit.id}},0),"opening order");
            }
            for(int i=0;i<900;i++)s.Tick(Skirmish.Step);
            if(text==lines[0])Check(s.score[0]>0,"opening oil");
            report.Add(text+" "+plan.Title+" "+s.ticks+" ticks");
        }
        foreach(int mode in Enumerable.Range(1,5))foreach(int level in Enumerable.Range(1,3))
        foreach(int wings in Enumerable.Range(1,8))foreach(int kit in Enumerable.Range(1,4))
        foreach(int rival in Enumerable.Range(0,5)){
            string css=lines[0].Substring(0,lines[0].LastIndexOf('/')+1)+mode+level+wings+kit+(rival==0?"":rival.ToString());
            bool valid=(mode!=3||(wings==1&&rival==0&&kit==1))&&(mode!=4||wings==1);
            bool ok=LandingCode.Read(css,false,out var plan);
            Check(ok==valid&&(!ok||LandingCode.Write(plan)==css),"mismatch "+css);
            if(ok)tests++;
        }
        return "Accepted "+tests+"/2400 settings. "+string.Join(" | ",report);
    }
}
