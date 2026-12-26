using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeceHatti
{
    /// <summary>
    /// Shared effects for every vehicle: one particle system per effect type and one skid mesh. Emitting costs no allocations
    /// and the particle caps bound the cost whatever happens on screen.
    /// </summary>
    public sealed class EffectsHub : MonoBehaviour
    {
        private const int SkidQuads = 3000;
        private static EffectsHub _hub;
        private ParticleSystem _smoke, _spray, _sparks, _flame;
        private Material _smokeMat, _sprayMat;

        private readonly List<Vector3> _sv = new List<Vector3>(SkidQuads * 4); private readonly List<Color32> _sc = new List<Color32>(SkidQuads * 4);
        private Mesh _skidMesh; private int _skidNext; private bool _skidDirty;

        public static void Ensure()
        {
            if (_hub != null) return;
            _hub = new GameObject("Effects").AddComponent<EffectsHub>();
        }

        private void Awake()
        {
            _hub = this; var a = GameAssets.Instance;
            _smokeMat = a.Effect("Smoke", 1.1f, false, 0.6f); _sprayMat = a.Effect("Smoke", 1.6f, false, 0.4f);
            _smoke = Make("Smoke", _smokeMat, 700, -0.05f, 1.6f, 0f, true);
            _spray = Make("Spray", _sprayMat, 900, 0.35f, 1.2f, 0f, true);
            _sparks = Make("Sparks", a.Effect("Glow", 260f, true), 500, 1f, 0f, 0.05f, false);
            _flame = Make("Flame", a.Effect("Glow", 190f, true), 260, 0f, 0f, 0.02f, false);
            Skids(a);
        }

        /// <summary>Particle ceiling follows the quality level.</summary>
        public static void Budget(float scale)
        {
            if (_hub == null) return;
            Max(_hub._smoke, 700 * scale); Max(_hub._spray, 900 * scale); Max(_hub._sparks, 500 * scale);
        }
        private static void Max(ParticleSystem p, float n) { var m = p.main; m.maxParticles = Mathf.Max(60, (int)n); }

        private ParticleSystem Make(string name, Material mat, int max, float gravity, float grow, float stretch, bool spin)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.gravityModifier = gravity; m.playOnAwake = false; m.loop = true; m.startSpeed = 0f; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var c = p.colorOverLifetime; c.enabled = true; var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(spin ? 0.2f : 1f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            c.color = grad;
            if (grow > 0f) { var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f + grow)); }
            if (spin) { var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f); }
            var re = g.GetComponent<ParticleSystemRenderer>(); re.sharedMaterial = mat; re.enabled = mat != null; re.shadowCastingMode = ShadowCastingMode.Off; re.receiveShadows = false;
            if (stretch > 0f) { re.renderMode = ParticleSystemRenderMode.Stretch; re.velocityScale = stretch; re.lengthScale = 1f; }
            p.Play(); return p;
        }

        private static void Emit(ParticleSystem p, Vector3 at, Vector3 vel, float size, float life, Color32 color, bool spin)
        {
            var e = new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = color };
            if (spin) e.rotation = Random.value * 360f;
            p.Emit(e, 1);
        }

        public static void Smoke(Vector3 at, Vector3 vel, float amount)
        {
            if (_hub == null) return; byte a = (byte)Mathf.Clamp(amount * 120f, 12f, 130f);
            Emit(_hub._smoke, at + Random.insideUnitSphere * 0.12f, vel + Random.insideUnitSphere * 0.7f + Vector3.up * 0.5f, 0.7f + amount * 0.5f, 1.1f + Random.value * 0.7f, new Color32(210, 212, 220, a), true);
        }

        public static void Spray(Vector3 at, Vector3 vel, float amount)
        {
            if (_hub == null) return; byte a = (byte)Mathf.Clamp(amount * 70f, 8f, 80f);
            Emit(_hub._spray, at, vel + Random.insideUnitSphere * 0.9f + Vector3.up * (0.8f + amount), 0.45f + amount * 0.45f, 0.45f + Random.value * 0.35f, new Color32(188, 200, 220, a), true);
        }

        public static void Sparks(Vector3 at, Vector3 normal, Vector3 vel, int count)
        {
            if (_hub == null) return;
            for (int i = 0; i < count; i++) Emit(_hub._sparks, at, vel * Random.Range(0.35f, 0.8f) + normal * Random.Range(0.5f, 3f) + Random.insideUnitSphere * 3f, Random.Range(0.02f, 0.05f), Random.Range(0.2f, 0.7f), new Color32(255, 190, 90, 255), false);
        }

        public static void Flame(Vector3 at, Vector3 vel, bool nitro)
        {
            if (_hub == null) return;
            Emit(_hub._flame, at, vel, nitro ? 0.20f : 0.32f, nitro ? 0.07f : 0.11f, nitro ? new Color32(90, 150, 255, 220) : new Color32(255, 150, 50, 255), false);
        }

        // ------------------------------------------------ skid marks

        private void Skids(GameAssets a)
        {
            var g = new GameObject("Skid marks"); g.transform.SetParent(transform, false);
            for (int i = 0; i < SkidQuads * 4; i++) { _sv.Add(Vector3.zero); _sc.Add(default); }
            var uv = new Vector2[SkidQuads * 4]; var idx = new int[SkidQuads * 6];
            for (int q = 0; q < SkidQuads; q++)
            {
                int v = q * 4, t = q * 6; uv[v] = new Vector2(0f, 0f); uv[v + 1] = new Vector2(1f, 0f); uv[v + 2] = new Vector2(0f, 1f); uv[v + 3] = new Vector2(1f, 1f);
                idx[t] = v; idx[t + 1] = v + 2; idx[t + 2] = v + 1; idx[t + 3] = v + 1; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            _skidMesh = new Mesh { name = "Skid marks", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt16 }; _skidMesh.MarkDynamic();
            _skidMesh.SetVertices(_sv); _skidMesh.SetColors(_sc); _skidMesh.uv = uv; _skidMesh.triangles = idx; _skidMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            g.AddComponent<MeshFilter>().sharedMesh = _skidMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = a.Effect("SkidMark", 0.02f, false); r.enabled = r.sharedMaterial != null; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Adds one segment between two wheel contact edges. The oldest segment is reused when the buffer is full.</summary>
        public static void Skid(Vector3 l0, Vector3 r0, Vector3 l1, Vector3 r1, byte a0, byte a1)
        {
            if (_hub == null) return; int v = _hub._skidNext * 4; _hub._skidNext = (_hub._skidNext + 1) % SkidQuads;
            _hub._sv[v] = l0; _hub._sv[v + 1] = r0; _hub._sv[v + 2] = l1; _hub._sv[v + 3] = r1;
            _hub._sc[v] = _hub._sc[v + 1] = new Color32(255, 255, 255, a0); _hub._sc[v + 2] = _hub._sc[v + 3] = new Color32(255, 255, 255, a1); _hub._skidDirty = true;
        }

        public static void ClearSkids()
        {
            if (_hub == null) return; for (int i = 0; i < _hub._sc.Count; i++) _hub._sc[i] = default; _hub._skidDirty = true;
        }

        private void LateUpdate()
        {
            if (!_skidDirty) return; _skidDirty = false;
            _skidMesh.SetVertices(_sv, 0, _sv.Count, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices); _skidMesh.SetColors(_sc);
        }

        private void OnDestroy() { if (_hub == this) _hub = null; if (_skidMesh != null) Destroy(_skidMesh); }
    }
}
