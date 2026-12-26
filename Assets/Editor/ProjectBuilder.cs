using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace GeceHatti.EditorTools
{
    /// <summary>
    /// Builds everything Unity-specific from source: settings, HDRP assets, materials, prefabs, mixer and scenes.
    /// Runs by itself the first time the project is opened, from the menu, or in batch mode with -executeMethod GeceHatti.EditorTools.ProjectBuilder.Batch.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBuilder
    {
        private static readonly string[] SceneNames = { GameRoot.Boot, GameRoot.Garage, GameRoot.City };
        private const string Tried = "GeceHatti.AutoBuild";
        private static string ScenePath(string n) => $"{Ed.Scenes}/{n}.unity";

        static ProjectBuilder()
        {
            if (Application.isBatchMode || SessionState.GetBool(Tried, false)) return; EditorApplication.delayCall += FirstOpen;
        }

        private static void FirstOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstOpen; return; }
            foreach (var n in SceneNames) if (!File.Exists(ScenePath(n))) { SessionState.SetBool(Tried, true); Build(); return; }
        }

        [MenuItem("Gece Hattı/Build Project", priority = 1)]
        public static void FromMenu() { if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build(); }

        [MenuItem("Gece Hattı/Open Bootstrap Scene", priority = 2)]
        public static void Open() { if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath(GameRoot.Boot)); }

        [MenuItem("Gece Hattı/Delete Save File", priority = 40)]
        public static void DeleteSave() { if (EditorUtility.DisplayDialog("Gece Hattı", "Delete the saved profile, cars and settings?", "Delete", "Cancel")) foreach (var s in new[] { "", ".bak", ".tmp" }) File.Delete(SaveSystem.FilePath + s); }

        public static void Batch() { bool ok = Build(); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }

        private static bool Build()
        {
            bool restart = false; var watch = System.Diagnostics.Stopwatch.StartNew(); string step = "";
            try
            {
                void Step(string text, float at, Action run) { step = text; EditorUtility.DisplayProgressBar("Gece Hattı", text, at); run(); }
                UnityEngine.Rendering.VolumeProfile night = null, garage = null; GameAssets assets = null;
                Step("Project settings and HDRP quality levels", 0.05f, () => restart = ProjectSetup.Apply());
                Step("Volume profiles", 0.12f, () => { night = ProjectSetup.Profile("NightCity", false); garage = ProjectSetup.Profile("GarageInterior", true); });
                Step("Materials", 0.18f, MaterialLibrary.Build);
                Step("Cars, cockpit and game assets", 0.30f, () => assets = Assets());
                Step("Bootstrap scene", 0.45f, () => { Ed.Folder(Ed.Scenes); SceneFactory.Bootstrap(ScenePath(GameRoot.Boot)); });
                Step("Garage scene", 0.50f, () => SceneFactory.Garage(ScenePath(GameRoot.Garage), garage));
                Step("Neon Merkez: geometry, props, occlusion", 0.60f, () => SceneFactory.City(ScenePath(GameRoot.City), night));
                Step("Saving", 0.95f, () => { assets.materials = MaterialLibrary.All(); EditorUtility.SetDirty(assets); var list = new EditorBuildSettingsScene[SceneNames.Length]; for (int i = 0; i < list.Length; i++) list[i] = new EditorBuildSettingsScene(ScenePath(SceneNames[i]), true); EditorBuildSettings.scenes = list; AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(ScenePath(GameRoot.Boot)); });
                Debug.Log($"Gece Hattı: project built in {watch.Elapsed.TotalSeconds:0} s. Press Play in the Bootstrap scene.");
            }
            catch (Exception e) { Debug.LogError($"Gece Hattı: the build stopped at '{step}'. Fix the cause below, then run Gece Hattı > Build Project."); Debug.LogException(e); return false; }
            finally { EditorUtility.ClearProgressBar(); }
            if (restart && !Application.isBatchMode && EditorUtility.DisplayDialog("Gece Hattı", "The new Input System was switched on. The editor has to restart once before keyboard and gamepad work.", "Restart now", "Later")) EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            return true;
        }

        private static GameAssets Assets()
        {
            var a = Ed.LoadOrCreate<GameAssets>(Ed.Generated + "/Resources/GameAssets.asset"); PrefabFactory.Reset(); a.cars = PrefabFactory.Cars(); a.cockpit = PrefabFactory.Cockpit(); a.barrier = PrefabFactory.Prop("Barrier"); a.clips = Ed.All<AudioClip>(Ed.Art + "/Audio", "t:AudioClip"); a.materials = MaterialLibrary.All();
            var tex = new[] { "Dashboard/Digits", "Dashboard/WarningLights", "Effects/GlassDrops", "Effects/Glow", "Effects/SkidMark", "Effects/Smoke", "Effects/Streak", "UI/MapArrow", "UI/Panel" }; a.textures = Array.ConvertAll(tex, Ed.Tex); a.input = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/GeceHatti.inputactions"); a.effectShader = Shader.Find("GeceHatti/Effect");
            var panel = Ed.LoadOrCreate<PanelSettings>(Ed.Generated + "/Settings/Panel.asset"); panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/GeceHatti.tss"); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 0.5f; EditorUtility.SetDirty(panel); a.panel = panel;
            MixerFactory.Build(a); EditorUtility.SetDirty(a); return a;
        }

        [MenuItem("Gece Hattı/Build Windows Player", priority = 20)]
        public static void Player()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Array.ConvertAll(SceneNames, ScenePath), locationPathName = "Builds/Windows/GeceHatti.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None }); bool ok = r.summary.result == BuildResult.Succeeded;
            if (ok) Debug.Log($"Gece Hattı: player built, {r.summary.totalSize / 1048576} MB."); else Debug.LogError("Gece Hattı: the player build failed. See the errors above."); if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
