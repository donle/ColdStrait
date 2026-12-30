using UnityEngine;
using UnityEngine.UI;

namespace Strait
{
    public sealed class SnowVeil : ScopeGraphic
    {
        float time;
        public void Advance(float elapsed){
            if(Mathf.Abs(time-elapsed)<.014f)return;
            time=elapsed;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            pen=vh;vh.Clear();Rect r=rectTransform.rect;
            if(r.width<1||r.height<1)return;
            float w=r.width+40,h=r.height+40;
            for(int i=1;i<157;i++){
                float layer=.24f+Mathf.Repeat(i*.73253f,1f);
                float drift=time*(18+30*layer);
                float x=r.xMin-20+Mathf.Repeat(i*973.53f+drift+15*Mathf.Sin(i+time*.85f),w);
                float y=r.yMin-20+Mathf.Repeat(i*71.83f-drift*(.48f+.27f*layer),h);
                var p=new Vector2(x,y);
                var amt=Mathf.Clamp01((x-r.xMin)/w*2.4f)*(.15f+.2f*Mathf.Sin(i-time*1.3f)+.13f*layer);
                Stroke(p,p+new Vector2(3,-2)*layer*layer,.62f+layer*.65f,new Color(.86f,.96f,1,amt));
            }
            pen=null;
        }
    }
}
