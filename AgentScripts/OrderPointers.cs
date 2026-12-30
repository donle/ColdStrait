using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Strait.Palette;

// Bake the command pointer set into readable RGBA32 cursor assets.
// No texture drawing or texture uploads are needed during play.
public static class OrderPointers
{
    public static string Run(){
        const string folder="Assets/Resources/Front/Orders/";
        Directory.CreateDirectory(folder);
        string[] names={"Pointer","Select","Move","Fire","March","Rally","Scan","Repair","Patrol","Blocked"};
        const int size=32,ss=5;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        foreach(string name in names){
            var data=new Color32[size*size];
            Color tint=name=="Fire"||name=="Blocked"?Hex("FF614B"):name=="Repair"||name=="Patrol"?Mint:
                name=="Rally"||name=="March"||name=="Pointer"?Gold:Aqua;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                Color sum=Color.clear;
                for(int v=0;v<ss;v++)for(int u=0;u<ss;u++){
                    float px=x+(u+.5f)/ss,py=y+(v+.5f)/ss;
                    Vector2 p=new Vector2(px,py);
                    Color colour=Color.clear;
                    bool Line(float ax,float ay,float bx,float by,float halfWidth){
                        var start=new Vector2(ax,ay);
                        var vec=new Vector2(bx,by)-start;
                        float t=Mathf.Clamp01(Vector2.Dot(p-start,vec)/vec.sqrMagnitude);
                        return (p-start-vec*t).sqrMagnitude<=halfWidth*halfWidth;
                    }
                    void Stroke(float x0,float y0,float x1,float y1,float r,Color c){
                        if(Line(x0,y0,x1,y1,r))colour=c;
                    }
                    if(name=="Pointer"||name=="Move"||name=="Select"||name=="Rally"){
                        // Split tail on the left, polished edge and recessed coloured insert.
                        for(int k=0;k<2;k++){
                            float e=k==0?1.4f:0;
                            if(px>2-e&&py>1.12f*px-.42f-e*1.54f&&py<=28-1.5f*px+2*e||
                               px>2-e&&py>1.12f*px-.42f-e*1.54f&&py<=11.7f+.36f*px+e)
                                colour=k==0?Dark:Color.white;
                        }
                        if(px>4&&py>1.12f*px+2&&py<25-1.52f*px)colour=tint;
                        Stroke(4.5f,9,4.5f,17,.73f,Panel);
                        if(name=="Rally"){
                            Stroke(21,17,21,29,2.2f,Dark);Stroke(21,17,21,29,.9f,Color.white);
                            if(px>21&&px<31&&Mathf.Abs(py-20)<(32-px)*.33f)colour=tint;
                        }
                        if(name=="Move"||name=="Select"){
                            for(int k=0;k<2;k++){
                                var c=k==0?Dark:tint;float width=k==0?2.53f:1.03f;
                                for(int j=0;j<2;j++){
                                    float a=17+5*j;
                                    if(name=="Move"){
                                        Stroke(16,a+5,22,a,width,c);Stroke(22,a,28,a+5,width,c);
                                    }else{
                                        Stroke(16+j*12,18,16+j*12,28,width,c);
                                        Stroke(16,18+j*10,20,18+j*10,width,c);Stroke(24,18+j*10,28,18+j*10,width,c);
                                    }
                                }
                            }
                        }
                    }else{
                        float dx=px-16,dy=py-16,d=Mathf.Sqrt(dx*dx+dy*dy);
                        float min=Mathf.Min(Mathf.Abs(dx),Mathf.Abs(dy));
                        if(name=="Blocked"){
                            if(Mathf.Abs(d-11)<3||Line(9,9,23,23,3))colour=Dark;
                            if(Mathf.Abs(d-11)<1.55f||Line(9,9,23,23,1.5f))colour=tint;
                        }else{
                            if(Mathf.Abs(d-10)<2.25f&&min>2||min<2.4f&&d>5&&d<15.7f)colour=Dark;
                            if(Mathf.Abs(d-10)<1.0f&&min>3.1f||min<1.15f&&d>6.3f&&d<14.95f)colour=tint;
                            if(d<3.5f)colour=Dark;if(d<1.85f)colour=Color.white;
                            if(name=="Repair"&&d<6&&min<2)colour=tint;
                            if(name=="March"){
                                Stroke(11,14,16,10,1.26f,tint);Stroke(16,10,21,14,1.26f,tint);
                            }
                            if(name=="Scan"&&Mathf.Abs(d-5.2f)<.88f)colour=Color.white;
                            if(name=="Patrol"){
                                Stroke(9,12,21,12,1.2f,tint);Stroke(17,9,21,12,1.2f,tint);
                                Stroke(23,20,11,20,1.2f,tint);Stroke(15,23,11,20,1.2f,tint);
                            }
                        }
                    }
                    sum+=colour;
                }
                if(sum.a>0)data[(size-y-1)*size+x]=new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a/(ss*ss));
            }
            tex.SetPixels32(data);tex.Apply(false);string path=folder+name+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Cursor;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;importer.isReadable=true;importer.mipmapEnabled=false;
            importer.SaveAndReimport();
        }
        UnityEngine.Object.DestroyImmediate(tex);
        return $"Baked {names.Length} hardware cursors";
    }
}
