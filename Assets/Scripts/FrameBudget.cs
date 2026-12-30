using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Strait
{
    // Modify an instance only. Quality presets and editor assets must survive a Play session.
    public sealed class FrameBudget
    {
        readonly int previousLevel,previousCap,previousSync;
        readonly float previousBias;
        readonly RenderPipelineAsset previousPipeline;
        RenderPipelineAsset source;
        UniversalRenderPipelineAsset runtime;
        VolumeProfile profileCopy;
        float elapsed,grace;
        double lastFrame;
        int samples,slow,late,headroom,recovery;
        float initialShadowDistance;
        public int Profile{get;private set;}
        // Share the same cost tier with mesh selection and effects. A runtime
        // downgrade deliberately leaves the QualitySettings asset in place.
        public static bool Economical=>QualitySettings.lodBias<1.1f;
        bool fallback;
        public bool Meter{get;private set;}
        public bool Reduced{get;private set;}
        public int Fps{get;private set;}
        public float Scale=>runtime?runtime.renderScale:1;
        public string Name=>Profile switch{0=>"自动",1=>"流畅",_=>"精细"};
        public FrameBudget(){
            previousCap=Application.targetFrameRate;previousSync=QualitySettings.vSyncCount;
            previousLevel=QualitySettings.GetQualityLevel();previousBias=QualitySettings.lodBias;
            previousPipeline=QualitySettings.renderPipeline;
            Reduced=PlayerPrefs.GetInt("strait.still")==1;Meter=PlayerPrefs.GetInt("strait.fps")==1;
            Set(Mathf.Clamp(PlayerPrefs.GetInt("strait.quality",0),0,2),false);
        }
        public void Set(int profile,bool persist=true){
            Profile=profile;
            if(persist)PlayerPrefs.SetInt("strait.quality",profile);
            Apply(profile==1?0:1);
        }
        void RemoveOverride(){
            if(ReferenceEquals(runtime,null))return;
            QualitySettings.renderPipeline=source;
#if UNITY_EDITOR
            // Shader compilation can cache the temporary quality override in Play mode.
            // With domain reload disabled that cache survives the next player build.
            // Drop it only if it points to the asset we are about to release.
            var cache=UnityEditor.Rendering.CoreBuildData.instance;
            if(cache.renderPipelineAssets.Exists(p=>!p||p==runtime))cache.Dispose();
#endif
            if(profileCopy){
                foreach(var part in profileCopy.components)if(part)Object.Destroy(part);
                Object.Destroy(profileCopy);profileCopy=null;
            }
            if(runtime)Object.Destroy(runtime);
            runtime=null;
        }
        void ConfigureVolume(){
            // Preserve authored colour, bloom and vignette. Half-resolution
            // occlusion keeps the effect on hulls and dense city blocks while
            // avoiding a full-resolution blur. Never edit the shared profile.
            profileCopy=ScriptableObject.CreateInstance<VolumeProfile>();
            profileCopy.name="Cold Strait / Auto";
            if(runtime.volumeProfile)
                foreach(var part in runtime.volumeProfile.components)
                    if(part&&!(part is ScreenSpaceAmbientOcclusionVolumeOverride))
                        profileCopy.components.Add(Object.Instantiate(part));
            var ao=profileCopy.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
            ao.mode=ScreenSpaceAmbientOcclusionMode.SSAO;
            ao.quality=ScreenSpaceAmbientOcclusionQuality.Custom;
            ao.intensity=.4f;ao.radius=.3f;ao.falloffDistance=100;ao.directLightingStrength=.25f;
            ao.depthSource=ScreenSpaceAmbientOcclusionDepthSource.DepthNormals;
            ao.blurQuality=ScreenSpaceAmbientOcclusionBlurQuality.Medium;
            ao.sampleCount=ScreenSpaceAmbientOcclusionSampleCount.Medium;
            ao.downsample=true;
            runtime.volumeProfile=profileCopy;
        }
        void Apply(int level){
            fallback=false;
            RemoveOverride();
            if(QualitySettings.GetQualityLevel()!=level)QualitySettings.SetQualityLevel(level,true);
            source=QualitySettings.renderPipeline;
            var asset=source as UniversalRenderPipelineAsset;
            if(asset){
                runtime=Object.Instantiate(asset);
                runtime.name="Cold Strait / "+Name;
                if(Profile==0){
                    ConfigureVolume();
                    // Mist reads scene depth. No material samples a colour copy.
                    runtime.supportsCameraOpaqueTexture=false;
                    initialShadowDistance=runtime.shadowDistance;
                    runtime.msaaSampleCount=2;
                    runtime.mainLightShadowmapResolution=2048;
                    runtime.additionalLightsShadowmapResolution=1024;
                    runtime.shadowCascadeCount=2;
                    runtime.renderScale=Ceiling();
                }
                QualitySettings.renderPipeline=runtime;
            }
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            QualitySettings.lodBias=Profile==2?2:level==1?1.47f:1;
            Reset();
        }
        static float Ceiling()=>Mathf.Clamp(1152f/Mathf.Max(1,Screen.height),.69f,1);
        public void Reset(){
            grace=2.5f;elapsed=0;samples=slow=late=0;headroom=recovery=0;lastFrame=0;
        }
        public void ToggleMeter(){Meter=!Meter;PlayerPrefs.SetInt("strait.fps",Meter?1:0);}
        public void ToggleMotion(){Reduced=!Reduced;PlayerPrefs.SetInt("strait.still",Reduced?1:0);}
        public void Update(bool playing){
            // Sample the wall clock at a fixed point after simulation. Alternating
            // movement and no-op ticks can look smooth at the start of Update.
            double now=Time.realtimeSinceStartupAsDouble;
            if(lastFrame>0)Sample((float)(now-lastFrame),playing);
            lastFrame=now;
        }
        void Sample(float dt,bool playing){
            if(dt<=0)return;
            grace-=dt;elapsed+=dt;samples++;
            if(dt>.016667f)late++;
            if(dt>.0175f)slow++;
            if(elapsed<1)return;
            Fps=Mathf.RoundToInt(samples/elapsed);
            // A good mean can hide uneven pacing in a crowded battle. Allow
            // small timing jitter on displays running at 59.94 or 60 Hz.
            bool over=Fps<60||slow>samples*.10f||(Fps>=63&&late>samples*.045f);
            bool even=late<=samples*.0125f;
            elapsed=0;samples=slow=late=0;
            if(!playing){headroom=recovery=0;return;}
            if(grace>0||Profile!=0||!runtime)return;
            float limit=Ceiling();
            if(fallback)limit=Mathf.Min(limit,.84f);
            if(runtime.renderScale>limit)runtime.renderScale=limit;
            // Revert the shadow and detail reduction after sustained, stable
            // headroom at the recovery ceiling. A brief lull is not enough.
            if(fallback&&even&&Fps>=90&&runtime.renderScale>=limit-.001f){
                if(++recovery>=30){
                    fallback=false;
                    runtime.shadowDistance=initialShadowDistance;
                    runtime.mainLightShadowmapResolution=2048;
                    QualitySettings.lodBias=1.47f;
                    Reset();
                    return;
                }
            }else recovery=0;
            if(over){
                headroom=Mathf.Min(0,headroom)-1;
                if(headroom>-2)return;
                if(runtime.renderScale>.685f)runtime.renderScale=Mathf.Max(.68f,runtime.renderScale-.08f);
                else if(!fallback){
                    // Replacing the whole pipeline here can stall a loaded
                    // battlefield on its first frame with a new renderer.
                    // Keep MSAA and cascade count as well. A first use of new
                    // shader variants in the same pipeline can also stall.
                    fallback=true;
                    QualitySettings.lodBias=1;
                    runtime.shadowDistance=Mathf.Min(74,runtime.shadowDistance);
                    runtime.mainLightShadowmapResolution=1024;
                }
                grace=2;headroom=0;
            }else{
                headroom=even&&Fps>=83?Mathf.Max(0,headroom)+1:0;
                if(headroom<9)return;
                runtime.renderScale=Mathf.Min(limit,runtime.renderScale+.045f);
                headroom=0;
            }
        }
        public void Dispose(){
            RemoveOverride();
            QualitySettings.SetQualityLevel(previousLevel,true);QualitySettings.renderPipeline=previousPipeline;
            QualitySettings.vSyncCount=previousSync;QualitySettings.lodBias=previousBias;Application.targetFrameRate=previousCap;
        }
    }
}
