using System.IO;
using UnityEditor;
using UnityEngine;
using Strait;

// Bake terrain fields in linear space. One sample contains signed shore,
// road shoulder and wetland distances plus the biome variation. Re-run when
// editing DeltaTerrain or the field's ridge coordinates.
public static class EstuarySurface
{
    const int W=2048,H=1536;
    const string path="Assets/Resources/Ground/DeltaSurvey.png";
    static byte Encode(float v)=> (byte)Mathf.Clamp(Mathf.RoundToInt(v*255),0,255);
    public static string Lots(){
        int count=0;
        foreach(bool capture in new[]{false,true}){
            string file="Assets/Resources/Ground/"+(capture?"DeltaTowers":"DeltaLots")+".bytes";
            var s=new Skirmish(new BattlePlan(capture?Operation.Control:Operation.Assault,Sector.Delta,Challenge.Regular,true));
            var buffer=s.SurveyLots();
            File.WriteAllBytes(file,buffer);
            count+=buffer.Length;
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        }
        return $"Baked two grid overlays, {count} bytes.";
    }
    public static string Relief(){
        // Channels are independent so the filtered borders on the tactical
        // display never create a third terrain type between two neighbours.
        const int w=896,h=616;
        const string file="Assets/Resources/Front/DeltaRelief.png";
        var grid=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true)).grid;
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            var p=new Vector2((x+.5f)/4-112,(y+.5f)/4-77);
            bool cliff=grid.BlockedByRock(p,1.05f);
            var kind=cliff?Surface.Rock:DeltaTerrain.At(p);
            pixels[x+w*y]=new Color32(Encode(DeltaTerrain.Height(p)/3),
                (byte)(kind==Surface.Marsh?255:0),
                (byte)(kind==Surface.Ford?255:0),
                (byte)(cliff?255:0));
        }
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
        t.SetPixels32(pixels);t.Apply();
        File.WriteAllBytes(file,t.EncodeToPNG());Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        var data=(TextureImporter)AssetImporter.GetAtPath(file);
        data.textureType=TextureImporterType.Default;
        data.sRGBTexture=data.mipmapEnabled=data.alphaIsTransparency=false;
        data.textureCompression=TextureImporterCompression.Uncompressed;
        data.wrapMode=TextureWrapMode.Clamp;data.filterMode=FilterMode.Bilinear;
        data.npotScale=TextureImporterNPOTScale.None;
        data.SaveAndReimport();
        return "Terrain layer "+w+" x "+h;
    }
    public static string Run(){
        Relief();
        Lots();
        var raw=new Color32[W*H];
        var map=FieldLayout.Delta;
        for(int j=0;j<H;j++)for(int i=0;i<W;i++){
            Vector2 p=new((i+.5f)/8-128,(j+.5f)/8-96);
            float bank=DeltaTerrain.Coast(p);
            float road=DeltaTerrain.Road(p);
            float marsh=DeltaTerrain.Wetland(p);
            float grass=.36f*Mathf.PerlinNoise(7+p.x*.042f,2+p.y*.045f)+
                .34f*Mathf.PerlinNoise(27+p.x*.145f,11+p.y*.13f)+
                .17f*Mathf.PerlinNoise(48+p.x*.43f,26+p.y*.45f)+
                .13f*Mathf.PerlinNoise(150+p.x*1.13f,122+p.y*1.36f);
            raw[j*W+i]=new Color32(Encode(.5f+bank/21),Encode(.5f+road/12),Encode(.5f+marsh/15),Encode(grass));
        }
        foreach(var rock in map.rocks){
            int x=(int)((128+rock.x)*8),z=(int)((96+rock.y)*8),r=(int)((rock.z+5)*8);
            for(int j=z-r;j<z+r;j++)for(int i=x-r;i<x+r;i++){
                float dist=Mathf.Sqrt((i-x)*(i-x)+(j-z)*(j-z))/8-rock.z;
                int index=j*W+i;
                var p=raw[index];
                p.a=Encode((p.a/255f)*(1-.46f*(1-Mathf.SmoothStep(0,1,(dist+1)*.22f))));
                raw[index]=p;
            }
        }
        var t=new Texture2D(W,H,TextureFormat.RGBA32,false,true);
        t.SetPixels32(raw);t.Apply();
        File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;importer.npotScale=TextureImporterNPOTScale.None;
        importer.alphaIsTransparency=false;importer.mipmapEnabled=true;importer.anisoLevel=1;
        importer.SaveAndReimport();
        return $"Baked {W} x {H}, {new FileInfo(path).Length} bytes";
    }
}
