using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Strait;
using Object=UnityEngine.Object;

public static class EstuaryLesson
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string why){if(!ok)throw new Exception("Lesson "+why);}
    static async Task Frames(int n){for(int i=0;i<n;i++)await Awaitable.NextFrameAsync();}
    public static async Task<string> Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Check(c!=null&&c.Battle.phase==Phase.Briefing,"start in menu");
        var ui=c.Ui;
        T Read<T>(string key)=>(T)ui.GetType().GetField(key,Flags).GetValue(ui);
        void Call(string key)=>ui.GetType().GetMethod(key,Flags).Invoke(ui,null);
        void State(int n){
            Call("TeachEstuary");
            var stage=Read<int>("step");
            Check(stage==n,"stage "+stage+" vs "+n);
        }
        void Click()=>Call("Direct");
        FieldRecord.BeginTrial();
        try{
            ui.ToggleGuide();await Frames(2);
            Read<Button>("miningTab").onClick.Invoke();await Frames(2);
            var open=Read<Button>("drillKey");
            Check(open.isActiveAndEnabled&&open.GetComponentInChildren<TMPro.TMP_Text>().text=="开矿演练","F1 link");
            open.onClick.Invoke();await Frames(10);
            var s=c.Battle;
            Check(s.plan.Wide&&s.plan.difficulty==Challenge.Recruit&&c.Rate==.5f,"settings "+s.plan.mode+" "+c.Rate);
            State(1);Click();State(2);Click();State(2);
            Check(c.Selected==10&&c.Aim==OrderAim.Expansion&&ui.Recommendation==s.layout.ore[6],"suggestion");
            int cash=s.funds[0];c.Destination(s.layout.ore[6]);State(3);
            Check(cash-s.funds[0]==920,"escrow");
            c.OpenMine();c.Destination(s.layout.ore[6]);State(2);
            Check(s.funds[0]==cash&&s.expeditions[0,6]==null,"refund");
            c.OpenMine();c.Destination(s.layout.ore[4]);State(3);
            Check(Read<int>("lessonMine")==4,"changed route");
            c.OpenMine();c.Destination(s.layout.ore[4]);
            c.OpenMine();c.Destination(s.layout.ore[6]);
            for(int i=0;i<1800&&s.Refinery(6)?.constructing!=false;i++)s.Tick(Skirmish.Step);
            State(4);Click();State(4);
            Check(c.Blueprint==Kind.Barracks&&ui.Recommendation!=null,"barracks pad");
            var pad=ui.Recommendation.Value;
            var issue=c.GetType().GetMethod("Issue",Flags);
            Check((bool)issue.Invoke(c,new object[]{new FieldOrder{action=Directive.Build,kind=Kind.Barracks,point=pad}}),"build");
            c.CancelPlace();
            for(int i=0;i<165;i++)s.Tick(Skirmish.Step);
            State(5);Click();State(6);
            Check(c.Focus?.kind==Kind.Barracks&&c.Focus.pos==pad&&s.queue[0].preference==c.Focus.id,"pinned reinforcements");
            Click();State(6);
            Check(c.March&&c.Selected==10&&ui.Recommendation==s.points[0].pos,"second group");
            c.Destination(s.points[0].pos);
            for(int i=0;i<2400&&s.owner!=0;i++)s.Tick(Skirmish.Step);
            State(7);Click();
            Check(!Read<RectTransform>("coach").gameObject.activeSelf&&ui.Recommendation==null,"dismissal");
            return $"PASS F1 -> mine tab, half speed, group 1, cancel, switch deposit, mine 07, forward camp {pad}, infantry and group 2 captures mid at {s.time:F1}s.";
        }finally{c.Title();FieldRecord.EndTrial();}
    }
}
