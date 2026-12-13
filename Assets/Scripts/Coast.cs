using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;
using Random=UnityEngine.Random;

namespace Dustfall
{
    public sealed partial class ChapterWorld
    {
        public Transform[] swimmers;
        public Transform boat;
        public static readonly int[] tones={0xe96433,0x2bced8,0xffc32f};
        public static float Beacon(int k)=>-13+k*120;
        void Coast(){
            var g=new Geometry();
            // Wheelhouse, painted decks and rails. The rounded housing is the focus of the orbit.
            g.Loft(new[]{V(-1.52f,-.4f,-4.5f),V(-1.48f,-.4f,2.4f),V(0,-.4f,4.8f),V(1.48f,-.4f,2.4f),V(1.52f,-.4f,-4.5f)},
                new[]{V(-1.8f,.86f,-4.7f),V(-1.8f,.86f,2.72f),V(0,.86f,5.1f),V(1.8f,.86f,2.72f),V(1.8f,.86f,-4.7f)},0x293740);
            g.Box(Y(.91f),V(3.54f,.19f,5.4f),Pearl);
            g.Box(Y(1.69f),V(2.84f,1.63f,3.24f),0xb4bcbf);
            g.Box(Y(2.57f),V(3.07f,.19f,3.53f),0xdfe2db);
            for(int s=-1;s<=1;s+=2){
                for(int i=-1;i<=1;i++){
                    g.Box(V(i*.888f,1.97f,s*1.629f),V(.8f,.74f,.039f),Ink);
                    g.Box(V(i*.888f,1.97f,s*1.659f),V(.71f,.64f,.018f),0x254353);
                    g.Box(V(s*1.427f,1.97f,i*1.02f),V(.08f,.76f,.94f),Ink);
                    g.Box(V(s*1.472f,1.97f,i*1.02f),V(.02f,.67f,.85f),0x375265);
                }
                for(int j=-4;j<=2;j++)g.Tube(V(s*1.76f,.85f,j),V(s*1.76f,1.58f,j),.024f,Metal);
                g.Tube(V(s*1.76f,1.58f,-4),V(s*1.76f,1.58f,2),.029f,Pearl);
                g.Tube(V(s*1.76f,1.58f,2),V(0,1.58f,5),.027f,Pearl);
                g.Tube(V(s*1.26f,2.61f,1.33f),V(s*.5f,4.54f,1.33f),.052f,Metal);
                g.Tube(V(s*.66f,4.07f,1.33f),V(s*.66f,4.29f,1.33f),.059f,Lit(s<0?0xfc5126:0x49d291));
            }
            for(int i=0;i<3;i++)g.Tube(V(-1+i*.24f,3.36f+i*.59f,1.33f),V(1-i*.24f,3.36f+i*.59f,1.33f),.049f,Metal);
            g.Tube(Y(2.63f),Y(2.76f),.34f,Ink,48);
            g.Tube(Y(2.76f),Y(3.21f),.414f,0xbcbcb5,56);
            g.Tube(Y(2.87f),Y(2.881f),.416f,Metal,56);
            for(int i=0;i<10;i++){
                float a=PI*i/20,b=PI*(i+1)/20;
                g.Tube(Y(3.21f+.41f*Sin(a)),Y(3.21f+.41f*Sin(b)),.414f*Cos(a),0xbcbcb5,56,.414f*Cos(b));
            }
            g.Box(V(0,3.218f,-.401f),V(.332f,.442f,.073f),Pearl,Quaternion.Euler(-12,0,0));
            g.Box(V(0,3.222f,-.439f),V(.279f,.374f,.026f),0x202838,Quaternion.Euler(-12,0,0));
            for(int j=0;j<20;j++){
                float a=j*PI/10;g.Box(V(.415f*Cos(a),2.95f,.415f*Sin(a)),Vector3.one*.021f,Metal);
            }
            boat=Spawn(g,"Wheelhouse and curved housing");
            for(int k=0;k<3;k++){
                g=new Geometry();
                var at=Quaternion.Euler(0,Beacon(k),0)*Vector3.forward*(35+5*k);
                for(int j=0;j<43;j++){
                    float a=Random.Range(0,6.28f),r=Random.Range(2,10f);
                    Boulder(g,V(r*.83f*Cos(a),-.24f,r*.83f*Sin(a)),Random.Range(1.15f,2.6f),Random.Range(1.6f,3.32f),Tint(0x6a6150,Random.Range(.61f,1.16f)));
                }
                g.At(Vector3.zero);
                g.Tube(Y(-.2f),Y(2.68f),5.41f,0x676456,18,3.67f);
                for(int j=0;j<6;j++)g.Tube(Y(2.65f+j*1.65f),Y(4.3f+j*1.65f),1.67f-j*.13f,j%2==1?tones[k]:Pearl,32,1.54f-j*.13f);
                g.Tube(Y(12.55f),Y(12.91f),1.53f,Ink,32);
                g.Tube(Y(12.91f),Y(14.24f),.77f,Lit(0xffdf9a),12);
                g.Tube(Y(14.24f),Y(15.1f),1.19f,tones[k],16,.16f);
                for(int j=0;j<16;j++){
                    g.At(Vector3.zero,j*22.5f);
                    g.Box(V(0,13.27f,1.36f),V(.056f,.83f,.059f),Metal);
                    g.Box(V(0,13.71f,1.36f),V(.56f,.06f,.066f),Metal);
                    if(j%2==0)g.Box(V(0,13.56f,.79f),V(.072f,1.4f,.079f),Ink);
                }
                g.At(V(3,2.42f,1),35);Cabin(g,3.7f,2.86f,3.2f);
                Spawn(g,"Striped lighthouse").position=at;Foreshore(at,8.3f);
            }
            swimmers=new Transform[7];
            for(int j=0;j<swimmers.Length;j++){
                g=new Geometry();
                for(int s=-1;s<=1;s+=2){
                    g.Quad(V(0,0,.16f),V(.51f*s,.18f,.05f),V(.51f*s,.17f,-.17f),V(0,0,-.18f),Pearl);
                    g.Quad(V(.51f*s,.18f,.05f),V(1.03f*s,.13f,-.31f),V(1.03f*s,.13f,-.32f),V(.51f*s,.17f,-.17f),Pearl);
                }
                g.Tube(V(0,0,-.32f),V(0,.04f,.36f),.082f,Pearl,7,.044f);
                swimmers[j]=Spawn(g,"Gull");
            }
        }
        Transform Fish(int stripe){
            var g=new Geometry();
            int baseColor=stripe;
            float[] rad={.02f,.114f,.18f,.21f,.212f,.17f,.11f,.036f};
            for(int j=0;j<7;j++)
                g.Tube(V(0,0,.318f-j*.092f),V(0,0,.226f-j*.092f),rad[j]*.51f,
                    j==2||j==5?Pearl:baseColor,12,rad[j+1]*.51f,1.81f);
            g.Tube(V(0,0,-.31f),V(0,0,-.52f),.017f,baseColor,8,.042f,3.7f);
            for(int s=-1;s<=1;s+=2){
                g.Box(V(s*.072f,.045f,.193f),Vector3.one*.047f,Ink);
                g.Beam(V(s*.06f,0,.025f),V(s*.194f,-.074f,-.124f),.072f,baseColor,.018f);
            }
            return Spawn(g,"Reef fish");
        }
        void Reef(){
            var g=new Geometry();
            g.Tube(V(-2.9f,0,0),V(2.9f,0,0),.573f,0x1c222a,64);
            for(int s=-1;s<=1;s+=2){
                g.Tube(V(2.08f*s,0,0),V(2.28f*s,0,0),.594f,0xb3b6bb,48);
                g.Tube(V(2.92f*s,0,0),V(3.17f*s,0,0),.548f,Ink,48,.326f);
                g.Tube(V(2.85f*s,0,0),V(2.926f*s,0,0),.579f,Metal,48);
                g.Box(V(1.63f*s,-.576f,0),V(.38f,.34f,1.32f),Metal);
                g.Box(V(1.63f*s,-1.4f,0),V(.31f,1.55f,1.18f),Ink);
                g.Tube(V(s*3.163f,0,0),V(s*3.214f,0,0),.29f,Metal,32);
                g.Tube(V(s*3.209f,0,0),V(s*3.24f,0,0),.259f,0x111722,32);
                g.Tube(V(s*.885f,0,0),V(s*.902f,0,0),.576f,0x111722,56);
                g.Tube(V(s*2.259f,0,0),V(s*2.292f,0,0),.6f,Metal,56);
                for(int j=0;j<18;j++){
                    float a=j*PI/9;
                    g.Box(V(2.18f*s,.593f*Sin(a),.593f*Cos(a)),Vector3.one*.045f,Ink);
                }
            }
            Spawn(g,"Banded cylinder on exhibit stand").position=Y(-.94f);
            hero.position=Y(-.91f);
            g=new Geometry();
            int[] coral={0xd44d37,0xf68432,0xbf5081,0xd9a83e,0xe8604a,0x34a995};
            for(int j=0;j<184;j++){
                float a=j*2.39f,r=Random.Range(1.53f,17f);
                float x=Cos(a)*r,z=Sin(a)*r;
                if(Abs(x)<3.4f&&Abs(z)<1.1f)continue;
                g.At(V(x,Depth(x,z)-.13f,z),j*66);
                int col=coral[j%6];
                float height=Random.Range(.35f,1.36f);
                for(int b=-2;b<=2;b++){
                    var h=V(.135f*b,height*(1-.08f*b*b),Random.Range(-.16f,.16f));
                    g.Tube(Y(0),h,.09f,col,6,.044f);
                    for(int k=-1;k<=1;k+=2)g.Tube(h*.64f,h+V(.154f*k,.083f,.06f*k),.047f,col,6,.023f);
                }
            }
            Spawn(g,"Sea fans");
            swimmers=new Transform[38];
            for(int k=0;k<swimmers.Length;k++){
                swimmers[k]=Fish(k%3==0?0x33c7d9:0xc2cdcb);
                swimmers[k].localScale=Vector3.one*Random.Range(.38f,.78f);
            }
        }
    }
}
