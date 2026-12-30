using UnityEngine;
using System.IO;
using Strait;
using System.Collections.Generic;

public static class EstuaryLens
{
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        if(!Application.isPlaying||!c)return "Play required";
        c.Begin(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,false,3));
        var lens=c.Lens;
        var p=lens.transform.position;var q=lens.transform.rotation;
        var old=lens.targetTexture;var active=RenderTexture.active;
        float size=lens.orthographicSize,aspect=lens.aspect;
        bool enabled=lens.enabled;
        const int w=1920,h=1080;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        var folder="output/Strait";
        Directory.CreateDirectory(folder);
        var fog=GameObject.Find("Battalions/Recon").GetComponent<Renderer>();
        void Photo(string id,float x,float z,float height,float yaw=-19,float tilt=53){
            var rot=Quaternion.Euler(tilt,yaw,0);
            lens.enabled=true;lens.orthographicSize=height;
            lens.transform.SetPositionAndRotation(new Vector3(x,0,z)-rot*Vector3.forward*Mathf.Max(64,height*1.38f),rot);
            lens.targetTexture=rt;lens.aspect=w/(float)h;
            lens.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,"Delta"+id+".jpg"),ImageConversion.EncodeToJPG(tex,96));
        }
        try{
            Photo("Start",-67,-1,27.6f);
            Photo("World",0,0,77,0,61);
            fog.enabled=false;
            Photo("Span",-32,0,12,-35,39);
            Photo("Bank",-30,26,11,24,37);
            Photo("Marsh",-58,-22,10,-23,41);
            Photo("Depot",-71,-32,12,-26,42);
            Photo("Road",-44,-1,10,28,41);
            Photo("North",-22,50,23,-25,46);
            Photo("Company",-59,6,10,32,37);
        }finally{
            fog.enabled=true;lens.targetTexture=old;lens.enabled=enabled;
            lens.orthographicSize=size;lens.aspect=aspect;
            lens.transform.SetPositionAndRotation(p,q);
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(tex);
            c.Title();
        }
        return "9 field captures";
    }
}
