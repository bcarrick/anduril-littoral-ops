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

        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        if (!File.Exists(plistPath))
        {
            Debug.LogWarning("TvOSBuild: Info.plist not found at " + plistPath);
            return;
        }

        try
        {
            var doc = XDocument.Load(plistPath);
            var dict = doc.Root?.Element("dict");
            if (dict == null) return;

            SetPlistBool(dict, "GCSupportsControllerUserInteraction", true);
            SetPlistBool(dict, "UIRequiresFullScreen", true);
            SetPlistBool(dict, "ITSAppUsesNonExemptEncryption", false);

            // Advertise Extended Gamepad (PS5 DualSense / Xbox / MFi) + MicroGamepad (Siri Remote)
            var controllers = new XElement("array",
                new XElement("dict",
                    new XElement("key", "ProfileName"),
                    new XElement("string", "ExtendedGamepad")),
                new XElement("dict",
                    new XElement("key", "ProfileName"),
                    new XElement("string", "MicroGamepad"))
            );
            SetPlistElement(dict, "GCSupportedGameControllers", controllers);

            doc.Save(plistPath);
            Debug.Log("TvOSBuild: Patched Info.plist with PS5 DualSense ExtendedGamepad + tvOS settings.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("TvOSBuild: Could not patch Info.plist: " + e.Message);
        }
    }

    static void SetPlistBool(XElement dict, string key, bool value)
    {
        SetPlistElement(dict, key, new XElement(value ? "true" : "false"));
    }

    static void SetPlistElement(XElement dict, string key, XElement valueElement)
    {
        var existingKey = dict.Elements("key").FirstOrDefault(k => k.Value == key);
        if (existingKey != null)
        {
            var next = existingKey.ElementsAfterSelf().FirstOrDefault();
            if (next != null) next.ReplaceWith(valueElement);
            else existingKey.AddAfterSelf(valueElement);
        }
        else
        {
            dict.Add(new XElement("key", key));
            dict.Add(valueElement);
        }
    }
}
