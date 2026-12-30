using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

// Play mode only, after entering the isolated test store.
public static class ModelChecks
{
    static T Get<T>(object from,string field)=>(T)from.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(from);
    static void Require(bool ok,string why){if(!ok)throw new Exception(why);}
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Require(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"run from title only");
        c.Begin(new BattlePlan(Operation.Control,Sector.Glacier,Challenge.Regular));
        var b=c.Battle;
        var view=Get<FrontView>(c,"board");
        var models=Get<Dictionary<Troop,FrontView.Model>>(view,"models");
        var kinds=new[]{Kind.Kite,Kind.Lancer,Kind.Volley,Kind.Mule,Kind.Rifle,Kind.Grenadier};
        int checks=0;
        try{
            foreach(var kind in kinds){
                var first=new Troop[2];
                var initial=new FrontView.Model[2];
                for(int i=0;i<2;i++){
                    var u=first[i]=b.Spawn(kind,i,new Vector2(5*i,-3));
                    u.visible=u.selected=true;
                    u.motion=1;u.travel=3.4f;u.ore=340;
                }
                view.Detail(18);view.Sync(b,null,.04f);
                for(int i=0;i<2;i++){
                    var m=initial[i]=models[first[i]];
                    Require(m.root.activeSelf&&m.ring.gameObject.activeSelf,"initial appearance");
                    if(m.machinery!=null)m.machinery.Fire(kind);
                    first[i].hp=0;first[i].selected=false;
                }
                view.Sync(b,null,.01f);
                Require(!initial[0].root.activeSelf&&!initial[1].root.activeSelf,"retire both");
                var replacements=new Troop[2];
                for(int i=0;i<2;i++){
                    replacements[i]=b.Spawn(kind,i,new Vector2(i*4,3));
                    replacements[i].visible=true;
                }
                view.Detail(4);view.Sync(b,null,.04f);
                for(int i=0;i<2;i++){
                    var u=replacements[i];var m=models[u];
                    Require(m==initial[i]&&!models.ContainsKey(first[i]),"wrong side, kind or stale model "+kind);
                    Require(m.root.activeSelf&&!m.ring.gameObject.activeSelf,"selection leaked into reserve");
                    var pos=m.root.transform.position;
                    Require(Vector2.Distance(new Vector2(pos.x,pos.z),u.pos)<.01f,"deployment position");
                    if(m.rifle){
                        Require((!m.march||!m.march.enabled)&&m.rifle.isActiveAndEnabled,"near pose");
                        Require(!float.IsNaN(m.rifle.muzzle.position.x),"invalid skeleton");
                    }else if(kind.Infantry()){
                        Require(m.field!=null&&m.machinery==null,"missing articulated infantry");
                        var port=m.root.transform.InverseTransformPoint(m.field.Muzzle);
                        Require(port.y>1&&port.y<1.75f&&port.z>.65f&&port.z<1.25f,"incorrect weapon pivot "+port);
                    }
                    if(m.machinery!=null){
                        Require(Get<int>(m.machinery,"index")==0&&Get<float>(m.machinery,"recoil")==0,"stale weapon");
                        Require(Get<float>(m.machinery,"oreLevel")==0,"stale load");
                    }
                    checks++;
                }
                view.Detail(22);view.Sync(b,null,.04f);
                foreach(var u in replacements){
                    var m=models[u];
                    if(m.rifle&&m.march)Require(m.march.enabled,"far pose");
                    u.hp=0;
                }
                view.Sync(b,null,.01f);
            }
            Require(Get<int>(view,"stored")==12,"reserve should be bounded by retired models");
            c.Title();
            Require(Get<int>(view,"stored")==0,"reserve not cleared on exit");
            return $"PASS: {checks} mobile reuses across both factions, selection, transforms, muzzle, cargo, LOD, skeleton, teardown";
        }finally{
            if(c.Battle.phase!=Phase.Briefing)c.Title();
        }
    }
}
