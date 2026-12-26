using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>The home garage: three bays that show the owned cars where the player left them, and a camera that frames the chosen bay.</summary>
    public sealed class GarageScene : MonoBehaviour
    {
        public Transform[] bays = new Transform[Profile.Slots]; public Camera view;
        public static GarageScene Current { get; private set; }
        /// <summary>Index in the catalogue of the car being looked at. It may be one the player does not own yet.</summary>
        public int Browse { get; private set; }
        public CarSpec Spec => CarCatalog.Playable[Browse]; public OwnedCar Owned => GameRoot.Instance.Profile.Find(Spec.id);

        private readonly Dictionary<string, CarRig> _cars = new Dictionary<string, CarRig>(); private Vector3 _focus; private float _orbit = 28f, _spin;

        private void Awake() { Current = this; GameRoot.Ensure(); }
        private void OnDestroy() { if (Current == this) Current = null; }

        private void Start()
        {
            var root = GameRoot.Instance; if (root == null) { Debug.LogError("Gece Hattı: start the game from the Bootstrap, Garage or NeonMerkez scene."); enabled = false; return; }
            for (int i = 0; i < CarCatalog.Playable.Length; i++) if (CarCatalog.Playable[i].id == root.Profile.selected) Browse = i; Refresh(); _focus = FocusPoint(); root.Ui.EnterGarage(this); AudioHub.Bed("garage_loop", 0.6f); if (view.GetComponent<AudioListener>() == null) view.gameObject.AddComponent<AudioListener>(); view.GetComponent<HDAdditionalCameraData>().antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        }

        /// <summary>Rebuilds what stands in the bays from the profile.</summary>
        public void Refresh()
        {
            var p = GameRoot.Instance.Profile; foreach (var own in p.cars) { var rig = Show(own.id); rig.transform.SetPositionAndRotation(bays[own.slot].position + Vector3.up * rig.comHeight, bays[own.slot].rotation); rig.Paint(Profile.Paints[own.color]); rig.gameObject.SetActive(true); }
            // A car that is for sale stands in a free bay while it is being looked at.
            foreach (var c in CarCatalog.Playable) if (p.Find(c.id) == null) { var rig = Show(c.id); int free = FreeBay(); rig.gameObject.SetActive(c.id == Spec.id && free >= 0); if (free >= 0) rig.transform.SetPositionAndRotation(bays[free].position + Vector3.up * rig.comHeight, bays[free].rotation); rig.Paint(Profile.Paints[4]); }
        }

        private int FreeBay() { var p = GameRoot.Instance.Profile; for (int i = 0; i < bays.Length; i++) { bool used = false; foreach (var c in p.cars) used |= c.slot == i; if (!used) return i; } return -1; }

        private CarRig Show(string id)
        {
            if (_cars.TryGetValue(id, out var r)) return r; var prefab = GameAssets.Instance.Car(id); r = prefab != null ? Instantiate(prefab, transform).GetComponent<CarRig>() : CarAssembler.Assemble(null, CarCatalog.Get(id), false); r.name = id; r.Tail(false); r.Head(false); r.Indicator(false); return _cars[id] = r;
        }

        private Vector3 FocusPoint() => _cars.TryGetValue(Spec.id, out var r) ? r.transform.position : bays[0].position;
        public void Next(int step) { int n = CarCatalog.Playable.Length; Browse = (Browse + step + n) % n; if (Owned != null) GameRoot.Instance.Profile.Select(Spec.id); Refresh(); AudioHub.Ui("ui_move"); GameRoot.Instance.Save(); }

        public void Drive(StartWith what) { var root = GameRoot.Instance; if (Owned == null) return; root.Profile.Select(Spec.id); root.Request = what; root.FromGarage = true; root.Load(GameRoot.City); }

        private void LateUpdate()
        {
            var root = GameRoot.Instance; if (root == null || view == null) return; float dt = Time.unscaledDeltaTime; Vector2 look = root.Controls.Look; _spin = Mathf.Clamp(_spin + look.x * 80f * dt, -60f, 32f); _orbit = 28f + _spin + Mathf.Sin(Time.unscaledTime * 0.12f) * 9f; _focus = MX.Damp(_focus, FocusPoint(), 4f, dt);
            Quaternion q = Quaternion.Euler(9f, _orbit, 0f); int bay = Mathf.Clamp(Owned != null ? Owned.slot : FreeBay(), 0, bays.Length - 1); q = Quaternion.Euler(0f, bays[bay].eulerAngles.y + 180f, 0f) * q; Vector3 right = q * Vector3.right;
            // The car sits left of centre so the panel on the right does not cover it.
            Vector3 target = _focus + right * 0.75f + Vector3.up * 0.1f; view.transform.position = target - q * Vector3.forward * 5.9f; view.transform.rotation = q; view.fieldOfView = 46f;
        }
    }
}
