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

    public static void SetupTvOSBranding()
    {
        const string dir = "Assets/Art/tvOS";
        Directory.CreateDirectory(dir);
        EnsureBanner(dir + "/AppIconBack_400x240.png", 400, 240, false);
        EnsureBanner(dir + "/AppIconFront_400x240.png", 400, 240, true);
        EnsureBanner(dir + "/AppIconBack_1280x768.png", 1280, 768, false);
        EnsureBanner(dir + "/AppIconFront_1280x768.png", 1280, 768, true);
        EnsureBanner(dir + "/TopShelf_1920x720.png", 1920, 720, false);
        AssetDatabase.Refresh();
#if UNITY_TVOS
        var smallBack = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/AppIconBack_400x240.png");
        var smallFront = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/AppIconFront_400x240.png");
        var largeBack = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/AppIconBack_1280x768.png");
        var largeFront = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/AppIconFront_1280x768.png");
        var topShelf = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/TopShelf_1920x720.png");

        var appIcons = PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.tvOS, UnityEditor.AppleTV.tvOSPlatformIconKind.App);
        for (int i = 0; i < appIcons.Length; i++)
        {
            if (appIcons[i].width >= 1200 && largeBack && largeFront)
                appIcons[i].SetTextures(new[] { largeFront, largeBack });
            else if (smallBack && smallFront)
                appIcons[i].SetTextures(new[] { smallFront, smallBack });
        }
        PlayerSettings.SetPlatformIcons(UnityEditor.Build.NamedBuildTarget.tvOS, UnityEditor.AppleTV.tvOSPlatformIconKind.App, appIcons);

        var shelfIcons = PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.tvOS, UnityEditor.AppleTV.tvOSPlatformIconKind.TopShelfImage);
        for (int i = 0; i < shelfIcons.Length; i++)
            if (topShelf) shelfIcons[i].SetTexture(topShelf);
        PlayerSettings.SetPlatformIcons(UnityEditor.Build.NamedBuildTarget.tvOS, UnityEditor.AppleTV.tvOSPlatformIconKind.TopShelfImage, shelfIcons);
#endif
    }

    static void EnsureBanner(string path, int w, int h, bool emblemOnly)
    {
        if (File.Exists(path)) return;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w * h];
        float aspect = w / (float)h;
        for (int py = 0; py < h; py++)
        {
            float v = (py + 0.5f) / h;
            float ny = v - 0.5f;
            for (int px = 0; px < w; px++)
            {
                float u = (px + 0.5f) / w;
                float nx = (u - 0.5f) * aspect;
                Color c;
                if (emblemOnly)
                {
                    c = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    float g = Clamp01(0.45f + ny * 0.85f - (u - 0.5f) * 0.25f);
                    c = Color.Lerp(new Color(0.035f, 0.045f, 0.06f, 1f), new Color(0.14f, 0.165f, 0.195f, 1f), g);
                    // Subtle orange accent horizon bar near bottom
                    if (Abs(v - 0.14f) < 0.012f && Abs(u - 0.5f) < 0.34f)
                        c = Color.Lerp(c, new Color(1f, 0.506f, 0.184f, 1f), 0.72f);
                }

                // Centered chevron insignia
                if (emblemOnly || w >= 1920)
                {
                    float a = Abs(nx);
                    float y = ny * 1.15f;
                    if (a < 0.34f && Abs(y) < 0.32f)
                    {
                        if (y < 0.295f - 1.62f * a && y > -0.065f - 0.44f * a && a < 0.307f)
                            c = new Color(1f, 0.42f + 0.32f * (y + 0.22f), 0.145f, 1f);
                        if (y < 0.143f - 1.97f * a && y > -0.18f - 0.3f * a && a < 0.22f)
                            c = new Color(0.08f, 0.095f, 0.115f, 1f);
                        if (y < -0.075f - 1.7f * a && y > -0.238f - 0.33f * a)
                            c = new Color(1f, 0.93f, 0.77f, 1f);
                    }
                }
                pixels[py * w + px] = c;
            }
        }
        t.SetPixels32(pixels);
        t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
    }
}
