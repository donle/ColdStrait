using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Strait;
using Object=UnityEngine.Object;

// Run first after entering play mode, before any real render of the map.
public static class ContactChecks
{
    static T Get<T>(object obj,string name)=>(T)obj.GetType()
        .GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static void Need(bool result,string task){
        if(!result)throw new Exception("First contact: "+task);
    }
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Need(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"start on main menu");
        var camera=new GameObject("First-contact test").AddComponent<Camera>();
        camera.enabled=false;
        camera.transform.SetPositionAndRotation(new Vector3(0,90,0),Quaternion.Euler(90,0,0));
        try{
            c.Begin(BattlePlan.Quick);
            var b=c.Battle;
            var view=Get<FrontView>(c,"board");
            var flight=Get<object>(view,"flights");
            var pool=Get<List<MeshRenderer>>(flight,"pool");
            int signature=DuelLink.Signature(b);
            void Call(string method,params object[] args)=>flight.GetType().GetMethod(method).Invoke(flight,args);
            Need(!Get<bool>(flight,"prepared")&&pool.Count==0,"unexpected earlier warmup");
            Call("Prepare",camera);Call("Prepare",camera);
            Need(pool.Count==2&&Get<bool>(flight,"prepared"),"one pair of renderers");
            foreach(var r in pool){
                Need(r.enabled&&r.gameObject.activeSelf&&r.bounds.max.y< -3,"mesh must stay below ground");
                Need(r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"shadow");
            }
            var fx=Get<object>(view,"effects");
            var particles=new ParticleSystem.Particle[500];
            foreach(var name in new[]{"clouds","flame","sparks"}){
                int invisible=0;
                int count=Get<ParticleSystem>(fx,name).GetParticles(particles);
                for(int i=0;i<count;i++)
                    if(particles[i].startColor.a==0&&particles[i].position.y< -3)invisible++;
                Need(invisible==1,name+" seeds: "+invisible);
            }
            view.Sync(b,null,0);
            foreach(var r in pool)Need(!r.gameObject.activeSelf,"idle renderer still visible");
            var first=pool[0];var second=pool[1];
            Call("BeginFrame");
            int j=0;
            foreach(var kind in new[]{Kind.Volley,Kind.Rifle}){
                var test=new Shot{source=new Troop{kind=kind,side=1},victim=b.headquarters[0],t=.3f,end=new Vector2(-12,-7)};
                Call("Draw",test,new Vector3(1,3,1),0f);
                Need(pool[j].gameObject.activeSelf&&pool[j].transform.position.y>0,"armed renderer "+kind);
                var mesh=pool[j++].GetComponent<MeshFilter>().sharedMesh;
                Need(mesh==Get<Mesh>(flight,kind==Kind.Volley?"rocket":"spark"),"stale projectile shape");
            }
            Call("EndFrame");
            Need(pool.Count==2&&first==pool[0]&&second==pool[1],"pooled reuse");
            Need(b.shots.Count==0&&DuelLink.Signature(b)==signature,"render changed simulation");
            return "PASS two hidden mesh shapes, three transparent particle seeds, no simulation shots, two reused renderers";
        }finally{
            if(c.Battle.phase!=Phase.Briefing)c.Title();
            Object.Destroy(camera.gameObject);
        }
    }
}
