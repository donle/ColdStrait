using UnityEngine;
using System.IO;
using Strait;
using System.Collections.Generic;

// Run in an isolated Play Mode session. Uses the production sun, lens, surface, instanced foliage and map layout.
// The overlay (troops, minerals, objectives, viewport and fog of war) is composed by RadarChart at runtime.
public static class ReconPass
{
    public static string Run()=>Bake(false);
    public static string Delta()=>Bake(true);
    static string Bake(bool estuary){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        if(!Application.isPlaying||!c) return "Play required";
        var lens=c.Lens;
        var p=lens.transform.position;var q=lens.transform.rotation;
        var old=lens.targetTexture;var active=RenderTexture.active;
        float size=lens.orthographicSize,aspect=lens.aspect;
        var hidden=new List<GameObject>();
        bool enabled=lens.enabled;
        const int w=1536,h=1056;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        var target="output/Strait";
        Directory.CreateDirectory(target);
        try{
            for(int i=estuary?3:0;i<(estuary?4:3);i++){
                var sector=(Sector)i;
                c.Begin(new BattlePlan(Operation.Frontier,sector,Challenge.Regular));
                var root=GameObject.Find("Battalions").transform;
                foreach(Transform t in root){
                    if(!t.gameObject.activeSelf)continue;
                    if(t.name=="Field scenery"){
                        foreach(Transform detail in t)
                            if(detail.gameObject.activeSelf&&(detail.name.StartsWith("Beacon")||detail.name=="Vein"||detail.name=="Motherlode")){
                                hidden.Add(detail.gameObject);
                                detail.gameObject.SetActive(false);
                            }
                    }else{hidden.Add(t.gameObject);t.gameObject.SetActive(false);}
                }
                lens.enabled=true;
                lens.transform.SetPositionAndRotation(new Vector3(0,66,0),Quaternion.Euler(90,0,0));
                lens.targetTexture=rt;lens.orthographicSize=estuary?77:33;lens.aspect=w/(float)h;
                lens.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(target,"Recon"+sector+".jpg"),ImageConversion.EncodeToJPG(tex,95));
                foreach(var g in hidden)if(g)g.SetActive(true);
                hidden.Clear();
            }
        }finally{
            foreach(var g in hidden)if(g)g.SetActive(true);
            lens.targetTexture=old;
            lens.enabled=enabled;
            lens.orthographicSize=size;lens.aspect=aspect;
            lens.transform.SetPositionAndRotation(p,q);
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(tex);
            c.Title();
        }
        return (estuary?"Delta · ":"Basin, Glacier, Harbour · ")+w+" × "+h;
    }
}
