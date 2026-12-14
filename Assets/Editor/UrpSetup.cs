using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dustfall.Editor
{
    public static class UrpSetup
    {
        const string SettingsDir = "Assets/Settings";
        const string PipelinePath = SettingsDir + "/LittoralURP.asset";
        const string RendererPath = SettingsDir + "/LittoralURP_Renderer.asset";
        const string VolumePath = SettingsDir + "/LittoralVolumeProfile.asset";

        [MenuItem("Dustfall/Configure URP Pipeline")]
        public static void Configure()
        {
            if (!Directory.Exists(SettingsDir))
                Directory.CreateDirectory(SettingsDir);

            // Configure Linear Color Space and Lighting
            PlayerSettings.colorSpace = ColorSpace.Linear;
            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = true;

            // Create or load UniversalRendererData
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            // Ensure Depth + Opaque copy modes are optimal for refraction water
            rendererData.copyDepthMode = CopyDepthMode.AfterOpaques;
            rendererData.depthPrimingMode = DepthPrimingMode.Disabled;
            rendererData.renderingMode = RenderingMode.ForwardPlus;

            // Attach Screen Space Ambient Occlusion feature if available via reflection (URP 17)
            EnsureSsaoFeature(rendererData);
            EditorUtility.SetDirty(rendererData);

            // Create or load UniversalRenderPipelineAsset
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelinePath);
            }
            else
            {
                // Make sure renderer list references our rendererData
                var so = new SerializedObject(urpAsset);
                var listProp = so.FindProperty("m_RendererDataList");
                if (listProp != null)
                {
                    listProp.arraySize = 1;
                    listProp.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                }
                var defaultIdx = so.FindProperty("m_DefaultRendererIndex");
                if (defaultIdx != null) defaultIdx.intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Configure high-realism URP parameters (balanced for M5 Mac + Apple TV 4K)
            urpAsset.supportsCameraDepthTexture = true;
            urpAsset.supportsCameraOpaqueTexture = true;
            urpAsset.supportsHDR = true;
            urpAsset.msaaSampleCount = 4;
            urpAsset.renderScale = 1.0f;
            urpAsset.shadowDistance = 320f;
            urpAsset.shadowCascadeCount = 4;
            urpAsset.cascade4Split = new Vector3(0.067f, 0.2f, 0.467f);
            urpAsset.mainLightShadowmapResolution = 4096;
            urpAsset.additionalLightsShadowmapResolution = 1024;

            // Ensure opaque downsampling is None (full-res crisp refraction through water!)
            var urpSo = new SerializedObject(urpAsset);
            var addShadows = urpSo.FindProperty("m_AdditionalLightsShadowsSupported");
            if (addShadows != null) addShadows.boolValue = true;
            var softShadows = urpSo.FindProperty("m_SoftShadowsSupported");
            if (softShadows != null) softShadows.boolValue = true;
            var opaqueDown = urpSo.FindProperty("m_OpaqueDownsampling");
            if (opaqueDown != null) opaqueDown.intValue = (int)Downsampling.None;
            var softShadowQual = urpSo.FindProperty("m_SoftShadowQuality");
            if (softShadowQual != null) softShadowQual.intValue = (int)SoftShadowQuality.High;
            var hdrPrecision = urpSo.FindProperty("m_ColorGradingMode");
            if (hdrPrecision != null) hdrPrecision.intValue = (int)ColorGradingMode.HighDynamicRange;
            var lutSize = urpSo.FindProperty("m_ColorGradingLutSize");
            if (lutSize != null) lutSize.intValue = 32;
            urpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);

            // Bind URP to GraphicsSettings and all Quality levels
            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int prevQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(prevQuality, QualitySettings.names.Length - 1), true);

            // Create / configure default Post-Processing VolumeProfile
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            ConfigureVolumeProfile(profile);
            EditorUtility.SetDirty(profile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("URP SETUP COMPLETE: " + PipelinePath);
        }

        static void EnsureSsaoFeature(UniversalRendererData rendererData)
        {
            foreach (var f in rendererData.rendererFeatures)
            {
                if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion")
                    return;
            }

            var ssaoType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType == null) return;

            var feature = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
            if (feature == null) return;
            feature.name = "ScreenSpaceAmbientOcclusion";
            feature.SetActive(true);

            // Configure SSAO settings nicely via SerializedObject
            AssetDatabase.AddObjectToAsset(feature, rendererData);
            var so = new SerializedObject(feature);
            var settings = so.FindProperty("m_Settings");
            if (settings != null)
            {
                var intensity = settings.FindPropertyRelative("Intensity");
                if (intensity != null) intensity.floatValue = 1.15f;
                var direct = settings.FindPropertyRelative("DirectLightingStrength");
                if (direct != null) direct.floatValue = 0.25f;
                var radius = settings.FindPropertyRelative("Radius");
                if (radius != null) radius.floatValue = 0.45f;
                var falloff = settings.FindPropertyRelative("Falloff");
                if (falloff != null) falloff.floatValue = 120f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var rSo = new SerializedObject(rendererData);
            var list = rSo.FindProperty("m_RendererFeatures");
            int idx = list.arraySize;
            list.InsertArrayElementAtIndex(idx);
            list.GetArrayElementAtIndex(idx).objectReferenceValue = feature;
            var map = rSo.FindProperty("m_RendererFeatureMap");
            if (map != null)
            {
                map.InsertArrayElementAtIndex(idx);
                map.GetArrayElementAtIndex(idx).longValue = unchecked((int)EntityId.ToULong(feature.GetEntityId()));
            }
            rSo.ApplyModifiedPropertiesWithoutUndo();
            rendererData.SetDirty();
        }

        static void ConfigureVolumeProfile(VolumeProfile profile)
        {
            if (!profile.TryGet<Tonemapping>(out var tone))
                tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.15f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.24f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;

            if (!profile.TryGet<ColorAdjustments>(out var color))
                color = profile.Add<ColorAdjustments>(true);
            color.postExposure.overrideState = true;
            color.postExposure.value = 0.15f;
            color.contrast.overrideState = true;
            color.contrast.value = 10f;
            color.saturation.overrideState = true;
            color.saturation.value = -7f;

            if (!profile.TryGet<Vignette>(out var vig))
                vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.18f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            if (!profile.TryGet<FilmGrain>(out var grain))
                grain = profile.Add<FilmGrain>(true);
            grain.type.overrideState = true;
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.overrideState = true;
            grain.intensity.value = 0.08f;
            grain.response.overrideState = true;
            grain.response.value = 0.85f;
        }
    }
}
