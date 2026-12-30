using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Compare assault plans on the same two shorelines, under real single-player
// rules. Only the public map, owned troops and visible targets inform orders.
// Results are measurements of an example opening, not estimated win rates.
public static class TideBlockade {
    enum Doctrine { Armour, Offshore, Pincer }
    const string South="T51/-117,72/87,-88/1241";
    const string North="T51/-117,72/20,89/1241";
    const string Coast="T51/-117,72/-113,-4/1243";
    static string Campaign(string key,Doctrine doctrine,int push=42,bool verify=false){
        if(!LandingCode.Read(key,false,out var plan)||plan.mode!=Operation.Assault||
           plan.difficulty!=Challenge.Regular||plan.duel)throw new Exception("assault code "+key);
        var s=new Skirmish(plan){phase=Phase.Running};
        var own=s.layout.Base(0);var rival=s.layout.Base(1);
        var entries=new List<FieldRecord.Entry>();
        var issued=new StringBuilder();
        bool naval=doctrine!=Doctrine.Armour;
        bool Command(Directive act,Kind kind=default,Vector2 point=default,IEnumerable<Troop> units=null,int target=0){
            var order=new FieldOrder{action=act,kind=kind,point=point,squad=units?.Select(u=>u.id).ToArray(),
                target=target,formation=Formation.Wedge};
            if(!s.Execute(order,0))return false;
            if(verify){
                string unit=act==Directive.Buy||act==Directive.Build?" "+kind:"";
                string pos=act==Directive.Buy?"":" "+point.ToString("F0");
                issued.Append($" {s.time:F0}s {act}{unit}{pos}"+(units==null?"":$" x{order.squad.Length}")+(target==0?"":" HQ")+"\n");
            }
            entries.Add(new FieldRecord.Entry{step=s.ticks,order=order});return true;
        }
        Troop[] Own()=>s.units.Where(u=>u.alive&&u.side==0&&!u.building).ToArray();
        Troop[] Army()=>Own().Where(u=>!u.kind.Vessel()&&u.weapon).ToArray();
        Troop[] Fleet()=>Own().Where(u=>u.kind.Vessel()&&u.weapon&&u.OilOrder<0).ToArray();
        bool Buy(Kind k)=>Command(Directive.Buy,k);
        void Install(Kind k){
            for(int r=8;r<=28;r++)for(int j=0;j<48;j++){
                var p=own+new Vector2(Mathf.Round(Mathf.Cos(Mathf.PI*j/24)*r),Mathf.Round(Mathf.Sin(Mathf.PI*j/24)*r));
                if(s.Invalid(k,p)==null&&Command(Directive.Build,k,p))return;
            }
            throw new Exception("building "+k);
        }
        void March(Troop[] squad,bool hard=false){
            if(squad.Length<1)return;
            var target=s.headquarters[1];
            int focus=hard&&target.spotted&&target.visible?target.id:0;
            Command(Directive.Attack,point:rival,units:squad,target:focus);
        }
        var landing=s.Closest(own,0,Kind.Ferry);
        var cutter=s.Closest(own,0,Kind.Cutter);
        Install(Kind.Dynamo);Install(Kind.Relay);
        if(naval){
            Command(Directive.Prospect,point:s.Sea.fields[0],units:new[]{cutter});
            Buy(Kind.Torpedo);Buy(Kind.Cutter);
        }else{
            Buy(Kind.Lancer);Buy(Kind.Lancer);
        }
        int ships=0,monitors=0,landed=0,impact=0,artillery=0,shot=0;
        bool landedOrder=false;
        int nearest=999;
        int maxTime=310;
        float range=Vector2.Distance(rival,s.lanes.Nearest(rival));
        for(int sec=0;sec<maxTime&&s.phase==Phase.Running;sec++){
            if(sec==10||sec==18||sec==28||sec==40||sec==55||sec==70||sec==85||sec==100)
                Buy(naval?Kind.Monitor:Kind.Volley);
            if(naval&&sec==32)Buy(Kind.Torpedo);
            if(naval&&sec==49)Buy(Kind.Cutter);
            if(naval&&sec>=push&&sec%12==push%12){
                var vessels=Fleet();
                if(vessels.Length>0)March(vessels,true);
            }
            if(naval&&sec==push+6&&landing.alive)
                landedOrder=Command(Directive.Unload,point:rival,units:new[]{landing});
            if(doctrine!=Doctrine.Offshore&&sec>=push&&sec%18==push%18)March(Army(),sec>push);
            if(sec==push+20||sec==push+70||sec==push+120)Command(Directive.Scan,point:rival);
            if(sec==push+29||sec==push+89){
                var injured=Own().Where(u=>u.weapon&&u.hp<u.spec.hp&&Vector2.Distance(rival,u.pos)<33)
                    .OrderByDescending(u=>u.spec.hp-u.hp).FirstOrDefault();
                if(injured!=null)Command(Directive.Repair,point:injured.pos);
            }
            if(naval&&sec>=push&&sec<125&&sec%20==10)Buy(Kind.Torpedo);
            ships=Math.Max(ships,Fleet().Length);
            monitors=Math.Max(monitors,s.Count(Kind.Monitor));
            if(landedOrder&&landing.alive&&landing.Load==0&&landed==0)landed=sec;
            foreach(var u in Fleet())nearest=Math.Min(nearest,Mathf.RoundToInt(Vector2.Distance(u.pos,rival)));
            for(int j=0;j<30&&s.phase==Phase.Running;j++){
                s.Tick(Skirmish.Step);
                foreach(var q in s.shots){
                    if(q.source.side!=0||q.t>Skirmish.Step/q.duration||!q.source.kind.Vessel())continue;
                    shot++;
                    if(q.source.kind==Kind.Monitor){
                        artillery++;
                        if(q.victim==s.headquarters[1])impact++;
                    }
                }
            }
            if(s.funds[0]<0)throw new Exception("overspent");
        }
        int signature=DuelLink.Signature(s);
        if(verify){
            var replay=new Skirmish(plan){phase=Phase.Running};
            for(int i=0;replay.ticks<s.ticks;){
                while(i<entries.Count&&entries[i].step==replay.ticks)
                    if(!replay.Execute(entries[i++].order,0))throw new Exception("order divergence");
                if(replay.phase!=Phase.Running)throw new Exception("phase divergence");
                replay.Tick(Skirmish.Step);
            }
            if(DuelLink.Signature(replay)!=signature||s.phase!=replay.phase)throw new Exception("result divergence");
        }
        return $"{key} {doctrine} start={push}s {s.phase} at {s.time:F1}s HQ={s.headquarters[0].hp}/{s.headquarters[1].hp} shore={range:F1} near={nearest} fleet={ships} monitor={monitors} landed={landed} navalShots={shot}/{artillery}/{impact} accepted={entries.Count} replay={signature}"+(verify?"\n"+issued:"");
    }
    public static string Run()=>string.Join("\n",new[]{North,South,Coast}.SelectMany(k=>new[]{Doctrine.Armour,Doctrine.Offshore,Doctrine.Pincer}.Select(d=>Campaign(k,d))));
    public static string Inlets()=>string.Join("\n",new[]{"-31,85","-137,-7","-46,-28","28,122"}.SelectMany(k=>new[]{Doctrine.Armour,Doctrine.Offshore,Doctrine.Pincer}.Select(d=>Campaign($"T51/-117,72/{k}/1241",d))));
    public static string Proof()=>string.Join("\n",new[]{Doctrine.Armour,Doctrine.Offshore,Doctrine.Pincer}.Select(d=>Campaign("T51/-117,72/-31,85/1241",d,42,true)));
}
