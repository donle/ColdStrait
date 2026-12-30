using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

// Play mode only. The handcrafted start must round-trip normal saves and
// restart from a fresh copy without mutating either persistent user slot.
public static class WestBankChecks
{
    static void Need(bool valid,string reason){
        if(!valid)throw new Exception("West bank: "+reason);
    }
    static async Task Ready(BattleCommand c){
        for(int i=0;c.Loading&&i<900;i++)await Awaitable.NextFrameAsync();
        Need(!c.Loading&&!c.TakingOver&&c.CanAct&&!c.Replaying,"orders unavailable");
    }
    public static async Task<string> Verify(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Need(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"open at title");
        FieldRecord.BeginTrial();
        try{
            c.Begin(BattlePlan.Quick);
            for(int i=0;i<60;i++)c.Battle.Tick(Skirmish.Step);
            Need(c.SaveGame(),"existing checkpoint");
            var previous=FieldRecord.Read(false);
            c.Title();c.Ui.WestBank();
            Need(c.Loading&&c.TakingOver&&!c.CanAct,"load guard");
            await Ready(c);
            var s=c.Battle;
            Need(s.ticks==3600&&c.Rate==.5f&&c.Selected==25&&s.troops.Sum()==249&&
                s.MineCount()==6&&s.structures[0]==22&&s.funds[0]==16320,"wrong starting state");
            int initial=DuelLink.Signature(s);
            var after=FieldRecord.Read(false);
            Need(after!=null&&previous.signature==after.signature&&after.until==60&&!after.handover&&!FieldRecord.Exists(true),"replaced slot");
            int[] sizes={25,25,25,26,12,12};
            int[] membership=new int[s.units.Max(u=>u.id)+1];
            for(int i=0;i<sizes.Length;i++){
                c.Team(i);Need(c.Selected==sizes[i],"team "+i);
                foreach(var u in s.units.Where(u=>u.selected)){
                    Need(u.weapon&&u.side==0&&u.alive&&!u.building&&++membership[u.id]==1,"team collision");
                }
            }
            Need(membership.Sum()==125,"team coverage");
            c.Speed();Need(c.Rate==1,"speed");
            c.Team(0);c.Send(new Vector2(-35,0),true);
            c.Team(1);c.Send(new Vector2(5,49),true);
            c.Team(2);c.Send(new Vector2(5,-49),true);
            for(int i=0;i<303;i++)s.Tick(Skirmish.Step);
            int branch=DuelLink.Signature(s);
            Need(c.SaveGame(),"manual save");
            var save=FieldRecord.Read(false);
            Need(save.handover&&save.until==3903&&save.commands.Count==83&&save.signature==branch,"save integrity");
            c.Title();Need(c.LoadGame(),"load manual");
            await Ready(c);
            Need(DuelLink.Signature(c.Battle)==branch&&c.Rate==1&&c.Battle.ticks==3903,"restore mismatch");
            c.StartRound();
            await Ready(c);
            Need(DuelLink.Signature(c.Battle)==initial&&c.Rate==.5f&&c.Battle.ticks==3600,"restart");
            c.Begin(BattlePlan.Quick);
            Need(!c.Loading&&c.Battle.ticks==0&&c.Rate==1&&c.Battle.troops[0]==41,"new round inherited handover");
            Need(FieldRecord.Read(false).signature==branch,"unexpected write");
            return $"PASS 249 mobile, six platoons, start {initial}, branch {branch} 3903 ticks, 83 orders, restart and quick; existing slot preserved until explicit save";
        }finally{
            if(c.Battle.phase!=Phase.Briefing)c.Title();
            FieldRecord.EndTrial();
        }
    }
}
