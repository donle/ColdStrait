using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

public static class CompanyChecks
{
    static T Get<T>(object from,string field)=>(T)from.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(from);
    static void Check(bool ok,string why){if(!ok)throw new Exception("Company "+why);}
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Check(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"run from title");
        var v=Get<FrontView>(c,"board");
        var models=Get<Dictionary<Troop,FrontView.Model>>(v,"models");
        var batch=Get<object>(v,"company");
        var sockets=Get<Dictionary<Troop,Vector3>>(batch,"muzzles");
        var seen=0;
        FieldRecord.BeginTrial();
        try{
            c.Begin(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,7));
            var b=c.Battle;
            foreach(var u in b.units){
                u.visible=true;
                u.selected=u.side==0;
                u.motion=1;
                u.travel=4.6f;
            }
            void Tick(float z){
                v.Detail(z);
                v.Sync(b,null,.01f);
                int visible=0;
                foreach(var u in b.units)if(!u.building&&u.weapon&&u.visible){
                    var rendered=models.TryGetValue(u,out var model)&&model.root.activeSelf;
                    if(rendered==sockets.ContainsKey(u))throw new Exception("missing or duplicated "+u.kind);
                    visible++;
                }
                seen+=visible;
            }
            Tick(56);
            Check(v.Instanced==160,"batch size "+v.Instanced);
            foreach(var u in sockets.Keys){
                var port=sockets[u];
                var delta=port-b.layout.World(u.pos);
                Check(delta.y>.7&&delta.y<3.6&&delta.magnitude<5,"port "+u.kind+" "+port);
            }
            for(int n=0;n<110;n++)Tick(5);
            Check(v.Instanced==0,"detail ramp");
            foreach(var u in b.units)if(u.weapon&&!u.building)
                Check(models[u].ring.gameObject.activeSelf==u.selected,"selection mismatch");
            Tick(45);
            Check(v.Instanced==160,"back to overview");
            foreach(var u in b.units)if(u.side==1)u.visible=false;
            Tick(45);Check(v.Instanced==80,"hidden models");
            c.Title();
            Check(v.Instanced==0,"stale render data");
            return "PASS "+seen+" actor checks, 160 unique poses and weapon sockets, smooth detail handoff, fog, cleanup.";
        }finally{if(c.Battle.phase!=Phase.Briefing)c.Title();FieldRecord.EndTrial();}
    }
}
