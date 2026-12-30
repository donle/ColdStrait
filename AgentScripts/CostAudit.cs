using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Strait;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

public static class CostAudit
{
    public static string Run(){
        var result=new StringBuilder();
        var camera=Camera.main;
        var planes=GeometryUtility.CalculateFrustumPlanes(camera);
        var renderers=Object.FindObjectsByType<Renderer>().Where(r=>r.enabled&&r.sharedMaterial&&GeometryUtility.TestPlanesAABB(planes,r.bounds)).ToArray();
        result.AppendLine("Tris "+UnityStats.triangles+"  Draws "+UnityStats.drawCalls+"  SetPass "+UnityStats.setPassCalls);
        foreach(var group in renderers.GroupBy(r=>r.sharedMaterial.name+" / "+r.sharedMaterial.shader.name).OrderByDescending(g=>g.Count()).Take(22)){
            long total=0;int cast=0;
            var names=new List<string>();
            foreach(var r in group){
                if(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off)cast++;
                var mesh=r is SkinnedMeshRenderer str?str.sharedMesh:r.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
                if(!mesh)continue;
                for(int j=0;j<mesh.subMeshCount;j++)total+=mesh.GetIndexCount(j)/3;
                if(!names.Contains(r.gameObject.name)&&names.Count<3)names.Add(r.gameObject.name+"("+mesh.vertexCount+"v,"+mesh.subMeshCount+"s)");
            }
            var mat=group.First().sharedMaterial;
            result.AppendLine(group.Key+" x"+group.Count()+" cast "+cast+" inst "+mat.enableInstancing+" tris "+total+" "+string.Join(" ",names));
        }
        return result.ToString();
    }
}
