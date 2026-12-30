using UnityEngine;

namespace Strait
{
    // Pool battle transients. Keep radio, UI and the perspective-dependent engine loop separate.
    public sealed class FieldAudio
    {
        readonly AudioSource ui,bed,menu,sortie,radio,engine,screw,surf;
        readonly AudioClip tube,breakwater;
        float throttle,marinePan,seaWind;
        readonly AudioClip press,latch,confirm;
        float lastKey=-1,engineClock,horsepower,enginePan,lastConfirmed=-1;
        readonly AudioClip cannon,barrage,impact,hulk,contact;
        readonly AudioSource[] spatial=new AudioSource[12];
        readonly AudioClip[] sounds=new AudioClip[8];
        readonly AudioClip click;
        readonly System.Random noise=new(77);
        int next;
        float lastShot,lastImpact,lastExplosion,warningHold;
        bool ducked;
        public float effects=.59f,wind=.22f,music=.52f;
        public FieldAudio(GameObject root){
            effects=PlayerPrefs.GetFloat("strait.effects",effects);wind=PlayerPrefs.GetFloat("strait.wind",wind);
            music=PlayerPrefs.GetFloat("strait.music",music);
            ui=root.AddComponent<AudioSource>();bed=root.AddComponent<AudioSource>();
            menu=root.AddComponent<AudioSource>();radio=root.AddComponent<AudioSource>();radio.priority=12;
            radio.playOnAwake=menu.playOnAwake=false;
            press=Resources.Load<AudioClip>("Audio/Deck");
            latch=Resources.Load<AudioClip>("Audio/Latch");
            confirm=Resources.Load<AudioClip>("Audio/Confirm");
            AudioSource Loop(string name,int priority){
                var source=root.AddComponent<AudioSource>();
                source.loop=true;source.playOnAwake=false;source.volume=0;source.priority=priority;
                source.clip=Resources.Load<AudioClip>("Audio/"+name);
                return source;
            }
            screw=Loop("Screw",67);surf=Loop("Surf",91);
            tube=Resources.Load<AudioClip>("Audio/Tube");
            breakwater=Resources.Load<AudioClip>("Audio/Breakwater");
            engine=root.AddComponent<AudioSource>();
            engine.clip=Resources.Load<AudioClip>("Audio/Tracks");
            engine.loop=true;engine.playOnAwake=false;engine.volume=0;engine.priority=65;
            cannon=Resources.Load<AudioClip>("Audio/Cannon");
            barrage=Resources.Load<AudioClip>("Audio/Burst");
            hulk=Resources.Load<AudioClip>("Audio/Hulk");impact=Resources.Load<AudioClip>("Audio/Impact");
            contact=Resources.Load<AudioClip>("Audio/Contact");
            menu.clip=Resources.Load<AudioClip>("Audio/Icewatch");
            menu.loop=true;menu.volume=0;menu.priority=34;
            if(menu.clip)menu.Play();
            sortie=root.AddComponent<AudioSource>();sortie.playOnAwake=false;
            sortie.clip=Resources.Load<AudioClip>("Audio/Windward");
            sortie.loop=true;sortie.volume=0;sortie.priority=35;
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
        public void Level(int id,float volume,bool duck){
            if(id==0)effects=volume;else if(id==1)wind=volume;else music=volume;
            PlayerPrefs.SetFloat(id==0?"strait.effects":id==1?"strait.wind":"strait.music",volume);SetGain(duck);
        }
        public void SetGain(bool duck){
            ducked=duck;float g=duck?.40f:1;radio.volume=effects;
            ui.volume=effects*g;bed.volume=wind*g;
            foreach(var a in spatial)a.volume=effects*g;
        }
        public void Click(){
            if(FieldTime.Now-lastKey<.032f)return;
            lastKey=FieldTime.Now;
            if(press)ui.PlayOneShot(press,.37f);
            else ui.PlayOneShot(click,.58f);
        }
        static void Crossfade(AudioSource source,float mix,float pan,float pitch,float dt){
            if(!source.clip)return;
            if(mix>0&&!source.isPlaying)source.UnPause();
            if(mix>0&&!source.isPlaying)source.Play();
            if(!source.isPlaying)return;
            source.volume=Mathf.MoveTowards(source.volume,mix,dt*(mix>source.volume?1.28f:.72f));
            source.panStereo=Mathf.MoveTowards(source.panStereo,pan,dt*1.7f);
            source.pitch=Mathf.MoveTowards(source.pitch,pitch,dt*.37f);
            if(source.volume==0&&mix==0)source.Pause();
        }
        // Aggregate visible engines by surface. A passing armoured column
        // should not change the pitch of propellers under the bridge.
        void Motors(BattleCommand c,float dt){
            engineClock-=dt;
            if(engineClock<=0){
                engineClock=.088f;
                horsepower=enginePan=throttle=marinePan=seaWind=0;
                if(c.Gallery&&!c.ShowConcept&&c.Pose==RiflePreview.Walk&&!c.Exhibit.Infantry()&&c.Exhibit.Info().speed>0){
                    if(c.Exhibit.Vessel()){throttle=.57f;marinePan=.22f;}
                    else{horsepower=.57f;enginePan=.22f;}
                }else if(c.Battle.phase==Phase.Running&&!c.Loading){
                    var side=(Quaternion.Euler(0,c.Bearing,0)*Vector3.right).XZ();
                    float radius=Mathf.Max(12,c.Zoom*1.12f),weight=0,boats=0;
                    float attenuation=Mathf.Lerp(.62f,.15f,Mathf.InverseLerp(6,37,c.Zoom));
                    if(c.Battle.plan.Sea){
                        // Sample public terrain only. Unseen ships contribute nothing.
                        float water=0;
                        for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
                            if(c.Battle.Sea.Water(c.Centre+new Vector2(x,z)*(radius*.38f)))
                                water+=x==0&&z==0?4:1;
                        }
                        seaWind=Mathf.Sqrt(water/28)*(.32f+attenuation*.85f);
                    }
                    foreach(var u in c.Battle.units){
                        if(!u.visible||!u.alive||u.motion<.016f||u.building||u.kind.Infantry())continue;
                        var p=u.pos-c.Centre;
                        float direct=Mathf.Clamp01(1-p.sqrMagnitude/(radius*radius*2.25f));
                        float volume=direct*direct*u.motion*(u.kind==Kind.Kite?.31f:u.kind==Kind.Mule?.56f:1);
                        float pan=volume*Vector2.Dot(p,side)/radius;
                        if(u.kind.Vessel()){boats+=volume;marinePan+=pan;}
                        else{weight+=volume;enginePan+=pan;}
                    }
                    if(weight>.001f){
                        enginePan=Mathf.Clamp(.56f*enginePan/weight,-.7f,.7f);
                        horsepower=Mathf.Clamp01(Mathf.Sqrt(weight)*.55f)*attenuation;
                    }
                    if(boats>.001f){
                        marinePan=Mathf.Clamp(.61f*marinePan/boats,-.7f,.7f);
                        throttle=Mathf.Clamp01(Mathf.Sqrt(boats)*.63f)*attenuation;
                    }
                }
            }
            float level=effects*(ducked?.15f:1);
            Crossfade(engine,horsepower*level,enginePan,.85f+horsepower*.37f,dt);
            Crossfade(screw,throttle*level,marinePan,.81f+throttle*.56f,dt);
            Crossfade(surf,seaWind*wind*(ducked?.22f:.77f),0,1,dt*.26f);
        }
        public void PreviewShot(Kind k){
            bool light=k==Kind.Rifle||k==Kind.Kite||k==Kind.Cutter;
            var clip=k==Kind.Torpedo?tube:light?barrage:cannon;
            if(clip)ui.PlayOneShot(clip,light?.22f:.52f);
        }
        public void Tick(BattleCommand commander,float dt){
            bool front=commander.Battle.phase==Phase.Briefing;
            Motors(commander,dt);
            warningHold=Mathf.Max(0,warningHold-dt);
            float mix=ducked?.38f:warningHold>0?.25f:1f;
            if(menu.clip){
                if(front&&!menu.isPlaying)menu.UnPause();
                menu.volume=Mathf.MoveTowards(menu.volume,front?music*mix:0,dt*.65f);
                if(!front&&menu.volume<=.001f&&menu.isPlaying)menu.Pause();
            }
            if(sortie.clip){
                if(!front&&!sortie.isPlaying&&music>0)sortie.Play();
                float target=front?0:music*.54f*mix;
                sortie.volume=Mathf.MoveTowards(sortie.volume,target,dt*(target<sortie.volume?1.03f:.27f));
                if(target==0&&sortie.volume==0&&sortie.isPlaying)sortie.Stop();
            }
            bed.volume=wind*(front?.41f:ducked?.40f:1);
        }
        public void Play(ActionFx what,Vector2 pos,Kind kind=Kind.Lancer){
            if(what==ActionFx.Move&&latch){ui.PlayOneShot(latch,.59f);return;}
            if((what==ActionFx.Capture||what==ActionFx.Build)&&confirm){
                if(FieldTime.Now-lastConfirmed>=.21f){
                    ui.PlayOneShot(confirm,what==ActionFx.Capture?.89f:.63f);
                    lastConfirmed=FieldTime.Now;
                }
                return;
            }
            if(what==ActionFx.Alert&&contact){
                if(warningHold<=0){warningHold=2.3f;radio.PlayOneShot(contact,.8f);}
                return;
            }
            if(what==ActionFx.Shot||what==ActionFx.Destroy||what==ActionFx.Impact){
                var now=FieldTime.Now;
                if(what==ActionFx.Impact){if(now-lastImpact<.095f)return;lastImpact=now;}
                if(what==ActionFx.Shot){if(now-lastShot<.056f)return;lastShot=now;}
                if(what==ActionFx.Destroy){if(now-lastExplosion<.094f)return;lastExplosion=now;}
                var a=spatial[next++%spatial.Length];a.transform.position=pos.Ground(1);
                bool light=kind==Kind.Rifle||kind==Kind.Kite||kind==Kind.Cutter&&what==ActionFx.Shot;
                bool sinking=kind.Vessel()&&what==ActionFx.Destroy;
                bool launch=kind==Kind.Torpedo&&what==ActionFx.Shot;
                var layer=what==ActionFx.Destroy?hulk:what==ActionFx.Impact?impact:launch?tube:light?barrage:cannon;
                a.pitch=Random.Range(.88f,1.10f)*(light?1.25f:1);a.clip=layer??sounds[(int)what];
                a.volume=effects*(ducked?.4f:1)*(light?.36f:what==ActionFx.Impact?.42f:what==ActionFx.Destroy?.65f:1);
                a.Stop();a.Play();
                if(sinking&&breakwater)a.PlayOneShot(breakwater,.94f);
                else if(!launch)a.PlayOneShot(sounds[(int)what],.41f);
            } else ui.PlayOneShot(sounds[(int)what],what==ActionFx.Income?.32f:1);
        }
        public void Dispose(){
            foreach(var a in sounds)Object.Destroy(a);Object.Destroy(bed.clip);Object.Destroy(click);
        }
    }
}
