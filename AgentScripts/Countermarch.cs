using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

// Change course while the army is spread between banks. The order used
// by Regroup is Move to the flag, one squad array per distinct flag.
public static class Countermarch
{
    enum Task { Recall, Outpost, Relay, Rich, Corner, Reverse }
    static string RunCase(int side, Task task){
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,7),null,side){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=side);s.Refresh();
        var army=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        int sign=side==0?1:-1;
        if(army.Length!=80)throw new Exception("starting army");
        void Go(int first,int count,Vector2 point,Formation shape,bool queue=false){
            var order=new FieldOrder{action=Directive.Move,point=point,formation=shape,append=queue,
                squad=army.Skip(first).Take(count).Select(u=>u.id).ToArray()};
            if(!s.Execute(order,side))throw new Exception("rejected order");
        }
        for(int i=0;i<8;i++){
            Go(i*10,10,new Vector2(66,(i%3-1)*49)*sign,Formation.Wedge);
            Go(i*10,10,new Vector2(79,(i%3-1)*39)*sign,Formation.Line,true);
        }
        int depart=task==Task.Reverse?37:task==Task.Corner?19:26;
        void Step(){s.score[side]=0;s.Tick(Skirmish.Step);}
        for(int i=0;i<30*depart;i++)Step();
        int inland=army.Count(u=>s.grid.Shore(u.pos)==1||s.grid.Shore(u.pos)==3-side);
        if(!army.Any(u=>u.directed))throw new Exception("relief must interrupt a live order");
        Vector2 flag=task switch {
            Task.Recall=>new Vector2(-58,-4)*sign,
            Task.Outpost=>s.layout.ore[6+side],
            Task.Relay=>s.points[0].pos,
            Task.Rich=>s.layout.ore[11-side],
            Task.Corner=>new Vector2(106,70)*sign,
            _=>s.layout.ore[2+side]};
        int bank=s.grid.Shore(flag);
        if(bank==0)throw new Exception("flag must be on a bank");
        if(task==Task.Outpost||task==Task.Reverse)
            for(int i=0;i<8;i++)Go(i*10,10,flag,(Formation)(i%3));
        else Go(0,80,flag,task==Task.Relay?Formation.Line:task==Task.Rich?Formation.Column:Formation.Wedge);
        int reserved=army.Select(u=>u.LastStop).Distinct().Count();
        if(reserved!=80||army.Any(u=>u.waypoints.Count>0))throw new Exception("stale queue or repeated goal");
        int bad=0,first=0,calm=0,wrong=0,remaining=0;
        for(int f=1;f<=165*30;f++){
            Step();
            foreach(var u in army)if(!s.grid.Free(u.pos))bad++;
            if(f%30!=0)continue;
            remaining=army.Count(u=>u.directed);
            wrong=army.Count(u=>s.grid.Shore(u.pos)!=bank);
            if(remaining+wrong==0){
                if(calm==0)first=f/30;
                if(++calm>=8)break;
            }else calm=0;
        }
        float[] distance=army.Select(u=>Vector2.Distance(u.pos,flag)).OrderBy(d=>d).ToArray();
        string result=$"redirect {task} side {side} at {depart}s across {inland}/80 settle {(calm==8?first:0)}s pending {remaining} wrong {wrong} invalid {bad} r90 {distance[71]:F1} max {distance[79]:F1}";
        if(remaining+wrong+bad>0||calm<8)
            result+=" "+string.Join(" / ",army.Where(u=>u.directed||s.grid.Shore(u.pos)!=bank).Take(4).Select(u=>u.id+" "+u.kind+" "+u.pos.ToString("F1")+" to "+u.goal.ToString("F1")));
        return result;
    }
    public static string Run(){
        var rows=new StringBuilder();
        for(int side=0;side<2;side++)foreach(Task t in Enum.GetValues(typeof(Task)))
            rows.AppendLine(RunCase(side,t));
        return rows.ToString();
    }
}
