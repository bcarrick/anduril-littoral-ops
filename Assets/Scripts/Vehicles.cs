using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;

namespace Dustfall
{
    public static class Vehicles
    {
        const int Dark=0x161921, Iron=0x48494c, Rim=0x727578, Amber=0xff9e32, Red=0xff442a;
        static Vector3[] Section(float z,float width,float rise,float y)
        {
            return new []{V(-width,y,z),V(-.8f*width,y+.54f*rise,z),V(-.42f*width,y+.94f*rise,z),
                V(.42f*width,y+.94f*rise,z),V(.8f*width,y+.54f*rise,z),V(width,y,z),
                V(.64f*width,y-.58f*rise,z),V(-.64f*width,y-.58f*rise,z)};
        }
        public static Geometry Flyer(int id)
        {
            int trim=Fleet.Trim[id],paint=Fleet.Hull[id],edge=Tint(paint,1.32f);
            Geometry g=new Geometry();
            float nose=3.45f+(id%3)*.37f, sweep=-2.34f+(id%5)*.36f, span=4.55f+(id%4)*.26f;
            var snout=Section(nose,.18f,.09f,-.23f);
            var deck=Section(.35f,1.17f,.58f,.0f);
            var back=Section(-1.87f,1.07f,.48f,.04f);
            var lip=Section(-2.26f,.72f,.194f,.125f);
            g.Loft(snout,deck,paint);g.Loft(deck,back,paint);g.Loft(back,lip,edge);
            g.Box(V(0,.134f,-2.28f),V(1.32f,.117f,.08f),Dark);
            g.Box(V(0,.137f,-2.327f),V(.87f,.049f,.018f),Lit(trim));
            for(int k=0;k<12;k++)g.Box(V(0,.565f-k*.004f,.24f-.115f*k),V(.55f,.045f,.064f),Dark);
            for(int s=-1;s<=1;s+=2){
                g.Beam(V(.078f*s,-.13f,nose-.05f),V(.46f*s,.555f,.35f),.033f,edge);
                g.Beam(V(.48f*s,.545f,.33f),V(.42f*s,.502f,-1.84f),.022f,Rim);
                g.Beam(V(.69f*s,.44f,.33f),V(.61f*s,.409f,-1.84f),.055f,Dark);
                for(int k=0;k<5;k++)g.Box(V((.75f+.08f*k)*s,.36f-.03f*k,-1.32f),V(.039f,.024f,.29f),k==0?trim:0xd8d9ce,Quaternion.Euler(0,12*s,-21*s));
                // Tapered swept wings with inset seams and matching identification bands.
                Vector3 Wing(float f,float t,float height){
                    float x=Lerp(.75f,span,f),z=Lerp(Lerp(1.73f,-1.94f,t),Lerp(sweep+.99f,sweep,t),f);
                    return V(s*x,.03f+f*f*.3f+height*Lerp(.258f,.053f,f),z);
                }
                float[] cuts={0,.26f,.30f,.62f,.85f,.918f,1};
                float[] cross={0,.15f,.65f,.79f,1};
                float[] profile={0,.81f,1,.78f,0};
                for(int i=0;i<cuts.Length-1;i++) for(int k=0;k<4;k++){
                    float a=cuts[i],b=cuts[i+1],c=cross[k],d=cross[k+1],h=profile[k],j=profile[k+1];
                    int color=i==4?trim:k==0?edge:k==3?Tint(paint,.73f):i==1?Dark:paint;
                    var p=Wing(a,c,h);var r=Wing(b,c,h);var t=Wing(b,d,j);var u=Wing(a,d,j);
                    g.Quad(p,r,t,u,color);
                    g.Quad(Wing(a,d,-j),Wing(b,d,-j),Wing(b,c,-h),Wing(a,c,-h),color);
                    if(k>0)g.Beam(p,r,.017f,Dark);
                    if(i>0)g.Beam(p,u,.013f,Dark);
                }
                for(int j=0;j<(id%3==0?2:1);j++){
                    float x=span-j*.18f;
                    g.Loft(new[]{V(s*x,.29f,sweep+.95f),V(s*x,.29f,sweep-.03f),V(s*(x-.065f),.29f,sweep-.03f),V(s*(x-.065f),.29f,sweep+.95f)},
                        new[]{V(s*(x+.35f),1.35f,sweep-.41f),V(s*(x+.4f),1.45f,sweep-.78f),V(s*(x+.38f),1.45f,sweep-.78f),V(s*(x+.33f),1.35f,sweep-.41f)},paint);
                }
                g.Beam(Wing(.942f,.68f,1),Wing(.99f,.68f,1),.049f,Lit(trim));
                float ex=s*1.58f;
                g.Tube(V(ex,.37f,1.05f),V(ex,.38f,-1.69f),.535f,edge,20,.554f,.73f);
                g.Tube(V(ex,.37f,1.06f),V(ex,.37f,1.12f),.479f,Dark,20,-1,.66f);
                g.Box(V(ex,.36f,1.13f),V(.8f,.043f,.026f),Lit(trim));
                g.Tube(V(ex,.38f,-1.7f),V(ex,.37f,-2.03f),.56f,Iron,20,.445f,.73f);
                for(int j=0;j<3;j++)g.Tube(V(ex,.38f,-1.69f-j*.09f),V(ex,.38f,-1.73f-j*.09f),.569f-j*.03f,Dark,20,-1,.742f);
                g.Tube(V(ex,.37f,-2.04f),V(ex,.37f,-2.12f),.412f,Dark,20,-1,.73f);
                g.Tube(V(ex,.37f,-2.125f),V(ex,.37f,-2.14f),.319f,Lit(trim),20,-1,.65f);
                g.Tube(V(ex,.37f,-2.14f),V(ex,.37f,-2.155f),.22f,Lit(0xfff7de),20,-1,.65f);
                for(int j=0;j<9;j++)g.Box(V(ex,.785f,-1.21f+j*.105f),V(.36f,.026f,.064f),Dark);
                for(int j=0;j<3;j++)g.Box(V(ex,.777f,.5f+j*.085f),V(.2f,.027f,.044f),trim);
                if(id%2==1)g.Beam(V(s*2.32f,.22f,-1.35f),V(s*2.58f,1.25f,-2.03f),.118f,paint,.58f);
            }
            return g;
        }
        public static readonly string[] Classes={"Rattler","Bulwark","Howitzer","Hauler","Colossus","Gnat","Moth"};
        public static Geometry Foe(int type)
        {
            var g=new Geometry();
            bool tracked=type==1||type==4;
            int hull=new[]{0x837154,0x615e54,0x777770,0x716047,0x484447}[type];
            float wide=tracked?1.84f:1.36f, length=type==0?2.34f:3.32f;
            int wheels=tracked?7:type==0?2:3;
            g.Box(V(0,.91f,0),V(wide*1.89f,.72f,length*2),hull);
            g.Box(V(0,.53f,0),V(wide*1.34f,.54f,length*1.78f),Dark);
            for(int s=-1;s<=1;s+=2){
                float x=wide*s;
                if(tracked){
                    g.Box(V(x,.54f,0),V(.86f,1,length*2),Dark);
                    for(int k=0;k<25;k++)g.Box(V(x,.58f,(k-12)*.277f),V(.89f,1.1f,.125f),0x2b292a);
                    g.Box(V(x,1.18f,0),V(.92f,.16f,6.88f),hull);
                    for(int k=0;k<6;k++)g.Box(V(x+s*.39f,1.04f,(k-2.5f)*1.1f),V(.21f,.55f,1.013f),k==4?Red:hull);
                }
                for(int k=0;k<wheels;k++){
                    float z=Lerp(-length+.63f,length-.63f,(float)k/(wheels-1));
                    g.Tube(V(x-.42f*s,.54f,z),V(x+.46f*s,.54f,z),tracked?.46f:.61f,Dark,14);
                    g.Tube(V(x+.46f*s,.54f,z),V(x+.49f*s,.54f,z),.32f,Iron,12);
                    g.Tube(V(x+.49f*s,.54f,z),V(x+.5f*s,.54f,z),.146f,Dark,8);
                    if(!tracked)g.Box(V(x,1.24f,z),V(.94f,.155f,1.47f),hull);
                }
                g.Box(V(x*.81f,.97f,length+.02f),V(.5f,.19f,.15f),Lit(0xffdc9f));
                g.Box(V(x*.74f,1.3f,-length+.21f),V(.5f,.135f,.19f),Lit(Red));
                g.Beam(V(x*.75f,1.2f,-length+.26f),V(x*.74f,2.92f,-length+.59f),.034f,Dark);
            }
            g.Box(V(0,.54f,length+.14f),V(wide*2,.28f,.33f),Iron);
            for(int k=-4;k<=4;k++)g.Box(V(k*.14f,.998f,length+.021f),V(.091f,.47f,.04f),Dark);
            if(!tracked){
                float cab=type==0?-.26f:1.66f, l=type==0?2.65f:1.75f;
                g.Box(V(0,1.65f,cab),V(2.65f,1.08f,l),hull);
                g.Box(V(0,1.9f,cab),V(2.69f,.702f,l+.067f),0x212936);
                for(int s=-1;s<=1;s+=2) for(int k=-1;k<=1;k++)g.Box(V(1.32f*s,1.95f,cab+(l*.5f-.04f)*k),V(.12f,.84f,.105f),hull);
                g.Box(V(0,2.33f,cab),V(2.8f,.18f,l+.18f),hull);
                g.Box(V(0,2.47f,cab+.45f),V(1.4f,.13f,.25f),Lit(Red));
                if(type==3){
                    g.Box(V(0,1.97f,-1.2f),V(2.94f,1.56f,3.68f),hull);
                    for(int k=-2;k<=2;k++)g.Box(V(0,1.99f,-1.2f+k*.8f),V(2.99f,1.66f,.11f),k==1?Red:Iron);
                }
            }
            if(tracked||type==2){
                float z=tracked?.12f:-1.38f;
                g.Tube(V(0,1.22f,z),V(0,2.24f,z),1.71f,hull,8,1.35f);
                g.Tube(V(-.56f,2.24f,z-.22f),V(-.56f,2.39f,z-.22f),.51f,Iron);
                g.Box(V(0,2.32f,z+.61f),V(1.74f,.16f,.34f),Lit(Red));
                for(int s=-1;s<=1;s+=2){
                    g.Box(V(s*1.27f,1.99f,z),V(.36f,.47f,1.86f),hull);
                    g.Box(V(s*1.28f,2.24f,z),V(.36f,.06f,.53f),Red);
                }
                for(int j=0;j<(type==4?2:1);j++){
                    float x=type==4?j*1.2f-.6f:0;
                    var origin=V(x,1.87f,z+1);var tip=V(x,type==2?4.3f:2.2f,z+5.27f);
                    g.Tube(origin,tip,.186f,hull,10);g.Tube(Vector3.Lerp(origin,tip,.84f),tip,.23f,Dark,10);
                }
            }
            return g;
        }
    }
}
