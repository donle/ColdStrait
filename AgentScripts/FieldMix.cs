using UnityEditor;
using UnityEngine;
using System.Text;

public static class FieldMix
{
    public static string Prepare(){
        AssetDatabase.Refresh();
        var log=new StringBuilder();
        foreach(var key in new[]{"Icewatch","Windward","Contact","Cannon","Impact","Hulk","Burst","Deck","Latch","Confirm","Tracks"}){
            var path="Assets/Resources/Audio/"+key+".wav";
            var imp=(AudioImporter)AssetImporter.GetAtPath(path);
            var cfg=imp.defaultSampleSettings;
            bool stream=key=="Icewatch"||key=="Windward";
            cfg.loadType=stream?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
            cfg.compressionFormat=stream?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
            cfg.quality=.72f;
            cfg.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            imp.defaultSampleSettings=cfg;imp.SaveAndReimport();
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            log.AppendLine($"{key} {clip.length:0.000} s, {clip.frequency} Hz, {clip.channels} channels, {clip.loadType}");
        }
        return log.ToString();
    }
}
