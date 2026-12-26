using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace GeceHatti
{
    /// <summary>
    /// Every asset the game loads by name, filled in by the project builder and kept in Resources.
    /// All lookups return null for a missing entry; callers skip that sound, texture or model and keep running.
    /// </summary>
    public sealed class GameAssets : ScriptableObject
    {
        [Serializable] public struct CarEntry { public string id; public GameObject prefab; }

        public CarEntry[] cars = Array.Empty<CarEntry>();
        public GameObject cockpit, barrier;
        public AudioClip[] clips = Array.Empty<AudioClip>();
        public Material[] materials = Array.Empty<Material>();
        public Texture2D[] textures = Array.Empty<Texture2D>();
        public InputActionAsset input;
        public PanelSettings panel;
        public Shader effectShader;
        public AudioMixerGroup mixEngine, mixEffects, mixAmbience, mixUi;

        private Dictionary<string, AudioClip> _clips;
        private Dictionary<string, Material> _materials;
        private Dictionary<string, Texture2D> _textures;
        private static GameAssets _instance;

        public static GameAssets Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<GameAssets>("GameAssets");
                if (_instance == null)
                {
                    Debug.LogWarning("Gece Hattı: Resources/GameAssets is missing. Run 'Gece Hattı > Build Project'. Continuing with placeholders.");
                    _instance = CreateInstance<GameAssets>();
                }
                return _instance;
            }
        }

        private static Dictionary<string, T> Index<T>(T[] list) where T : UnityEngine.Object
        {
            var d = new Dictionary<string, T>(list.Length);
            foreach (var a in list) if (a != null) d[a.name] = a;
            return d;
        }

        public AudioClip Clip(string id) { _clips ??= Index(clips); return _clips.TryGetValue(id, out var c) ? c : null; }
        public Material Mat(string id) { _materials ??= Index(materials); return _materials.TryGetValue(id, out var m) ? m : null; }
        public Texture2D Tex(string id) { _textures ??= Index(textures); return _textures.TryGetValue(id, out var t) ? t : null; }
        public GameObject Car(string id) { foreach (var c in cars) if (c.id == id) return c.prefab; return null; }

        /// <summary>New unlit effect material (particles, skid marks, dashboard glyphs, coronas).</summary>
        public Material Effect(string texture, float nits, bool additive, float soft = 0f, bool exposed = false)
        {
            if (effectShader == null) return null;
            var m = new Material(effectShader) { name = "Effect " + texture, hideFlags = HideFlags.DontSave };
            var tex = Tex(texture); if (tex != null) m.SetTexture("_MainTex", tex);
            m.SetFloat("_Nits", nits); m.SetFloat("_Soft", soft); m.SetFloat("_Exposed", exposed ? 1f : 0f);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return m;
        }
    }
}
