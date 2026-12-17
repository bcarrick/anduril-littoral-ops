using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class DustfallTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/"))return;
        var t=(TextureImporter)assetImporter;
        bool tileable=assetPath.Contains("Hardpan")||assetPath.Contains("Sandstone");
        t.npotScale=TextureImporterNPOTScale.None;
        t.mipmapEnabled=tileable;t.anisoLevel=tileable?16:1;
        t.maxTextureSize=assetPath.EndsWith(".jpg")?2048:4096;
        t.wrapMode=tileable?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        t.textureCompression=assetPath.EndsWith(".jpg")?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Uncompressed;

        // Hardware ASTC 6x6 compression on Apple TV (tvOS) and Android cuts VRAM & package size ~10x without affecting macOS
        foreach(string plat in new[]{"tvOS","Android"}){
            var s=t.GetPlatformTextureSettings(plat);
            s.name=plat;
            s.overridden=true;
            s.maxTextureSize=2048;
            s.format=TextureImporterFormat.ASTC_6x6;
            s.compressionQuality=85;
            t.SetPlatformTextureSettings(s);
        }
    }
}
public static class MacBuild
{
    const string Scene="Assets/Scenes/Dustfall.unity";
    [MenuItem("Dustfall/Build Mac app")]
    public static void Build()
    {
        if(!File.Exists(Scene)){
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var type=Type.GetType("Dustfall.Game, Assembly-CSharp",true);
            new GameObject("Dustfall",type);
            EditorSceneManager.SaveScene(s,Scene);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        DockArt.Setup();
        PlayerSettings.companyName="Anduril";
        PlayerSettings.productName="Dustfall Atlas";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.anduril.dustfall");
        PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.bundleVersion="3.3.0";
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,UnityEditor.ScriptingImplementation.Mono2x);
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Dustfall Atlas Studio.app",BuildTarget.StandaloneOSX,BuildOptions.CleanBuildCache);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed "+report.summary.result);
        Debug.Log("DUSTFALL BUILD OK: "+report.summary.totalSize);
    }
}
