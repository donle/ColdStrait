using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Strait
{
    // A single offline checkpoint contains the initial settings and accepted commands.
    // Advancing with the same fixed tick also restores shot flight, AI timers and path intent.
    [Serializable, Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class FieldRecord
    {
        [Serializable] public struct Entry{
            public int step;
            public FieldOrder order;
        }
        [Serializable] public struct LocalUnit{
            public int id,groups;
            public bool selected;
        }
        public const int Revision=9;
        const int MaxTicks=30*60*60*6,MaxBytes=8000000;
        public int signature;
        public bool handover;
        public Formation formation;
        public List<LocalUnit> locals=new();
        public byte[] survey;
        public int version=Revision;
        public BattlePlan plan;
        public int initialFunds;
        public float firstWave;
        public int until;
        public Vector2 centre;
        public float bearing,zoom;
        // Local UI state, zero in old saves and all replays.
        public float heldRate;
        public List<Entry> commands=new();
        [NonSerialized] int cursor;
        static string Storage=>Application.persistentDataPath;
#if UNITY_EDITOR
        // Keep integration trials out of both the player's save slot and their campaign progress.
        static string sandbox;
        static int testChapters;
        public static string BeginTrial(){
            testChapters=0;
            sandbox=Path.Combine(Application.temporaryCachePath,"StraitTrial-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sandbox);
            return sandbox;
        }
        public static void EndTrial(){sandbox=null;testChapters=0;}
#endif
        static string PathFor(bool replay,string release="Tide"){
            string folder=Storage;
#if UNITY_EDITOR
            if(sandbox!=null)folder=sandbox;
#endif
            return Path.Combine(folder,release+(replay?".replay":".sav"));
        }
        // Never overwrite another release's checkpoint. Import old land
        // battles when no newer file exists, even in a shared data folder.
        static string ReadPath(bool replay){
            var local=PathFor(replay);
            if(File.Exists(local))return local;
            var previous=PathFor(replay,"Reach");
            return File.Exists(previous)?previous:PathFor(replay,"Estuary");
        }
        public static bool Exists(bool replay=false)=>File.Exists(ReadPath(replay));
        public static int Cleared{
            get{
#if UNITY_EDITOR
                if(sandbox!=null)return testChapters;
#endif
                return Mathf.Clamp(PlayerPrefs.GetInt("strait.story",0),0,3);
            }
        }
        public static void Pass(int chapter){
            if(chapter+1<=Cleared||chapter<0||chapter>=3)return;
#if UNITY_EDITOR
            if(sandbox!=null){testChapters=chapter+1;return;}
#endif
            PlayerPrefs.SetInt("strait.story",chapter+1);PlayerPrefs.Save();
        }
        public void Track(Skirmish s,FieldOrder order){
            commands.Add(new Entry{step=s.ticks,order=order});
        }
        public bool Write(BattleCommand c,bool replay){
            if(plan.duel||c.Battle.ticks>MaxTicks)return false;
            until=c.Battle.ticks;centre=c.Battle.layout.Clamp(c.Centre);bearing=c.Bearing;zoom=c.Zoom;
            signature=DuelLink.Signature(c.Battle);
            heldRate=!replay&&c.OrdersHeld?c.Rate:0;
            locals.Clear();survey=null;
            if(!replay)c.Remember(this);
            string path=PathFor(replay),tmp=path+".tmp";
            try{
                string json=JsonUtility.ToJson(this);
                if(System.Text.Encoding.UTF8.GetByteCount(json)>MaxBytes)return false;
                File.WriteAllText(tmp,json);
                if(File.Exists(path))File.Replace(tmp,path,null);
                else File.Move(tmp,path);
                return true;
            }catch(IOException){return false;}
            catch(UnauthorizedAccessException){return false;}
        }
        public static FieldRecord Read(bool replay)=>Decode(replay,false);
        internal static FieldRecord Handover()=>Decode(false,true);
        static FieldRecord Decode(bool replay,bool bundled){
            try{
                string json;
                if(bundled){
                    // Load a fresh command list on every attempt. New orders must
                    // not mutate the bundled start or the user's own checkpoint.
                    var asset=Resources.Load<TextAsset>("Front/WestBank");
                    if(!asset||asset.bytes.Length>MaxBytes)return null;
                    json=asset.text;
                }else{
                    var path=ReadPath(replay);
                    if(!File.Exists(path)||new FileInfo(path).Length>MaxBytes)return null;
                    json=File.ReadAllText(path);
                }
                var rec=JsonUtility.FromJson<FieldRecord>(json);
                if(rec==null||rec.version!=Revision||rec.plan.duel||rec.plan.mode>Operation.OilRush||
                   rec.plan.sector>Sector.Tide||!rec.plan.ValidStart||rec.plan.difficulty>Challenge.Veteran||rec.commands==null||
                   (uint)rec.plan.extraGroups>(rec.plan.Sized?rec.plan.Wide?7:2:0)||
                   rec.formation>Formation.Column||rec.locals==null||rec.locals.Count>Skirmish.UnitLimit+Skirmish.BuildingLimit||
                   (!replay&&(rec.survey==null||rec.survey.Length!=8192))||
                   rec.plan.sector!=new BattlePlan(rec.plan.mode,rec.plan.sector,rec.plan.difficulty).sector||
                   rec.until<(replay?1:0)||rec.until>MaxTicks||rec.initialFunds<900||rec.initialFunds>9500||
                   !(rec.firstWave>=35&&rec.firstWave<=240&&rec.zoom>=BattleCommand.MinLens&&rec.zoom<=BattleCommand.MaxLens&&Mathf.Abs(rec.bearing)<1000000&&
                     FieldLayout.For(rec.plan.sector).Contains(rec.centre)))return null;
                if(bundled&&!rec.handover||rec.handover&&(rec.plan.sector!=Sector.Delta||
                   rec.plan.mode!=Operation.Assault||rec.plan.difficulty!=Challenge.Regular||
                   rec.plan.extraGroups!=7||rec.until<3600))return null;
                if(rec.heldRate!=0&&(replay||bundled||rec.heldRate!=.5f&&rec.heldRate!=1&&rec.heldRate!=2))return null;
                int previous=0;
                foreach(var unit in rec.locals){
                    if(unit.id<=previous||(uint)unit.groups>=(1<<BattleCommand.GroupCount))return null;
                    previous=unit.id;
                }
                int last=0;
                foreach(var e in rec.commands){
                    if(e.step<last||e.step>rec.until||e.order.action==Directive.Withdraw||!e.order.Valid()||!FieldLayout.For(rec.plan.sector).Contains(e.order.point))return null;
                    last=e.step;
                }
                return rec;
            }catch(Exception ex)when(ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException){
                return null;
            }
        }
        public void Feed(Skirmish s){
            while(cursor<commands.Count&&commands[cursor].step<=s.ticks)s.Execute(commands[cursor++].order,s.player);
        }
    }
}
