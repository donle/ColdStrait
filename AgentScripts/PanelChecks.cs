using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Strait;
using Object=UnityEngine.Object;

// Run a fresh pass after changing screen aspect, before capturing the current menu.
public static class PanelChecks
{
    public static string Run(){
        Canvas.ForceUpdateCanvases();
        var systems=Object.FindObjectsByType<EventSystem>();
        if(systems.Length!=1||!systems[0].TryGetComponent<InputSystemUIInputModule>(out var module)||!module.isActiveAndEnabled)
            throw new InvalidOperationException("Expected one live UI module.");
        var safe=(RectTransform)GameObject.Find("Command deck/Safe area").transform;
        if(!safe.GetComponentInParent<GraphicRaycaster>().enabled)throw new InvalidOperationException("Missing raycaster");
        var corners=new Vector3[4];
        Rect BoundsOf(RectTransform element){
            element.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(v=>v.x),corners.Min(v=>v.y),corners.Max(v=>v.x),corners.Max(v=>v.y));
        }
        var area=BoundsOf(safe);
        var c=Object.FindAnyObjectByType<BattleCommand>();
        var all=safe.GetComponentsInChildren<RectTransform>();
        var issues=new List<string>();
        var frames=new List<string>();
        int click=0,labels=0;
        string[] key={"Restoring","Headquarters","Survey table","Deployment orders","Call sign","Plan","Room","Specifications","Intelligence","Instruments","Debrief","Results","Pause menu","Figures","Confirm","Field manual","Command reference","System settings","Overview","Sector controls","Requisitions"};
        foreach(var t in all){
            bool named=key.Contains(t.name);
            if(named)frames.Add(t.name);
            bool takesInput=t.TryGetComponent<Graphic>(out var g)&&g.raycastTarget&&g.enabled;
            if(takesInput)click++;
            bool hasText=t.TryGetComponent<TMPro.TextMeshProUGUI>(out var label)&&!string.IsNullOrEmpty(label.text);
            if(hasText)labels++;
            if(!(takesInput||hasText||named))continue;
            var box=BoundsOf(t);
            if(box.width<1||box.height<1)issues.Add(t.name+" empty");
            if(hasText){
                if(!label.enableAutoSizing&&label.textWrappingMode==TMPro.TextWrappingModes.NoWrap&&label.preferredWidth>t.rect.width+4)
                    issues.Add(label.text+" width "+label.preferredWidth.ToString("F0")+"/"+t.rect.width);
                if(label.preferredHeight>t.rect.height+9)issues.Add(t.name+" height "+label.preferredHeight.ToString("F0")+"/"+t.rect.height);
            }
            if(!takesInput&&!named)continue;
            if(!area.Contains(box.center)&&box.width>2&&box.height>2)issues.Add(t.name+" off screen");
            if(box.width>area.width+3||box.height>area.height+3)issues.Add(t.name+" oversized");
        }
        if(frames.Count==0||click==0||labels==0)throw new InvalidOperationException("Missing panel");
        return $"{area.width:F0}x{area.height:F0} {c.Battle.phase} [{string.Join("/",frames)}] module={module.isActiveAndEnabled} hit={click} text={labels} issues=[{string.Join(", ",issues)}]";
    }
}
