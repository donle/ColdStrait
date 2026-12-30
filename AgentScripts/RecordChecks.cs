using System;
using System.IO;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

// Run in Play mode. Uses a disposable folder and a separate chapter counter.
// Verify waits for the incremental restore and inspects it before combat resumes.
public static class RecordChecks
{
    static BattleCommand Command=>Object.FindAnyObjectByType<BattleCommand>();
    static void Require(bool expression,string reason){
        if(!expression)throw new Exception(reason);
    }
    public static async System.Threading.Tasks.Task<string> Verify(){
        var c=Command;
        Require(Application.isPlaying&&c!=null&&c.Battle.phase==Phase.Briefing,"Play required at the main menu");
        try{
            string report=Run();
            var saved=FieldRecord.Read(false);
            for(int i=0;c.Loading&&i<300;i++)await Awaitable.NextFrameAsync();
            Require(!c.Loading&&c.Battle.ticks==saved.until,"restore did not finish at the expected tick");
            Require(c.Selected==saved.locals.FindAll(u=>u.selected).Count,"selection count");
            foreach(var u in saved.locals)Require(c.Battle.Find(u.id)?.selected==u.selected,"selection membership");
            return report+" | "+Inspect();
        }finally{Finish();}
    }
    public static string Run(){
        var c=Command;
        Require(Application.isPlaying&&c!=null,"Play required");
        string directory=FieldRecord.BeginTrial();
        string save=Path.Combine(directory,"Tide.sav"),older=Path.Combine(directory,"Estuary.sav");
        Require(!FieldRecord.Exists(false)&&!FieldRecord.Exists(true)&&FieldRecord.Cleared==0,"isolation");
        c.Begin(new BattlePlan(Operation.Control,Sector.Harbour,Challenge.Regular));
        var s=c.Battle;
        c.FormationNext();c.SelectAll();
        c.SupportMode(Support.Sweep);c.CallSupport(new Vector2(15,15));
        c.Choose(Kind.Kite);
        Require(c.SaveGame()&&File.Exists(save),"initial write");
        // Emulate a previous release slot in the isolated test directory.
        File.Move(save,older);
        string imported=File.ReadAllText(older);
        Require(FieldRecord.Exists(false)&&FieldRecord.Read(false)?.until==s.ticks,"legacy resume");
        Require(c.SaveGame()&&File.Exists(save)&&File.ReadAllText(older)==imported,"legacy slot changed");
        string reach=Path.Combine(directory,"Reach.sav");
        File.Move(save,reach);
        string previous=File.ReadAllText(reach);
        Require(FieldRecord.Read(false)?.until==s.ticks&&c.SaveGame()&&File.Exists(save)&&File.ReadAllText(reach)==previous,"v0.4 import");
        // Use the accepted command stream, including multiple events on the same tick.
        for(int i=0;i<88;i++){
            if(i%8==0){c.SelectAll();c.Send(s.points[(i/8)%3].pos,true);}
            if(i%13==0)c.Choose(Kind.Lancer);
            if(i%17==0)c.Choose(Kind.Rifle);
            if(i==16)c.Refund();
            if(i==44){c.SupportMode(Support.Restore);c.CallSupport(Vector2.zero);}
            if(i==68){c.SupportMode(Support.Sweep);c.CallSupport(new Vector2(18,8));}
            for(int j=0;j<30;j++)s.Tick(Skirmish.Step);
        }
        c.SelectAll();c.Pause();
        Require(s.phase==Phase.Paused&&c.SaveGame(),"replace paused checkpoint");
        var rec=FieldRecord.Read(false);
        Require(rec!=null&&rec.until==2640&&rec.commands.Count>=8&&rec.locals.Count>0,"checkpoint data");
        Require(File.ReadAllText(older)==imported,"legacy checkpoint overwritten");
        string original=File.ReadAllText(save);
        string oldFilm=Path.Combine(directory,"Estuary.replay");
        File.WriteAllText(oldFilm,original);
        Require(FieldRecord.Exists(true)&&FieldRecord.Read(true)?.until==s.ticks,"legacy replay");
        Require(rec.Write(c,true)&&File.Exists(Path.Combine(directory,"Tide.replay"))&&
            File.ReadAllText(oldFilm)==original,"legacy replay overwritten");
        rec=FieldRecord.Read(false);
        var bad=new[]{string.Empty,"{trash","{}",original.Substring(0,original.Length/2),original.Replace("\"version\":"+rec.version,"\"version\":-1"),original.Replace("\"until\":2640","\"until\":-1")};
        foreach(string test in bad){
            File.WriteAllText(save,test);
            Require(!c.LoadGame()&&c.Battle==s,"invalid data must not discard live match");
        }
        File.WriteAllText(save,original);
        var copy=new Skirmish(rec.plan,GameObject.Find("Basin 09").transform,0,rec.initialFunds,rec.firstWave){phase=Phase.Running};
        for(int i=0;i<rec.until;i++){rec.Feed(copy);copy.Tick(Skirmish.Step);}
        rec.Feed(copy);
        Require(DuelLink.Signature(copy)==rec.signature&&s.queue.Count==copy.queue.Count&&s.kills==copy.kills&&
            s.losses==copy.losses&&s.earned==copy.earned&&s.shots.Count==copy.shots.Count&&s.waves==copy.waves,"deterministic reconstruction");
        Require(c.LoadGame(),"resume");
        return $"PASS: legacy save and replay preserved, 6 damaged saves rejected without losing match, overwrite and full restore: {rec.commands.Count} orders / {rec.until} ticks, {rec.locals.Count} selected, {rec.signature}, {original.Length} chars";
    }
    public static string Inspect(){
        var c=Command;
        Require(!c.Loading&&c.Plan.mode==Operation.Control&&c.Battle.ticks>=2640&&c.Shape==Formation.Line&&
            c.Selected>0&&c.Battle.phase==Phase.Running,"restored local state");
        c.Pause();
        return $"PASS: controller resumed, {c.Selected} selected, {c.Shape}, {c.Battle.ticks} ticks, save available={c.CanSave}";
    }
    public static string Finish(){
        Command.Title();
        FieldRecord.EndTrial();
        return "PASS: isolated records closed";
    }
}
