using UnityEngine;
using UnityEditor;
using System.IO;

public static class EstuaryGrain
{
    // A seamless mask for broad erosion, fine stones, fractured concrete and lichen.
    const int N=1024;
    static float Random(int x,int y){
        unchecked{
            uint k=(uint)(x*19349663+y*73856093+370199);
            k=(k^(k>>16))*0x45d9f3bu;
            k=(k^(k>>16))*0x45d9f3bu;
            return (k^(k>>16))*(1f/4294967296f);
        }
    }
    static float Tile(float u,float v,int n){
        float x=u*n,y=v*n;
        int ix=(int)x,iy=(int)y;
        float sx=Mathf.SmoothStep(0,1,x-ix),sy=Mathf.SmoothStep(0,1,y-iy);
        return Mathf.Lerp(Mathf.Lerp(Random(ix,iy),Random((ix+1)%n,iy),sx),
            Mathf.Lerp(Random(ix,(iy+1)%n),Random((ix+1)%n,(iy+1)%n),sx),sy);
    }
    static Vector2 Cells(float x,float y,int n){
        x*=n;y*=n;
        int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
        float a=20,b=20;
        for(int i=ix-1;i<=ix+1;i++)for(int j=iy-1;j<=iy+1;j++){
            int u=(i+n)%n,v=(j+n)%n;
            float dx=i+.05f+.9f*Random(u,v)-x;
            float dy=j+.05f+.9f*Random(u+111,v)-y;
            float d=dx*dx+dy*dy;
            if(d<a){b=a;a=d;}else if(d<b)b=d;
        }
        return new Vector2(Mathf.Sqrt(a),Mathf.Sqrt(b)-Mathf.Sqrt(a));
    }
    public static string Run(){
        var raw=new Color32[N*N];
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            float x=(float)i/N,y=(float)j/N;
            float cloud=Tile(x,y,7)*.43f+Tile(x,y,15)*.26f+Tile(x,y,32)*.155f+Tile(x,y,69)*.093f+
                Tile(x,y,133)*.042f+Tile(x,y,237)*.02f;
            float gravel=Tile(x,y,96)*.34f+Tile(x,y,221)*.28f+Tile(x,y,440)*.22f+Random(i,j)*.16f;
            var rock=Cells(x+.001f*gravel,y+.007f*gravel,118);
            var fracture=Cells(x+.029f*cloud+.004f*gravel,y+.021f*cloud-.004f*gravel,11);
            float crack=(1-Mathf.SmoothStep(0,1,fracture.y/.026f))*Mathf.SmoothStep(0,1,(gravel-.33f)*4);
            float grit=Mathf.SmoothStep(0,1,.4f+rock.y*3.5f-rock.x*1.14f+gravel*.29f);
            raw[j*N+i]=new Color(.5f+(cloud-.5f)*1.26f,.5f+(gravel-.5f)*1.73f,crack,grit);
        }
        string path="Assets/Resources/Ground/Alluvium.png";
        var texture=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
        texture.SetPixels32(raw);texture.Apply();
        File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;
        importer.alphaIsTransparency=false;importer.mipmapEnabled=true;importer.anisoLevel=2;
        importer.SaveAndReimport();
        return "Alluvium / 1024² / linear / 4 masks";
    }
}
