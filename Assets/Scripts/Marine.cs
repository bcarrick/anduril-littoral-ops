using UnityEngine;
using static Dustfall.Geometry;
using static UnityEngine.Mathf;

namespace Dustfall
{
    public partial class Game
    {
        Camera reflection;
        RenderTexture reflectedSea;
        Texture2D wind;
        bool AtSea=>chapter==1||chapter==3||chapter==8;
        // A tile of overlapping periodic wave slopes. Integer wave counts ensure seamless mip levels.
        Texture2D MakeSeaSlopes(){
            const int n=512;
            var rng=new System.Random(8203);
            var pixels=new Color[n*n];
            float[] s=new float[n];
            for(int k=0;k<86;k++){
                float a=(float)rng.NextDouble()*PI*2;
                float radius=Pow(1.055f,k)*2;
                int dx=RoundToInt(Cos(a)*radius),dy=RoundToInt(Sin(a)*radius);
                float phase=(float)rng.NextDouble()*PI*2;
                for(int j=0;j<n;j++)s[j]=Cos(2*PI*j/n+phase);
                float amp=.034f*Pow(radius,-.135f);
                float ax=amp*dx/radius,ay=amp*dy/radius;
                for(int j=0,i=0;j<n;j++)for(int m=0;m<n;m++,i++){
                    float v=s[(m*dx+j*dy)&(n-1)];
                    pixels[i].r+=ax*v;pixels[i].g+=ay*v;
                    pixels[i].b+=amp*v*.76f;
                }
            }
            for(int j=0;j<n*n;j++)pixels[j]+=new Color(.5f,.5f,.5f,1);
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=5};
            tex.SetPixels(pixels);tex.Apply(true,true);return tex;
        }
        void BindWater(){
            if(!wind)wind=MakeSeaSlopes();
            liquid.SetTexture("_Wind",wind);ocean.SetTexture("_Wind",wind);
            field.paint.SetTexture("_Wind",wind);
            liquid.SetFloat("_Sea",AtSea?1:0);
            liquid.SetFloat("_Coast",chapter);
            liquid.SetFloat("_Swell",alternate&&chapter==3?1.7f:1);
        }
        void ReflectSea(){
            if(!Academy||!AtSea||!liquid)return;
            if(!reflection){
                reflection=new GameObject("Sea reflection",typeof(Camera)).GetComponent<Camera>();
                reflection.enabled=false;
                int rw=IsPhone?512:IsTV?960:1280;
                int rh=IsPhone?320:IsTV?540:768;
                reflectedSea=new RenderTexture(rw,rh,24,RenderTextureFormat.ARGB32){
                    name="Planar mirror",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                reflectedSea.Create();
                liquid.SetTexture("_Mirror",reflectedSea);
            }
            if(chapter==3)liquid.SetVector("_Deck",model.barge.position);
            reflection.CopyFrom(cam);reflection.enabled=false;
            reflection.cullingMask=cam.cullingMask&~(1<<4);
            reflection.allowMSAA=false;reflection.useOcclusionCulling=false;
            reflection.targetTexture=reflectedSea;
            reflection.aspect=cam.aspect;
            var flip=Matrix4x4.Scale(V(1,-1,1));
            var view=cam.worldToCameraMatrix*flip;
            var p=flip.MultiplyPoint(cam.transform.position);
            reflection.transform.SetPositionAndRotation(p,Quaternion.LookRotation(flip.MultiplyVector(cam.transform.forward),flip.MultiplyVector(cam.transform.up)));
            reflection.worldToCameraMatrix=view;
            Vector3 planePoint=view.MultiplyPoint(V(0,-.06f,0));
            Vector3 planeNormal=view.MultiplyVector(Vector3.up).normalized;
            var clip=new Vector4(planeNormal.x,planeNormal.y,planeNormal.z,-Vector3.Dot(planeNormal,planePoint));
            reflection.projectionMatrix=cam.CalculateObliqueMatrix(clip);
            bool invert=GL.invertCulling;
            try{
                GL.invertCulling=!invert;
                var req=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=reflectedSea};
                if(UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(reflection,req))
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(reflection,req);
            }
            finally{GL.invertCulling=invert;}
        }
        void ReleaseWater(){
            if(reflectedSea){reflectedSea.Release();Destroy(reflectedSea);}
            if(wind)Destroy(wind);
            if(reflection)Destroy(reflection.gameObject);
        }
    }
    public sealed partial class ChapterWorld
    {
        void OuterCoast(){
            var g=new Geometry();
            // Two staggered rings of ridgelines with channels between the headlands.
            for(int layer=0;layer<2;layer++){
                int ticks=690,depth=32;
                Vector3[] prev=new Vector3[depth+1];
                for(int i=0;i<=ticks;i++){
                    float a=2*PI*i/ticks;
                    float x=Cos(a),z=Sin(a);
                    var row=new Vector3[depth+1];
                    float c=layer*39;
                    float baseR=97+layer*46+22*Sin(a*3.0f)+11*Cos(a*6);
                    float broad=PerlinNoise(21+3*x+c,16+3*z);
                    for(int j=0;j<=depth;j++){
                        float u=j/(float)depth;
                        float r=baseR+u*52;
                        float noise=PerlinNoise(32+x*r*.069f+c,71+z*r*.069f);
                        float rough=PerlinNoise(22+x*r*.25f,31+z*r*.19f);
                        float h=(.4f+layer*.35f)*(38*broad+14*noise+4*rough-13)*Sin(PI*u)-4.2f;
                        h+=2.2f*noise+.63f*rough;
                        row[j]=V(x*r,h,z*r);
                        if(i==0||j==0)continue;
                        int stone=Tint(layer==0?0x4e5a51:0x646967,.74f+rough*.34f+noise*.24f);
                        g.Quad(prev[j-1],row[j-1],row[j],prev[j],stone);
                    }
                    prev=row;
                }
            }
            Spawn(g,"Headlands",field.scene.Find("Sandstone").GetComponent<MeshRenderer>().sharedMaterial,false);
        }
        void Boulder(Geometry g,Vector3 pos,float radius,float height,int stone){
            g.At(pos,UnityEngine.Random.Range(0,360));
            var prev=new Vector3[11];
            for(int h=0;h<5;h++){
                float taper=new[]{.87f,1,.85f,.59f,.013f}[h];
                var row=new Vector3[11];
                for(int i=0;i<11;i++){
                    float a=i*(2*PI/11);
                    float r=taper*radius*UnityEngine.Random.Range(.79f,1.19f);
                    row[i]=V(r*Cos(a)+h*.092f*radius,height*(h*.283f-.206f+.069f*Sin(i*7.1f+h)),.82f*r*Sin(a));
                }
                if(h>0)for(int i=0;i<11;i++){
                    int j=(i+1)%11;
                    g.Quad(prev[i],row[i],row[j],prev[j],Tint(stone,.63f+.106f*h));
                }
                prev=row;
            }
        }
        void Foreshore(Vector3 center,float radius){
            var stone=new Geometry();
            for(int k=0;k<79;k++){
                float a=k*PI*2/79, r=radius+UnityEngine.Random.Range(-.85f,.08f);
                float size=UnityEngine.Random.Range(.18f,.88f);
                Boulder(stone,center+V(r*Cos(a),-.025f,Sin(a)*r),size,size*UnityEngine.Random.Range(.59f,1.25f),Tint(0x6a6661,UnityEngine.Random.Range(.71f,1.14f)));
            }
            Spawn(stone,"Intertidal rocks");
        }
        Transform SeaGrid(Material surface,float height){
            const int half=112,w=half*2+1;
            var v=new Vector3[w*w];var tris=new int[6*(w-1)*(w-1)];
            float Unit(int i){
                float f=i-half;
                return f*.284f+Sign(f)*Pow(Abs(f)/half,5)*310;
            }
            for(int z=0,j=0;z<w;z++)for(int x=0;x<w;x++){
                int i=z*w+x;v[i]=V(Unit(x),height,Unit(z));
                if(x==w-1||z==w-1)continue;
                tris[j++]=i;tris[j++]=i+w;tris[j++]=i+w+1;
                tris[j++]=i;tris[j++]=i+w+1;tris[j++]=i+1;
            }
            var mesh=new Mesh{name="Tidal surface",vertices=v,triangles=tris};
            mesh.bounds=new Bounds(Y(height),V(690,4,690));
            var obj=new GameObject("Ocean",typeof(MeshFilter),typeof(MeshRenderer));
            obj.layer=4;obj.transform.SetParent(root,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.GetComponent<MeshRenderer>();r.sharedMaterial=surface;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj.transform;
        }
    }
}
