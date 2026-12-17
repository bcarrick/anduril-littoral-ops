using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.Rendering;

public static class TvOSBuild
{
    const string Scene = "Assets/Scenes/Dustfall.unity";
    const string XcodeProjectPath = "Builds/DustfallAtlas-tvOS";

    [MenuItem("Dustfall/Build Apple TV (tvOS) Xcode Project")]
    public static void BuildXcodeProject()
    {
        if (!File.Exists(Scene))
            throw new Exception("Missing scene: " + Scene);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        DockArt.Setup();
        DockArt.SetupTvOSBranding();

        PlayerSettings.companyName = "Anduril";
        PlayerSettings.productName = "Dustfall Atlas";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.tvOS, "com.anduril.dustfall.tv");
        PlayerSettings.bundleVersion = "3.3.0";
        PlayerSettings.tvOS.targetOSVersionString = "16.0";
        PlayerSettings.tvOS.sdkVersion = tvOSSdkVersion.Device;
        PlayerSettings.tvOS.requireExtendedGameController = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = false;

        // Metal + IL2CPP for Apple TV HD & Apple TV 4K with PS5 DualSense controller support
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.tvOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.tvOS, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.tvOS, new[] { GraphicsDeviceType.Metal });

        Directory.CreateDirectory("Builds");
        AssetDatabase.SaveAssets();

        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = XcodeProjectPath,
            target = BuildTarget.tvOS,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Apple TV (tvOS) Xcode project export failed: " + report.summary.result);

        Debug.Log("DUSTFALL TVOS BUILD OK: " + XcodeProjectPath + " (" + report.summary.totalSize + " bytes)");
    }

    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.tvOS) return;
#if UNITY_IOS || UNITY_TVOS
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        if (!File.Exists(plistPath))
        {
            Debug.LogWarning("TvOSBuild: Info.plist not found at " + plistPath);
            return;
        }

        try
        {
            // Use Unity's PlistDocument so the file is written exactly as Xcode expects
            // (no UTF-8 BOM, no empty "[]" internal subset in the DOCTYPE).
            var plist = new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            root.SetBoolean("GCSupportsControllerUserInteraction", true);
            root.SetBoolean("UIRequiresFullScreen", true);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);

            // Advertise Extended Gamepad (PS5 DualSense / Xbox / MFi) + MicroGamepad (Siri Remote)
            var controllers = root.CreateArray("GCSupportedGameControllers");
            controllers.AddDict().SetString("ProfileName", "ExtendedGamepad");
            controllers.AddDict().SetString("ProfileName", "MicroGamepad");

            plist.WriteToFile(plistPath);
            Debug.Log("TvOSBuild: Patched Info.plist with PS5 DualSense ExtendedGamepad + tvOS settings.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("TvOSBuild: Could not patch Info.plist: " + e.Message);
        }
#endif
    }
}
