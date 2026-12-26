using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>Drives sky, fog, rain, wet surfaces and tyre grip from one state. Works on copies of the wet materials, never on the assets.</summary>
    public sealed class WeatherController : MonoBehaviour
    {
        public struct State { public float wet, rain, fog, grip; }

        public static readonly string[] WeatherNames = { "Açık ve kuru", "Islak yollar", "Yağmur", "Fırtına" };
        public static readonly string[] TimeNames = { "Gece", "Akşam üstü", "Gece yarısı", "Şafak öncesi" };
        private static readonly State[] Presets =
        {
            new State { wet = 0f, rain = 0f, fog = 420f, grip = 1f }, new State { wet = 0.75f, rain = 0f, fog = 260f, grip = 0.93f },
            new State { wet = 1f, rain = 0.6f, fog = 190f, grip = 0.86f }, new State { wet = 1f, rain = 1f, fog = 115f, grip = 0.80f }
        };
        private static readonly HashSet<string> Wettable = new HashSet<string> { "Road", "RoadWorn", "Sidewalk", "Yard", "Kerb", "Marking", "Concrete", "Roof" };
        private static readonly int RemapMin = Shader.PropertyToID("_SmoothnessRemapMin"), RemapMax = Shader.PropertyToID("_SmoothnessRemapMax"), Smoothness = Shader.PropertyToID("_Smoothness"), BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseColorMap");

        public static WeatherController Current { get; private set; }
        public State Now { get; private set; }
        public float Grip => Now.grip;
        /// <summary>The camera is under a roof (tunnel, parking deck).</summary>
        public bool Covered { get; private set; }

        private struct Wet { public Material mat; public float min, max, smooth; public Color color; }
        private readonly List<Wet> _wet = new List<Wet>(); private Material _water; private Vector2 _flow;
        private Volume _volume; private Light _moon; private State _target; private ParticleSystem _rain; private int _time; private float _cover, _coverTimer; private Vector3 _lastEye;

        private void Awake() { Current = this; _volume = GetComponentInChildren<Volume>(); }
        private void OnDestroy()
        {
            if (Current == this) Current = null; QualityManager.Changed -= ApplyQuality; CarEffects.Wetness = 0f;
            foreach (var w in _wet) Destroy(w.mat); if (_water != null) Destroy(_water);
        }

        public void Init(Transform city, Light moon)
        {
            _moon = moon; var copies = new Dictionary<Material, Material>();
            foreach (var r in city.GetComponentsInChildren<MeshRenderer>(true))
            {
                var src = r.sharedMaterial; if (src == null) continue; bool water = src.name == "Water"; if (!water && !Wettable.Contains(src.name)) continue;
                if (!copies.TryGetValue(src, out var m))
                {
                    copies[src] = m = new Material(src) { name = src.name, hideFlags = HideFlags.DontSave };
                    if (water) _water = m; else _wet.Add(new Wet { mat = m, min = m.GetFloat(RemapMin), max = m.GetFloat(RemapMax), smooth = m.GetFloat(Smoothness), color = m.GetColor(BaseColor) });
                }
                r.sharedMaterial = m;
            }
            MakeRain(); QualityManager.Changed += ApplyQuality; ApplyQuality();
        }

        public void Set(int weather, int time, bool instant)
        {
            _target = Presets[Mathf.Clamp(weather, 0, 3)]; _time = Mathf.Clamp(time, 0, 3); if (instant) Now = _target;
            Sky(); Push();
        }

        private void Sky()
        {
            if (_volume == null || !_volume.profile.TryGet(out GradientSky sky)) return;
            // Horizon carries the warm glow of the city; the zenith stays dark but never black.
            Color top = _time == 1 ? new Color(0.06f, 0.075f, 0.16f) : _time == 3 ? new Color(0.05f, 0.065f, 0.12f) : _time == 2 ? new Color(0.018f, 0.021f, 0.034f) : new Color(0.030f, 0.036f, 0.060f);
            Color mid = _time == 1 ? new Color(0.50f, 0.26f, 0.22f) : _time == 3 ? new Color(0.24f, 0.24f, 0.34f) : _time == 2 ? new Color(0.13f, 0.105f, 0.115f) : new Color(0.22f, 0.17f, 0.18f);
            sky.top.Override(top); sky.middle.Override(mid);
            if (_moon != null) { _moon.intensity = _time == 1 ? 1.1f : _time == 3 ? 0.8f : _time == 2 ? 0.22f : 0.4f; _moon.color = _time == 1 ? new Color(1f, 0.72f, 0.58f) : new Color(0.72f, 0.80f, 1f); }
        }

        private void ApplyQuality()
        {
            if (_volume != null)
            {
                var p = _volume.profile;
                if (p.TryGet(out Fog fog)) fog.enableVolumetricFog.Override(QualityManager.Volumetrics);
                if (p.TryGet(out ScreenSpaceReflection ssr)) ssr.enabled.Override(QualityManager.Reflections);
                if (p.TryGet(out ScreenSpaceAmbientOcclusion ao)) ao.intensity.Override(QualityManager.Level == 0 ? 0f : 0.9f);
                if (p.TryGet(out ContactShadows contact)) contact.enable.Override(QualityManager.Level >= 2);
                if (p.TryGet(out MotionBlur blur)) blur.intensity.Override(GameRoot.Settings.motionBlur && QualityManager.Level > 0 ? 0.35f : 0f);
            }
            if (_moon != null) _moon.shadows = QualityManager.MoonShadows ? LightShadows.Soft : LightShadows.None;
        }

        private void Push()
        {
            CarEffects.Wetness = Now.wet;
            for (int i = 0; i < _wet.Count; i++)
            {
                var w = _wet[i]; float k = Now.wet; w.mat.SetFloat(RemapMin, Mathf.Lerp(w.min, 0.42f, k)); w.mat.SetFloat(RemapMax, Mathf.Lerp(w.max, 0.96f, k)); w.mat.SetFloat(Smoothness, Mathf.Lerp(w.smooth, 0.86f, k));
                w.mat.SetColor(BaseColor, w.color * Mathf.Lerp(1f, 0.62f, k));
            }
            if (_volume != null && _volume.profile.TryGet(out Fog fog)) fog.meanFreePath.Override(Now.fog);
            var e = _rain != null ? _rain.emission : default; if (_rain != null) e.rateOverTime = Now.rain * (1f - _cover) * 2600f * QualityManager.Particles;
        }

        private void MakeRain()
        {
            var mat = GameAssets.Instance.Effect("Streak", 2.2f, false); if (mat == null) return;
            var g = new GameObject("Rain"); g.transform.SetParent(transform, false); _rain = g.AddComponent<ParticleSystem>(); _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = _rain.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 4000; m.startLifetime = 0.75f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f); m.startColor = new Color(0.8f, 0.87f, 1f, 0.30f); m.playOnAwake = false; m.loop = true;
            var s = _rain.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(34f, 6f, 34f); var v = _rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 1.6f; v.y = -21f; v.z = 0.8f;
            var e = _rain.emission; e.rateOverTime = 0f; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.032f; r.lengthScale = 1f; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; _rain.Play();
        }

        private void Update()
        {
            float dt = Time.deltaTime, k = 1f - Mathf.Exp(-dt * 0.35f);
            var n = Now; n.wet += (_target.wet - n.wet) * k; n.rain += (_target.rain - n.rain) * k; n.fog += (_target.fog - n.fog) * k; n.grip += (_target.grip - n.grip) * k; Now = n;

            var cam = Camera.main;
            if (cam != null && dt > 0f)
            {
                Vector3 eye = cam.transform.position, vel = (eye - _lastEye) / dt; _lastEye = eye; if (vel.sqrMagnitude > 14400f) vel = Vector3.zero;
                if (_rain != null) _rain.transform.position = eye + Vector3.up * 9f + Vector3.ClampMagnitude(new Vector3(vel.x, 0f, vel.z) * 0.45f, 30f);
                _coverTimer -= dt; if (_coverTimer <= 0f) { _coverTimer = 0.15f; Covered = Physics.Raycast(eye + Vector3.up * 0.2f, Vector3.up, 30f, Layers.SightMask, QueryTriggerInteraction.Ignore); }
            }
            _cover = Mathf.MoveTowards(_cover, Covered ? 1f : 0f, dt * 5f);
            if (_water != null) { _flow += new Vector2(0.012f, 0.02f) * dt; _water.SetTextureOffset(BaseMap, _flow); }
            Push();

            AudioHub.Bed("rain_loop", Now.rain * (1f - _cover) * Mathf.Lerp(0.85f, 0.25f, CarAudio.Cabin)); AudioHub.Bed("rain_roof_loop", Now.rain * CarAudio.Cabin * (1f - _cover) * 0.8f);
            AudioHub.Bed("tunnel_loop", _cover * 0.65f); AudioHub.Bed("city_loop", (1f - _cover) * Mathf.Lerp(0.45f, 0.2f, CarAudio.Cabin));
        }
    }
}
