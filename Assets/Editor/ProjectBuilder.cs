using System;
using System.Collections.Generic;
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
        private const string Tried = "GeceHatti.AutoBuild", Checked = "GeceHatti.HdrpChecked";
        private const int MaxTries = 3;
        private static string ScenePath(string n) => $"{Ed.Scenes}/{n}.unity";

        static ProjectBuilder()
        {
            if (Application.isBatchMode || SessionState.GetInt(Tried, 0) >= MaxTries) return; EditorApplication.delayCall += FirstOpen;
        }

        private static void FirstOpen()
        {
            // With compile errors Shader Graph files cannot be imported either. The next successful compile loads this class again.
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.scriptCompilationFailed) return; if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstOpen; return; }
            foreach (var n in SceneNames) if (!File.Exists(ScenePath(n))) { SessionState.SetInt(Tried, SessionState.GetInt(Tried, 0) + 1); if (Build()) SessionState.SetInt(Tried, MaxTries); return; }
            if (SessionState.GetBool(Checked, false)) return; SessionState.SetBool(Checked, true); if (!ListComplete()) RegisterScenes();
            var wrong = HdrpRepair.Problems(); if (wrong.Count > 0) Debug.LogError($"Gece Hattı: HDRP is not set up correctly, so the Game view would stay black. Run Gece Hattı > Repair HDRP and Rebuild Project.\n{string.Join("\n", wrong)}");
        }

        /// <summary>Puts the scenes that exist into the build list. Runs after every scene, so a later failure cannot leave the list empty.</summary>
        private static void RegisterScenes()
        {
            var list = new List<EditorBuildSettingsScene>(); foreach (var n in SceneNames) if (File.Exists(ScenePath(n))) list.Add(new EditorBuildSettingsScene(ScenePath(n), true));
            // The second list is the one behind a build profile that does not bring its own scenes.
            EditorBuildSettings.scenes = list.ToArray(); EditorBuildSettings.globalScenes = list.ToArray();
        }

        private static bool ListComplete()
        {
            foreach (var n in SceneNames) if (!Array.Exists(EditorBuildSettings.scenes, s => s.enabled && s.path == ScenePath(n))) return false; return true;
        }

        [MenuItem("Gece Hattı/Repair HDRP and Rebuild Project", priority = 0)]
        public static void Repair()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Gece Hattı: leave Play mode first."); return; } if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || !Build()) return;
            var wrong = HdrpRepair.Problems(); if (!ListComplete()) wrong.Add("The build list does not contain all three scenes."); if (wrong.Count > 0) Debug.LogError("Gece Hattı: the rebuild finished, but problems remain:\n" + string.Join("\n", wrong)); else Debug.Log("Gece Hattı: HDRP is repaired: all resources are assigned, the pipeline starts, and Bootstrap, Garage and NeonMerkez are in the build list.");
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
                Step("Checking HDRP resources", 0.02f, HdrpRepair.Prepare);
                Step("Project settings and HDRP quality levels", 0.05f, () => restart = ProjectSetup.Apply());
                Step("Starting HDRP", 0.10f, HdrpRepair.StartPipeline);
                Step("Volume profiles", 0.12f, () => { night = ProjectSetup.Profile("NightCity", false); garage = ProjectSetup.Profile("GarageInterior", true); });
                Step("Materials", 0.18f, MaterialLibrary.Build);
                Step("Cars, cockpit and game assets", 0.30f, () => assets = Assets());
                Step("Bootstrap scene", 0.45f, () => { Ed.Folder(Ed.Scenes); SceneFactory.Bootstrap(ScenePath(GameRoot.Boot)); RegisterScenes(); });
                Step("Garage scene", 0.50f, () => { SceneFactory.Garage(ScenePath(GameRoot.Garage), garage); RegisterScenes(); });
                Step("Neon Merkez: geometry, props, occlusion", 0.60f, () => { SceneFactory.City(ScenePath(GameRoot.City), night); RegisterScenes(); });
                Step("Saving", 0.95f, () => { assets.materials = MaterialLibrary.All(); EditorUtility.SetDirty(assets); RegisterScenes(); if (!ListComplete()) throw new InvalidOperationException("The build list does not contain all three scenes."); AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(ScenePath(GameRoot.Boot)); });
                Debug.Log($"Gece Hattı: project built in {watch.Elapsed.TotalSeconds:0} s. Press Play in the Bootstrap scene.");
            }
            catch (HdrpRepair.NotReadyException e) { Debug.LogError($"Gece Hattı: nothing was built, because HDRP is not ready ('{step}'). {e.Message}\nThen run Gece Hattı > Repair HDRP and Rebuild Project."); return false; }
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
