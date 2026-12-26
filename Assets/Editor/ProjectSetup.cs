using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti.EditorTools
{
    /// <summary>Project-wide settings: colour space, input backend, layers and one HDRP asset per quality level.</summary>
    internal static class ProjectSetup
    {
        private static readonly string[] Names = { "Low", "Medium", "High", "Ultra" };

        /// <returns>True when the editor has to restart before the new input backend is active.</returns>
        public static bool Apply()
        {
            PlayerSettings.companyName = "Gece Hatti"; PlayerSettings.productName = "Gece Hatti"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.runInBackground = false; PlayerSettings.gcIncremental = true; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            bool restart = false; var ps = Ed.Settings("PlayerSettings", "ProjectSettings"); var input = ps.FindProperty("activeInputHandler"); if (input != null && input.intValue == 0) { input.intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo(); restart = true; }
            Layers(); Physics.gravity = new Vector3(0f, -9.81f, 0f); Quality(); Lightmaps(); AssetDatabase.SaveAssets(); return restart;
        }

        private static void Layers()
        {
            var tags = Ed.Settings("TagManager", "TagManager"); var layers = tags.FindProperty("layers"); layers.GetArrayElementAtIndex(GeceHatti.Layers.Vehicle).stringValue = "Vehicle"; layers.GetArrayElementAtIndex(GeceHatti.Layers.Prop).stringValue = "Prop"; tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Quality()
        {
            var assets = new HDRenderPipelineAsset[4]; for (int i = 0; i < 4; i++) assets[i] = Pipeline(i); GraphicsSettings.defaultRenderPipeline = assets[2];
            var q = Ed.Settings("QualitySettings", "QualitySettings"); var levels = q.FindProperty("m_QualitySettings"); levels.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var l = levels.GetArrayElementAtIndex(i); void Int(string n, int v) { var p = l.FindPropertyRelative(n); if (p != null) p.intValue = v; } void Num(string n, float v) { var p = l.FindPropertyRelative(n); if (p != null) p.floatValue = v; }
                l.FindPropertyRelative("name").stringValue = Names[i]; l.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i]; Int("vSyncCount", 1); Int("shadows", (int)ShadowQuality.All); Int("shadowmaskMode", (int)ShadowmaskMode.DistanceShadowmask); Int("anisotropicTextures", i == 0 ? 1 : 2); Int("globalTextureMipmapLimit", i == 0 ? 1 : 0); Num("lodBias", new[] { 0.7f, 1f, 1.3f, 1.8f }[i]); Int("maximumLODLevel", 0);
            }
            // A new project starts with six levels and platform defaults that point past the four kept here.
            var defaults = q.FindProperty("m_PerPlatformDefaultQuality"); if (defaults != null) foreach (SerializedProperty p in defaults) { var level = p.FindPropertyRelative("second"); if (level != null && level.intValue > 3) level.intValue = 2; }
            q.FindProperty("m_CurrentQuality").intValue = 2; q.ApplyModifiedPropertiesWithoutUndo(); QualitySettings.SetQualityLevel(2, true);
        }

        /// <summary>
        /// HDRP expects high quality lightmap encoding on every platform. Unity has no public call for it, so this uses the one the HDRP Wizard uses.
        /// </summary>
        private static void Lightmaps()
        {
            const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic; var get = typeof(PlayerSettings).GetMethod("GetLightmapEncodingQualityForPlatform", any); var set = typeof(PlayerSettings).GetMethod("SetLightmapEncodingQualityForPlatform", any);
            if (get == null || set == null) { Debug.LogWarning("Gece Hattı: set Project Settings > Player > Lightmap Encoding to High Quality by hand."); return; }
            object high = System.Enum.ToObject(set.GetParameters()[1].ParameterType, 2); bool changed = false;
            foreach (var t in new[] { BuildTarget.StandaloneWindows, BuildTarget.StandaloneWindows64, BuildTarget.StandaloneLinux64, BuildTarget.StandaloneOSX, BuildTarget.Android, BuildTarget.iOS, BuildTarget.Switch, BuildTarget.Switch2, BuildTarget.WSAPlayer }) if (!Equals(get.Invoke(null, new object[] { t }), high)) { set.Invoke(null, new[] { t, high }); changed = true; }
            if (changed) typeof(Lightmapping).GetMethod("OnUpdateLightmapEncoding", any)?.Invoke(null, new object[] { BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget) });
        }

        private static HDRenderPipelineAsset Pipeline(int i)
        {
            string path = $"{Ed.Generated}/Settings/HDRP_{Names[i]}.asset"; var a = Ed.LoadOrCreate<HDRenderPipelineAsset>(path); var s = a.currentPlatformRenderPipelineSettings;
            s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly; s.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R11G11B10; s.msaaSampleCount = MSAASamples.None; s.supportMotionVectors = true; s.supportDecals = false; s.supportWater = false; s.supportVolumetricClouds = false; s.supportSSGI = false; s.supportSubsurfaceScattering = false; s.supportRayTracing = false; s.supportDistortion = false; s.supportTransparentBackface = false;
            s.supportSSR = i > 0; s.supportSSRTransparent = false; s.supportSSAO = true; s.supportVolumetrics = i > 0; s.lodBias = new FloatScalableSetting(new[] { 0.7f, 1f, new[] { 1f, 1f, 1.3f, 1.8f }[i] }, ScalableSettingSchemaId.With3Levels);
            var ll = s.lightLoopSettings; ll.maxPunctualLightsOnScreen = i == 0 ? 128 : 256; ll.maxAreaLightsOnScreen = 16; ll.maxDecalsOnScreen = 64; ll.maxLightsPerClusterCell = i == 0 ? 12 : 24; ll.maxDirectionalLightsOnScreen = 4; s.lightLoopSettings = ll;
            var sh = s.hdShadowInitParams; sh.maxShadowRequests = 48; sh.punctualLightShadowAtlas.shadowAtlasResolution = new[] { 1024, 2048, 4096, 8192 }[i]; sh.areaLightShadowAtlas.shadowAtlasResolution = 512; sh.cachedPunctualLightShadowAtlas = 512; sh.cachedAreaLightShadowAtlas = 512; sh.maxDirectionalShadowMapResolution = new[] { 512, 1024, 2048, 2048 }[i]; sh.maxPunctualShadowMapResolution = new[] { 512, 512, 1024, 2048 }[i];
            sh.punctualShadowFilteringQuality = sh.directionalShadowFilteringQuality = i == 0 ? HDShadowFilteringQuality.Low : i == 3 ? HDShadowFilteringQuality.High : HDShadowFilteringQuality.Medium; s.hdShadowInitParams = sh;
            // Low and Medium render below native resolution and scale up; the interface always stays native.
            var dr = s.dynamicResolutionSettings; dr.enabled = i < 2; dr.dynResType = DynamicResolutionType.Hardware; dr.upsampleFilter = DynamicResUpscaleFilter.TAAU; dr.forceResolution = true; dr.forcedPercentage = i == 0 ? 67f : 83f; dr.minPercentage = 50f; dr.maxPercentage = 100f; s.dynamicResolutionSettings = dr;
            a.currentPlatformRenderPipelineSettings = s; EditorUtility.SetDirty(a); return a;
        }

        public static VolumeProfile Profile(string name, bool indoor)
        {
            string path = $"{Ed.Generated}/Settings/{name}.asset"; AssetDatabase.DeleteAsset(path); var p = Ed.LoadOrCreate<VolumeProfile>(path); NightProfile.Fill(p, indoor); foreach (var c in p.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, p); } EditorUtility.SetDirty(p); return p;
        }
    }
}
