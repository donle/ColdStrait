using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Strait
{
    public sealed partial class BattleCommand
    {
        public const int GroupCount=10;
        readonly List<Troop>[] teams=EmptyGroups();
        static List<Troop>[] EmptyGroups(){
            var groups=new List<Troop>[GroupCount];
            for(int i=0;i<groups.Length;i++)groups[i]=new List<Troop>();
            return groups;
        }
        public bool ClassicKeys {get;private set;}
        internal bool KeepChart=>OrdersHeld||control||Appending;
        internal bool Inspecting=>checking;
        public bool ShowSlots=>control&&Selected>0&&CanAct&&!Ui.MapOpen;
        public static string GroupKey(int index)=>((index+1)%10).ToString();
        public void SwitchKeys(){
            ClassicKeys=!ClassicKeys;
            PlayerPrefs.SetInt("strait.keys",ClassicKeys?0:1);
            pan=default;
        }
        InputAction arrows;
        Vector2 PanInput=>ClassicKeys?arrows?.ReadValue<Vector2>()??Vector2.zero:pan;

        void BindOrders(Action<string,Action> bind){
            arrows=controls.AddAction("camera arrows",InputActionType.Value);
            arrows.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow")
                .With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");
            BindChord("f",keys=>{if(keys.alt&&Plan.Sea)SelectFleet();else SelectAll();});
            bind("f2",()=>{if(ClassicKeys)SelectAll();else Ui.NextSize();});
            bind("f4",()=>Ui.NextSize());
            bind("g",AttackMode);bind("x",Halt);
            bind("a",()=>{if(ClassicKeys)AttackMode();});
            bind("s",()=>{if(ClassicKeys)Halt();});
            bind("m",MoveMode);
            bind("i",SelectIdle);
            bind("k",JumpToRaid);
            bind("h",()=>{if(ClassicKeys)Hold();else JumpToRaid();});
            bind("l",()=>{if(!ClassicKeys)PatrolMode();});
            bind("n",()=>{if(!ClassicKeys)Hold();else if(CanAct&&Plan.Sea)Ui.Navy();});
            bind("p",()=>{if(ClassicKeys&&!Replaying)PatrolMode();else if(!Ui.Guide&&!Ui.MapOpen)Pause();});
            bind("pause",()=>{if(!Ui.Guide&&!Ui.MapOpen)Pause();});
            bind("home",Overview);
            BindChord("r",keys=>{
                if(Ui.Guide)return;
                if(Gallery)RestoreView();
                else if(Battle.phase==Phase.Running){
                    if(ProducerSelected&&CanAct){
                        if(keys.alt)SiteRallyMode(keys.shift);else RallyMode(true,keys.shift);
                    }
                    else Ui.ToggleWheel();
                }else if(!Battle.plan.duel&&(Battle.phase==Phase.Defeat||Battle.phase==Phase.Victory))StartRound();
            });
            BindChord("y",keys=>RallyMode(false,keys.shift));
            BindChord("j",keys=>Regroup(keys.ctrl));
            for(int i=0;i<GroupCount;i++){
                int n=i;
                BindChord(GroupKey(n),keys=>{
                    if(Ui.HintLanding(n,keys.shift))return;
                    // On the chart the modifiers belong to map orders or the
                    // terrain layer. Holding one while swapping fronts must
                    // never overwrite or disband a saved team.
                    if(Ui.MapOpen)Team(n,false,false,false);
                    else Team(n,keys.ctrl,keys.shift,keys.alt);
                });
            }
        }
        void SelectIdle(){
            if(!CanAct)return;
            int found=0;
            foreach(var u in Battle.units)if(Member(u,true)&&!u.engaged&&!u.directed&&!u.holding)found++;
            if(found==0){Battle.Note("没有空闲的作战单位");return;}
            CancelPlace();SelectNone();
            foreach(var u in Battle.units)if(Member(u,true)&&!u.engaged&&!u.directed&&!u.holding)u.selected=true;
            Recount();Sound.Click();
            Battle.Note("选中空闲部队    /    "+found);
        }
        public void Team(int index){
            var keys=ClickKeys;
            Team(index,keys.ctrl,keys.shift,keys.alt);
        }
        internal void Team(int n,bool replace,bool add,bool split){
            if((uint)n>=GroupCount)return;
            if(!replace&&!add&&!split&&n==9&&(Replaying||teams[n].TrueForAll(u=>u.hp<=0))){
                Overview();return;
            }
            if(!CanAct)return;
            var group=teams[n];
            group.RemoveAll(u=>u.hp<=0);
            var name="编队 "+GroupKey(n);
            if(replace||add||split){
                lastGroup=-1;
                bool remove=replace&&add&&!split;
                if(remove){
                    group.RemoveAll(u=>u.selected);
                }else{
                    if(Selected==0&&(add||split)){Battle.Note("先选中要编组的单位");return;}
                    if(add&&group.Count>0&&(Focus?.building==true||group[0].building)){
                        Battle.Note("建筑可单独编组，不能与部队合编");return;
                    }
                    if(!add)group.Clear();
                    if(split){
                        // Remove the selected members from all *other* teams.
                        for(int j=0;j<teams.Length;j++)if(j!=n)teams[j].RemoveAll(t=>t.selected||t.hp<=0);
                    }
                    foreach(var u in Battle.units)
                        if(u.selected&&u.alive&&u.side==Battle.player&&!group.Contains(u))group.Add(u);
                }
                Sound.Click();
                string action=remove?"已移除所选":split?"独立编组":add?"已增编":"已保存";
                Battle.Note(name+"   /   "+(group.Count==0?"已清空":action+"   "+group.Count+" 个单位"),1.7f);
                return;
            }
            if(group.Count==0){Battle.Note(name+" 为空   /   选中部队后按 Ctrl 或 ⌘ + "+GroupKey(n)+" 保存",1.8f);return;}
            CancelPlace();SelectNone();
            foreach(var u in group)if((u.aboard??u).alive)(u.aboard??u).selected=true;
            Recount();Sound.Click();
            if(lastGroup==n&&FieldTime.Now-recalled<.39f)FrameSelection();
            lastGroup=n;recalled=FieldTime.Now;
        }
    }
}
