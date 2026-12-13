using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class AndroidBuild
{
    const string Scene = "Assets/Scenes/Dustfall.unity";
    const string ApkPath = "Builds/LittoralOps.apk";

    [MenuItem("Dustfall/Build Android APK")]
    public static void BuildApk()
    {
        if (!File.Exists(Scene))
            throw new Exception("Missing scene: " + Scene);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.companyName = "Anduril";
        PlayerSettings.productName = "Littoral Ops";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.anduril.littoral");
        PlayerSettings.bundleVersion = "3.2.0";
        PlayerSettings.Android.bundleVersionCode = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // ARM64 + IL2CPP for modern Android phones/tablets with Vulkan + OpenGLES3 fallback
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

        Directory.CreateDirectory("Builds");
        AssetDatabase.SaveAssets();

        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Android APK build failed: " + report.summary.result);

        Debug.Log("LITTORAL ANDROID BUILD OK: " + ApkPath + " (" + report.summary.totalSize + " bytes)");
    }
}
