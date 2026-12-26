using System.Collections;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GeceHatti
{
    public enum StartWith { FreeRoam, Race, TimeTrial, Police }

    /// <summary>Survives scene changes. Owns the profile, input, audio, UI and scene flow. Created automatically, so Play works from any scene.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public const string Boot = "Bootstrap", City = "NeonMerkez", Garage = "Garage";
        private static readonly GameSettings Defaults = new GameSettings();

        public static GameRoot Instance { get; private set; }
        public static GameSettings Settings => Instance != null && Instance.Profile != null ? Instance.Profile.settings : Defaults;

        public Profile Profile { get; private set; }
        public InputReader Controls { get; private set; }
        public AudioHub Audio { get; private set; }
        public GameUi Ui { get; private set; }
        public bool Paused { get; private set; }
        public bool Loading { get; private set; }
        public StartWith Request { get; set; }
        public bool FromGarage { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return; string scene = SceneManager.GetActiveScene().name;
            // Leave unrelated scenes (such as the test runner's) alone.
            if (scene == Boot || scene == City || scene == Garage) Ensure();
        }

        /// <summary>Every game scene calls this first, so each of them can be started on its own.</summary>
        public static void Ensure()
        {
            if (Instance != null) return; var g = new GameObject("Game Root"); DontDestroyOnLoad(g); g.AddComponent<GameRoot>();
        }

        private void Awake()
        {
            Instance = this; Time.fixedDeltaTime = 0.01f; Time.maximumDeltaTime = 0.08f;
            Profile = SaveSystem.Load(); Controls = new InputReader(GameAssets.Instance.input);
            Audio = AudioHub.Create(transform); Audio.Apply(Profile.settings); QualityManager.Apply(Profile.settings.quality, Profile.settings.vsync);
            Ui = GameUi.Create(transform);
        }

        private void OnDestroy() { if (Instance == this) { Controls?.Dispose(); Instance = null; Time.timeScale = 1f; AudioListener.pause = false; } }
        private void OnApplicationQuit() => Save();

        public void Save() => SaveSystem.Save(Profile);

        /// <summary>Applies everything in the settings page that does not need a scene reload.</summary>
        public void ApplySettings()
        {
            var s = Profile.settings; Audio.Apply(s); QualityManager.Apply(s.quality, s.vsync);
            if (CityScene.Current != null) CityScene.Current.ApplySettings();
        }

        public void Pause(bool on)
        {
            if (Loading) return; Paused = on; Time.timeScale = on ? 0f : 1f; AudioListener.pause = on; if (!on) Save();
        }

        public void Load(string scene) { if (!Loading) StartCoroutine(LoadRoutine(scene)); }

        private IEnumerator LoadRoutine(string scene)
        {
            Pause(false); Loading = true; Save(); AudioHub.Silence(); Ui.Fade(true, "Yükleniyor…"); yield return new WaitForSecondsRealtime(0.3f);
            if (Application.CanStreamedLevelBeLoaded(scene)) { var op = SceneManager.LoadSceneAsync(scene); while (!op.isDone) yield return null; }
            else Debug.LogError($"Gece Hattı: scene '{scene}' is not in the build list. Run 'Gece Hattı > Build Project'.");
            yield return null; Loading = false; Ui.Fade(false, "");
        }
    }
}
