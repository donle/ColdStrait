using System;
using System.Collections.Generic;
using UnityEngine;
using Random=System.Random;

namespace Strait
{
    // Instanced little clumps of reed canary grass. Colour channels carry
    // self-shading, wind weight, and the straw-coloured tops of seed heads.
    static class MarshGrass
    {
        internal static Mesh Create(bool near){
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var pigments=new List<Color32>();
            var indices=new List<int>();
            var r=new Random(743);
            float Sample()=>(float)r.NextDouble();
            Vector3 Polar(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
            void Add(Vector3 p,Vector3 n,int shade,int tip,int seed){
                vertices.Add(p);normals.Add(n);
                pigments.Add(new Color32((byte)shade,(byte)tip,(byte)seed,255));
            }
            void Blade(Vector3 a,Vector3 d,Vector3 width,bool seed){
                int j=vertices.Count;
                Vector3 upright=(Vector3.up*1.8f+d.normalized).normalized;
                var tip=a+d;
                int straw=seed?245:15;
                Vector3 left=(upright-width.normalized*.54f).normalized,right=(upright+width.normalized*.54f).normalized;
                Add(a-width,left,50,0,0);Add(a+width,right,50,0,0);
                if(near){
                    var mid=a+d*.55f+Vector3.up*(d.y*(seed?.07f:.22f));
                    Add(mid-width*.56f,left,195,89,12);
                    Add(mid+width*.56f,right,195,89,12);
                    Add(tip,upright,255,255,straw);
                    indices.Add(j);indices.Add(j+1);indices.Add(j+2);
                    indices.Add(j+2);indices.Add(j+1);indices.Add(j+3);
                    indices.Add(j+2);indices.Add(j+3);indices.Add(j+4);
                    if(seed){
                        var foot=tip-d*.135f;
                        var blade=width*1.1f;
                        Add(foot-blade,left,208,224,238);Add(foot+blade,right,208,224,238);
                        Add(tip+d*.1f,upright,255,255,255);
                        indices.Add(j+5);indices.Add(j+6);indices.Add(j+7);
                    }
                }else{
                    Add(tip,upright,255,255,straw);
                    indices.Add(j);indices.Add(j+1);indices.Add(j+2);
                }
            }
            for(int i=0;i<13;i++){
                var root=Polar(i*2.4f)*Mathf.Sqrt(i/12f)*1.31f;
                float size=(i>7?.51f:.76f)+Sample()*.32f;
                for(int j=0;j<13;j++){
                    float angle=Sample()*Mathf.PI*2;
                    var radial=Polar(angle);
                    bool seed=j==0||j==3;
                    float height=(seed?.83f:.27f+Sample()*.36f)*size;
                    float lean=(seed?.12f:.12f+Sample()*.3f)*size;
                    var lateral=Polar(angle+1.57f)*((near?.029f:.067f)+Sample()*.023f)*size;
                    if(!near&&(j>4||i>8))continue;
                    var rootPos=root+radial*(lean*.36f);
                    Blade(rootPos,radial*lean+Vector3.up*height,lateral,seed);
                }
            }
            var mesh=new Mesh{name=near?"Sedge and seed heads":"Marsh grass"};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(pigments);
            mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            mesh.UploadMeshData(true);return mesh;
        }
    }
}
