using UnityEngine;
using System.Collections.Generic;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;

namespace Dustfall
{
    public class Basin
    {
        public readonly Material paint, cloud, light, beam;
        public readonly Camera camera;
        public readonly Transform scene, sky, studio;
        public readonly List<Transform> blades=new List<Transform>();
        public readonly GameObject[] frames=new GameObject[Fleet.Names.Length];
        public readonly GameObject[] foes=new GameObject[7];
        public readonly Light sun;
        public int selected;
        Material MaterialFor(string shader,string tex=null)
        {
            var m=new Material(Resources.Load<Shader>(shader));
            if(tex!=null)m.mainTexture=Resources.Load<Texture2D>(tex);
            return m;
        }
        public Basin()
        {
            var root=new GameObject("Red Basin");
            scene=root.transform;
            camera=new GameObject("Flight camera",typeof(AudioListener)).AddComponent<Camera>();
            camera.nearClipPlane=.14f;camera.farClipPlane=640;
            camera.backgroundColor=new Color(.065f,.078f,.096f);camera.clearFlags=CameraClearFlags.SolidColor;
            bool isMobilePhone=Application.isMobilePlatform&&Application.platform!=RuntimePlatform.tvOS;
            bool isTv=Application.platform==RuntimePlatform.tvOS;
            camera.allowHDR=!isMobilePhone&&!isTv;
            var urpCam=camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing=false;
            sun=new GameObject("Dusk").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;sun.shadowBias=.10f;sun.shadowNormalBias=.36f;sun.shadowStrength=.92f;
            sun.transform.rotation=Quaternion.LookRotation(V(-.71f,-.66f,-.74f));
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowCascades=(isMobilePhone||isTv)?2:4;
            QualitySettings.shadowDistance=isMobilePhone?115:isTv?150:159;
            QualitySettings.shadowResolution=isMobilePhone?ShadowResolution.Medium:ShadowResolution.High;
            paint=MaterialFor("Surface","Hardpan");
            var ground=MaterialFor("Surface","Hardpan");ground.SetFloat("_Kind",1);
            var stone=MaterialFor("Surface","Hardpan");stone.SetFloat("_Kind",2);stone.SetTexture("_Rock",Resources.Load<Texture2D>("Sandstone"));
            cloud=MaterialFor("Plume");light=MaterialFor("Plume");beam=MaterialFor("Plume");
            light.SetFloat("_Dst",1);beam.SetFloat("_Dst",1);
            var tex=new Texture2D(96,96,TextureFormat.RGBA32,true);
            var fire=new Texture2D(96,96,TextureFormat.RGBA32,true);
            for(int x=0;x<96;x++)for(int y=0;y<96;y++){
                float t=Clamp01(1-new Vector2(x-47.5f,y-47.5f).magnitude/47.5f);
                float a=.33f+.81f*PerlinNoise(x*.072f,y*.072f)+.36f*PerlinNoise(x*.31f,y*.31f);
                tex.SetPixel(x,y,new Color(1,1,1,Clamp01(t*a*1.66f-.066f)));
                fire.SetPixel(x,y,new Color(1,1,1,t*t*t));
            }
            tex.Apply();fire.Apply();cloud.mainTexture=tex;light.mainTexture=fire;
            var g=new Geometry();
            g.Box(Vector3.zero,Vector3.one*590,0xffffff);
            sky=g.Make("Sunset",MaterialFor("Atmosphere","Valley"),scene,false).transform;
            g=new Geometry();
            for(int z=-100;z<300;z+=2)for(int x=-200;x<200;x+=2){
                g.Quad(Point(x,z),Point(x,z+2),Point(x+2,z+2),Point(x+2,z),0xffffff);
            }
            g.Make("Windblown hardpan",ground,scene,false);
            Random.InitState(718);
            g=new Geometry();
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<24;j++){
                    float z=Random.Range(-32,214),x=Random.Range(74,163);
                    float w=Random.Range(8,29);
                    Mesa(g,V(x*s,-3,z),w,Random.Range(9,34),18);
                }
                for(int j=0;j<130;j++)Mesa(g,V(Random.Range(50,88)*s,-1.7f,Random.Range(-18,166)),Random.Range(1f,9f),Random.Range(2f,9f),9);
            }
            for(int i=0;i<1450;i++){
                var p=Point(Random.Range(-58f,58f),Random.Range(-11f,145f));
                float radius=Random.Range(.06f,.41f)*(Abs(p.x)>34?2:1);
                Mesa(g,p-Vector3.up*radius*.34f,radius,radius*Random.Range(.65f,1.39f),5,1);
            }
            g.Make("Sandstone",stone,scene);
            g=new Geometry();
            for(int k=0;k<920;k++){
                float x=Random.Range(-60f,60f),z=Random.Range(-7,151);
                if(Abs(x)<5||Abs(Abs(x)-21)<5)continue;
                g.At(Point(x,z));
                float h=Random.Range(.084f,.46f);
                for(int j=0;j<9;j++){
                    float a=j*2.39f;
                    g.Beam(Vector3.zero,V(Cos(a)*h,Random.Range(.35f,1.46f)*h,Sin(a)*h),h*.22f,Tint(0x706139,Random.Range(.54f,1.41f)));
                }
            }
            g.Make("Sagebrush",paint,scene);
            BuildOutpost();
            studio=BuildStudio();
            for(int i=0;i<foes.Length;i++){
                foes[i]=(i<5?Vehicles.Foe(i):Exhibits.Drone(i==6)).Make(Vehicles.Classes[i],paint);
                foes[i].SetActive(false);
            }
            scene.gameObject.SetActive(false);
        }
        public GameObject Select(int i)
        {
            if(frames[selected]) frames[selected].SetActive(false);
            selected=i;
            if(!frames[i]) frames[i]=Vehicles.Flyer(i).Make(Fleet.Names[i],paint);
            frames[i].SetActive(true);
            return frames[i];
        }
        public static float Floor(float x,float z) => (PerlinNoise(x*.063f+39,z*.047f+51)-.5f)*.76f+SmoothStep(0,6,(Abs(x)-41)/31)*PerlinNoise(x*.046f,z*.066f);
        static Vector3 Point(float x,float z)=>V(x,Floor(x,z),z);
        void Mesa(Geometry g,Vector3 pos,float w,float h,int n,int levels=6)
        {
            g.At(pos);
            float[] radii={1.33f,1,.825f,.812f,.761f,.727f,.609f};
            float[] ht={0,.22f,.39f,.5f,.54f,.91f,1};
            int co=Tint(0x986247,Random.Range(.71f,1.22f));
            var outline=new Vector3[n];var level=new Vector3[n];
            for(int k=0;k<n;k++){
                float a=k*2*PI/n;outline[k]=V(Cos(a),0,Sin(a))*Random.Range(.78f,1.24f);
            }
            for(int j=0;j<=levels;j++){
                int t=(j*6)/levels;
                Vector3 prev=level[n-1],first=level[0];
                for(int k=0;k<n;k++){
                    var next=outline[k]*(w*radii[t]*Random.Range(.935f,1.06f))+Vector3.up*(h*ht[t]*Random.Range(.94f,1.04f));
                    var prior=k==0?level[n-1]:level[k-1];
                    if(j>0&&k>0)g.Quad(prev,prior,next,level[k],Tint(co,Random.Range(.90f,1.082f)));
                    prev=level[k];level[k]=next;
                    if(j==levels&&k>0)g.Quad(prior,V(0,h,0),V(0,h,0),next,co);
                }
                if(j>0)g.Quad(prev,level[n-1],level[0],first,co);
                if(j==levels)g.Quad(level[n-1],V(0,h,0),level[0],level[0],co);
            }
        }

        Transform BuildStudio()
        {
            // A real turntable and a ribbed curved cyclorama behind the preview.
            var g=new Geometry();
            g.Box(V(0,-1.97f,0),V(80,.34f,80),0x171b22);
            g.Tube(V(0,-1.81f,0),V(0,-1.54f,0),6.9f,0x242a31,112,6.84f);
            g.Tube(V(0,-1.54f,0),V(0,-1.5f,0),5.7f,0x313742,112);
            for(int k=0;k<120;k++){

                g.At(Vector3.zero,k*3);
                g.Box(V(0,-1.522f,6.46f),V(.342f,.048f,.042f),k%20<4?Lit(0xff9752):0x656570);
                g.Box(V(0,-1.49f,5.68f),V(.299f,.02f,.104f),0x151a22);
                g.Box(V(0,-1.51f,6.13f),V(.036f,.063f,k%10==0?.49f:.16f),0x8b908b);
                if(k%3==0)g.Box(V(0,-1.777f,12),V(.068f,.061f,10),0x353c43);
                if(k%2==0&&(k<=32||k>=88)){
                    g.Box(V(0,4.5f,15),V(1.566f,14,.62f),0x171c23);
                    g.Box(V(.753f,4.5f,14.64f),V(.04f,14,.12f),0x393f47);
                    g.Box(V(0,-.55f,14.62f),V(1.56f,.74f,.18f),0x272c37);
                    if(k%10==0){
                        g.Box(V(0,4.5f,14.48f),V(.69f,14,.44f),0x292e39);
                        g.Box(V(0,3.45f,14.23f),V(.114f,7.4f,.048f),Lit(0xacbbbf));
                    }
                    g.Box(V(0,1.27f,14.41f),V(1.52f,.072f,.16f),0x787e89);
                }
            }
            var obj=g.Make("Turntable",paint);obj.SetActive(false);
            return obj.transform;
        }
        void BuildOutpost()
        {
            const int Steel=0x555052,Sand=0xb69672,Ink=0x272830;
            var g=new Geometry();
            for(int s=-1;s<=1;s+=2){
                for(int k=0;k<4;k++){
                    float x=(45+k*4)*s,z=25+k*28;
                    g.At(V(x,0,z));
                    g.Tube(V(0,-1,0),V(0,14,0),.38f,Sand,10,.21f);
                    g.Box(V(0,14,0),V(.93f,.89f,2),Sand);
                    g.Box(V(0,14.5f,0),V(.23f,.18f,.25f),Lit(0xff5f31));
                    var fan=new Geometry();
                    for(int j=0;j<3;j++){
                        var q=Quaternion.Euler(0,0,120*j);
                        fan.Beam(q*V(0,.23f,0),q*V(.15f,6,0),.26f,Sand);
                        fan.Beam(q*V(.15f,5.24f,0),q*V(.15f,5.75f,0),.27f,0xf95116);
                    }
                    fan.Tube(V(0,0,.44f),V(0,0,-.55f),.51f,Sand,12,.15f);
                    var b=fan.Make("Wind farm",paint,scene);b.transform.position=V(x,14,z-1.21f);
                    blades.Add(b.transform);
                }
                for(int j=0;j<5;j++){
                    g.At(V(s*(18+j*7),0,-10),j%2*8);
                    g.Box(V(0,1.8f,0),V(6.55f,4.71f,9),Sand);
                    g.Box(V(0,4.26f,0),V(6.91f,.38f,9.2f),Steel);
                    g.Box(V(0,1.61f,4.49f),V(4.7f,3.49f,.26f),Ink);
                    g.Box(V(0,3.57f,4.64f),V(3,.11f,.12f),Lit(0x52ffff));
                    for(int a=0;a<13;a++)g.Box(V(-3.15f+a*.525f,4.5f,0),V(.17f,.11f,9),Sand);
                }
                for(int k=0;k<15;k++){
                    var p=V(38*s,0,3+k*8);
                    g.At(p);
                    g.Box(V(0,.49f,0),V(.18f,1.64f,.16f),Steel);
                    g.Box(V(0,1.41f,0),V(.22f,.41f,.22f),Lit(0xffb744));
                    if(k%4==0)for(int a=0;a<3;a++){
                        g.Box(V(3*s,.7f,3*a),V(4.4f,1.92f,2.66f),a==1?0x9a452c:Steel);
                        for(int j=-4;j<=4;j++)g.Box(V(.8f*s,.7f,3*a+j*.28f),V(.11f,1.95f,.078f),Ink);
                    }
                }
            }
            g.At(Vector3.zero);
            for(int k=-12;k<=12;k++){
                g.Box(V(k*3,.16f,-2.82f),V(2.94f,1.22f,.99f),Steel);
                g.Box(V(k*3,.82f,-2.82f),V(2.69f,.11f,.32f),Lit(0x64ecff));
            }
            g.Make("Outpost",paint,scene);
        }
    }
}
