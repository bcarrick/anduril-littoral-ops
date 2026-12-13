using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;
using Random=UnityEngine.Random;

namespace Dustfall
{
    public sealed class Effects
    {
        public ParticleSystem dust,glow,sparks,smoke;
        readonly AudioSource sound,rumble,bed;
        readonly AudioClip[] beds=new AudioClip[5];
        readonly AudioClip[] clips=new AudioClip[7];
        readonly List<LineRenderer> rays=new List<LineRenderer>();
        readonly GameObject root=new GameObject("Effects");
        readonly Material beam;
        int next;
        public Effects(Basin field)
        {
            beam=field.beam;
            dust=Emitter("Dust",field.cloud,2.8f,0);
            glow=Emitter("Glow",field.light,1.18f,0);
            sparks=Emitter("Sparks",field.light,.44f,1.2f);
            smoke=Emitter("Smoke",field.cloud,2.4f,-.11f);
            for(int k=0;k<20;k++){
                var r=new GameObject("Pulse").AddComponent<LineRenderer>();
                r.transform.SetParent(root.transform);r.sharedMaterial=beam;r.enabled=false;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                rays.Add(r);
            }
            bed=root.AddComponent<AudioSource>();bed.loop=true;bed.volume=.26f;
            sound=root.AddComponent<AudioSource>();rumble=root.AddComponent<AudioSource>();
            for(int k=0;k<7;k++)clips[k]=Synthesize(k);
            rumble.clip=clips[6];rumble.loop=true;rumble.volume=.24f;
        }
        ParticleSystem Emitter(string name,Material mat,float size,float gravity)
        {
            var ps=new GameObject(name).AddComponent<ParticleSystem>();
            ps.transform.SetParent(root.transform);
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.playOnAwake=false;m.loop=true;m.maxParticles=2500;
            m.simulationSpace=ParticleSystemSimulationSpace.World;m.gravityModifier=gravity;
            var e=ps.emission;e.enabled=false;
            var shape=ps.shape;shape.enabled=false;
            var co=ps.colorOverLifetime;co.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.64f,.26f),new GradientAlphaKey(0,1)});
            co.color=g;
            var sc=ps.sizeOverLifetime;sc.enabled=true;
            sc.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,size));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            ps.Play();
            return ps;
        }
        public void Emit(ParticleSystem ps,Vector3 pos,Vector3 vel,float size,float life,int co,float alpha=1)
        {
            var c=Paint(co);c.a=(byte)(255*Clamp01(alpha));
            var p=new ParticleSystem.EmitParams{startColor=c,startSize=size,startLifetime=life,position=pos,velocity=vel,rotation=Random.Range(0,360f)};
            ps.Emit(p,1);
        }
        public void Boom(Vector3 p,float f)
        {
            Play(1,.78f);
            Emit(glow,p,Vector3.zero,19*f,.52f,0xff8640);
            for(int i=0;i<22;i++) {
                Vector3 v=Random.insideUnitSphere;
                Emit(smoke,p+v*f,(v*2+V(1,3,0))*f,Random.Range(1.7f,3.8f)*f,Random.Range(1.7f,3.62f),i<15?0x282528:0x685044,.93f);
                Emit(glow,p+v*1.8f*f,(v*3+V(0,3,0))*f,Random.Range(2f,7f)*f,Random.Range(.27f,.75f),i<10?0xff5820:0xffba44);
                Emit(dust,p+v,V(v.x,.14f,v.z)*f*6,4*f,1.9f,0xb48551,.52f);
            }
            for(int i=0;i<76;i++)Emit(sparks,p,(Random.insideUnitSphere*14+Vector3.up*6)*f,Random.Range(.14f,.63f),Random.Range(.37f,1.9f),0xffa439);
        }
        public void Ray(Vector3 a,Vector3 b,int color,float w)
        {
            var r=rays[next++%rays.Count];r.enabled=true;r.widthMultiplier=w;
            r.positionCount=2;r.SetPosition(0,a);r.SetPosition(1,b);
            Color c=Paint(color);c.a=1;
            r.startColor=c;r.endColor=c;
        }
        public void Ring(Vector3 pos,float radius,int color,float width)
        {
            var r=rays[next++%rays.Count];r.enabled=true;r.widthMultiplier=width;
            r.positionCount=65;Color c=Paint(color);c.a=1;r.startColor=c;r.endColor=c;
            for(int i=0;i<=64;i++){float a=i*PI/32;r.SetPosition(i,pos+V(Cos(a)*radius,0,Sin(a)*radius));}
        }
        public void Step(float dt,float speed)
        {
            foreach(var r in rays)if(r.enabled){
                r.widthMultiplier*=Exp(-dt*19);if(r.widthMultiplier<.008f)r.enabled=false;
            }
            rumble.pitch=Lerp(rumble.pitch,.82f+speed*.019f,.075f);
        }
        public void Running(bool on,bool clear=false)
        {
            foreach(var ps in new[]{dust,smoke,sparks,glow}){
                if(clear) ps.Clear();
                if(on) ps.Play();else ps.Pause();
            }
            if(clear)foreach(var r in rays)r.enabled=false;
            if(on)rumble.Play();else rumble.Stop();
        }
        public void Ambience(int id)
        {
            if(id<0||AudioListener.pause){bed.Stop();return;}
            int kind=id==8||id==1||id==3?0:id==2||id==9?1:id==11?2:id==0||id==5?3:4;
            if(beds[kind]==null){
                const int hz=24000;
                var rng=new System.Random(701+kind);
                var data=new float[8*hz];
                float lo=0,mid=0;
                for(int j=0;j<data.Length;j++){
                    float t=(float)j/hz,u=2*PI*t;
                    float noise=(float)rng.NextDouble()*2-1;
                    lo+=.013f*(noise-lo);mid+=.13f*(noise-mid);
                    float wash=.68f+.23f*Sin(.25f*u)+.09f*Sin(.625f*u);
                    float bubble=Repeat(t,.5f);
                    float v=kind==0?(lo*2.3f+.38f*mid)*wash+.036f*Sin(47*u):
                            kind==1?lo*.81f+.108f*Sin(56*u+Sin(.25f*u))+.025f*Sin((255+19*Sin(.375f*u))*u)*Exp(-18*bubble):
                            kind==2?.072f*Sin(u*73)+.05f*Sin(u*146)+mid*(.119f+.55f*Exp(-19*bubble)):
                            kind==3?lo*1.09f+.089f*Sin(52*u)+.043f*Sin(102*u)+mid*.225f*(1+Sin(22*u)):
                            lo*wash*1.8f+.08f*mid+.033f*Sin(82*u);
                    data[j]=v*Clamp01(Min(t,8-t)*16);
                }
                var clip=AudioClip.Create("Environment "+kind,data.Length,1,hz,false);clip.SetData(data,0);beds[kind]=clip;
            }
            if(bed.clip==beds[kind]&&bed.isPlaying)return;
            bed.clip=beds[kind];bed.Play();
        }
        public void Play(int n,float volume=.5f){if(!AudioListener.pause)sound.PlayOneShot(clips[n],volume);}
        // Procedural arcade sound palette. No clips or recordings are loaded.
        AudioClip Synthesize(int kind)
        {
            const int rate=32000;
            float len=new[]{.19f,1.7f,.48f,.13f,1.18f,1.2f,4f}[kind];
            var data=new float[(int)(len*rate)];
            float lo=0,mid=0,phase=0;
            for(int j=0;j<data.Length;j++){
                float t=(float)j/rate,u=t/len,n=Random.Range(-1f,1f);
                lo+=.031f*(n-lo);mid+=.16f*(n-mid);
                float freq=kind==0?93+594*Exp(-27*t):kind==1?35+84*Exp(-22*t):kind==2?96:kind==3?702:kind==4?261*Pow(2,Floor(t*4)/3):kind==5?74+135*t:54;
                phase+=2*PI*freq/rate;
                float f=Sin(phase);
                float v=kind==0?f*.5f+mid+n*.06f:kind==1?lo*3+mid*.76f+f*.39f+n*.19f*Exp(-6*t):
                    kind==2?mid+f*.46f:kind==3?f*.34f:kind==4?f*.36f+Sin(phase*1.5f)*.17f:
                    kind==5?lo*2+f*.5f+Sin(phase*1.03f)*.22f:
                    lo*.87f+.096f*Sin(2*PI*t*54)+.04f*Sin(2*PI*t*107)+.04f*mid;
                data[j]=Clamp(v,-.94f,.94f)*(kind==6?1:Min(1,t*600)*Exp(-u*4)*(1-u));
            }
            var clip=AudioClip.Create("Dustfall "+kind,data.Length,1,rate,false);
            clip.SetData(data,0);return clip;
        }
    }
}
