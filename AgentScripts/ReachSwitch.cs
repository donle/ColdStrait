#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Watch=System.Diagnostics.Stopwatch;

namespace Strait
{
    // Temporary player probe. For QA builds only. Run the full marching
    // benchmark with -straitSwitch to measure the first frame of each step.
    public sealed class ReachSwitch : MonoBehaviour
    {
        const int Steps=7, Detail=12;
        static double Now=>Watch.GetTimestamp()*1000d/Watch.Frequency;
        static bool Has(string s)=>Array.IndexOf(Environment.GetCommandLineArgs(),s)>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach(){
            if(Has("-straitBenchmark")&&Has("-straitMarch")&&Has("-straitSwitch"))
                new GameObject("Test adaptive quality").AddComponent<ReachSwitch>();
        }
        IEnumerator Start(){
            var c=FindAnyObjectByType<BattleCommand>();
            yield return null;
            if(!c)throw new Exception("no command");
            var sample=(Action<float,bool>)Delegate.CreateDelegate(typeof(Action<float,bool>),c.Video,
                typeof(FrameBudget).GetMethod("Sample",BindingFlags.NonPublic|BindingFlags.Instance));
            var readings=new double[Steps*Detail];
            var cost=new double[Steps];
            var first=new float[Steps];
            var last=new float[Steps];
            var switches=new bool[Steps];
            var aa=new int[Steps];
            var cascades=new int[Steps];
            var sizes=new int[Steps];
            var tier=new int[Steps];
            var far=new float[Steps];
            var pause=new int[Steps];
            var active=new int[Steps];
            var ms=new double[Steps];
            double origin=Now;
            while(Now-origin<7200)yield return null;
            for(int i=0;i<Steps;i++){
                double pre=Now;
                while(Now-pre<850)yield return null;
                if(!c||c.Battle==null||c.Video.Profile!=0)throw new Exception("use auto");
                active[i]=c.Battle.troops[0]+c.Battle.troops[1];
                var old=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                first[i]=c.Video.Scale;
                int gc=GC.CollectionCount(0),msa=old.msaaSampleCount;
                var tick=Now;
                ms[i]=tick-origin;
                if(i==6){
                    // Advance only the quality controller through a sustained
                    // recovery. Everything else continues at wall-clock rate.
                    for(int j=0;j<12000&&old.mainLightShadowmapResolution==1024;j++)
                        sample(1/120f,true);
                }else if(i!=0){
                    for(int j=0;j<240&&c.Video.Scale>=first[i]&&
                        ReferenceEquals(QualitySettings.renderPipeline,old)&&old.msaaSampleCount==msa;j++)
                        sample(1/30f,true);
                }
                cost[i]=Now-tick;
                var after=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                switches[i]=!ReferenceEquals(old,after);
                last[i]=c.Video.Scale;
                aa[i]=after.msaaSampleCount;
                cascades[i]=after.shadowCascadeCount;
                sizes[i]=after.mainLightShadowmapResolution;
                far[i]=after.shadowDistance;
                tier[i]=QualitySettings.GetQualityLevel();
                for(int f=0;f<Detail;f++){
                    yield return null;
                    double stamp=Now;
                    readings[i*Detail+f]=stamp-tick;
                    tick=stamp;
                }
                pause[i]=GC.CollectionCount(0)-gc;
            }
            var rows=new StringBuilder();
            for(int i=0;i<Steps;i++){
                rows.Append(FormattableString.Invariant($"SWITCH stage={i} at={ms[i]:F1} units={active[i]} before={first[i]:F3} after={last[i]:F3} tier={tier[i]} pipelineChanged={switches[i]} msaa={aa[i]} cascades={cascades[i]} resolution={sizes[i]} far={far[i]:F1} gc={pause[i]} call={cost[i]:F3} frames="));
                for(int f=0;f<Detail;f++)rows.Append(f==0?"":",").Append(readings[i*Detail+f].ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                rows.Append('\n');
            }
            Debug.Log(rows.ToString());
            Application.Quit();
        }
    }
}
#endif
