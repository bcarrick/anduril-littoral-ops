using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;

namespace Dustfall
{
    public partial class Game
    {
        class Falling { public Transform body; public Vector3 velocity,spin; }
        readonly System.Collections.Generic.List<Falling> falling=new System.Collections.Generic.List<Falling>();
        void ClearFalling(){
            foreach(var f in falling)if(f.body)Destroy(f.body.gameObject);
            falling.Clear();
        }
        void Fall(float dt){
            for(int j=falling.Count-1;j>=0;j--){
                var f=falling[j];f.velocity.y-=17.5f*dt;
                f.body.position+=f.velocity*dt;f.body.Rotate(f.spin*dt);
                var p=f.body.position;
                fx.Emit(fx.glow,p,Vector3.up*1.32f,1.7f,.36f,0x4faeff);
                fx.Emit(fx.smoke,p,Vector3.up,.77f,.91f,0x323745,.35f);
                if(p.y<Basin.Floor(p.x,p.z)+.37f){
                    fx.Boom(p,.55f);Destroy(f.body.gameObject);falling.RemoveAt(j);
                }
            }
        }
        float pulseTimer,flare;
        int flights;
        Vector3 pulseAt;
        void SpawnSwarm(float z){
            int count=4+run.wave;
            for(int i=0;i<count;i++){
                var lane=(i-(count-1)*.5f)*5.6f;
                Spawn(i%3==1?6:5,i,z+Abs(lane)*.48f,lane);
                var e=enemies[enemies.Count-1];
                e.tr.position=V(lane,7.4f+Sin(i)*2,z+Abs(lane)*.48f);
                e.next=5+i*.48f;
            }
            flights++;
            notice=PadUI?"DRONE WAVE    /    "+PadTag(PadNorth,"  ")+"SKY PULSE":TouchUI?"DRONE WAVE    /    TAP PULSE":"DRONE WAVE    /    Q   SKY PULSE";
            noticeTime=2.4f;
        }
        void SkyPulse(){
            if(pulseTimer>0)return;
            int count=0;
            foreach(var e in enemies.ToArray())if(e.type>=5){
                count++;
                for(int j=0;j<12;j++)fx.Emit(fx.glow,e.Center,Random.insideUnitSphere*11,.97f,.99f,0x43dfff);
                Damage(e,e.hp,true);
            }
            noticeTime=1.7f;
            if(count==0){notice="NO DRONES IN PLAY";return;}
            notice="SKY PULSE   /   "+count+" DRONES";
            pulseAt=pos;pulseTimer=12;flare=1.1f;fx.Play(5);
            Rumble(.48f,.62f,.26f);
        }
        void SwarmTick(float step,float dt)
        {
            Fall(step);
            pulseTimer=Max(0,pulseTimer-dt);
            if(flare>0){
                flare-=dt;
                float r=1+(1.1f-flare)*78;
                for(int i=0;i<3;i++)fx.Ring(pulseAt+YUp(i+.3f),r+i,0x37cbff,.26f);
            }
            if((spawned>=3&&flights==0)||(run.wave>=2&&flights==1&&spawned>=waves[run.wave-1].Length-4))SpawnSwarm(59);
        }
        static Vector3 YUp(float h)=>Vector3.up*h;
    }
}
