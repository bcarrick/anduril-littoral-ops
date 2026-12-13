using System.Collections.Generic;
using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;

namespace Dustfall
{
    public sealed partial class ChapterWorld
    {
        public readonly Transform root,hero,sky;
        public readonly List<Transform> spin=new List<Transform>();
        public readonly List<Transform> sites=new List<Transform>();
        public Transform water,trolley,rope,barge,cable,clinics;
        public Transform[] returns=new Transform[3];
        public readonly Transform[] team=new Transform[3];
        public Transform[] glints;
        public Transform[] parcels=new Transform[3];
        public Transform[] crossings=new Transform[3];
        readonly Basin field;
        readonly int ch;
        const int Ink=0x222932,Metal=0x58646d,Sand=0xaf9b7d,Ice=0x50dded,Tan=0xdfb061;
        static Vector3 Y(float v)=>V(0,v,0);
        public ChapterWorld(int id,Basin b,Material liquid,Material deep)
        {
            field=b;ch=id;
            root=new GameObject("Chapter "+(id+1)).transform;
            sky=Object.Instantiate(b.sky,root);sky.gameObject.SetActive(true);
            var state=Random.state;Random.InitState(819+id);
            if(id<6)hero=Exhibits.Build(id,root,b.paint,spin);
            else hero=new GameObject("Table center").transform;
            if(id>=6)hero.SetParent(root);
            if(id==0||id==4||id==5)Desert();
            if(id==1||id==3||id==8)Ocean(liquid);
            if(id==2||id==9)Blue(deep);
            if(id==3)Harbor();
            if(id==6||id==7)Table(liquid);
            if(id==8)Coast();if(id==9)Reef();if(id==10)Camp();if(id==11)Depot();
            Random.state=state;
            root.gameObject.SetActive(false);
        }
        Transform Spawn(Geometry g,string n,Material m=null,bool shadow=true)=>g.Make(n,m??field.paint,root,shadow).transform;
        void Marker(Vector3 p,float radius,int color=Ice){
            var g=new Geometry();
            for(int k=0;k<48;k++){
                float a=2*PI*k/48,b=a+PI/24;
                if(k%12<10)g.Beam(V(Cos(a),0,Sin(a))*radius,V(Cos(b),0,Sin(b))*radius,.052f*radius,Lit(color));
            }
            var at=Spawn(g,"Checkpoint",null,false);at.position=p;sites.Add(at);
        }
        public static Vector3 Landmark(int i)=>Quaternion.Euler(0,120*i+60,0)*Vector3.forward*17;
        public static float Depth(float x,float z)=>-3.8f+1.63f*PerlinNoise(x*.116f+11,z*.086f+7)+.49f*Sin(.56f*z)+.27f*Cos(.48f*x);
        void Cabin(Geometry g,float w,float h,float d)
        {
            g.Box(Y(h*.49f),V(w,h,d),Sand);
            g.Box(Y(h),V(w+.18f,.15f,d+.21f),Metal);
            for(int j=-4;j<=4;j++){
                g.Box(V(j*w*.109f,h+.081f,0),V(.063f,.056f,d+.13f),Sand);
                g.Box(V(j*w*.109f,h*.416f,d*.503f),V(.04f,h*.85f,.044f),Metal);
            }
            for(int k=-1;k<=1;k+=2){
                g.Box(V(w*k*.502f,h*.6f,0),V(.058f,h*.33f,d*.62f),Ink);
                for(int n=-1;n<=1;n++)g.Box(V(w*k*.518f,h*.6f,n*d*.206f),V(.06f,h*.31f,d*.18f),0x465359);
            }
            g.Box(V(0,h*.45f,-d*.5f),V(w*.74f,h*.8f,.15f),Ink);
            g.Box(V(0,h*.87f,-d*.537f),V(w*.54f,.057f,.051f),Lit(Ice));
        }
        void Desert(){
            var g=new Geometry();
            if(ch==0){
                for(int i=0;i<3;i++){
                    var p=Landmark(i);g.At(p);Marker(p+Y(.67f),3.12f);
                    if(i==0){
                        g.Tube(Y(.17f),Y(4.71f),1.319f,Sand,16,1.01f);
                        g.Tube(Y(4.71f),Y(5.2f),1.052f,Metal,16,.12f);
                        for(int s=-1;s<=1;s+=2)g.Box(V(s*.22f,2.37f,1.309f),V(.053f,4.74f,.064f),Ink);
                        for(int r=0;r<16;r++)g.Box(V(0,.237f+r*.28f,1.312f),V(.44f,.063f,.06f),Metal);
                        for(int q=0;q<4;q++)g.Tube(Y(1.2f*q+.58f),Y(1.2f*q+.66f),1.337f-q*.077f,Metal,20);
                    }
                    if(i==1){
                        for(int s=-1;s<=1;s+=2)g.Box(V(1.81f*s,2,0),V(.45f,4.13f,.53f),Metal);
                        g.Box(Y(4.13f),V(4.9f,.97f,.7f),Tan);
                        g.Box(V(0,4.18f,.39f),V(3.5f,.13f,.04f),Lit(Ice));
                    }
                    if(i==2){
                        g.Tube(Vector3.zero,Y(2.75f),2.18f,0xaf6233,24,1.94f);
                        g.Tube(Y(2.75f),Y(3.02f),2f,Sand,24,.25f);
                    }
                }
            }
            if(ch==4){hero.position=Y(.44f);g.Box(Vector3.zero,V(10,.84f,10),Sand);}
            if(ch==5){
                var signs=new Geometry();
                for(int i=0;i<4;i++){
                    float z=7+i*12;
                    for(int s=-1;s<=1;s+=2){
                        g.At(V(7*s,0,z));
                        Cabin(g,4,3.3f,4.1f);
                        g.Box(Y(3.24f),V(4.34f,.297f,4.41f),Metal);
                        for(int t=-1;t<=1;t++)g.Box(V(t,1,-2.089f),V(.78f,1.56f,.081f),Ink);
                        Marker(V(4.58f*s,.52f,z),1.6f);
                        signs.At(V(7*s,2.58f,z-2.18f));signs.Box(Y(0),V(.98f,.95f,.11f),Pearl);
                        signs.Box(V(0,0,-.082f),V(.248f,.75f,.092f),0xbd301c);signs.Box(V(0,0,-.083f),V(.748f,.247f,.098f),0xbd301c);
                    }
                }
                clinics=Spawn(signs,"Clinic signs");clinics.position=Vector3.forward*37;
            }

            foreach(var o in sites)o.position+=Vector3.forward*37;
            var props=Spawn(g,"Landmarks");props.position=Vector3.forward*37;
            if(ch==4)hero.position+=Vector3.forward*37;
        }
        Transform Plane(Material m,float h){
            var g=new Geometry();
            g.Quad(V(-264,h,-264),V(-264,h,264),V(264,h,264),V(264,h,-264),0xffffff);
            return Spawn(g,"Water",m,false);
        }
        void Ocean(Material m){
            water=SeaGrid(m,0);
            var g=new Geometry();
            OuterCoast();
            if(ch==1)for(int j=0;j<3;j++){
                var p=V(0,0,18*j-18);g.At(p);
                Foreshore(p,5.54f);
                g.Tube(Y(-.59f),Y(.82f),6,0x857c6a,31,4.49f);
                g.Tube(Y(.82f),Y(1.01f),3.18f,Metal,36);
                Marker(p+Y(1.134f),2.65f);
                for(int s=-1;s<=1;s+=2){
                    g.Box(V(3.6f*s,1.41f,0),V(.29f,1.25f,.29f),Ink);
                    g.Box(V(3.6f*s,2.13f,0),V(.292f,.31f,.292f),Lit(Tan));
                }
                g.At(p+V(4.47f,.15f,2));Cabin(g,2.34f,2.61f,2.48f);
                for(int k=0;k<9;k++){
                    float a=k*2*PI/9;
                    Boulder(g,p+V(Cos(a)*4.63f,.02f,Sin(a)*4.63f),1.09f,Random.Range(.56f,1.06f),0x57534a);
                }
                var crate=new Geometry();crate.Box(Y(.42f),V(1.18f,.84f,1.14f),0xd57128);
                for(int k=-1;k<=1;k+=2)crate.Box(V(k*.36f,.433f,0),V(.097f,.87f,1.17f),Pearl);
                parcels[j]=Spawn(crate,"Parcel");parcels[j].position=p+Y(1.05f);
            }
            Spawn(g,"Archipelago");
        }
        void Blue(Material m){
            sky.gameObject.SetActive(false);water=SeaGrid(m,14);
            var g=new Geometry();
            for(int x=-55;x<55;x++)for(int z=-65;z<65;z++){
                Vector3 Pt(int a,int b)=>V(a,Depth(a,b),b);
                g.Quad(Pt(x,z),Pt(x,z+1),Pt(x+1,z+1),Pt(x+1,z),0x827967);
            }
            for(int j=0;j<780;j++){
                float x=Random.Range(-35f,35f),z=Random.Range(-53f,53f);
                float r=Random.Range(.29f,1.46f)*(Abs(x)<11?.32f:1.97f);
                g.At(V(x,Depth(x,z)-.31f,z));
                Boulder(g,V(x,Depth(x,z)-.24f,z),r*1.25f,r*Random.Range(.69f,1.17f),Tint(0x506468,Random.Range(.72f,1.19f)));
                if(j%4==0)for(int k=-4;k<=4;k++){
                    var u=V(k*.067f,Random.Range(.38f,1.04f),Random.Range(-.28f,.28f));
                    int leaf=Tint(0x34715b,Random.Range(.68f,1.48f));
                    g.Beam(Y(.038f),u*.64f,.039f,leaf,.012f);
                    g.Beam(u*.64f,u+V(.087f,0,0),.029f,leaf,.012f);
                }
            }
            Spawn(g,"Sea floor");
            g=new Geometry();
            for(int i=0;i<780;i++){
                var p=V(Random.Range(-17f,17f),Random.Range(-2f,11f),Random.Range(-34f,34f));
                g.Box(p,Vector3.one*Random.Range(.009f,.038f),0x86b7bc);
            }
            glints=new[]{Spawn(g,"Plankton",null,false)};
            if(ch==9)return;
            for(int i=0;i<6;i++){
                float x=Lane(i),z=-15+i*6;
                Marker(V(x,Depth(x,z)+.77f,z),1.93f);
            }
        }
        public void ShowCable(bool on){
            if(!cable){
                var g=new Geometry();var last=Vector3.zero;
                for(int j=0;j<=200;j++){
                    float z=-20+j*.2f,v=Clamp((z+15)/6,0,5);
                    int i=Min(4,FloorToInt(v));float x=-SmoothStep(Lane(i),Lane(i+1),v-i);
                    var point=V(x,Depth(x,z)+.2f,z);
                    if(j>0)g.Tube(last,point,.095f,j%13==0?Metal:Lit(0xff8f36),8);
                    last=point;
                }
                cable=Spawn(g,"Illustrative ocean survey cable");
            }
            cable.gameObject.SetActive(on);
            for(int k=0;k<sites.Count;k++){
                float x=(on?-1:1)*Lane(k),z=-15+6*k;
                sites[k].position=V(x,Depth(x,z)+.77f,z);
            }
        }
        public static float Lane(int i)=>new[]{0,-4,-4,0,4,0}[i];
        void Harbor(){
            var g=new Geometry();
            g.Box(V(-12,0,0),V(12,2.11f,44),Metal);
            for(int j=0;j<12;j++){
                float z=j*3.31f-18;
                g.Box(V(-13.5f,2.47f,z),V(6.13f,2.67f,2.95f),j%3==0?0x99472b:SlateColor(j));
                for(int k=-6;k<=6;k++)g.Box(V(-10.4f,2.49f,z+.217f*k),V(.1f,2.71f,.075f),Ink);
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(V(-7.93f,6,4.69f*s),V(.62f,12,.69f),Tan);
                g.Beam(V(-7.93f,12,4.69f*s),V(-8,15,0),.46f,Tan);
                g.Beam(V(-8,15,0),V(7,10.9f,0),.081f,Ink);
            }
            g.Box(V(0,10.51f,0),V(19,.74f,1.17f),Tan);
            g.Box(V(0,10.01f,0),V(19,.15f,.56f),Ink);
            for(int j=-8;j<=8;j++){
                g.Beam(V(j,10.879f,0),V(j+1,11.579f,0),.068f,Tan);
                g.Beam(V(j+1,10.879f,0),V(j,11.579f,0),.068f,Tan);
                g.Box(V(j,11.6f,0),V(1.08f,.118f,.85f),Tan);
                g.Box(V(-6.3f,1.18f,j*2.27f),V(.4f,.083f,1.17f),Lit(Tan));
            }
            for(int j=0;j<9;j++){
                g.Beam(V(-8,1+j,4.44f),V(-8,2+j,-4.44f),.12f,Tan);
                g.Beam(V(-8,1+j,-4.44f),V(-8,2+j,4.44f),.12f,Tan);
            }
            Spawn(g,"Pier and crane");
            g=new Geometry();g.Box(Vector3.zero,V(1.85f,.79f,2.12f),0xcf6529);
            trolley=Spawn(g,"Trolley");
            g=new Geometry();
            for(int s=-1;s<=1;s+=2)g.Beam(V(0,0,.76f*s),V(0,-1,2.4f*s),.074f,0xa53426);
            rope=Spawn(g,"Slings");
            g=new Geometry();g.Box(Vector3.zero,V(5.68f,1.4f,16.8f),Ink);
            g.Box(Y(.74f),V(5.53f,.141f,16.65f),Metal);
            for(int s=-1;s<=1;s+=2){
                g.Box(V(s*1.66f,.821f,0),V(.14f,.082f,12.44f),Tan);
                g.Box(V(s*2.4f,1.45f,7.24f),V(.44f,1.48f,.42f),Pearl);
            }
            for(int k=-7;k<=7;k++){
                g.Box(V(0,.834f,k*1.01f),V(4,.034f,.042f),Ink);
                for(int s=-1;s<=1;s+=2){
                    g.Box(V(s*2.58f,1.315f,k),V(.077f,1.028f,.073f),Pearl);
                    g.Box(V(s*2.58f,1.81f,k),V(.071f,.085f,1.08f),Metal);
                }
            }
            barge=Spawn(g,"Transport");
        }
        const int Pearl=0xcacfc7;
        static int SlateColor(int j)=>j%2==0?0x6e746d:0x37536a;
        public static Vector3 Station(int i)=>new[]{V(-5.8f,1.5f,-3),V(.1f,1.5f,5.7f),V(5.9f,1.5f,-2)}[i];
        void Table(Material m){
            var g=new Geometry();
            g.Tube(Y(-1.82f),Y(-.56f),10.57f,Ink,96);
            g.Tube(Y(-.56f),Y(-.45f),10.55f,Metal,96);
            for(int a=0;a<120;a++){
                g.At(Vector3.zero,a*3);
                g.Box(V(0,-.427f,10.14f),V(.036f,.047f,a%5==0?.621f:.25f),Lit(a%10==0?Tan:Ice));
            }
            g.At(Vector3.zero);
            for(int ix=-32;ix<32;ix++)for(int iz=-32;iz<32;iz++){
                float x=ix*.3f,z=iz*.3f;
                if(x*x+z*z>91)continue;
                float h=PerlinNoise(7+x*.21f,6.12f+z*.23f)*1.86f;
                int stone=h<.705f?0x206173:h<1.02f?0x41695c:h<1.24f?0x749070:0xa2ad8e;
                if(ch==7)stone=Tint(0x246076,.44f+h*.4f);
                g.Box(V(x,h*.5f-.46f,z),V(.296f,h,.296f),stone);
            }
            for(int i=0;i<3;i++){
                var st=Station(i);Marker(st,1.03f);
                g.At(st-Y(.303f));
                for(int k=0;k<6;k++){
                    float x=Cos(k*PI/3)*1.255f,z=Sin(k*PI/3)*1.255f;
                    var h=.21f+k*.121f;
                    g.Box(V(x,0,z),V(.48f,h*2,.48f),Metal);
                    g.Box(V(x,h,z),V(.48f,.054f,.48f),Lit(ch==6?0x91e28c:Ice));
                }
                g.At(Vector3.zero);
                var road=new Geometry();
                road.Beam(Vector3.zero,V(st.x,0,st.z),.281f,0xbab7a1,.089f);
                for(int k=0;k<17;k++)road.Box(V(st.x*k/17,.062f,st.z*k/17),V(.072f,.056f,.073f),Lit(0xffb642));
                crossings[i]=Spawn(road,"Crossing");
                g.Box(st-Y(.59f),V(1.79f,1.09f,1.67f),Ink);
                g.Box(st+Y(.47f),V(.097f,1,.097f),Lit(Tan));
                if(ch==7)for(int k=0;k<18;k++)g.Box(Vector3.Lerp(Y(1.54f),st,k/18f),V(.111f,.073f,.11f),Lit(Ice));
            }
            Spawn(g,"Relief map");sky.gameObject.SetActive(false);
            if(ch==6){
                g=new Geometry();g.Tube(Y(-.07f),Vector3.zero,9.65f,0x507da0,96);water=Spawn(g,"Flood plane",m,false);
            }
            for(int i=0;i<3;i++){
                team[i]=Exhibits.Build(i==0?0:i==1?5:1,root,field.paint,spin);
                team[i].localScale=Vector3.one*(i==0?.39f:i==1?.277f:.21f);
            }
        }
    }
}
