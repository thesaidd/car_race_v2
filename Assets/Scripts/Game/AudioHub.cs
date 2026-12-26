using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace GeceHatti
{
    public enum Bus { Engine, Effects, Ambience, Ui }

    /// <summary>Volume buses, one-shot pool and ambience beds. Missing clips are skipped silently.</summary>
    public sealed class AudioHub : MonoBehaviour
    {
        private const int Voices = 14;
        private static AudioHub _hub;
        private readonly AudioSource[] _pool = new AudioSource[Voices]; private int _next; private AudioSource _ui;
        private readonly Dictionary<string, AudioSource> _beds = new Dictionary<string, AudioSource>(); private readonly Dictionary<string, float> _bedTarget = new Dictionary<string, float>();
        private readonly Dictionary<string, float> _last = new Dictionary<string, float>();
        private GameSettings _settings = new GameSettings();

        public static AudioHub Create(Transform parent)
        {
            var g = new GameObject("Audio"); g.transform.SetParent(parent, false); return g.AddComponent<AudioHub>();
        }

        private void Awake()
        {
            _hub = this;
            for (int i = 0; i < Voices; i++) { _pool[i] = Source(Bus.Effects, 1f); _pool[i].minDistance = 6f; _pool[i].maxDistance = 140f; }
            _ui = Source(Bus.Ui, 0f); _ui.ignoreListenerPause = true;
        }

        private AudioSource Source(Bus bus, float spatial)
        {
            var g = new GameObject(bus.ToString()); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = spatial; s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0.4f; s.outputAudioMixerGroup = Group(bus); return s;
        }

        public static AudioMixerGroup Group(Bus b)
        {
            var a = GameAssets.Instance; return b == Bus.Engine ? a.mixEngine : b == Bus.Effects ? a.mixEffects : b == Bus.Ambience ? a.mixAmbience : a.mixUi;
        }

        public void Apply(GameSettings s) { _settings = s; AudioListener.volume = s.master; }

        public static float Volume(Bus b)
        {
            if (_hub == null) return 1f; var s = _hub._settings;
            return b == Bus.Engine ? s.engine : b == Bus.Ambience ? s.ambience : s.effects;
        }

        public static void Ui(string clip, float volume = 0.7f)
        {
            var c = GameAssets.Instance.Clip(clip); if (_hub == null || c == null) return; _hub._ui.PlayOneShot(c, volume * Volume(Bus.Ui));
        }

        /// <param name="interval">Minimum time between two plays of the same clip.</param>
        public static void At(string clip, Vector3 pos, float volume, float pitch = 1f, float interval = 0.05f)
        {
            var c = GameAssets.Instance.Clip(clip); if (_hub == null || c == null) return;
            if (_hub._last.TryGetValue(clip, out float t) && Time.unscaledTime - t < interval) return; _hub._last[clip] = Time.unscaledTime;
            var s = _hub._pool[_hub._next]; _hub._next = (_hub._next + 1) % Voices; s.transform.position = pos; s.clip = c; s.volume = Mathf.Clamp01(volume) * Volume(Bus.Effects); s.pitch = pitch; s.Play();
        }

        /// <summary>Fades an ambience loop towards a volume.</summary>
        public static void Bed(string clip, float volume)
        {
            if (_hub == null) return;
            if (!_hub._beds.TryGetValue(clip, out var s))
            {
                if (volume <= 0f) return; var c = GameAssets.Instance.Clip(clip); if (c == null) return;
                s = _hub.Source(Bus.Ambience, 0f); s.clip = c; s.loop = true; s.volume = 0f; s.Play(); _hub._beds[clip] = s;
            }
            _hub._bedTarget[clip] = volume;
        }

        public static void Silence() { if (_hub != null) foreach (var k in new List<string>(_hub._beds.Keys)) _hub._bedTarget[k] = 0f; }

        private void Update()
        {
            foreach (var b in _beds)
            {
                float v = _bedTarget[b.Key] * _settings.ambience; b.Value.volume = Mathf.MoveTowards(b.Value.volume, v, Time.unscaledDeltaTime * 0.8f);
                if (b.Value.volume <= 0.0001f && v <= 0f) { if (b.Value.isPlaying) b.Value.Pause(); } else if (!b.Value.isPlaying) b.Value.UnPause();
            }
        }
    }
}
