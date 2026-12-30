using System.Collections.Generic;
using UnityEngine;
using static Strait.Palette;

namespace Strait
{
    // A visible projectile has one mesh and no collider. Damage and time of impact
    // are still determined solely by the simulation.
    sealed class FlightView
    {
        readonly Transform parent;
        readonly FieldFx effects;
        readonly Material tracer,ally,foe;
        readonly Mesh spark,rocket;
        readonly MaterialPropertyBlock tint=new();
        readonly List<MeshRenderer> pool=new();
        int used;
        public int player;
        public FieldLayout layout;

        float displayTime;
        Kind displayKind;
        Vector3 displayStart,displayAxis,displaySmoke;

        public FlightView(Transform parent, FieldFx effects, Material tracer, Material ally, Material foe) {
            this.parent=parent;this.effects=effects;
            this.tracer=tracer;this.ally=ally;this.foe=foe;
            var shapes=Resources.Load<GameObject>("Forces/Flight").transform;
            spark=shapes.Find("Spark").GetComponent<MeshFilter>().sharedMesh;
            rocket=shapes.Find("Comet").GetComponent<MeshFilter>().sharedMesh;
        }
        public void Clear(){
            used=0;displayTime=0;
            EndFrame();
        }
        bool prepared;
        // Metal creates a pipeline for the actual mesh layout, material and
        // camera target together. Draw one of each projectile beneath the
        // terrain on entry and reuse both pooled renderers from then on.
        public void Prepare(Camera lens){
            if(prepared)return;
            var ray=lens.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(ray.direction.y>=-.01f)return;
            var below=ray.GetPoint((-6-ray.origin.y)/ray.direction.y);
            var last=below;
            Place(Kind.Rifle,player,below,Vector3.right,0,ref last);
            Place(Kind.Volley,player,below,Vector3.right,0,ref last);
            effects.Prepare(below);
            prepared=true;
        }
        public void BeginFrame(){used=0;}
        public void EndFrame(){
            for(int i=used;i<pool.Count;i++)
                if(pool[i].gameObject.activeSelf)pool[i].gameObject.SetActive(false);
        }
        public void Demonstrate(Kind k,Vector3 at,Vector3 axis){
            if(k!=Kind.Grenadier && k!=Kind.Volley)return;
            displayKind=k;
            displayTime=.31f;
            displayAxis=k==Kind.Volley?(axis+Vector3.up*.419f).normalized:axis;
            displayStart=displaySmoke=at;
        }
        public void Preview(float dt){
            if(displayTime<=0)return;
            displayTime-=dt;
            float speed=displayKind==Kind.Volley?15:8;
            var point=displayStart+displayAxis*((.31f-displayTime)*speed+(displayKind==Kind.Volley?.63f:.278f));
            Place(displayKind,player,point,displayAxis,dt,ref displaySmoke);
        }
        public void Draw(Shot shot,Vector3 origin,float dt){
            var end=layout.OnSurface(shot.victim.kind,shot.end,shot.victim.kind.Infantry()?1.16f:1.04f);
            var kind=shot.source.kind;
            if(kind==Kind.Torpedo){
                end.y=FieldLayout.Waterline+.132f;
                origin.y=Mathf.Lerp(origin.y,end.y,Mathf.Clamp01(shot.t*6));
            }
            float arc=kind switch{Kind.Monitor=>3.27f,Kind.Torpedo=>0,Kind.Cutter=>.1f,Kind.Volley=>4.9f, Kind.Kite=>.085f, Kind.Rifle=>0, _=>.26f};
            var point=Vector3.Lerp(origin,end,shot.t)+Vector3.up*(4*arc*shot.t*(1-shot.t));
            var axis=end-origin+Vector3.up*(4*arc*(1-2*shot.t));
            Place(kind,shot.source.side,point,axis.normalized,dt,ref shot.exhaust);
        }
        void Place(Kind kind,int side,Vector3 at,Vector3 axis,float dt,ref Vector3 lastSmoke){
            if(axis.sqrMagnitude<.5f)return;
            if(used==pool.Count){
                var node=new GameObject("Flight",typeof(MeshFilter),typeof(MeshRenderer));
                node.transform.SetParent(parent,false);
                var r=node.GetComponent<MeshRenderer>();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                pool.Add(r);
            }
            var surface=pool[used++];
            var body=surface.transform;
            surface.gameObject.SetActive(true);
            body.SetPositionAndRotation(at,Quaternion.LookRotation(axis));
            bool guided=kind==Kind.Grenadier||kind==Kind.Volley||kind==Kind.Torpedo;
            var filter=body.GetComponent<MeshFilter>();
            var shape=guided?rocket:spark;
            if(filter.sharedMesh!=shape)filter.sharedMesh=shape;
            if(guided){
                float size=kind==Kind.Grenadier?.44f:kind==Kind.Torpedo?.79f:1;
                surface.sharedMaterial=side==player?ally:foe;
                surface.SetPropertyBlock(null);
                body.localScale=Vector3.one*size;
                if(dt>0){
                    var tip=at-axis*(.748f*size);
                    if(kind==Kind.Torpedo)effects.Spray(tip,1);
                    else effects.Exhaust(lastSmoke,tip,size);
                    lastSmoke=tip;
                }
            }else{
                surface.sharedMaterial=tracer;
                body.localScale=kind switch{
                    Kind.Rifle=>new Vector3(.018f,.018f,.24f),
                    Kind.Kite or Kind.Cutter=>new Vector3(.036f,.036f,.473f),
                    Kind.Monitor=>new Vector3(.145f,.145f,.91f),
                    _=>new Vector3(.093f,.093f,.704f)};
                tint.SetColor("_BaseColor",side==player?Gold*2:Fire*2);
                surface.SetPropertyBlock(tint);
            }
        }
    }
}
