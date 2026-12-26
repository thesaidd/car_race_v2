using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>Row of textured glyph quads (digits, warning lamps) in one small mesh. Rebuilt only when a value changes.</summary>
    public sealed class GlyphStrip
    {
        private readonly Mesh _mesh; private readonly Vector2[] _uv; private readonly Color32[] _col; private readonly int _cells, _count; private bool _dirty;
        public readonly GameObject Object;

        public GlyphStrip(Transform parent, string name, Material mat, int count, int cells, float w, float h, float gap)
        {
            _cells = cells; _count = count; Object = new GameObject(name); Object.transform.SetParent(parent, false); var v = new Vector3[count * 4]; _uv = new Vector2[count * 4]; _col = new Color32[count * 4]; var t = new int[count * 6];
            float x0 = -((w + gap) * count - gap) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float x = x0 + i * (w + gap); int k = i * 4; v[k] = new Vector3(x, -h / 2f); v[k + 1] = new Vector3(x + w, -h / 2f); v[k + 2] = new Vector3(x, h / 2f); v[k + 3] = new Vector3(x + w, h / 2f);
                int q = i * 6; t[q] = k; t[q + 1] = k + 2; t[q + 2] = k + 1; t[q + 3] = k + 1; t[q + 4] = k + 2; t[q + 5] = k + 3; Set(i, 0, Color.clear);
            }
            _mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = v, uv = _uv, colors32 = _col, triangles = t }; Object.AddComponent<MeshFilter>().sharedMesh = _mesh; var r = Object.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.enabled = mat != null; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Set(int i, int cell, Color32 c)
        {
            int k = i * 4; float u = (float)cell / _cells, u1 = (cell + 1f) / _cells; if (_uv[k].x == u && _uv[k + 1].x == u1 && _col[k].Equals(c)) return;
            _uv[k] = new Vector2(u, 0f); _uv[k + 1] = new Vector2(u1, 0f); _uv[k + 2] = new Vector2(u, 1f); _uv[k + 3] = new Vector2(u1, 1f); _col[k] = _col[k + 1] = _col[k + 2] = _col[k + 3] = c; _dirty = true;
        }

        /// <summary>Right aligned number without leading zeros.</summary>
        public void Number(int value, Color32 c)
        {
            for (int i = _count - 1; i >= 0; i--) { bool show = value > 0 || i == _count - 1; Set(i, value % 10, show ? c : new Color32(0, 0, 0, 0)); value /= 10; }
        }

        public void Apply() { if (!_dirty) return; _dirty = false; _mesh.uv = _uv; _mesh.colors32 = _col; }
        public void Dispose() { if (_mesh != null) UnityEngine.Object.Destroy(_mesh); }
    }

    /// <summary>Working cabin: steering wheel follows the road wheels, needles, gear, nitro, warning lamps and a rear view mirror.</summary>
    public sealed class Cockpit : MonoBehaviour
    {
        public const float MaxSpeed = 360f, MaxRpm = 9000f, WheelRatio = 12.5f;
        private const int GlyphR = 10, GlyphN = 11;
        private Vehicle _car; private Transform _wheel, _speed, _rpm; private Vector3 _tilt = new Vector3(14f, 0f, 0f); private GameObject _model;
        private GlyphStrip _gear, _digits, _warn; private Transform _nitro; private Material _nitroMat, _dropsMat; private GameObject _drops; private float _speedShown, _rpmShown;
        private Camera _mirrorCam; private RenderTexture _mirrorTex; private Material _mirrorMat; private GameObject _mirror; private bool _shown; private Light _glow;

        /// <summary>Driver's eye relative to the centre of mass. Left hand drive.</summary>
        public static Vector3 Eye(CarSpec s)
        {
            float z = s.id == "karayel_v12" ? 0.50f : s.id == "lodos_rs" ? -0.20f : 0f; return new Vector3(-0.37f, -s.comHeight + s.bodySize.y * 0.85f, z);
        }

        public static Cockpit Create(Vehicle car)
        {
            var g = new GameObject("Cockpit"); g.transform.SetParent(car.transform, false); g.transform.localPosition = Eye(car.Spec); var c = g.AddComponent<Cockpit>(); c._car = car; c.Build(); c.Show(false); return c;
        }

        private void Build()
        {
            var a = GameAssets.Instance; var root = transform; if (a.cockpit != null) { _model = Instantiate(a.cockpit, root, false); _model.name = "Interior"; }
            Transform Anchor(string n, Vector3 fallback) { var t = _model != null ? Find(_model.transform, n) : null; var p = new GameObject(n + " pivot").transform; p.SetParent(root, false); p.localPosition = t != null ? root.InverseTransformPoint(t.position) : fallback; return p; }
            void Attach(string part, Transform to) { var t = _model != null ? Find(_model.transform, part) : null; if (t == null) return; var q = t.localRotation; var s = t.localScale; t.SetParent(to, false); t.localPosition = Vector3.zero; t.localRotation = q; t.localScale = s; }

            _wheel = Anchor("AnchorSteering", new Vector3(0f, -0.365f, 0.47f)); _wheel.localPosition += new Vector3(0f, -0.055f, -0.03f); Attach("SteeringWheel", _wheel);
            _speed = Anchor("AnchorSpeed", new Vector3(-0.082f, -0.222f, 0.68f)); Attach("NeedleSpeed", _speed); _rpm = Anchor("AnchorRpm", new Vector3(0.082f, -0.222f, 0.68f)); Attach("NeedleRpm", _rpm);

            var digits = a.Effect("Digits", 14f, true); var gear = Anchor("AnchorGear", new Vector3(0f, -0.2f, 0.683f)); _gear = new GlyphStrip(gear, "Gear", digits, 1, 16, 0.026f, 0.034f, 0f); gear.localPosition += new Vector3(0f, 0f, -0.012f);
            var sp = new GameObject("Digital speed").transform; sp.SetParent(root, false); sp.localPosition = _speed.localPosition + new Vector3(0f, -0.036f, -0.012f); _digits = new GlyphStrip(sp, "Speed digits", digits, 3, 16, 0.011f, 0.016f, 0.0005f);
            var warn = Anchor("AnchorWarn", new Vector3(0f, -0.298f, 0.682f)); warn.localPosition = new Vector3(0f, gear.localPosition.y + 0.036f, gear.localPosition.z); _warn = new GlyphStrip(warn, "Warning lamps", a.Effect("WarningLights", 16f, true), 8, 8, 0.011f, 0.011f, 0.001f); warn.localScale = Vector3.one * 0.75f;

            _nitroMat = a.Effect("", 12f, true); var bar = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(bar.GetComponent<Collider>()); bar.name = "Nitro gauge"; _nitro = bar.transform; _nitro.SetParent(root, false); var br = bar.GetComponent<MeshRenderer>(); br.shadowCastingMode = ShadowCastingMode.Off; br.sharedMaterial = _nitroMat; br.enabled = _nitroMat != null; if (_nitroMat != null) _nitroMat.SetColor("_Color", new Color(0.1f, 0.75f, 1f, 1f));
            _nitroY = gear.localPosition + new Vector3(0f, -0.045f, 0f);

            _dropsMat = a.Effect("GlassDrops", 0.9f, false); if (_dropsMat != null) { _drops = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(_drops.GetComponent<Collider>()); _drops.name = "Drops on the windscreen"; var t = _drops.transform; t.SetParent(root, false); t.localPosition = new Vector3(0.37f, 0.10f, 0.86f); t.localRotation = Quaternion.Euler(52f, 0f, 0f); t.localScale = new Vector3(1.35f, 0.95f, 1f); _dropsMat.SetTextureScale("_MainTex", new Vector2(1.6f, 1.1f)); var r = _drops.GetComponent<MeshRenderer>(); r.sharedMaterial = _dropsMat; r.shadowCastingMode = ShadowCastingMode.Off; }
            _glow = LightKit.Point(root, "Dash glow", new Vector3(0.1f, -0.05f, 0.35f), 1.3f, 0.12f, new Color(0.75f, 0.85f, 1f));
            MakeMirror(root); Layers.Set(gameObject, Layers.Prop);
        }

        private Vector3 _nitroY;
        private static Transform Find(Transform root, string name) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t; return null; }

        private void MakeMirror(Transform root)
        {
            _mirrorMat = GameAssets.Instance.Effect("", 1f, false, 0f, true); if (_mirrorMat == null) return;
            var at = _model != null ? Find(_model.transform, "AnchorMirror") : null; _mirror = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(_mirror.GetComponent<Collider>()); _mirror.name = "Mirror image"; var t = _mirror.transform; t.SetParent(root, false);
            t.localPosition = (at != null ? root.InverseTransformPoint(at.position) : new Vector3(0.31f, 0.10f, 0.36f)) + new Vector3(0f, 0f, -0.006f);
            // Turned towards the driver; mirrored horizontally by a negative texture scale.
            t.localRotation = Quaternion.LookRotation(t.localPosition.normalized, Vector3.up); t.localRotation = Quaternion.Euler(t.localRotation.eulerAngles.x * 0.3f, t.localRotation.eulerAngles.y * 0.35f, 0f); t.localScale = new Vector3(0.205f, 0.052f, 1f);
            var r = _mirror.GetComponent<MeshRenderer>(); r.sharedMaterial = _mirrorMat; r.shadowCastingMode = ShadowCastingMode.Off; _mirrorMat.SetTextureScale("_MainTex", new Vector2(-1f, 1f)); _mirrorMat.SetTextureOffset("_MainTex", new Vector2(1f, 0f));
        }

        private void MirrorCamera(bool on)
        {
            if (on && _mirrorCam == null && _mirrorMat != null)
            {
                _mirrorTex = new RenderTexture(512, 128, 24, RenderTextureFormat.ARGB32) { name = "Mirror", hideFlags = HideFlags.DontSave }; _mirrorMat.SetTexture("_MainTex", _mirrorTex);
                var g = new GameObject("Mirror camera"); g.transform.SetParent(_car.transform, false); g.transform.localPosition = new Vector3(0f, -_car.Spec.comHeight + _car.Spec.bodySize.y * 0.9f, _car.Rig.back + 0.25f); g.transform.localRotation = Quaternion.Euler(2f, 180f, 0f);
                _mirrorCam = g.AddComponent<Camera>(); _mirrorCam.targetTexture = _mirrorTex; _mirrorCam.fieldOfView = 17f; _mirrorCam.nearClipPlane = 0.3f; _mirrorCam.farClipPlane = 220f; _mirrorCam.cullingMask = ~(1 << Layers.Prop);
                // The mirror is tiny, so everything expensive is switched off for it.
                var hd = g.AddComponent<HDAdditionalCameraData>(); hd.customRenderingSettings = true;
                foreach (var f in new[] { FrameSettingsField.SSR, FrameSettingsField.SSAO, FrameSettingsField.Volumetrics, FrameSettingsField.ContactShadows, FrameSettingsField.ShadowMaps, FrameSettingsField.MotionBlur, FrameSettingsField.DepthOfField, FrameSettingsField.Bloom, FrameSettingsField.Decals })
                { hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; hd.renderingPathCustomFrameSettings.SetEnabled(f, false); }
            }
            if (_mirrorCam != null) _mirrorCam.gameObject.SetActive(on); if (_mirror != null) _mirror.SetActive(on);
        }

        public void Show(bool on) { _shown = on; gameObject.SetActive(on); MirrorCamera(on && QualityManager.Mirror); }

        private void LateUpdate()
        {
            if (!_shown || _car == null) return; var sim = _car.Sim; float dt = Time.deltaTime;
            _wheel.localRotation = Quaternion.Euler(_tilt) * Quaternion.AngleAxis(-sim.Steer * Mathf.Rad2Deg * WheelRatio, Vector3.forward);
            _speedShown = MX.Damp(_speedShown, sim.SpeedKmh, 14f, dt); _rpmShown = MX.Damp(_rpmShown, sim.Rpm, 16f, dt);
            _speed.localRotation = Quaternion.Euler(0f, 0f, 135f - 270f * Mathf.Clamp01(_speedShown / MaxSpeed)); _rpm.localRotation = Quaternion.Euler(0f, 0f, 135f - 270f * Mathf.Clamp01(_rpmShown / MaxRpm));

            var white = new Color32(255, 246, 230, 255); bool shift = sim.Rpm > sim.Spec.redline * 0.94f && Mathf.Repeat(Time.time, 0.16f) < 0.08f;
            _gear.Set(0, sim.Gear < 0 ? GlyphR : _car.Hold ? GlyphN : sim.Gear, shift ? new Color32(255, 50, 30, 255) : white); _gear.Apply();
            _digits.Number(Mathf.RoundToInt(sim.SpeedKmh * (GameRoot.Settings.mph ? 0.6214f : 1f)), white); _digits.Apply();

            bool blink = Mathf.Repeat(Time.time, 0.7f) < 0.4f; float steer = _car.Input.steer;
            Warn(0, _car.Damage > 0.45f, new Color32(255, 150, 20, 255)); Warn(1, sim.AbsActive, new Color32(255, 170, 30, 255)); Warn(2, sim.TractionActive, new Color32(255, 170, 30, 255)); Warn(3, _car.Input.handbrake || _car.Hold, new Color32(255, 40, 30, 255)); Warn(4, _car.Damage > 0.75f, new Color32(255, 40, 30, 255)); Warn(5, true, new Color32(60, 140, 255, 255));
            Warn(6, blink && steer < -0.5f && sim.SpeedKmh < 50f, new Color32(60, 230, 90, 255)); Warn(7, blink && steer > 0.5f && sim.SpeedKmh < 50f, new Color32(60, 230, 90, 255)); _warn.Apply();

            const float width = 0.055f; float n = Mathf.Max(0.001f, sim.Nitro); _nitro.localScale = new Vector3(width * n, 0.0045f, 1f); _nitro.localPosition = _nitroY + new Vector3(-width * 0.5f * (1f - n), 0f, 0f);
            if (_drops != null) { var w = WeatherController.Current; float rain = w != null ? w.Now.rain * (w.Covered ? 0.35f : 1f) : 0f; _drops.SetActive(rain > 0.05f); _dropsMat.SetColor("_Color", new Color(1f, 1f, 1f, rain * 0.55f)); _dropsMat.SetTextureOffset("_MainTex", new Vector2(0f, Mathf.Repeat(Time.time * 0.03f, 1f))); }
        }

        private void Warn(int i, bool on, Color32 c) => _warn.Set(i, i, on ? c : new Color32(26, 26, 28, 60));

        private void OnDestroy()
        {
            _gear?.Dispose(); _digits?.Dispose(); _warn?.Dispose(); if (_mirrorTex != null) { _mirrorTex.Release(); Destroy(_mirrorTex); } if (_mirrorCam != null) Destroy(_mirrorCam.gameObject);
        }
    }
}
