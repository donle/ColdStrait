using System;
using System.Linq;
using System.Text;
using UnityEngine;
using Strait;

public static class ReachWar {
    static string Matches(Operation mode,int groups=3){
        var r=new StringBuilder();
        int i=0;
        foreach(var pair in new[]{(3,8),(2,1),(6,4),(4,7),(5,1),(8,2)}){
            var m=ReachTerrain.Shared;
            var plan=new BattlePlan(mode,Sector.Reach,(Challenge)(i%3),false,groups)
                .WithLanding(m.hints[pair.Item1-1],m.hints[pair.Item2-1],(Opening)(i%4));
            if(!plan.ValidStart)throw new Exception("invalid "+pair);
            var s=new Skirmish(plan){phase=Phase.Running};
            int maxTroops=0,maxSites=0,claims=0,posts=0,mines=0,nearest=999,attacks=0;
            float first=0;
            for(int t=1;t<=30*465&&s.phase==Phase.Running;t++){
                s.Tick(Skirmish.Step);
                if(t%15!=0)continue;
                if(s.kills+s.losses>0&&first==0)first=s.time;
                maxTroops=Math.Max(maxTroops,s.troops[1]);
                maxSites=Math.Max(maxSites,s.structures[1]);
                claims=Math.Max(claims,s.points.Count(x=>x.owner==1));
                mines=Math.Max(mines,s.MineCount(1));
                posts=Math.Max(posts,s.Count(Kind.Relay,1,true));
                foreach(var u in s.units)if(u.side==1&&u.weapon){
                    nearest=Math.Min(nearest,Mathf.RoundToInt((s.headquarters[0].pos-u.pos).magnitude));
                    if(u.engaged)attacks++;
                }
            }
            r.AppendLine($"AI mode={mode} spawn={pair.Item1}>{pair.Item2} force={plan.opening} level={plan.difficulty} time={s.time:F1} result={s.phase}.{s.result} first={first} waves={s.waves} max={maxTroops} sites={maxSites} posts={posts} claims={claims} mines={mines} nearest={nearest} attacks={attacks} kills={s.kills} losses={s.losses} bank={s.funds[1]}");
            i++;
        }
        return r.ToString();
    }
    public static string Run()=>Duel()+"\n"+Towers()+"\n"+Hold()+"\n"+Found();
    public static string Duel()=>Matches(Operation.Assault);
    public static string Towers()=>Matches(Operation.Control);
    public static string Hold()=>Matches(Operation.Siege);
    public static string Found()=>Matches(Operation.Frontier);
}
