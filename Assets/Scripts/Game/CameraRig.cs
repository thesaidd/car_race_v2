using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    public enum CameraMode { Chase, Close, Hood, Cockpit }

    /// <summary>
    /// All driving cameras in one rig. Motion comes from the car's own state (acceleration, slip, suspension); it is low-pass filtered,
    /// has hard limits and scales with the shake setting, so it stays comfortable.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public static readonly string[] Names = { "Takip", "Yakın takip", "Kaput", "Kokpit" };

        public Camera Cam { get; private set; }
        public CameraMode Mode { get; private set; }
        public bool RearLook { get; set; }
        public Vector2 Look { get; set; }

        private Vehicle _car; private Cockpit _cockpit; private float _yaw, _fov = 60f, _kick, _rough, _dist, _lookYaw; private Vector3 _accel, _lastVel, _head; private readonly float[] _comp = new float[4]; private bool _snap = true;
        private HDAdditionalCameraData _hd;

        public static CameraRig Create()
        {
            foreach (var other in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (other.CompareTag("MainCamera")) Destroy(other.gameObject);
            var g = new GameObject("Camera") { tag = "MainCamera" }; var c = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); var r = g.AddComponent<CameraRig>(); r.Cam = c; r._hd = g.AddComponent<HDAdditionalCameraData>();
            c.nearClipPlane = 0.06f; c.farClipPlane = 2600f; r._hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; r._hd.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; r._hd.dithering = true; r._hd.allowDynamicResolution = true; r._hd.volumeLayerMask = 1;
            return r;
        }

        public void Follow(Vehicle car, Cockpit cockpit)
        {
            if (_car != null) _car.Impact -= OnImpact; _car = car; _cockpit = cockpit; if (_car != null) _car.Impact += OnImpact; Snap(); SetMode(Mode);
        }

        private void OnDestroy() { if (_car != null) _car.Impact -= OnImpact; CarAudio.Cabin = 0f; }
        private void OnImpact(float dv, Vector3 at, Collider other) => _kick = Mathf.Min(1f, _kick + dv * 0.05f);

        /// <summary>Jumps to the target instead of easing, after a teleport.</summary>
        public void Snap() { _snap = true; }

        public void SetMode(CameraMode m)
        {
            Mode = m; bool inside = m == CameraMode.Cockpit; if (_cockpit != null) _cockpit.Show(inside); CarAudio.Cabin = inside ? 1f : 0f; _snap = true;
        }
        public void Next() => SetMode((CameraMode)(((int)Mode + 1) % 4));

        private void LateUpdate()
        {
            if (_car == null || _car.Sim == null) return;
            float dt = Time.deltaTime; if (dt <= 0f) return; var s = GameRoot.Settings; var t = _car.transform; var sim = _car.Sim; Vector3 vel = _car.Body.linearVelocity; float speed = vel.magnitude;
            if (_snap) { _lastVel = vel; _accel = _head = Vector3.zero; _yaw = Yaw(t.forward); }

            Vector3 raw = Quaternion.Inverse(t.rotation) * ((vel - _lastVel) / dt); _lastVel = vel; raw = Vector3.ClampMagnitude(raw, 30f); _accel = MX.Damp(_accel, raw, 5f, dt);
            float bump = 0f; for (int i = 0; i < 4; i++) { bump += Mathf.Abs(sim.Wheels[i].compression - _comp[i]) / dt; _comp[i] = sim.Wheels[i].compression; }
            _rough = MX.Damp(_rough, Mathf.Clamp01(bump * 0.12f), 9f, dt); _kick = MX.Damp(_kick, 0f, 5f, dt);

            float baseFov = Mode == CameraMode.Cockpit ? s.cockpitFov : s.chaseFov + (Mode == CameraMode.Hood ? 4f : 0f);
            float wide = MX.Smooth(12f, 85f, speed) * (Mode == CameraMode.Cockpit ? 5f : 13f) + (sim.NitroActive ? (Mode == CameraMode.Cockpit ? 2f : 5f) : 0f);
            _fov = _snap ? baseFov : MX.Damp(_fov, baseFov + wide, 3.2f, dt); Cam.fieldOfView = _fov;

            if (Mode == CameraMode.Chase || Mode == CameraMode.Close) Chase(t, vel, speed, dt); else Fixed(t, dt);

            float amp = s.shake * (0.004f + 0.012f * _rough * Mathf.Clamp01(speed / 30f) + 0.05f * _kick) * Mathf.Clamp01(speed / 12f + _kick) * (Mode == CameraMode.Cockpit ? 0.35f : 1f), time = Time.time;
            transform.position += transform.right * (Mathf.PerlinNoise(time * 13f, 0.3f) - 0.5f) * amp + transform.up * (Mathf.PerlinNoise(0.7f, time * 15f) - 0.5f) * amp;
            transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time * 11f, 5f) - 0.5f) * amp * 14f, 0f, (Mathf.PerlinNoise(5f, time * 9f) - 0.5f) * amp * 14f);
            _snap = false;
        }

        private static float Yaw(Vector3 f) => Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;

        private void Chase(Transform t, Vector3 vel, float speed, float dt)
        {
            bool close = Mode == CameraMode.Close; float dist = close ? 4.3f : 5.9f, height = close ? 1.25f : 1.75f;
            // In a slide the camera looks part of the way towards the direction of travel, so the driver sees where the car is going.
            float want = Yaw(t.forward); if (speed > 6f && Vector3.Dot(vel, t.forward) > 0f) want = Mathf.LerpAngle(want, Yaw(vel), 0.45f);
            _yaw = _snap ? want : Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-dt * (close ? 9f : 6.5f)));
            _lookYaw = MX.Damp(_lookYaw, Look.x * 130f, 8f, dt); float yaw = _yaw + _lookYaw + (RearLook ? 180f : 0f);
            float stretch = Mathf.Clamp(_accel.z * 0.018f, -0.25f, 0.35f) + MX.Smooth(20f, 90f, speed) * 0.5f; _dist = _snap ? dist : MX.Damp(_dist, dist + stretch, 6f, dt);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f); Vector3 pivot = t.position + Vector3.up * (height * 0.62f), pos = pivot + q * new Vector3(Mathf.Clamp(-_accel.x * 0.006f, -0.12f, 0.12f), height * 0.55f, -_dist);
            Vector3 d = pos - pivot; float len = d.magnitude;
            if (Physics.SphereCast(pivot, 0.28f, d / len, out var hit, len, Layers.SightMask, QueryTriggerInteraction.Ignore)) pos = pivot + d / len * Mathf.Max(1.2f, hit.distance - 0.05f);
            transform.position = pos; transform.rotation = Quaternion.LookRotation(pivot + Vector3.up * 0.12f + q * Vector3.forward * 5f - pos, Vector3.up);
        }

        private void Fixed(Transform t, float dt)
        {
            bool inside = Mode == CameraMode.Cockpit; Vector3 local = inside ? Cockpit.Eye(_car.Spec) : new Vector3(0f, -_car.Spec.comHeight + _car.Spec.bodySize.y * 0.86f, _car.Rig.front * 0.36f);
            // The head lags behind the cabin: back under power, forward under braking, outwards in corners.
            Vector3 lag = new Vector3(Mathf.Clamp(-_accel.x * 0.0022f, -0.03f, 0.03f), Mathf.Clamp(-_accel.y * 0.0010f, -0.015f, 0.015f), Mathf.Clamp(-_accel.z * 0.0024f, -0.035f, 0.045f)) * Mathf.Lerp(0.4f, 1.2f, GameRoot.Settings.shake);
            _head = MX.Damp(_head, inside ? lag : lag * 0.4f, 7f, dt); _lookYaw = MX.Damp(_lookYaw, Look.x * (inside ? 95f : 60f), 8f, dt);
            // Looking slightly into the corner, as a driver does.
            float into = inside ? Mathf.Clamp(_car.Sim.SteerInput * 7f, -7f, 7f) * Mathf.Clamp01(_car.Sim.SpeedKmh / 60f) : 0f;
            transform.position = t.TransformPoint(local + _head); transform.rotation = t.rotation * Quaternion.Euler(RearLook ? 4f : inside ? 3f : 2f, RearLook ? 180f : _lookYaw + into, Mathf.Clamp(_accel.x * 0.05f, -1.2f, 1.2f));
        }
    }
}
