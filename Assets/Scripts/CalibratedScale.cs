using UnityEngine;
using UnityEngine.UI;
using static Strait.Palette;

namespace Strait
{
    // A full segmented instrument readout uses one mesh even when the weapon changes.
    public sealed class CalibratedScale : ScopeGraphic
    {
        float reading;
        public void Set(float ratio, Color tone){
            reading=Mathf.Clamp01(ratio);
            color=tone;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper helper){
            pen=helper;pen.Clear();
            const int steps=30;
            var r=rectTransform.rect;
            float pitch=r.width/steps,segment=pitch-2.8f;
            for(int i=0;i<steps;i++){
                float x=r.xMin+i*pitch;
                var p=new Vector2(x,r.yMin+5);
                Band(p,segment,r.height-5,Rib);
                float f=Mathf.Clamp01(steps*reading-i);
                if(f>0)Band(p,Mathf.Max(1.45f,f*segment),r.height-5,color);
                if(i%5==0)Band(new Vector2(x,r.yMin),1.7f,3,Silver.Opacity(.58f));
            }
        }
    }
}
