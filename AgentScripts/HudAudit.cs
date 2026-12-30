using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Strait;
using Object=UnityEngine.Object;

// Run in Play mode. Areas are conservative outer housing rectangles, clipped to
// the screen. Excludes transient messages, command wheel, map and world marks.
public static class HudAudit
{
#if UNITY_EDITOR
    public static async System.Threading.Tasks.Task<string> Delta(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        if(c.Battle.phase!=Phase.Briefing)throw new Exception("Menu required");
        FieldRecord.BeginTrial();
        var result="";
        try{
            foreach(int n in new[]{4,8}){
                c.Begin(new BattlePlan(n==4?Operation.Assault:Operation.Control,Sector.Delta,Challenge.Regular,false,n-1));
                for(int j=0;j<18;j++)await Awaitable.NextFrameAsync();
                result+=Run()+"\n";
                c.SelectAll();
                for(int j=0;j<15;j++)await Awaitable.NextFrameAsync();
                result+=Run()+"\n";
                c.Title();
            }
        }finally{c.Title();FieldRecord.EndTrial();}
        return result;
    }
#endif
    public static string Run(){
        var c=Object.FindAnyObjectByType<BattleCommand>();
        if(!c || c.Battle.phase!=Phase.Running || c.Ui.MapOpen || c.Ui.Guide)
            throw new Exception("Start a match with the HUD visible first.");
        Canvas.ForceUpdateCanvases();
        var systems=Object.FindObjectsByType<EventSystem>();
        if(systems.Length!=1||!systems[0].TryGetComponent<InputSystemUIInputModule>(out var module)||!module.isActiveAndEnabled)
            throw new Exception("Expected one EventSystem with the Input System UI module.");
        var root=GameObject.Find("Command deck/Safe area/Tactical");
        if(!root)throw new Exception("Missing tactical UI");
        if(!root.GetComponentInParent<GraphicRaycaster>().enabled)throw new Exception("Missing raycaster");
        var c4=new Vector3[4];
        ((RectTransform)root.transform).GetWorldCorners(c4);
        var safe=Rect.MinMaxRect(c4[0].x,c4[0].y,c4[2].x,c4[2].y);
        var controls=root.transform.Find("Instruments");
        var parts=new List<Rect>();
        var faults=new List<string>();
        string[] names={"Orders","Operations clock","Operations clock/Stations","Operations clock/White Gull","Assigned groups","Field tutor","Resources","Resources/Ore network","Resources/Field command","Resources/Offshore network","Intelligence","Command powers","Command group","Construction and deployment","Construction and deployment/Production queue","Construction and deployment/Requisitions"};
        foreach(var name in names){
            var rect=controls.Find(name) as RectTransform;
            if(!rect&&name=="Resources/Field command")rect=controls.Find("Resources/Ore network/Field command") as RectTransform;
            if(!rect)throw new Exception("Missing "+name);
            if(!rect.gameObject.activeInHierarchy)continue;
            var corners=new Vector3[4];rect.GetWorldCorners(corners);
            var bounds=Rect.MinMaxRect(corners[0].x,Mathf.Max(0,corners[0].y),corners[2].x,Mathf.Min(safe.yMax,corners[2].y));
            if(bounds.width<2||bounds.height<2||bounds.xMin<safe.xMin-1||bounds.xMax>safe.xMax+1||bounds.yMin<safe.yMin-1||bounds.yMax>safe.yMax+1)faults.Add(name+" clipped");
            foreach(var r in parts){
                float width=Mathf.Min(bounds.xMax,r.xMax)-Mathf.Max(bounds.xMin,r.xMin);
                float height=Mathf.Min(bounds.yMax,r.yMax)-Mathf.Max(bounds.yMin,r.yMin);
                if(width>4&&height>4)faults.Add(name+" overlaps another instrument");
            }
            parts.Add(bounds);
        }
        var xs=parts.SelectMany(p=>new float[]{p.xMin,p.xMax}).Distinct().OrderBy(v=>v).ToArray();
        float area=0;
        for(int i=1;i<xs.Length;i++){
            float a=xs[i-1],b=xs[i],top=0;
            foreach(var p in parts.Where(p=>p.xMax>a&&p.xMin<b).OrderBy(p=>p.yMin)){
                area+=(b-a)*Mathf.Max(0,p.yMax-Mathf.Max(p.yMin,top));top=Mathf.Max(top,p.yMax);
            }
        }
        int count=0,visible=0;
        var occluded=new List<string>();
        foreach(var unit in c.Battle.units)if(unit.side==c.Battle.player&&!unit.building&&unit.alive){
            count++;var p=c.ProjectUnit(unit,1);
            if(safe.Contains(p)&&!parts.Any(b=>b.Contains(p)))visible++;
            else if(occluded.Count<5)occluded.Add($"{unit.kind} {unit.pos:F1} @ {p:F1}");
        }
        if(count-visible is >0 and <=5)Debug.Log("HUD obscured: "+string.Join(", ",occluded));
        foreach(var t in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>()){
            if(string.IsNullOrWhiteSpace(t.text)||t.rectTransform.rect.width<=0)continue;
            if(!t.enableAutoSizing&&t.preferredWidth>t.rectTransform.rect.width+4&&t.textWrappingMode==TMPro.TextWrappingModes.NoWrap)
               faults.Add(t.text+" wider than box "+t.preferredWidth+"/"+t.rectTransform.rect.width);
        }
        return $"{safe.width:F0}x{safe.height:F0} ({c.Ui.ScaleName}), {c.Plan.mode}, selected={c.Selected}, zoom={c.Zoom:F1}, HUD={100*area/(safe.width*safe.height):F2}%, friendly mobiles in clear view={visible}/{count}, widgets={parts.Count}, events={systems.Length}, InputSystem={module.isActiveAndEnabled}, issues=[{string.Join(", ",faults)}]";
    }
}
