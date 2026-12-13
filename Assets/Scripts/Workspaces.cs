using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;
namespace Dustfall
{
    public sealed partial class ChapterWorld
    {
        public readonly Transform[,] tiles=new Transform[3,3];
        public readonly Transform[] arms=new Transform[6];
        public Transform shuttle;
        static float Ridge(float x,int scene){
            return .57f+.25f*Sin(x*(1.83f+scene*.61f)+.73f*scene)+.114f*Cos(x*4.91f+scene)+.031f*Cos(x*20);
        }
        void Camp(){
            var g=new Geometry();
            // A timber shelter above a pine valley.
            g.Tube(Y(-3.5f),Y(-.18f),72,0x5c6148,64,41);
            for(int j=0;j<335;j++){
                float a=j*2.401f,radius=Random.Range(7.2f,43f);
                g.At(V(Cos(a)*radius,-.38f,Sin(a)*radius),j);
                float h=Random.Range(2.84f,8.5f);
                g.Tube(Y(0),Y(h*.9f),.079f,0x58422c,8);
                for(int k=0;k<8;k++){
                    float r=h*(.142f-.014f*k);
                    float yy=h*(.22f+.096f*k);
                    int green=Tint(0x2f5344,.79f+k*.049f+Random.Range(-.21f,.18f));
                    g.Tube(Y(yy),Y(yy+.16f*h),r,green,7,.021f);
                    for(int b=0;b<6;b++){
                        float theta=k*.63f+b*1.0472f;
                        float reach=r*Random.Range(1,1.56f);
                        var tip=V(Cos(theta)*reach,yy-Random.Range(.01f,.24f),Sin(theta)*reach);
                        var width=V(Sin(theta),0,-Cos(theta))*.49f*r;
                        g.Quad(tip,Y(yy)+width,Y(yy+.13f*h),Y(yy)-width,green);
                    }
                }
            }
            g.At(Vector3.zero);
            for(int j=-16;j<=16;j++)g.Box(V(j*.277f,-.092f,0),V(.272f,.164f,8),Tint(0x796552,Random.Range(.79f,1.1f)));
            for(int s=-1;s<=1;s+=2){
                for(int q=-1;q<=1;q+=2){
                    g.Box(V(s*3.81f,2,q*3.28f),V(.118f,4,.118f),Metal);
                    g.Box(V(s*1.89f,.51f,q*.78f),V(.12f,1.04f,.12f),Ink);
                }
                g.Box(V(1.986f*s,4.46f,0),V(4.23f,.087f,7.58f),0x94866c,Quaternion.Euler(0,0,-s*13));
                g.Beam(V(3.81f*s,2,-3.28f),V(3.81f*s,3.97f,-1.19f),.086f,Metal);
                g.Box(V(3.81f*s,3.98f,0),V(.152f,.17f,7),Ink);
            }
            g.Box(Y(1.061f),V(4.48f,.164f,1.94f),0x776959);
            g.Box(Y(1.139f),V(4.4f,.036f,1.89f),0xa39783);
            g.Box(Y(1.34f),V(3.3f,.36f,1.6f),0x4f5848);
            g.Box(Y(1.50f),V(3.35f,.104f,1.62f),Ink);
            g.Box(V(0,2.238f,.485f),V(3.39f,1.68f,.302f),0x535e4d);
            g.Box(V(0,2.243f,.329f),V(3.28f,1.54f,.066f),Ink);
            var guides=new[]{new Geometry(),new Geometry(),new Geometry()};
            for(int k=-1;k<=1;k++){
                g.Box(V(k*1.034f,2.263f,.286f),V(.996f,1.287f,.07f),Metal);
                g.Box(V(k*1.034f,2.263f,.244f),V(.94f,1.21f,.034f),0x112533);
                for(int j=0;j<9;j++)g.Box(V(k*1.034f,1.79f+j*.119f,.22f),V(.92f,.006f,.006f),0x265465);
                for(int j=-4;j<=4;j++)g.Box(V(k*1.034f+j*.103f,2.26f,.22f),V(.005f,1.15f,.006f),0x265465);
                for(int j=0;j<11;j++)g.Box(V(k*1.034f-.37f+j*.075f,2.78f,.207f),V(.058f,.036f,.012f),j<6?Lit(Ice):Metal);
                for(int j=0;j<3;j++)g.Box(V(k*1.034f-.041f*k+j*.04f,1.673f,.206f),V(.016f,.063f,.018f),j<=k+1?Lit(Tan):Ink);
                for(int scene=0;scene<3;scene++){
                    var screen=new Geometry();
                    for(int j=0;j<43;j++){
                        float x=(j-21)*.021f;
                        float h=Ridge(k*1.034f+x,scene)-.58f;
                        screen.Box(V(x,h*.5f-.241f,0),V(.02f,.48f+h,.02f),Tint(0x278592,1+.16f*Sin(j*.87f)));
                        screen.Box(V(x,h,.0f),V(.021f,.027f,.039f),Lit(Ice));
                        screen.Box(V(x,h-.126f,-.014f),V(.021f,.011f,.015f),0x90a47e);
                        if(j%3==0){
                            var guide=new Vector3((k*1.034f)+x,2.26f+h,.145f);
                            var guideDots=guides[scene];
                            guideDots.Box(guide,V(.021f,.044f,.013f),Lit(0xffefb0));
                        }
                    }
                    tiles[scene,k+1]=Spawn(screen,"Topographic illustration",null,false);
                }
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(V(s*1.59f,1.305f,0),V(.18f,.36f,1.673f),Ink);
                g.Box(V(s*1.63f,2.275f,.46f),V(.174f,1.64f,.422f),Ink);
                g.Box(V(s*.951f,1.35f,-.813f),V(.18f,.261f,.072f),Metal);
                g.Box(V(s*.951f,1.37f,-.864f),V(.131f,.114f,.036f),Tan);
                g.Box(V(s*.483f,1.34f,-.883f),V(.094f,.081f,.18f),Metal);
                for(int k=0;k<5;k++)g.Box(V(1.28f*s,1.574f,-.5f+.134f*k),V(.324f,.051f,.089f),Metal);
            }
            g.Box(V(0,1.34f,-.95f),V(1.02f,.091f,.092f),Ink);
            for(int k=0;k<5;k++)for(int j=-8;j<=8;j++)g.Box(V(j*.113f,1.578f,.14f-.121f*k),V(.098f,.06f,.1f),j==8?0xe27534:0x404648);
            g.Box(V(0,1.57f,-.603f),V(.681f,.046f,.298f),Metal);
            for(int j=0;j<28;j++)g.Box(V(-1.42f+j*.104f,3.092f,.487f),V(.069f,.04f,.282f),Metal);
            g.Tube(V(1.926f,1.158f,.509f),V(1.926f,1.862f,.509f),.141f,0xbc6d37,20);
            g.Tube(V(1.926f,1.862f,.509f),V(1.926f,1.94f,.509f),.143f,Ink,20);
            for(int j=0;j<3;j++)team[j]=Spawn(guides[j],"Contour guide",null,false);
            Spawn(g,"Illustrative modular workstation");
            hero.position=V(0,2.14f,0);
        }
        void Depot(){
            var g=new Geometry();
            g.Box(Y(-.143f),V(48,.27f,47),0x53606b);
            for(int k=-8;k<=8;k++){
                g.Box(V(k*2,0,0),V(.022f,.017f,35),Ink);
                g.Box(V(0,0,k*2),V(35,.017f,.022f),Ink);
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(V(0,6,18*s),V(42,13,.41f),Ink);
                g.Box(V(20*s,6,0),V(.46f,13,37),Ink);
                for(int i=-4;i<=4;i++){
                    float z=i*4;
                    g.Box(V(s*16,5,z),V(.44f,10,.48f),Metal);
                    g.Box(V(0,10,z),V(35,.42f,.41f),Metal);
                    g.Box(V(0,9.743f,z),V(28,.076f,.22f),Lit(0xfff2ce));
                    for(int j=-2;j<=2;j++){
                        g.Box(V(s*9,2.8f+j*1.22f,z),V(3.72f,.14f,3.92f),0xc65c25);
                        g.Box(V(s*9,3.381f+j*1.22f,z),V(2.87f,.91f,3.34f),j%2==0?0x968261:Metal);
                    }
                    g.Box(V(s*7.21f,3,z-1.92f),V(.16f,6,.18f),Ink);
                    g.Box(V(s*6.21f,.018f,z),V(.078f,.032f,3.48f),Tan);
                }
            }
            for(int k=0;k<3;k++){
                float x=3.4f*(k-1);
                g.Box(V(x,2.76f,9.45f),V(3.36f,5.55f,1.01f),0x27343e);
                for(int j=0;j<14;j++)g.Box(V(x,.19f+.282f*j,8.92f),V(3.04f,.261f,.114f),0x485560);
                g.Box(V(x,4.03f,8.83f),V(3.12f,.132f,.185f),Lit(tones[k]));
                string[] digits={"0110000","1101101","1111001"};
                for(int b=0;b<7;b++)if(digits[k][b]=='1'){
                    float xx=b==1||b==2?.256f:b==4||b==5?-.256f:0;
                    float yy=b==0?.52f:b==3?-.52f:b==6?0:b==1||b==5?.26f:-.26f;
                    g.Box(V(x+xx,4.81f+yy,8.87f),xx==0?V(.56f,.082f,.061f):V(.082f,.54f,.061f),Lit(Pearl));
                }
                for(int s=-1;s<=1;s+=2){
                    g.Box(V(x+s*1.08f,.56f,5.25f),V(.172f,1.12f,7.22f),Metal);
                    g.Box(V(x+s*1.08f,1.124f,5.25f),V(.138f,.068f,7.22f),Lit(tones[k]));
                }
                for(int j=0;j<32;j++)g.Tube(V(x-.97f,.98f,1.82f+.22f*j),V(x+.97f,.98f,1.82f+.22f*j),.099f,Metal,10);
                var parcel=new Geometry();
                parcel.Box(Y(.62f),V(1.54f,1.24f,1.49f),0xb29062);
                for(int s=-1;s<=1;s+=2)parcel.Box(V(.504f*s,.643f,0),V(.105f,1.29f,1.54f),Ink);
                parcel.Box(Y(.688f),V(1.59f,.321f,1.56f),Lit(tones[k]));
                parcel.Box(Y(1.253f),V(.466f,.075f,1.514f),Lit(tones[k]));
                for(int i=0;i<=k;i++)parcel.Box(V((i-k*.5f)*.155f,.7f,-.8f),V(.084f,.196f,.054f),Ink);
                parcels[k]=Spawn(parcel,"Relief parcel");
                var sleeve=new Geometry();
                sleeve.Box(Y(.68f),V(1.614f,.37f,1.65f),0xcacdc5);
                sleeve.Box(Y(1.26f),V(.51f,.096f,1.553f),0xcacdc5);
                for(int i=0;i<(k+1)%3+1;i++){
                    float d=(i-((k+1)%3)*.5f)*.143f;
                    sleeve.Box(V(d,.68f,-.84f),V(.089f,.283f,.048f),Ink);
                    sleeve.Box(V(d,1.319f,0),V(.089f,.03f,1.15f),Ink);
                }
                returns[k]=Spawn(sleeve,"Return label");returns[k].SetParent(parcels[k],false);
            }
            for(int s=-1;s<=1;s+=2){
                g.Box(V(s*1.16f,.48f,-5.76f),V(.18f,.96f,8.44f),Metal);
                g.Box(V(0,.12f,s*1.06f),V(9,.24f,.196f),Ink);
            }
            for(int i=0;i<38;i++)g.Tube(V(-1.09f,.98f,-9.68f+i*.22f),V(1.09f,.98f,-9.68f+i*.22f),.1f,Metal,10);
            for(int i=0;i<6;i++){
                var mount=V(i%2==0?-5.75f:5.75f,0,(i/2-1)*5.2f);
                g.At(mount);g.Tube(Y(0),Y(.85f),.85f,Ink,24,.69f);
                g.Tube(Y(.8f),Y(1.1f),.61f,0xf17d32,24);
                var a=new Geometry();
                a.Beam(Y(0),V(0,2.45f,-.61f),.62f,0xd05b24);
                a.Beam(V(0,2.48f,-.61f),V(0,2.65f,1.58f),.461f,0xdd7226);
                a.Tube(V(-.451f,2.45f,-.61f),V(.451f,2.45f,-.61f),.412f,Metal,24);
                a.Tube(V(0,2.68f,1.58f),V(0,1.66f,1.58f),.18f,Ink,16);
                a.Box(V(0,1.63f,1.58f),V(.93f,.19f,.752f),Metal);
                arms[i]=Spawn(a,"Packing arm");arms[i].position=mount+Y(1.1f);
            }
            Spawn(g,"Numbered receiving bays");
            g=new Geometry();
            g.Box(Y(.663f),V(2.32f,.81f,2.86f),Ink);
            for(int s=-1;s<=1;s+=2){
                g.Box(V(s*1.14f,1,0),V(.12f,.49f,2.8f),Tan);
                g.Box(V(0,.78f,s*1.435f),V(1.9f,.105f,.061f),Lit(Ice));
            }
            shuttle=Spawn(g,"Transfer carriage");
            hero.position=V(0,2,1.79f);
        }
    }
}
