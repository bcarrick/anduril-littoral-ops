using System.Collections.Generic;
using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;

namespace Dustfall
{
    // External exhibition forms only. Dimensions are artistic scene units.
    public static class Exhibits
    {
        const int Ink=0x171a20, C=0x323840, Alloy=0x80878b, Pearl=0xd8d7cd, Slate=0x414952, Gold=0xe48935, Aqua=0x53ede7;
        static Vector3 U(float y)=>V(0,y,0);
        static Vector3 Z(float z)=>V(0,0,z);
        static void Shell(Geometry g,float[] depths,float[] radius,int color,float ratio=1)
        {
            for(int i=1;i<depths.Length;i++)
                g.Tube(Z(depths[i-1]),Z(depths[i]),radius[i-1],color,32,radius[i],ratio);
        }
        static void Blade(Geometry g,Vector3 p,Vector3 end,float length,float width,int co){
            var s=Vector3.Cross((end-p).normalized,Vector3.up).normalized;
            var a=p-s*length*.5f;var b=p+s*length*.5f;
            var c=end+s*length*.32f;var d=end-s*length*.32f;
            g.Loft(new[]{a,b,c,d},new[]{a+U(width),b+U(width),c+U(width*.43f),d+U(width*.43f)},co);
            g.Beam(a+U(width),d+U(width*.43f),.012f,Alloy);
        }
        static Geometry Helicopter(){
            var g=new Geometry();
            g.Box(V(0,0,.18f),V(.46f,.39f,1.65f),C);
            g.Tube(V(0,.058f,-.88f),V(0,.051f,-.53f),.074f,Ink,16,.219f);
            for(int i=0;i<13;i++){
                float z=-.62f+i*.118f;
                g.Box(V(0,.263f,z),V(.34f,.018f,.029f),i<6?Slate:Ink);
            }
            for(int j=0;j<4;j++){
                float z=-.89f-.32f*j;
                g.Tube(V(0,.074f,z),V(0,.079f,z-.028f),.112f-.009f*j,Alloy,16);
            }
            for(int side=-1;side<=1;side+=2){
                for(int k=0;k<5;k++){
                    var x=side*.234f;
                    g.Box(V(x,.012f,-.61f+k*.337f),V(.021f,.386f,.019f),Slate);
                    for(int j=-1;j<=1;j+=2)g.Tube(V(x,.159f*j,-.61f+k*.337f),V(x*1.065f,.159f*j,-.61f+k*.337f),.012f,Alloy,8);
                }
                g.Box(V(.236f*side,-.069f,.685f),V(.025f,.055f,.225f),Pearl);
                g.Beam(V(.157f*side,-.068f,-.719f),V(.23f*side,-.224f,-.772f),.018f,Alloy);
                g.Beam(V(.23f*side,-.224f,-.772f),V(.185f*side,-.283f,-.516f),.018f,Ink);
                g.Beam(V(.185f*side,-.283f,-.516f),V(.131f*side,-.093f,-.403f),.018f,Ink);
                g.Box(V(.051f*side,.34f,0),V(.048f,.138f,.174f),Slate);
            }
            g.Box(V(0,.21f,.15f),V(.4f,.09f,1.52f),Ink);
            g.Tube(V(0,0,1.02f),V(0,0,1.17f),.22f,Slate,16,.171f);
            g.Tube(V(0,0,1.165f),V(0,0,1.19f),.14f,Ink);
            g.Tube(V(0,.045f,-.49f),V(0,.117f,-2.14f),.116f,C,12,.052f);
            g.Beam(V(0,.09f,-2.09f),V(0,.44f,-2.23f),.06f,C,.15f);
            g.Beam(V(0,.11f,-2.11f),V(0,-.5f,-2.23f),.032f,Ink,.066f);
            g.Tube(U(.19f),U(.48f),.057f,Alloy);
            g.Tube(U(.235f),U(.32f),.177f,C);
            g.Tube(U(.38f),U(.49f),.105f,Ink);
            g.Box(V(0,-.273f,.63f),V(.424f,.157f,.49f),Ink);
            g.Tube(V(0,-.275f,.629f),V(0,-.39f,.629f),.178f,Alloy,22,.107f);
            g.Tube(V(0,-.389f,.629f),V(0,-.413f,.629f),.097f,Ink,20,.066f);
            for(int s=-1;s<=1;s+=2){
                g.Tube(V(.121f*s,-.19f,-.42f),V(.121f*s,-.19f,.29f),.13f,Slate,16);
                g.Box(V(.229f*s,-.038f,-.34f),V(.024f,.117f,.491f),Ink);
                g.Box(V(.247f*s,.064f,-.34f),V(.012f,.03f,.37f),Gold);
                for(int i=0;i<7;i++)g.Box(V(.237f*s,.054f,.31f+i*.074f),V(.024f,.136f,.034f),Ink);
                for(int t=-1;t<=1;t+=2){
                    var pos=V(.442f*s,-.69f,t*.72f);
                    g.Beam(V(.193f*s,-.09f,t*.375f),pos,.042f,Ink);
                    g.Beam(pos+Z(.062f),pos-Z(.062f),.051f,C);
                }
                g.Box(V(.229f*s,.12f,.78f),V(.025f,.048f,.1f),Lit(s==1?0xff5036:Aqua));
            }
            return g;
        }
        static Geometry Sail(){
            var g=new Geometry();
            Shell(g,new[]{-1.71f,-1.35f,-.46f,1.26f,1.93f,2.32f},new[]{.057f,.36f,.433f,.32f,.243f,.023f},C,1.28f);
            g.Box(V(0,.24f,-.76f),V(.4f,.34f,.83f),Slate);
            for(int i=0;i<6;i++){
                float x=i*.063f-.16f;
                g.Box(V(x,.517f,.115f),V(.026f,.048f,.419f),Ink);
            }
            for(int k=-1;k<=1;k+=2){
                g.Beam(V(k*.47f,.103f,-1.31f),V(k*4.13f,.009f,-1.173f),.024f,Slate);
                g.Beam(V(k*.64f,.101f,-.929f),V(k*4.09f,.008f,-.965f),.025f,Ink);
                g.Beam(V(k*.68f,.105f,-.224f),V(k*3.99f,.009f,-.452f),.021f,Alloy);
                for(int i=0;i<5;i++){
                    float x=2.07f+.372f*i;
                    g.Beam(V(k*x,.069f-i*.014f,-1.19f),V(k*x,.069f-i*.014f,-.45f),.021f,Slate);
                }
                for(int j=0;j<5;j++)g.Box(V(k*.378f,-.094f,.24f+.091f*j),V(.045f,.216f,.048f),Pearl);
            }
            for(int s=-1;s<=1;s+=2){
                Blade(g,V(.19f*s,-.08f,-.73f),V(s*4.15f,-.08f,-.81f),1.21f,.182f,C);
                Blade(g,V(.16f*s,.08f,1.78f),V(s*1.12f,.08f,1.61f),.382f,.072f,Slate);
                g.At(V(1.54f*s,.01f,0));
                Shell(g,new[]{-1.72f,-.73f,.34f,.94f,1.46f},new[]{.029f,.292f,.335f,.236f,.021f},Ink);
                g.Tube(Z(.94f),Z(1.03f),.23f,Slate,24,.19f);
                for(int t=-1;t<=1;t+=2){
                    g.Beam(V(0,t*.187f,-.45f),V(0,t*.87f,-1.68f),.085f,Slate,.24f);
                    g.Box(V(0,t*.825f,-1.714f),V(.09f,.197f,.047f),Alloy);
                }
                g.At(Vector3.zero);
                g.Beam(V(s*3.87f,.018f,-1.07f),V(s*3.87f,.018f,-.54f),.051f,Alloy);
                g.Box(V(s*4.124f,0,-.795f),V(.041f,.061f,.398f),Lit(s>0?Aqua:0xff5844));
                for(int j=0;j<4;j++)g.Box(V(s*.413f,-.037f,-.25f+j*.092f),V(.031f,.14f,.04f),Ink);
            }
            return g;
        }
        static Geometry Sub(bool large){
            var g=new Geometry();
            if(large){
                Shell(g,new[]{-6,-5.29f,-3.61f,3.82f,5.34f,5.93f,6.14f},new[]{.39f,.907f,1.17f,1.17f,.958f,.561f,.076f},0x1d252e,.815f);
                g.Box(V(0,.873f,.26f),V(.632f,.19f,8.1f),Slate);
                g.Box(V(0,1.207f,-2.77f),V(.32f,.7f,.94f),C);
                for(int s=-1;s<=1;s+=2){
                    g.Beam(V(s*.64f,.04f,-4.38f),V(s*1.77f,.69f,-5.85f),.2f,Slate,1.06f);
                    g.Box(V(s*1.161f,.11f,.05f),V(.04f,.069f,6.96f),Slate);
                    for(int j=0;j<4;j++)g.Box(V(s*1.173f,.04f,2.24f-j*.103f),V(.03f,.24f,.048f),Pearl);
                }
                for(int k=-1;k<=1;k++)g.Tube(Z(k*3.42f),Z(k*3.42f+.063f),1.179f,Ink,32,-1,.818f);
            }else{
                Shell(g,new[]{-2.95f,-2.36f,-1.62f,1.56f,2.24f,2.62f,2.86f},new[]{.106f,.372f,.606f,.613f,.55f,.387f,.107f},0x9ba5ad);
                g.Tube(Z(2.605f),Z(2.88f),.405f,Ink,32,.12f);
                for(int k=-2;k<=2;k++)g.Tube(Z(k*.69f),Z(k*.69f+.019f),.619f,Slate,32);
                for(int k=0;k<4;k++){
                    g.rotation=Quaternion.AngleAxis(45+k*90,Vector3.forward);
                    Blade(g,V(.279f,0,-2.16f),V(.862f,0,-2.56f),.88f,.065f,Slate);
                }
                g.rotation=Quaternion.identity;
                for(int s=-1;s<=1;s+=2){
                    g.Box(V(.599f*s,-.08f,.31f),V(.072f,.224f,1.68f),C);
                    for(int i=0;i<8;i++)g.Box(V(.643f*s,-.081f,.97f-i*.19f),V(.013f,.173f,.138f),Ink);
                }
                g.Tube(Z(-1.52f),Z(-1.27f),.62f,0xbd492d,32);
                g.Box(V(0,.59f,.05f),V(.17f,.093f,.88f),Pearl);
            }
            return g;
        }
        static Geometry Solar(){
            var g=new Geometry();
            int tan=0xbca888;
            g.Tube(U(0),U(9),.164f,tan,12,.102f);
            for(int i=0;i<4;i++){
                g.At(Vector3.zero,i*90);g.Beam(U(1.5f),V(0,.19f,1.3f),.084f,Slate);
                g.Box(V(0,.11f,1.3f),V(.758f,.21f,.48f),Alloy);
            }
            g.At(Vector3.zero);
            g.Box(U(.8f),V(.824f,1.52f,.73f),tan);
            for(int j=0;j<10;j++){
                g.Tube(U(j*.76f+.32f),U(j*.76f+.37f),.182f-.005f*j,Slate);
                g.Box(V(0,.23f+.069f*j,.378f),V(.481f,.024f,.045f),Alloy);
            }
            for(int k=-1;k<=1;k+=2){
                g.Beam(V(k*1.8f,.14f,1.27f),V(k*.092f,4.24f,0),.016f,Alloy);
                g.Box(V(k*.38f,.9f,.388f),V(.028f,1.09f,.049f),Alloy);
            }
            g.Tube(U(8.64f),U(9.25f),.381f,tan,12);
            g.Box(U(9.5f),V(.877f,.63f,.665f),tan);
            g.Box(V(0,9.46f,.34f),V(.7f,.388f,.027f),Ink);
            g.Tube(U(9.8f),U(10.23f),.223f,Slate);
            for(int j=-1;j<=1;j++){
                g.At(V(1.83f*j,.994f,2.92f));
                for(int s=-1;s<=1;s+=2)g.Beam(V(s*.775f,-.97f,-.752f),V(s*.775f,.69f,-.727f),.077f,tan);
                g.rotation=Quaternion.Euler(45,0,0);
                g.Box(V(0,.031f,0),V(1.751f,.098f,2.41f),Pearl);
                for(int x=0;x<6;x++)for(int z=0;z<8;z++)
                    g.Box(V((x-2.5f)*.28f,.093f,(z-3.5f)*.29f),V(.267f,.03f,.279f),0x233c5c);
            }
            return g;
        }
        static Geometry Buggy(){
            var g=new Geometry();int moss=0x4a5040;
            g.Box(U(.623f),V(1.89f,.386f,4.789f),moss);
            g.Box(V(0,1.05f,1.74f),V(1.85f,.48f,1.1f),moss);
            g.Box(V(0,1.03f,-1.74f),V(1.93f,.43f,1.28f),Ink);
            for(int i=-6;i<=6;i++)g.Box(V(.066f*i,.949f,2.306f),V(.038f,.429f,.074f),Ink);
            g.Box(V(0,.62f,2.489f),V(2.012f,.169f,.179f),Slate);
            g.Box(V(0,1.32f,1.67f),V(.875f,.054f,.602f),Slate);
            for(int j=-3;j<=3;j++)g.Box(V(j*.102f,1.352f,1.67f),V(.049f,.023f,.564f),Ink);
            g.Box(V(0,1.316f,1.087f),V(1.583f,.24f,.328f),Ink);
            for(int j=-3;j<=3;j++)g.Box(V(j*.204f,1.361f,.912f),V(.163f,.105f,.04f),0x519199);
            for(int s=-1;s<=1;s+=2){
                g.Beam(V(s*.951f,.46f,-1.037f),V(s*.951f,.46f,1.05f),.112f,Slate);
                g.Box(V(s*.828f,1.149f,-2.435f),V(.219f,.124f,.059f),Lit(0xfc5431));
                g.Beam(V(s*.828f,1.123f,-1.28f),V(s*.828f,2.8f,-1.47f),.026f,Ink);
                g.Beam(V(s*.951f,.89f,1.29f),V(s*.92f,1.369f,2.13f),.083f,moss);
                g.Beam(V(s*.938f,.924f,1.18f),V(s*.919f,.603f,.63f),.085f,moss);
                g.Beam(V(s*.833f,1.67f,1.16f),V(s*1.17f,1.661f,1.181f),.048f,Ink);
                g.Box(V(s*1.12f,1.704f,1.15f),V(.177f,.245f,.088f),Slate);
                for(int t=-1;t<=1;t+=2){
                    g.Box(V(s*.516f,1.581f,t*.53f-.37f),V(.366f,.23f,.155f),0x353534);
                    g.Box(V(s*.45f+t*.268f,1.44f,-1.76f),V(.062f,.612f,1.125f),0x50432d);
                    for(int i=0;i<9;i++){
                        float a=i*2*PI/9;
                        g.Tube(V(s*1.291f,.483f+.18f*Cos(a),t*1.65f+.18f*Sin(a)),V(s*1.311f,.483f+.18f*Cos(a),t*1.65f+.18f*Sin(a)),.034f,Alloy,7);
                    }
                    g.Tube(V(s*1.297f,.483f,t*1.65f),V(s*1.341f,.483f,t*1.65f),.111f,Ink,12);
                }
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(V(.45f*s,1.44f,-1.76f),V(.85f,.517f,1.055f),s>0?0x998d73:Slate);
                g.Box(V(.45f*s,1.716f,-1.76f),V(.88f,.046f,1.09f),Ink);
                g.Beam(V(s*.907f,1.28f,1.52f),V(s*.823f,2.13f,.65f),.081f,Ink);
                g.Beam(V(s*.823f,2.13f,.65f),V(s*.823f,2.13f,-1.17f),.081f,Ink);
                g.Beam(V(s*.823f,2.13f,-1.17f),V(s*.907f,1.28f,-1.56f),.081f,Ink);
                g.Beam(V(s*.903f,.74f,-1.17f),V(s*.823f,2.13f,-1.17f),.081f,Ink);
                g.Beam(V(s*.91f,.85f,1.28f),V(s*.91f,1.04f,-1.17f),.08f,Ink);
                for(int k=-1;k<=1;k+=2){
                    float z=k*1.65f;
                    g.Box(V(s*.507f,1.11f,k*.536f-.26f),V(.595f,.838f,.219f),Ink,Quaternion.Euler(-12,0,0));
                    g.Tube(V(.814f*s,.483f,z),V(1.248f*s,.483f,z),.48f,Ink,20);
                    g.Tube(V(1.25f*s,.483f,z),V(1.297f*s,.483f,z),.305f,Slate,14);
                    for(int j=0;j<20;j++){float a=j*PI/10;
                        g.Box(V(1.03f*s,.483f+.47f*Cos(a),z+.47f*Sin(a)),V(.46f,.07f,.094f),0x202121,Quaternion.Euler(j*18,0,0));}
                    g.Box(V(.916f*s,1.074f,z),V(.65f,.09f,1.41f),moss);
                }
                g.Box(V(.643f*s,1.08f,2.31f),V(.38f,.178f,.055f),Lit(0xffedc8));
            }
            for(int j=0;j<3;j++)g.Box(V(0,2.13f,.65f-j*.91f),V(1.73f,.08f,.08f),Ink);
            return g;
        }
        static Transform Spinner(Transform t,Vector3 at,float r,bool vertical,Material mat){
            var g=new Geometry();
            g.Box(Vector3.zero,V(r*2,.028f,r*.067f),Ink);
            for(int s=-1;s<=1;s+=2)g.Box(V(s*r*.96f,0,0),V(r*.079f,.032f,r*.068f),Alloy);
            var p=g.Make("Rotor",mat,t).transform;p.localPosition=at;
            if(vertical)p.localRotation=Quaternion.Euler(90,0,0);
            return p;
        }
        public static Transform Build(int index,Transform parent,Material mat,List<Transform> spin)
        {
            var g=index==0?Helicopter():index==1?Sail():index==4?Solar():index==5?Buggy():Sub(index==3);
            var t=g.Make("Illustrative model",mat,parent).transform;
            if(index==0){
                spin.Add(Spinner(t,U(.49f),1.98f,false,mat));
                var tail=Spinner(t,V(-.064f,.214f,-2.165f),.302f,true,mat);
                tail.localRotation=Quaternion.Euler(0,0,90);spin.Add(tail);
            }
            if(index==1)for(int k=-1;k<=1;k+=2)spin.Add(Spinner(t,V(1.54f*k,0,1.046f),1.016f,true,mat));
            if(index==2)spin.Add(Spinner(t,Z(-3),.357f,true,mat));
            return t;
        }
        public static Geometry Drone(bool wide)
        {
            var g=new Geometry();
            g.Tube(Z(-.91f),Z(.59f),.421f,C,10,.33f,.72f);
            g.Tube(Z(.59f),Z(.824f),.335f,Ink,10,.207f,.73f);
            g.Box(V(0,0,.841f),V(.31f,.078f,.077f),Lit(0xff3427));
            for(int s=-1;s<=1;s+=2){
                if(wide){
                    Blade(g,V(0,0,0),V(s*2.23f,.176f,-.682f),1.53f,.175f,Slate);
                    g.Beam(V(2.11f*s,.21f,-.643f),V(2.17f*s,.777f,-.946f),.084f,0xc74427,.35f);
                }else for(int t=-1;t<=1;t+=2){
                    Vector3 at=V(1.02f*s,.215f,.9f*t);
                    g.Beam(Z(.28f*t),at,.145f,C);g.Tube(at-U(.13f),at+U(.114f),.155f,Ink);
                    for(int j=0;j<20;j++){
                        float a=j*PI*.1f,b=(j+1)*PI*.1f;
                        g.Beam(at+V(Cos(a),0,Sin(a))*.61f,at+V(Cos(b),0,Sin(b))*.61f,.068f,j<5?0xe74725:Ink);
                    }
                    g.Box(at+U(.128f),V(1.17f,.026f,.073f),Slate,Quaternion.Euler(0,t*s*42,0));
                }
            }
            return g;
        }
    }
}
