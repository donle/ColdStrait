using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using Strait;
using Object=UnityEngine.Object;

// Enter Play mode on the title screen. Keep one unit under inspection as its
// position changes, with health, orders and visibility held constant.
public static class ReadoutChecks
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool matches,string failure){
        if(!matches)throw new InvalidOperationException(failure);
    }
    public static async Task<string> Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Check(c&&c.Battle.phase==Phase.Briefing,"open from menu");
        var ui=c.Ui;
        T Get<T>(string n)=>(T)ui.GetType().GetField(n,Hidden).GetValue(ui);
        void Set(string property,object value)=>c.GetType().GetProperty(property).SetValue(c,value);
        var alt=c.GetType().GetField("checking",Hidden);
        var draw=ui.GetType().GetMethod("Instrument",Hidden);
        var font=Get<TMP_FontAsset>("face");
        string chars="空中侦察视野保持10秒矿区开工护送队抢修";
        Check(chars.All(ch=>font.HasCharacter(ch)),"unprepared HUD font");
        FieldRecord.BeginTrial();
        try{
            c.Begin(BattlePlan.Quick);
            for(int i=0;i<5;i++)await Awaitable.NextFrameAsync();
            var s=c.Battle;
            var mode=Get<TextMeshProUGUI>("modeName");
            var target=Get<TextMeshProUGUI>("targetLabel");
            Vector2 Find(Surface type,bool high=false){
                for(int y=-70;y<=70;y++)for(int x=-101;x<=101;x++){
                    var p=new Vector2(x,y);
                    if(s.grid.High(p)==high&&s.grid.Material(p)==type&&s.grid.Free(p))return p;
                }
                throw new Exception("missing "+type+" high="+high);
            }
            int count=0;
            Set("Aiming",true);
            alt.SetValue(c,true);
            foreach(var kind in new[]{Kind.Rifle,Kind.Grenadier,Kind.Kite,Kind.Lancer,Kind.Mule,Kind.Volley}){
                var u=s.units.First(x=>x.kind==kind&&x.side==0);
                var origin=u.pos;
                Set("Hover",u);
                Check(c.Inspected==u,"inspect "+kind);
                bool foot=kind.Infantry();
                void At(Surface type,string info,string extra="",bool high=false){
                    u.pos=Find(type,high);
                    draw.Invoke(ui,null);
                    Check(mode.text.Contains(info)&&target.text.Contains(extra),kind+" "+type+" "+mode.text+" | "+target.text);
                    Check(high==mode.text.Contains("高地视野+4")&&(type==Surface.Marsh&&foot)==target.text.Contains("-20%"),target.text);
                    foreach(var t in new[]{mode,target}){
                        t.ForceMeshUpdate();
                        Check(t.renderedWidth<=t.rectTransform.rect.width+2,t.text+" overrun "+t.renderedWidth);
                    }
                    count++;
                }
                At(Surface.Road,"公路 +18%");
                At(Surface.Bridge,"桥面 +9%");
                At(Surface.Ford,foot?"浅滩 -26%":"浅滩 -46%");
                At(Surface.Marsh,foot?"湿地 -10%":"湿地 -32%",foot?"直射 -20%":"");
                At(Surface.Marsh,foot?"湿地 -10%":"湿地 -32%",foot?"直射 -20%":"",true);
                At(Surface.Road,"公路 +18%","",true);
                At(Surface.Ground,"高地","",true);
                At(Surface.Ground,"耐久");
                Check(!mode.text.Contains("%"),"stale speed");
                u.pos=origin;
            }
            return $"PASS {count} terrain changes including speed, cover, height and label widths, {chars.Length} HUD glyphs.";
        }finally{
            alt.SetValue(c,false);Set("Hover",null);c.Title();FieldRecord.EndTrial();
        }
    }
}
