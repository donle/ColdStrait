using UnityEngine;

namespace Strait
{
    // Short non-musical speaker clicks, servo chirps and shell transients, all generated locally.
    public sealed class FieldAudio
    {
        readonly AudioSource ui,bed;
        readonly AudioSource[] spatial=new AudioSource[12];
        readonly AudioClip[] sounds=new AudioClip[8];
        readonly AudioClip click;
        readonly System.Random noise=new(77);
        int next;
        float lastHit;
        public float effects=.59f,wind=.27f;
        public FieldAudio(GameObject root){
            ui=root.AddComponent<AudioSource>();bed=root.AddComponent<AudioSource>();
            for(int i=0;i<spatial.Length;i++){
                var t=new GameObject("Field radio "+i);t.transform.SetParent(root.transform);
                var source=t.AddComponent<AudioSource>();spatial[i]=source;
                source.spatialBlend=1;source.dopplerLevel=0;source.minDistance=60;source.maxDistance=101;
                source.rolloffMode=AudioRolloffMode.Linear;
            }
            click=Burst(.049f,1550,921,.27f,.25f);
            sounds[(int)ActionFx.Shot]=Burst(.345f,189,39,.73f,.91f);
            sounds[(int)ActionFx.Impact]=Burst(.212f,100,27,.89f,.51f);
            sounds[(int)ActionFx.Destroy]=Burst(1.06f,128,26,.82f,1);
            sounds[(int)ActionFx.Build]=Burst(.28f,304,851,.12f,.24f);
            sounds[(int)ActionFx.Income]=Burst(.14f,912,1460,.055f,.16f);
            sounds[(int)ActionFx.Capture]=Burst(.476f,245,867,.1f,.278f);
            sounds[(int)ActionFx.Move]=Burst(.086f,790,516,.17f,.217f);
            sounds[(int)ActionFx.Alert]=Burst(.701f,417,172,.082f,.36f);
            bed.clip=Burst(8,0,0,1,.56f);bed.loop=true;SetGain(false);bed.Play();
        }
        AudioClip Burst(float length,float a,float b,float rough,float volume){
            int n=(int)(length*22050);var pcm=new float[n];float phase=0,smooth=0;
            for(int i=0;i<n;i++){
                float f=(float)i/n;float white=(float)noise.NextDouble()*2-1;
                smooth=Mathf.Lerp(smooth,white,length>1.1f?.016f:.23f);
                float envelope=Mathf.Clamp01(Mathf.Min(i,n-i)/110f);
                if(length>1.1f)envelope*=.63f+.24f*Mathf.Sin(f*21)+.11f*Mathf.Sin(f*58);
                else envelope*=Mathf.Exp(-f*4.2f);
                phase+=Mathf.Lerp(a,b,1-Mathf.Exp(-f*6))*Mathf.PI*2/22050;
                pcm[i]=(float)System.Math.Tanh(((1-rough)*Mathf.Sin(phase)+rough*(smooth*1.94f+white*.36f*Mathf.Exp(-f*22)))*volume)*envelope;
            }
            var c=AudioClip.Create("Field signal",n,1,22050,false);c.SetData(pcm,0);return c;
        }
        public void SetGain(bool duck){
            float g=duck?.5f:1;
            ui.volume=effects*g;bed.volume=wind*g;
            foreach(var a in spatial)a.volume=effects*g;
        }
        public void Click()=>ui.PlayOneShot(click);
        public void Play(ActionFx what,Vector2 pos){
            if(what==ActionFx.Shot||what==ActionFx.Destroy||what==ActionFx.Impact){
                if(what==ActionFx.Impact && Time.unscaledTime-lastHit<.09f)return;
                lastHit=Time.unscaledTime;
                var a=spatial[next++%spatial.Length];a.transform.position=pos.Ground(1);
                a.pitch=Random.Range(.84f,1.12f);a.clip=sounds[(int)what];a.Play();
            } else ui.PlayOneShot(sounds[(int)what]);
        }
        public void Dispose(){
            foreach(var a in sounds)Object.Destroy(a);Object.Destroy(bed.clip);Object.Destroy(click);
        }
    }
}
