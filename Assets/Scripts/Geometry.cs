using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Dustfall
{
    // One indexed mesh per assembly, with material properties encoded in vertex color.
    public class Geometry
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<int> indices=new List<int>();
        readonly List<Color32> colors=new List<Color32>();
        public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public static Color32 Paint(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,(byte)((hex>>24)>0?0:255));
        public static int Tint(int hex,float f)=> (Clamp((int)((hex>>16&255)*f),0,255)<<16) | (Clamp((int)((hex>>8&255)*f),0,255)<<8) | Clamp((int)((hex&255)*f),0,255);
        public static int Lit(int hex)=>hex|0x1000000;
        public Vector3 offset;
        public Quaternion rotation=Quaternion.identity;
        public void At(Vector3 p,float yaw=0){offset=p;rotation=Quaternion.Euler(0,yaw,0);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
        {
            int j=vertices.Count;
            vertices.Add(offset+rotation*a);vertices.Add(offset+rotation*b);
            vertices.Add(offset+rotation*c);vertices.Add(offset+rotation*d);
            for(int i=0;i<4;i++) colors.Add(Paint(color));
            indices.Add(j);indices.Add(j+1);indices.Add(j+2);
            indices.Add(j);indices.Add(j+2);indices.Add(j+3);
        }
        public void Box(Vector3 pos,Vector3 size,int color,Quaternion q=default)
        {
            if(q==default) q=Quaternion.identity;
            Vector3 x=q*Vector3.right*size.x*.5f,y=q*Vector3.up*size.y*.5f,z=q*Vector3.forward*size.z*.5f;
            Face(pos+x,y,z,color);Face(pos-x,z,y,color);Face(pos+y,z,x,color);
            Face(pos-y,x,z,color);Face(pos+z,x,y,color);Face(pos-z,y,x,color);
        }
        void Face(Vector3 p,Vector3 x,Vector3 y,int co)=>Quad(p-x-y,p+x-y,p+x+y,p-x+y,co);
        public void Beam(Vector3 a,Vector3 b,float width,int color,float h=0)
        {
            var d=b-a;
            Box((a+b)*.5f,V(width,h==0?width:h,d.magnitude),color,Quaternion.LookRotation(d,Abs(d.normalized.y)>.99f?Vector3.forward:Vector3.up));
        }
        public void Tube(Vector3 a,Vector3 b,float radius,int co,int n=12,float end=-1,float aspect=1)
        {
            var d=(b-a).normalized;
            var x=Vector3.Cross(d,Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized;
            var y=Vector3.Cross(d,x)*aspect;
            if(end<0) end=radius;
            for(int k=0;k<n;k++){
                float angle=k*PI*2/n, next=(k+1)*PI*2/n;
                var p=Cos(angle)*x+Sin(angle)*y;var r=Cos(next)*x+Sin(next)*y;
                Quad(a+p*radius,a+r*radius,b+r*end,b+p*end,co);
                Quad(a,a+r*radius,a+p*radius,a,co);
                Quad(b,b+p*end,b+r*end,b,co);
            }
        }
        public void Loft(Vector3[] lower,Vector3[] upper,int color)
        {
            int count=lower.Length;
            for (int i=0;i<count;i++) {int j=(i+1)%count;
                Quad(lower[i],lower[j],upper[j],upper[i],color);
                if(i>=1&&i<count-1){
                    Quad(lower[0],lower[j],lower[i],lower[0],color);
                    Quad(upper[0],upper[i],upper[j],upper[0],color);
                }
            }
        }
        public GameObject Make(string name,Material m,Transform parent=null,bool shadow=true)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            Mesh mesh=new Mesh {name=name, indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=m;
            r.shadowCastingMode=shadow?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
            return go;
        }
    }
}
