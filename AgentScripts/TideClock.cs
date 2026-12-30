// Standalone timing probe. Copy only to a disposable diagnostic build.
// Insert timestamp markers between Unity loop stages. This also measures
// time after the last stage and before the next player loop starts.
#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.LowLevel;
using Debug=UnityEngine.Debug;

namespace Strait {
    public static class TideClock {
        struct Delay {
            public string phase;
            public int frame;
            public long at,length;
        }
        static Delay[] events=new Delay[120],peaks;
        static List<string> labels=new(400);
        static int count,loops,previous=-1;
        static long boot,stamp,frequency;
        static double anchor;
        // Store samples in a fixed buffer. Logging and strings only on exit.
        static void Visit(int index){
            long now=Stopwatch.GetTimestamp();
            if(index==0)loops++;
            long dt=now-stamp;
            if(previous>=0&&now-boot>8*frequency){
                if(dt>peaks[previous].length){
                    peaks[previous]=new Delay{phase=labels[previous],frame=loops,at=now-boot,length=dt};
                }
                if(dt>=frequency/85&&count<events.Length){
                    events[count++]=new Delay{phase=labels[previous],frame=loops,at=now-boot,length=dt};
                }
            }
            stamp=now;previous=index;
        }
        static PlayerLoopSystem Clock(string label){
            int i=labels.Count;
            labels.Add(label);
            return new PlayerLoopSystem{type=typeof(TideClock),updateDelegate=()=>Visit(i)};
        }
        static PlayerLoopSystem Add(PlayerLoopSystem root,bool main=false){
            if(root.subSystemList==null||root.subSystemList.Length==0)return root;
            var result=new List<PlayerLoopSystem>(2*root.subSystemList.Length+1);
            foreach(var entry in root.subSystemList){
                string group=root.type==null?"Begin":root.type.Name;
                result.Add(Clock(group+"."+(entry.type==null?"Anonymous":entry.type.Name)));
                result.Add(Add(entry));
            }
            if(main)
                result.Add(Clock("BetweenPlayerLoops"));
            root.subSystemList=result.ToArray();
            return root;
        }
        static void Report(Delay d,string tag){
            Debug.Log(FormattableString.Invariant($"TIDE.CLOCK {tag} frame={d.frame} at={anchor+d.at/(double)frequency:F4} ms={d.length*1000.0/frequency:F3} stage={d.phase}"));
        }
        static void Finish(){
            Debug.Log($"TIDE.CLOCK phases={peaks.Length} events={count} loops={loops} last={labels[peaks.Length-1]}");
            for(int i=0;i<count;i++)Report(events[i],"gap");
            Array.Sort(peaks,(a,b)=>b.length.CompareTo(a.length));
            for(int i=0;i<Math.Min(12,peaks.Length);i++)Report(peaks[i],"max");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start(){
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-straitBenchmark")<0||Array.IndexOf(args,"-tideTrace")<0)return;
            var loop=Add(PlayerLoop.GetCurrentPlayerLoop(),true);
            peaks=new Delay[labels.Count];
            frequency=Stopwatch.Frequency;
            boot=stamp=Stopwatch.GetTimestamp();anchor=Time.realtimeSinceStartupAsDouble;
            Application.quitting+=Finish;
            PlayerLoop.SetPlayerLoop(loop);
        }
    }
}
#endif
