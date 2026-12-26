using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Entry point of the open world. The scene holds the static city; this creates the moving parts around the player's car.</summary>
    public sealed class CityScene : MonoBehaviour
    {
        public Transform city; public Light moon; public LampPool lamps; public WeatherController weather;

        public static CityScene Current { get; private set; }
        public static float Grip => WeatherController.Current != null ? WeatherController.Current.Grip : 1f;
        public Vehicle Player { get; private set; } public CameraRig Rig { get; private set; } public Cockpit Cabin { get; private set; }
        public TrafficManager Traffic { get; private set; } public PoliceManager Police { get; private set; } public ActivityManager Activities { get; private set; } public ParkingManager Parking { get; private set; }

        private float _upside; private DriveInput _input;

        private void Awake() { Current = this; GameRoot.Ensure(); }
        private void OnDestroy() { if (Current == this) Current = null; }

        private void Start()
        {
            var root = GameRoot.Instance; if (root == null) { Debug.LogError("Gece Hattı: start the game from the Bootstrap, Garage or NeonMerkez scene."); enabled = false; return; }
            Physics.gravity = new Vector3(0f, -MX.G, 0f); EffectsHub.Ensure(); Rig = CameraRig.Create(); if (weather != null) { weather.Init(city, moon); weather.Set(root.Profile.settings.weather, root.Profile.settings.time, true); }
            SpawnPlayer(); Traffic = Child<TrafficManager>("Traffic"); Traffic.Init(Player.transform); Police = Child<PoliceManager>("Police"); Police.Init(Player, Traffic); Parking = Child<ParkingManager>("Parking"); Parking.Init(Player); Activities = Child<ActivityManager>("Activities"); Activities.Init(this);
            Rig.SetMode((CameraMode)root.Profile.settings.camera); Rig.Follow(Player, Cabin); QualityManager.Changed += OnQuality; OnQuality(); root.Ui.EnterCity(this);
            var want = root.Request; if (want != StartWith.FreeRoam) Activities.Begin(want == StartWith.Race ? Activity.Race : want == StartWith.TimeTrial ? Activity.TimeTrial : Activity.Police); else Activities.Stop(true);
            Police.Brain.OnState += OnPolice;
        }

        private T Child<T>(string name) where T : Component { var g = new GameObject(name); g.transform.SetParent(transform, false); return g.AddComponent<T>(); }

        private void SpawnPlayer()
        {
            var root = GameRoot.Instance; var own = root.Profile.Active; var spec = CarCatalog.WithUpgrades(CarCatalog.Get(own.id), own.engine, own.tires, own.brakes, own.nitro); var plan = CityPlan.Shared; plan.SpawnPoint(out var pos, out var dir);
            // Out of the workshop when coming from the garage, otherwise where the car was last parked.
            if (root.FromGarage) { foreach (var m in plan.Markers) if (m.kind == MarkerKind.Garage) { pos = m.pos; dir = m.dir; } } else if (root.Profile.lastParking >= 0 && root.Profile.lastParking < plan.Parking.Count) { var s = plan.Parking[root.Profile.lastParking]; pos = s.pos; dir = s.dir; }
            Player = Vehicle.Create(own.id, spec, (HandlingMode)root.Profile.settings.handling, Profile.Paints[own.color], pos, dir, "Player"); Player.IsPlayer = true; Player.Damage = own.damage; Player.Sim.ManualGearbox = root.Profile.settings.manual; Player.Sim.WeatherGrip = Grip; Player.Rig.Head(true);
            Player.gameObject.AddComponent<CarEffects>().Init(Player); Player.gameObject.AddComponent<CarAudio>().Init(Player, true); Player.gameObject.AddComponent<CarLights>().Init(Player); Cabin = Cockpit.Create(Player); root.FromGarage = false;
        }

        public void ApplySettings()
        {
            var s = GameRoot.Settings; Player.Sim.Assists = Assists.For((HandlingMode)s.handling); Player.Sim.ManualGearbox = s.manual; if (weather != null) weather.Set(s.weather, s.time, false); if ((int)Rig.Mode != s.camera) Rig.SetMode((CameraMode)s.camera);
        }

        private void OnQuality() { if (lamps != null) lamps.Configure(QualityManager.Lamps, QualityManager.ShadowLamps); if (Player != null) Player.GetComponent<CarLights>().Refresh(); if (Traffic != null) Traffic.Resize(); EffectsHub.Budget(QualityManager.Particles); }
        private void OnDisable() => QualityManager.Changed -= OnQuality;

        /// <summary>Outcomes in free roam; the police activity scores its own.</summary>
        private void OnPolice(PoliceState s)
        {
            var root = GameRoot.Instance; if (Activities.Current == Activity.Police || root == null) return; var hud = root.Ui.Hud;
            if (s == PoliceState.Chase) hud.Big("ARANIYORSUN", "Polis peşinde", 2f);
            else if (s == PoliceState.Escaped) { root.Profile.cash += 500; hud.Toast("Kaçtın +500 ₺", new Color(0.3f, 1f, 0.5f)); AudioHub.Ui("ui_reward"); }
            else if (s == PoliceState.Busted) { int fine = Mathf.Min(root.Profile.cash, 1500); root.Profile.cash -= fine; hud.Big("YAKALANDIN", $"Ceza {fine:N0} ₺", 3.5f); AudioHub.Ui("ui_error"); }
        }

        public void ToGarage() { SaveCar(); GameRoot.Instance.Request = StartWith.FreeRoam; GameRoot.Instance.Load(GameRoot.Garage); }
        private void SaveCar() { if (Player != null) GameRoot.Instance.Profile.Active.damage = Player.Damage; }

        private void Update()
        {
            var root = GameRoot.Instance; if (root.Loading) return; var c = root.Controls; if (c.PausePressed) { if (root.Paused) root.Ui.ClosePause(); else if (!root.Ui.Hud.ResultOpen) { SaveCar(); root.Ui.OpenPause(); } } if (root.Paused) return;
            _input = c.Drive(root.Profile.settings.steering); if (Activities.Over) { Player.Rig.Head(true); } else Player.Input = _input; Player.Sim.WeatherGrip = Grip;
            if (c.ShiftUpPressed) Player.Sim.ShiftUp(); if (c.ShiftDownPressed) Player.Sim.ShiftDown(); if (c.CameraPressed) { Rig.Next(); root.Profile.settings.camera = (int)Rig.Mode; root.Ui.Hud.Toast("Kamera: " + CameraRig.Names[(int)Rig.Mode], Color.white); }
            Rig.RearLook = c.RearLook; Rig.Look = c.Look; if (c.ResetPressed) ResetPlayer(true);
            _upside = Player.transform.up.y < 0.25f && Player.Body.linearVelocity.sqrMagnitude < 4f ? _upside + Time.deltaTime : 0f; if (_upside > 2.5f || Player.Body.position.y < -11f) ResetPlayer(false);
        }

        /// <summary>Puts the car back on the course or on the nearest lane.</summary>
        public void ResetPlayer(bool asked)
        {
            if (Player.Hold) return; if (asked && Police.Brain.State == PoliceState.Chase && Player.transform.up.y > 0.5f) { GameRoot.Instance.Ui.Hud.Toast("Takip sırasında sıfırlama yok", new Color(1f, 0.6f, 0.2f)); return; }
            _upside = 0f; if (!Activities.ResetPoint(out var pos, out var dir)) { var h = CityPlan.Shared.Roads.Nearest(MX.XZ(Player.Body.position), MX.XZ(Player.transform.forward), out float s, out _); s = Mathf.Clamp(s, h.Start + 2f, h.End - 2f); pos = TrafficSim.LanePoint(h, 0, s); dir = h.At(s).dir; }
            Player.Place(pos, dir); Rig.Snap();
        }
    }
}
