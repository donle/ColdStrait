using UnityEngine;
using UnityEditor;
using System;
using System.Text;

public static class FieldImports
{
    // A serialized instanced material is the build-time reference for the Frost pass.
    // With only a runtime-created Material, unused-variant stripping drops INSTANCING_ON.
    public static string Headland(){
        var shader=Resources.Load<Shader>("Ground/Headland");
        const string path="Assets/Resources/Ground/Outcrop.mat";
        var asset=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!asset){
            asset=new Material(shader){name="Outcrop"};
            AssetDatabase.CreateAsset(asset,path);
        }
        asset.shader=shader;
        asset.enableInstancing=true;
        asset.SetTexture("_Grain",Resources.Load<Material>("Forces/Fjord").GetTexture("_Patina"));
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
        return $"{asset.name}/{asset.shader.name} instancing={asset.enableInstancing}";
    }
    public static string Briefing(){
        AssetDatabase.Refresh();
        const string path="Assets/Resources/Front/Crossing.png";
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.npotScale=TextureImporterNPOTScale.None;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;
        imp.mipmapEnabled=true;imp.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return $"{texture.name} {texture.width}x{texture.height} mips={texture.mipmapCount}";
    }
    public static string Recon(){
        AssetDatabase.Refresh();
        var report=new StringBuilder();
        foreach(string name in new[]{"Basin","Glacier","Harbour","Delta"}){
            string path="Assets/Resources/Front/Recon"+name+".jpg";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.npotScale=TextureImporterNPOTScale.None;
            imp.textureCompression=TextureImporterCompression.CompressedHQ;
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.filterMode=FilterMode.Trilinear;
            imp.mipmapEnabled=true;
            imp.sRGBTexture=true;
            imp.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(texture.width!=1536||texture.height!=1056||texture.mipmapCount<7)throw new Exception(path);
            report.AppendLine($"{name} {texture.width}x{texture.height} {texture.format}");
        }
        return report.ToString();
    }
    public static string Prepare(){
        AssetDatabase.Refresh();
        var report=new StringBuilder();
        foreach(string name in new[]{"Strait","Boreal","Skua","WhiteGull"}){
            string path="Assets/Resources/Front/"+name+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.npotScale=TextureImporterNPOTScale.None;
            imp.textureCompression=name=="Strait"?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.alphaIsTransparency=name!="Strait";imp.mipmapEnabled=name!="Strait";imp.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            report.AppendLine($"{name} {texture.width}x{texture.height}");
        }
        return report.ToString()+Props();
    }
    public static string Props(){
        var report=new StringBuilder();
        for(int i=0;i<=6;i++){
            string name=i==0?"Cliff1":"Moss"+i;
            string path="Assets/Resources/Front/"+name+"Far.fbx";
            var imp=(ModelImporter)AssetImporter.GetAtPath(path);
            imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.importAnimation=false;
            imp.SaveAndReimport();
            foreach(var p in new[]{"Assets/Art/Coast/"+name+".prefab",path}){
                var m=AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<MeshFilter>().sharedMesh;
                report.AppendLine($"{m.name} bounds {m.bounds} parts {m.subMeshCount} verts {m.vertexCount} first {m.GetIndexCount(0)}");
            }
        }
        foreach(string name in new[]{"Boreal","Skua","WhiteGull","Freight","Vein","Pallet","Quay","Terminal"}){
            var view=Resources.Load<GameObject>("Forces/"+name);
            if(!view||view.GetComponent<LODGroup>().lodCount!=2)throw new InvalidOperationException(name);
        }
        var shader=Resources.Load<Shader>("Ground/Tide");
        foreach(var msg in ShaderUtil.GetShaderMessages(shader))report.AppendLine(msg.message);
        return report.ToString();
    }
}
