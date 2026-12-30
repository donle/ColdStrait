using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Strait;
using Object=UnityEngine.Object;

// Play mode. Feed synthetic frame intervals to the real runtime quality
// controller, preserving the commander's preference and the project URP asset.
// This checks the feedback logic. It is not a hardware performance benchmark.
public static class BudgetChecks
{
    static void Need(bool valid,string reason){if(!valid)throw new Exception("video: "+reason);}
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        Need(Application.isPlaying&&c&&c.Battle.phase==Phase.Briefing,"start from title");
        var video=c.Video;
        var sample=(Action<float,bool>)Delegate.CreateDelegate(typeof(Action<float,bool>),video,
            typeof(FrameBudget).GetMethod("Sample",BindingFlags.Instance|BindingFlags.NonPublic));
        void Frames(int count,float fps,bool playing=true){
            for(int i=0;i<count;i++)sample(1/fps,playing);
        }
        int previous=video.Profile;
        int preference=PlayerPrefs.GetInt("strait.quality",-1);
        try{
            video.Set(0,false);
            float initial=video.Scale;
            Need(initial>=.689f&&initial<=1&&QualitySettings.GetQualityLevel()==1,"auto preset");
            Frames(260,30,false);Need(video.Scale==initial,"menu");
            Frames(950,59.94f);Need(video.Scale==initial,"59.94 Hz stability");
            sample(.091f,true);Frames(360,60);Need(video.Scale==initial,"isolated hitch");
            Frames(365,59);float at59=video.Scale;
            Need(at59<initial&&at59>=.679f,"sustained 59");
            Frames(2800,120);Need(video.Scale>at59&&video.Scale<=initial,"recovery");
            video.Set(0,false);
            for(int i=0;i<660;i++)sample(i%13==0?.0172f:.012f,true);
            Need(video.Fps>=75&&video.Scale<initial,"uneven frame delivery at high fps");
            float uneven=video.Scale;
            for(int i=0;i<1400;i++)sample(i%32==0?.0171f:.0105f,true);
            Need(video.Scale<=uneven+.001f,"recovered despite persistent late frames");
            video.Set(0,false);
            for(int i=0;i<720;i++)sample(i%5==0?.020f:.012f,true);
            Need(video.Fps>65&&video.Scale<initial,"uneven delivery");
            var original=QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            Need(original&&original.msaaSampleCount==2&&original.shadowCascadeCount==2&&!FrameBudget.Economical,"automatic renderer");
            Need(!original.supportsCameraOpaqueTexture&&original.supportsCameraDepthTexture&&
                original.volumeProfile.TryGet<ScreenSpaceAmbientOcclusionVolumeOverride>(out var ao)&&ao.downsample&&
                ao.IsActive(),"automatic occlusion and depth");
            float distance=original.shadowDistance;
            float before=video.Scale;
            for(int i=0;i<1150;i++){
                sample(1/30f,true);
                Need(video.Scale<=before+.001f,"increased load during fallback");
                before=video.Scale;
            }
            Need(video.Scale>=.679f&&video.Scale<=.685f,"scale floor");
            Need(QualitySettings.GetQualityLevel()==1&&ReferenceEquals(original,QualitySettings.renderPipeline),"renderer replaced");
            Need(FrameBudget.Economical&&original.mainLightShadowmapResolution==1024&&
                original.shadowDistance<=74&&original.shadowCascadeCount==2&&original.msaaSampleCount==2,"automatic fallback");
            float minimum=video.Scale;
            Frames(8000,120);
            float restored=video.Scale;
            Need(restored>minimum&&restored<=Mathf.Min(.841f,initial+.001f),"budget recovery cap");
            Frames(12500,120);
            Need(ReferenceEquals(original,QualitySettings.renderPipeline)&&!FrameBudget.Economical&&
                original.shadowDistance==distance&&original.mainLightShadowmapResolution==2048&&
                video.Scale==initial,"detail recovery");
            for(int profile=1;profile<=2;profile++){
                video.Set(profile,false);
                Need(FrameBudget.Economical==(profile==1),"explicit detail tier");
                float manual=video.Scale;
                Frames(950,30);Frames(3000,120);
                Need(video.Profile==profile&&video.Scale==manual,"manual override");
            }
            video.Set(0,false);
            Need(!FrameBudget.Economical&&video.Scale==initial,"auto after manual");
            Need(PlayerPrefs.GetInt("strait.quality",-1)==preference,"user preset changed");
            return $"PASS auto {initial:F2}, stable 59.94 and single hitch, uneven 80 FPS and suppressed recovery, half-size occlusion, sustained 59 to {at59:F2}, uneven delivery, fallback {minimum:F2} on original pipeline, recovery {restored:F2} then full detail, two manual presets and preference";
        }finally{video.Set(previous,false);}
    }
}
