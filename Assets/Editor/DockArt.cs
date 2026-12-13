using UnityEngine;
using UnityEditor;
using System.IO;
using static UnityEngine.Mathf;

public static class DockArt
{
    public static void Setup()
    {
        const string path="Assets/Art/Dustfall.png";
        if(!File.Exists(path))
        {
            // A miniature of the game's orange and graphite racing insignia.
            const int dim=1024;
            var t=new Texture2D(dim,dim,TextureFormat.RGBA32,false);
            var pixels=new Color32[dim*dim];
            for(int i=0;i<pixels.Length;i++){
                float x=(i%dim+.5f)/dim-.5f,y=(i/dim+.5f)/dim-.5f;
                float dist=Max(0,Abs(x)-.26f),vert=Max(0,Abs(y)-.26f);
                float edge=Sqrt(dist*dist+vert*vert)-.18f;
                if(edge>0)continue;
                Color c=Color.Lerp(new Color(.045f,.05f,.065f),new Color(.21f,.224f,.234f),.5f+y-.25f*x);
                if(edge>-.0065f)c+=Color.white*.14f;
                if(Abs(x)<.32f&&Abs(y)<.29f){
                    float a=Abs(x);
                    if(y<.295f-1.62f*a&&y>-.065f-.44f*a&&a<.307f)c=new Color(1,.42f+.32f*(y+.22f),.145f);
                    if(y<.143f-1.97f*a&&y>-.18f-.3f*a&&a<.22f)c=new Color(.09f,.1f,.12f);
                    if(y<-.075f-1.7f*a&&y>-.238f-.33f*a)c=new Color(1,.93f,.77f);
                }
                c.a=Clamp01(-edge*dim);
                pixels[i]=c;
            }
            t.SetPixels32(pixels);t.Apply();
            File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
    }
}
