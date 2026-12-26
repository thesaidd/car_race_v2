using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace GeceHatti.EditorTools
{
    /// <summary>
    /// Makes sure HDRP can really start before anything is built on top of it.
    ///
    /// HDRP keeps its shaders, compute shaders, materials and textures in the HDRP Global Settings asset, not in the pipeline assets.
    /// Unity fills the empty fields of each resource group in order and gives up on the whole group at the first file it cannot load.
    /// One Shader Graph that was imported without a shader therefore leaves everything after it empty, the HDRenderPipeline constructor
    /// asserts on the first empty compute shader (EncodeBC6H), no pipeline exists and the Game view stays black.
    ///
    /// The repair goes in the same order: get the package files imported properly, fill the global settings, then start the pipeline.
    /// It only calls the editor API. Nothing in Library/PackageCache is changed; a reimport only renews Unity's import cache.
    /// </summary>
    public static class HdrpRepair
    {
        public const string Hdrp = "com.unity.render-pipelines.high-definition", Expected = "17.3.";
        private const string GlobalSettingsPath = "Assets/HDRPDefaultResources/HDRenderPipelineGlobalSettings.asset";
        private const BindingFlags AnyField = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const ImportAssetOptions Reimport = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.DontDownloadFromCacheServer;

        /// <summary>HDRP cannot start yet, so nothing may be built.</summary>
        public sealed class NotReadyException : Exception { public NotReadyException(string message) : base(message) { } }

        /// <summary>One file HDRP asks for through a [ResourcePath] attribute.</summary>
        private struct Resource { public Type owner, type; public FieldInfo field; public string path; public SearchType place; public bool optional; }

        // ------------------------------------------------ what the menu command and the builder call

        /// <summary>Repairs imports and global settings. Throws <see cref="NotReadyException"/> when HDRP still cannot start.</summary>
        public static void Prepare()
        {
            if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) throw new NotReadyException("Scripts are still compiling or have compile errors. Unity can only import Shader Graph files once all scripts compile.");
            string version = VersionProblem(); if (version != null) throw new NotReadyException(version);

            var bad = Unusable();
            if (bad.Count > 0)
            {
                Debug.LogWarning($"Gece Hattı: {bad.Count} HDRP package files are not imported properly and will be imported again.\n{Describe(bad)}");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); ImportAgain(Unusable()); bad = Unusable();
            }
            var fatal = bad.FindAll(r => !r.optional);
            if (fatal.Count > 0) throw new NotReadyException($"{fatal.Count} HDRP package files still cannot be loaded after importing them again. Close Unity, delete the project's Library folder and open the project again.\n{Describe(fatal)}");

            FillGlobalSettings(); var empty = Empty();
            if (empty.Count > 0) throw new NotReadyException("The HDRP Global Settings still have empty resources:\n" + string.Join("\n", empty));
        }

        /// <summary>Makes HDRP render one small picture, which forces Unity to construct the pipeline. Throws when it does not come up.</summary>
        public static void StartPipeline()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { Debug.LogWarning("Gece Hattı: started with -nographics, so the pipeline start could not be checked."); return; }
            var target = new RenderTexture(64, 64, 24); var go = EditorUtility.CreateGameObjectWithHideFlags("HDRP start check", HideFlags.HideAndDontSave, typeof(Camera));
            try { var cam = go.GetComponent<Camera>(); cam.enabled = false; cam.cullingMask = 0; cam.targetTexture = target; cam.Render(); cam.targetTexture = null; }
            finally { Object.DestroyImmediate(go); target.Release(); Object.DestroyImmediate(target); }
            if (!(RenderPipelineManager.currentPipeline is HDRenderPipeline)) throw new NotReadyException("HDRP did not start although all its resources are assigned. The exception just above this message in the Console is the reason.");
        }

        /// <summary>Everything that is wrong right now, in words. Changes nothing. Empty means healthy.</summary>
        public static List<string> Problems()
        {
            var list = new List<string>(); string version = VersionProblem(); if (version != null) list.Add(version);
            foreach (var r in Unusable()) if (!r.optional) list.Add(Describe(r));
            if (EditorGraphicsSettings.GetRenderPipelineGlobalSettingsAsset<HDRenderPipeline>() == null) list.Add("No HDRP Global Settings asset is registered in the Graphics settings."); else list.AddRange(Empty());
            if (!Saved(GraphicsSettings.defaultRenderPipeline)) list.Add("The Graphics settings do not point to a saved HDRP asset.");
            for (int i = 0; i < QualitySettings.names.Length; i++) if (!Saved(QualitySettings.GetRenderPipelineAssetAt(i))) list.Add($"Quality level '{QualitySettings.names[i]}' does not point to a saved HDRP asset.");
            return list;
        }

        private static bool Saved(RenderPipelineAsset a) => a is HDRenderPipelineAsset && AssetDatabase.Contains(a);

        // ------------------------------------------------ package files

        private static string VersionProblem()
        {
            var p = PackageInfo.FindForAssembly(typeof(HDRenderPipeline).Assembly); if (p == null) return $"The package {Hdrp} is not installed.";
            return p.version.StartsWith(Expected) ? null : $"HDRP {p.version} is installed, but this Unity version ({Application.unityVersion}) and project need {Expected}x. Correct Packages/manifest.json.";
        }

        /// <summary>The same list Unity's own loader works through.</summary>
        private static IEnumerable<Resource> Resources()
        {
            foreach (var t in EditorGraphicsSettings.GetSupportedRenderPipelineGraphicsSettingsTypesForPipeline<HDRenderPipelineAsset>())
            {
                if (!typeof(IRenderPipelineResources).IsAssignableFrom(t)) continue; var package = PackageInfo.FindForAssembly(t.Assembly); string root = package == null ? "Assets/" : $"Packages/{package.name}/";
                foreach (var f in t.GetFields(AnyField))
                {
                    var a = f.GetCustomAttribute<ResourcePathsBaseAttribute>(false); if (a?.paths == null) continue; var type = a.isField ? f.FieldType : f.FieldType.GetElementType();
                    // The game does not use ray tracing, so a graphics card or API without it must not block the project.
                    foreach (var p in a.paths) yield return new Resource { owner = t, field = f, type = type, place = a.location, path = a.location == SearchType.ProjectPath ? root + p : p, optional = t.Name.Contains("RayTracing") };
                }
            }
        }

        private static List<Resource> Unusable() { var list = new List<Resource>(); foreach (var r in Resources()) if (!Usable(r)) list.Add(r); return list; }

        private static bool Usable(Resource r)
        {
            // Files built into Unity itself cannot be damaged by an import.
            if (r.place != SearchType.ProjectPath) return true; var o = AssetDatabase.LoadAssetAtPath(r.path, r.type); if (o == null) return false;
            // Shader Graph stores this stand-in when its own import failed.
            var s = o is Material m ? m.shader : o as Shader; return s == null || !s.name.Contains("GraphErrorShader");
        }

        private static bool IsGraph(string path) => path.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase);
        private static bool IsSubGraph(string path) => path.EndsWith(".shadersubgraph", StringComparison.OrdinalIgnoreCase);

        private static void ImportAgain(List<Resource> bad)
        {
            // Sub graphs first, because the graphs are generated from them. Then every other graph with the same fault, then the rest.
            var order = new List<string>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); void Add(string p) { if (seen.Add(p)) order.Add(p); }
            var stale = new List<string>(); foreach (var p in AssetDatabase.GetAllAssetPaths()) if (p.StartsWith("Packages/") && (IsGraph(p) || IsSubGraph(p))) { var t = AssetDatabase.GetMainAssetTypeAtPath(p); if (t == null || t == typeof(DefaultAsset)) stale.Add(p); }
            foreach (var p in stale) if (IsSubGraph(p)) Add(p); foreach (var p in stale) Add(p); foreach (var r in bad) Add(r.path);
            for (int i = 0; i < order.Count; i++) { EditorUtility.DisplayProgressBar("Gece Hattı", "Importing " + order[i], (float)i / order.Count); AssetDatabase.ImportAsset(order[i], Reimport); }
        }

        private static string Describe(List<Resource> list) => string.Join("\n", list.ConvertAll(Describe));

        private static string Describe(Resource r)
        {
            if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(r.path))) return $"{r.path}: file not found in the package.";
            var importer = AssetDatabase.GetImporterType(r.path); var main = AssetDatabase.GetMainAssetTypeAtPath(r.path);
            return $"{r.path}: needs a {r.type.Name}, but {(importer == null ? "no importer" : importer.Name)} produced {(main == null ? "nothing" : main.Name)} ({r.owner.Name}.{r.field.Name}).";
        }

        // ------------------------------------------------ global settings

        private static void FillGlobalSettings()
        {
            var s = EditorGraphicsSettings.GetRenderPipelineGlobalSettingsAsset<HDRenderPipeline>(); if (s == null) s = FindGlobalSettings(); if (s == null) s = CreateGlobalSettings();
            // Registering fills every empty resource field first.
            EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<HDRenderPipeline>(s);
            if (Empty().Count > 0) { string old = AssetDatabase.GetAssetPath(s); s = CreateGlobalSettings(); EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<HDRenderPipeline>(s); Debug.LogWarning($"Gece Hattı: '{old}' could not be repaired and was replaced by '{AssetDatabase.GetAssetPath(s)}'. The old file is no longer used and can be deleted.", s); }
            // An asset created while its resources were empty never received its default volume profile.
            if (!EditorGraphicsSettings.TryGetRenderPipelineSettingsForPipeline<HDRPDefaultVolumeProfileSettings, HDRenderPipeline>(out var volume) || volume.volumeProfile == null) s.Initialize();
            EditorUtility.SetDirty(s); AssetDatabase.SaveAssetIfDirty(s);
        }

        private static RenderPipelineGlobalSettings FindGlobalSettings()
        {
            foreach (var g in AssetDatabase.FindAssets("t:HDRenderPipelineGlobalSettings")) { var s = AssetDatabase.LoadAssetAtPath<RenderPipelineGlobalSettings>(AssetDatabase.GUIDToAssetPath(g)); if (s != null) return s; } return null;
        }

        // The class is internal to HDRP, but Unity's public factory takes it as a Type.
        private static RenderPipelineGlobalSettings CreateGlobalSettings() => RenderPipelineGlobalSettingsUtils.Create(typeof(HDRenderPipeline).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings", true), GlobalSettingsPath);

        /// <summary>Resource fields of the registered global settings that hold nothing.</summary>
        private static List<string> Empty()
        {
            var held = new Dictionary<Type, IRenderPipelineResources>(); if (EditorGraphicsSettings.TryGetRenderPipelineSettingsFromInterfaceForPipeline<IRenderPipelineResources>(typeof(HDRenderPipeline), out var groups)) foreach (var g in groups) if (g != null) held[g.GetType()] = g;
            var list = new List<string>(); var done = new HashSet<FieldInfo>(); var absent = new HashSet<Type>();
            foreach (var r in Resources())
            {
                if (r.optional) continue; if (!held.TryGetValue(r.owner, out var g)) { if (absent.Add(r.owner)) list.Add($"HDRP Global Settings: the group {r.owner.Name} is missing."); continue; }
                if (!done.Add(r.field)) continue; object v = r.field.GetValue(g); bool empty = Nothing(v); if (!empty && v is IList many) { empty = many.Count == 0; foreach (var x in many) empty |= Nothing(x); }
                if (empty) list.Add($"HDRP Global Settings: {r.owner.Name}.{r.field.Name} is empty ({r.path}).");
            }
            return list;
        }

        private static bool Nothing(object o) => o == null || o is Object u && u == null;
    }
}
