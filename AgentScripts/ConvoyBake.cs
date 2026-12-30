using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Strait;
using Object=UnityEngine.Object;
using Foot=Strait.ConvoyKit.Infantry;

// Portable() in Edit mode rebuilds the checked-in column from Models/.
// Run() in Play mode is for the optional local animation rig.
public static class ConvoyBake
{
    static string Path;
    // Atlas slot in SourceArt/foundry.py to SourceArt/Drydock/enamel.json.
    static readonly byte[] Enamel={1,2,4,5,6,13,8,9,11,20,22,41,25,28,30,34,
                                   35,21,32,8,10,11,15,3,21,33,3,0,2,6,42,42};
    static ConvoyKit data;
    static System.Text.StringBuilder report;
    static T Use<T>(string assetName) where T:Object,new(){
        foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(Path))
            if(obj.name==assetName&&obj is T existing)return existing;
        var result=new T{name=assetName};
        AssetDatabase.AddObjectToAsset(result,data);
        return result;
    }
    static Mesh Combine(GameObject model,string category,int frame=-1){
        bool foot=frame>=0;
        var t=model.transform;
        var origin=foot||category=="Hull"?t:t.Find("Turret");
        var mesh=Use<Mesh>(model.name+" "+category);
        mesh.Clear();
        var verts=new List<Vector3>();var normals=new List<Vector3>();
        var paint=new List<Color32>();var indices=new List<int>();
        var parts=foot?model.GetComponentsInChildren<Renderer>():model.GetComponent<LODGroup>().GetLODs()[1].renderers;
        foreach(var part in parts){
            string piece=part.transform.parent.name;
            if(!foot&&(piece=="Turret"||piece=="Barrel"?piece:"Hull")!=category)continue;
            var xform=origin.worldToLocalMatrix*part.transform.localToWorldMatrix;
            var sub=part.GetComponent<MeshFilter>().sharedMesh;
            var points=sub.vertices;var normal=sub.normals;var chips=sub.colors32;
            if(foot){
                var uv=sub.uv;
                chips=new Color32[uv.Length];
                for(int i=0;i<uv.Length;i++){
                    int slot=Mathf.Clamp((int)(uv[i].x*8),0,7)+8*Mathf.Clamp((int)(uv[i].y*4),0,3);
                    chips[i]=new Color32(Enamel[slot],205,70,255);
                }
            }
            var tris=sub.triangles;
            var remap=new int[points.Length];
            // Weld tread and rim details smaller than a pixel in the overhead view.
            // Average positions before splitting the material and normal seams.
            float cell=foot?.075f:piece.StartsWith("Wheel")?.155f:piece=="Chain"?.109f:.056f;
            var clusters=new Dictionary<Vector3Int,int>();
            var centre=new List<Vector3>();var count=new List<int>();
            for(int i=0;i<points.Length;i++){
                var key=Vector3Int.RoundToInt(points[i]/cell);
                if(!clusters.TryGetValue(key,out int id)){
                    id=centre.Count;clusters[key]=id;centre.Add(Vector3.zero);count.Add(0);
                }
                centre[id]+=points[i];count[id]++;remap[i]=id;
            }
            var used=new Dictionary<(int,byte,Vector3Int),int>();
            var faces=new HashSet<(int,int,int)>();
            int Vertex(int i){
                var key=(remap[i],chips[i].r,Vector3Int.RoundToInt(4*normal[i]));
                if(used.TryGetValue(key,out int id))return id;
                used[key]=id=verts.Count;
                verts.Add(xform.MultiplyPoint3x4(centre[remap[i]]/count[remap[i]]));
                normals.Add(xform.MultiplyVector(normal[i]).normalized);
                paint.Add(chips[i]);
                return id;
            }
            for(int i=0;i<tris.Length;i+=3){
                int a=remap[tris[i]],b=remap[tris[i+1]],c=remap[tris[i+2]];
                if(a==b||b==c||a==c)continue;
                int lo=Math.Min(a,Math.Min(b,c)),hi=Math.Max(a,Math.Max(b,c));
                if(!faces.Add((lo,hi,a+b+c-lo-hi)))continue;
                indices.Add(Vertex(tris[i]));indices.Add(Vertex(tris[i+1]));indices.Add(Vertex(tris[i+2]));
            }
        }
        if(indices.Count<3||verts.Count>=65535)throw new Exception(mesh.name+" geometry invalid");
        mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetColors(paint);mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        return mesh;
    }
    static ConvoyKit.Vehicle Vehicle(string name){
        var model=Resources.Load<GameObject>("Forces/"+name);
        var pivot=model.transform.Find("Turret").localPosition;
        var ports=new List<Vector3>();
        foreach(Transform child in model.transform)if(child.name.StartsWith("Muzzle"))ports.Add(child.localPosition-pivot);
        var car=new ConvoyKit.Vehicle{body=Combine(model,"Hull"),head=Combine(model,"Turret"),gun=Combine(model,"Barrel"),
            pivot=pivot,ports=ports.ToArray()};
        report.AppendLine($"{name} {(car.body.triangles.Length+car.head.triangles.Length+car.gun.triangles.Length)/3} tris, {ports.Count} muzzles");
        return car;
    }
    static Foot Kit(Kind k){
        var actor=Object.Instantiate(Resources.Load<GameObject>("Forces/"+k));
        try{
            actor.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var rig=actor.GetComponent<RifleMotion>();
            var skin=Resources.Load<MarchingKit>("Front/"+k+"March").Attach(actor.transform,Resources.Load<Material>("Forces/Fjord"));
            var u=new Troop{kind=k};
            var foot=new Foot{poses=new Mesh[Foot.Frames],muzzle=new Vector3[Foot.Frames],stepLength=rig.run.length*k.Info().speed};
            void Save(int frame,float dt){
                rig.Step(u,dt,null);
                var mesh=foot.poses[frame]=Use<Mesh>(k+" "+frame);
                mesh.Clear();skin.BakeMesh(mesh,false);mesh.RecalculateBounds();
                if(mesh.vertexCount<300||mesh.colors32.Length!=mesh.vertexCount||mesh.bounds.size.y<.9f||
                    mesh.bounds.size.magnitude>5)throw new Exception(k+" frame "+frame+", "+mesh.bounds+" cg "+mesh.colors32.Length+" vertex "+mesh.vertexCount);
                foot.muzzle[frame]=actor.transform.InverseTransformPoint(rig.muzzle.position);
                EditorUtility.SetDirty(mesh);
            }
            Save(Foot.Stand,0);
            u.engaged=true;
            Save(Foot.Aim,.25f);
            u.cooldown=u.spec.cooldown;
            for(int j=Foot.Kick;j<Foot.Run;j++){
                Save(j,j==Foot.Kick?.025f:.087f);u.cooldown-=.087f;
            }
            u.engaged=false;u.motion=1;u.cooldown=0;
            for(int j=0;j<10;j++)rig.Step(u,.05f,null);
            for(int j=Foot.Run;j<Foot.Frames;j++)Save(j,rig.run.length/(Foot.Frames-Foot.Run));
            report.AppendLine($"{k} {foot.poses[0].triangles.Length/3} tris, cycle {foot.stepLength:F2}m, muzzle {foot.muzzle[1]}, run {foot.poses[8].bounds.size}");
            return foot;
        }finally{Object.DestroyImmediate(actor);}
    }
    static Foot Column(Kind kind){
        var model=Object.Instantiate(Resources.Load<GameObject>("Models/"+kind));
        try{
            model.name=kind.ToString();
            model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var rig=new FieldInfantry(model.transform,kind);
            var foot=new Foot{poses=new Mesh[Foot.Frames],muzzle=new Vector3[Foot.Frames],stepLength=FieldInfantry.Cycle};
            for(int frame=0;frame<Foot.Frames;frame++){
                bool run=frame>=Foot.Run;
                float phase=run?2*Mathf.PI*(frame-Foot.Run)/(Foot.Frames-Foot.Run):0;
                float age=!run&&frame>=Foot.Kick?(frame-Foot.Kick)*.09f:10;
                rig.Pose(phase,run?1:0,0,!run&&frame>=Foot.Aim,age);
                foot.muzzle[frame]=rig.Muzzle;
                var mesh=foot.poses[frame]=Combine(model,frame.ToString(),frame);
                if(mesh.bounds.size.y<1.45f||mesh.bounds.size.magnitude>3.6f||mesh.vertexCount<300)
                    throw new Exception($"{kind}, frame {frame}, invalid geometry {mesh.bounds}");
            }
            report.AppendLine($"{kind} {foot.poses[0].triangles.Length/3} tris, {foot.poses.Length} poses, muzzle {foot.muzzle[Foot.Aim]}");
            return foot;
        }finally{Object.DestroyImmediate(model);}
    }
    public static string Run(){
        if(!Application.isPlaying)throw new Exception("Run in Play mode");
        return Bake(false);
    }
    public static string Portable(){
        if(Application.isPlaying)throw new Exception("Run Portable in Edit mode");
        return Bake(true);
    }
    static string Bake(bool portable){
        Path=portable?"Assets/Resources/Front/FieldColumn.asset":"Assets/Resources/Front/Convoy.asset";
        report=new System.Text.StringBuilder();
        data=AssetDatabase.LoadAssetAtPath<ConvoyKit>(Path);
        if(!data){
            data=ScriptableObject.CreateInstance<ConvoyKit>();
            AssetDatabase.CreateAsset(data,Path);
        }
        data.lancer=Vehicle("Lancer");data.boreal=Vehicle("Boreal");
        data.kite=Vehicle("Kite");data.volley=Vehicle("Volley");
        data.rifle=portable?Column(Kind.Rifle):Kit(Kind.Rifle);
        data.grenadier=portable?Column(Kind.Grenadier):Kit(Kind.Grenadier);
        data.stamp=Use<Mesh>("Perimeter");
        data.stamp.Clear();
        data.stamp.vertices=new Vector3[]{new(-.5f,0,-.5f),new(-.5f,0,.5f),new(.5f,0,.5f),new(.5f,0,-.5f)};
        data.stamp.triangles=new[]{0,1,2,2,3,0};data.stamp.RecalculateBounds();
        if(!data.contact){
            data.contact=new Material(Resources.Load<Shader>("Ground/Company")){name="Company",enableInstancing=true};
            AssetDatabase.AddObjectToAsset(data.contact,data);
        }
        EditorUtility.SetDirty(data.stamp);EditorUtility.SetDirty(data.contact);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        return report.ToString();
    }
}
