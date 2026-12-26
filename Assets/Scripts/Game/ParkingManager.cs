using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeceHatti
{
    /// <summary>Street parking: watches the player with <see cref="ParkingJudge"/>, frames the bay in a state colour and gives text feedback.</summary>
    public sealed class ParkingManager : MonoBehaviour
    {
        public const int Reward = 250;
        private readonly ParkingJudge _judge = new ParkingJudge(); private Vehicle _player; private GameObject _frame; private Material _mat; private ParkState _last; private int _paid = -1; private bool _enabled = true;

        public void Init(Vehicle player)
        {
            _player = player; _mat = GameAssets.Instance.Effect("", 9f, true); _frame = new GameObject("Bay frame"); _frame.transform.SetParent(transform, false);
            var m = new Mesh { name = "Bay frame", hideFlags = HideFlags.DontSave }; const float t = 0.05f;
            var v = new Vector3[16]; var idx = new int[24]; int n = 0;
            void Quad(float x0, float z0, float x1, float z1) { int k = n * 4, q = n * 6; v[k] = new Vector3(x0, 0f, z0); v[k + 1] = new Vector3(x1, 0f, z0); v[k + 2] = new Vector3(x0, 0f, z1); v[k + 3] = new Vector3(x1, 0f, z1); idx[q] = k; idx[q + 1] = k + 2; idx[q + 2] = k + 1; idx[q + 3] = k + 1; idx[q + 4] = k + 2; idx[q + 5] = k + 3; n++; }
            Quad(-0.5f, -0.5f, 0.5f, -0.5f + t * 0.45f); Quad(-0.5f, 0.5f - t * 0.45f, 0.5f, 0.5f); Quad(-0.5f, -0.5f, -0.5f + t, 0.5f); Quad(0.5f - t, -0.5f, 0.5f, 0.5f);
            m.vertices = v; m.triangles = idx; _frame.AddComponent<MeshFilter>().sharedMesh = m; var r = _frame.AddComponent<MeshRenderer>(); r.sharedMaterial = _mat; r.enabled = _mat != null; r.shadowCastingMode = ShadowCastingMode.Off; _frame.SetActive(false);
        }

        public void SetPlayer(Vehicle v) => _player = v;
        public void SetActive(bool on) { _enabled = on; if (!on && _frame != null) { _frame.SetActive(false); GameRoot.Instance.Ui.Hud.Parking(null, Color.white, 0f); } }

        private void Update()
        {
            if (!_enabled || _player == null || Time.deltaTime <= 0f) return; var hud = GameRoot.Instance.Ui.Hud; var spots = CityPlan.Shared.Parking; Vector3 at = _player.Body.position - Vector3.up * _player.Spec.comHeight;
            Vector3 f = _player.transform.forward; Vector2 fwd = new Vector2(f.x, f.z).normalized; Vector3 size = _player.Spec.bodySize; float speed = _player.Body.linearVelocity.magnitude;
            Vector3 centre = at + _player.transform.forward * ((_player.Rig.front + _player.Rig.back) * 0.5f); var s = _judge.Tick(Time.deltaTime, spots, centre, fwd, speed, size);
            bool show = _judge.Spot != null && speed < 14f; _frame.SetActive(show); if (!show) { if (_last != ParkState.None) hud.Parking(null, Color.white, 0f); _last = ParkState.None; return; }

            Color c = s == ParkState.Parked ? new Color(0.1f, 1f, 0.35f) : s == ParkState.Hold ? new Color(0.35f, 0.9f, 0.55f) : s == ParkState.None ? new Color(0.35f, 0.65f, 1f) : s == ParkState.TooFast ? new Color(1f, 0.12f, 0.08f) : new Color(1f, 0.6f, 0.08f);
            var spot = _judge.Spot; _frame.transform.SetPositionAndRotation(spot.pos + Vector3.up * 0.05f, MX.Yaw(MX.XZ(spot.dir))); _frame.transform.localScale = new Vector3(spot.width, 1f, spot.length); if (_mat != null) _mat.SetColor("_Color", c);
            string text = s == ParkState.None ? $"Park yeri: {spot.area}" : s == ParkState.TooFast ? "Çok hızlı girdin. Çıkıp yavaşça tekrar dene" : s == ParkState.Crooked ? $"Aracı düzelt: {Mathf.RoundToInt(_judge.AngleError)}° eğik" : s == ParkState.Outside ? "Çizgilerin içine gir" : s == ParkState.Hold ? "Güzel. Şimdi dur" : "Park edildi. Araç burada kayıtlı";
            hud.Parking(text, c, s == ParkState.Parked ? 1f : _judge.Hold / ParkingJudge.HoldTime);
            if (s == ParkState.Parked && _last != ParkState.Parked) Done(spot); if (s == ParkState.TooFast && _last != ParkState.TooFast) AudioHub.Ui("ui_error"); _last = s;
        }

        private void Done(ParkingSpot spot)
        {
            var root = GameRoot.Instance; root.Profile.lastParking = spot.id; AudioHub.Ui("ui_confirm");
            // The same bay pays once until another one is used.
            if (_paid != spot.id) { _paid = spot.id; root.Profile.cash += Reward; root.Ui.Hud.Toast($"Düzgün park +{Reward} ₺", new Color(0.3f, 1f, 0.5f)); }
            root.Save();
        }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }
    }
}
