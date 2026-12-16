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
    const string AabPath = "Builds/DustfallAtlas.aab";

    static void ConfigureAndroid(bool buildAppBundle)
    {
        if (!File.Exists(Scene))
            throw new Exception("Missing scene: " + Scene);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        DockArt.Setup();
        PlayerSettings.companyName = "Anduril";
        PlayerSettings.productName = "Dustfall Atlas";
        // Retain Firebase App Distribution package identifier for seamless App Tester deploys
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.anduril.littoral");
        PlayerSettings.bundleVersion = "3.3.0";
        PlayerSettings.Android.bundleVersionCode = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.renderOutsideSafeArea = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // ARM64 + IL2CPP for modern Android phones with Vulkan + OpenGLES3 fallback
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        EditorUserBuildSettings.buildAppBundle = buildAppBundle;

        Directory.CreateDirectory("Builds");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Dustfall/Build Android APK")]
    public static void BuildApk()
    {
        ConfigureAndroid(false);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Android APK build failed: " + report.summary.result);

        Debug.Log("DUSTFALL ANDROID APK OK: " + ApkPath + " (" + report.summary.totalSize + " bytes)");
    }

    [MenuItem("Dustfall/Build Android AAB (Play Store)")]
    public static void BuildAab()
    {
        ConfigureAndroid(true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = AabPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Android AAB build failed: " + report.summary.result);

        Debug.Log("DUSTFALL ANDROID AAB OK: " + AabPath + " (" + report.summary.totalSize + " bytes)");
    }
}
