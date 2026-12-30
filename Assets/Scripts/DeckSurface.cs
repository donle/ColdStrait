using UnityEngine;
using UnityEngine.UI;

namespace Strait
{
    // One material for all instruments. Local dimensions keep the bevel and grain
    // at the same pitch on a large housing, a production slot and a small key.
    public sealed class DeckSurface : Image
    {
        public enum Shape{Fade,Key,Housing,Dial}
        public Shape style=Shape.Key;
        public float cut=10,rim=1,slope=.34f;
        public Color edge=new(.27f,.35f,.38f,.96f);
        public bool mirror;

        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();var r=rectTransform.rect;
            if(r.width<=0||r.height<=0)return;
            var v=UIVertex.simpleVert;
            v.color=color;
            v.uv1=new Vector4(Mathf.Min(cut,Mathf.Min(r.width,r.height)*.47f),rim,slope,(float)style*(mirror?-1:1));
            v.uv2=QualitySettings.activeColorSpace==ColorSpace.Linear?(Vector4)edge.linear:(Vector4)edge;
            for(int i=0;i<4;i++){
                float u=i>1?1:0,t=i==1||i==2?1:0;
                v.position=new Vector2(r.xMin+r.width*u,r.yMin+r.height*t);
                v.uv0=new Vector4(u,t,r.width,r.height);vh.AddVert(v);
            }
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }
        public override bool IsRaycastLocationValid(Vector2 pixel,Camera view){
            if(style!=Shape.Dial)return true;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,pixel,view,out var p))return false;
            var r=rectTransform.rect;
            return (p-r.center).sqrMagnitude<=r.width*r.height*.25f;
        }
    }
}
