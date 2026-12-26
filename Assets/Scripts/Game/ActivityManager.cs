using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeceHatti
{
    public enum Activity { None, Race, TimeTrial, Police }

    /// <summary>Starts, runs and scores the three activities, and shows their markers in free roam.</summary>
    public sealed class ActivityManager : MonoBehaviour
    {
        private sealed class Rival { public Vehicle car; public AiDriver ai; public RaceEntry entry; public float bias = 1f; public int frame; }

        public Activity Current { get; private set; }
        public RaceSession Session { get; private set; }
        public RaceEntry Me { get; private set; }
        public float Elapsed { get; private set; }
        public bool Over { get; private set; }

        private CityScene _city; private readonly List<Rival> _rivals = new List<Rival>(); private readonly List<CarPose> _poses = new List<CarPose>(8); private readonly List<GameObject> _barriers = new List<GameObject>(); private readonly List<GameObject> _rings = new List<GameObject>(); private Material _ringMat; private GameObject _gate; private int _count = -1; private float _wrongShown;
        private const int RaceLaps = 2, TrialLaps = 3, Rivals = 5;
        private static readonly string[] Names = { "Deniz", "Rüzgar", "Ege", "Toprak", "Yaman" };

        public void Init(CityScene city)
        {
            _city = city; _ringMat = GameAssets.Instance.Effect("", 7f, true); var ring = Ring(); var colors = new[] { new Color(1f, 0.35f, 0.7f), new Color(0.25f, 0.85f, 1f), new Color(0.35f, 0.45f, 1f), new Color(1f, 0.7f, 0.2f) };
            foreach (var m in CityPlan.Shared.Markers)
            {
                var g = new GameObject("Marker " + m.title); g.transform.SetParent(transform, false); g.transform.position = m.pos + Vector3.up * 0.06f; g.AddComponent<MeshFilter>().sharedMesh = ring; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
                if (_ringMat != null) { var mat = new Material(_ringMat) { hideFlags = HideFlags.DontSave }; mat.SetColor("_Color", colors[(int)m.kind]); r.sharedMaterial = mat; } else r.enabled = false; _rings.Add(g);
            }
            if (_ringMat != null) { _gate = new GameObject("Checkpoint gate"); _gate.transform.SetParent(transform, false); _gate.AddComponent<MeshFilter>().sharedMesh = GateMesh(); var gr = _gate.AddComponent<MeshRenderer>(); var gm = new Material(_ringMat) { hideFlags = HideFlags.DontSave }; gm.SetColor("_Color", new Color(0.2f, 0.85f, 1f)); gr.sharedMaterial = gm; gr.shadowCastingMode = ShadowCastingMode.Off; _gate.SetActive(false); }
        }

        private void OnDestroy()
        {
            foreach (var g in _rings) if (g != null) Destroy(g.GetComponent<MeshRenderer>().sharedMaterial); if (_gate != null) Destroy(_gate.GetComponent<MeshRenderer>().sharedMaterial); if (_ringMat != null) Destroy(_ringMat);
        }

        private static Mesh Ring()
        {
            const int n = 40; var v = new Vector3[n * 4]; var c = new Color32[n * 4]; var t = new List<int>(n * 12);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); v[i * 4] = d * 2.7f; v[i * 4 + 1] = d * 3.1f; v[i * 4 + 2] = d * 3.1f; v[i * 4 + 3] = d * 3.1f + Vector3.up * 1.3f; c[i * 4] = c[i * 4 + 1] = new Color32(255, 255, 255, 230); c[i * 4 + 2] = new Color32(255, 255, 255, 120); c[i * 4 + 3] = new Color32(255, 255, 255, 0); int j = (i + 1) % n; for (int k = 0; k < 4; k += 2) t.AddRange(new[] { i * 4 + k, i * 4 + k + 1, j * 4 + k, j * 4 + k, i * 4 + k + 1, j * 4 + k + 1 }); }
            return new Mesh { name = "Marker ring", hideFlags = HideFlags.DontSave, vertices = v, colors32 = c, triangles = t.ToArray() };
        }

        /// <summary>Two light posts and a faint line on the road, one unit wide.</summary>
        private static Mesh GateMesh()
        {
            var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, byte lo, byte hi) { int k = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); c.Add(new Color32(255, 255, 255, lo)); c.Add(new Color32(255, 255, 255, lo)); c.Add(new Color32(255, 255, 255, hi)); c.Add(new Color32(255, 255, 255, hi)); t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            foreach (float s in new[] { -0.5f, 0.5f }) { Quad(new Vector3(s, 0f, -0.14f), new Vector3(s, 0f, 0.14f), new Vector3(s, 5f, -0.14f), new Vector3(s, 5f, 0.14f), 230, 0); Quad(new Vector3(s - 0.007f, 0f, 0f), new Vector3(s + 0.007f, 0f, 0f), new Vector3(s - 0.007f, 5f, 0f), new Vector3(s + 0.007f, 5f, 0f), 230, 0); }
            Quad(new Vector3(-0.5f, 0.04f, -0.12f), new Vector3(0.5f, 0.04f, -0.12f), new Vector3(-0.5f, 0.04f, 0.12f), new Vector3(0.5f, 0.04f, 0.12f), 110, 110);
            var m = new Mesh { name = "Gate", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); return m;
        }

        // ------------------------------------------------ start and stop

        public void Begin(Activity a)
        {
            Stop(false); Current = a; Over = false; Elapsed = 0f; _count = -1; var ui = GameRoot.Instance.Ui; var player = _city.Player; foreach (var g in _rings) g.SetActive(false); _city.Parking.SetActive(false); EffectsHub.ClearSkids(); GameRoot.Instance.Request = a == Activity.Race ? StartWith.Race : a == Activity.TimeTrial ? StartWith.TimeTrial : StartWith.Police;
            if (a == Activity.Police)
            {
                _city.Police.SetActive(true); _city.Traffic.SetActive(true); _city.Police.StartChase(1.4f); _city.Police.Brain.OnState += OnPolice; ui.Hud.Big("KAÇ!", "Görüş alanlarından çık ve izini kaybettir", 3f); ui.Hud.Mode(Current); return;
            }
            bool race = a == Activity.Race; var track = CityPlan.Shared.Track; Session = new RaceSession(track, race ? RaceLaps : TrialLaps); Session.OnCheckpoint += OnCheckpoint; Session.OnLap += OnLap; Session.OnFinish += OnFinish; Session.OnStart += OnStart;
            _city.Police.SetActive(false); _city.Traffic.SetActive(false); Barriers(true);
            // The player starts at the back: there is something to overtake.
            int slots = race ? Rivals + 1 : 1;
            for (int i = 0; i < slots; i++)
            {
                Session.GridSlot(i, out var pos, out var dir); if (i == slots - 1) { Me = Session.Add("Sen", true); player.Place(pos, dir); player.Hold = true; _city.Rig.Snap(); break; }
                var spec = CarCatalog.Playable[(i + 1) % 3]; var car = Vehicle.Create(spec.id, spec, HandlingMode.Balanced, Profile.Paints[(i * 3 + 1) % Profile.Paints.Length], pos, dir, Names[i]); car.Hold = true; car.Sim.WeatherGrip = CityScene.Grip; car.gameObject.AddComponent<CarEffects>().Init(car); car.gameObject.AddComponent<CarAudio>().Init(car, false); car.Rig.Head(true);
                _rivals.Add(new Rival { car = car, ai = new AiDriver(track, spec, car.Sim.Assists.grip * CityScene.Grip, 0.955f - i * 0.018f), entry = Session.Add(Names[i], false) });
            }
            ui.Hud.Mode(Current);
        }

        /// <summary>Ends the activity and restores free roam.</summary>
        public void Stop(bool toRoam)
        {
            if (Current == Activity.Police) _city.Police.Brain.OnState -= OnPolice; foreach (var r in _rivals) Destroy(r.car.gameObject); _rivals.Clear(); Barriers(false); Session = null; Me = null; if (_gate != null) _gate.SetActive(false); _city.Player.Hold = false; bool was = Current != Activity.None; Current = Activity.None; Over = false;
            if (!toRoam) return; GameRoot.Instance.Request = StartWith.FreeRoam; foreach (var g in _rings) g.SetActive(true); _city.Traffic.SetActive(true); if (was) _city.Police.SetActive(false); _city.Police.SetActive(true); _city.Parking.SetActive(true); GameRoot.Instance.Ui.Hud.Mode(Current);
        }

        public void Restart() { var a = Current; if (a != Activity.None) Begin(a); }

        private void Barriers(bool on)
        {
            if (on && _barriers.Count == 0 && GameAssets.Instance.barrier != null) foreach (var (pos, axis) in CityPlan.Shared.CourseBarriers()) _barriers.Add(Instantiate(GameAssets.Instance.barrier, pos, Quaternion.LookRotation(Vector3.Cross(MX.XZ(axis), Vector3.up), Vector3.up), transform));
            foreach (var b in _barriers) b.SetActive(on);
        }

        // ------------------------------------------------ events

        private void OnStart() { _city.Player.Hold = false; foreach (var r in _rivals) r.car.Hold = false; AudioHub.Ui("ui_go"); GameRoot.Instance.Ui.Hud.Big("BAŞLA", "", 1f); }
        private void OnCheckpoint(RaceEntry e, int next) { if (e.player) AudioHub.Ui("ui_checkpoint", 0.45f); }
        private void OnLap(RaceEntry e, float time)
        {
            if (!e.player) return; var p = GameRoot.Instance.Profile; bool best = p.bestLap <= 0f || time < p.bestLap; if (best) p.bestLap = time; GameRoot.Instance.Ui.Hud.Toast((best ? "En iyi tur " : "Tur ") + Format.Time(time), best ? new Color(1f, 0.8f, 0.25f) : Color.white); AudioHub.Ui("ui_checkpoint");
        }

        private void OnFinish(RaceEntry e)
        {
            if (!e.player || Over) return; Over = true; Session.Rank(); bool race = Current == Activity.Race; var profile = GameRoot.Instance.Profile; if (race && (profile.bestRace <= 0f || e.finishTime < profile.bestRace)) profile.bestRace = e.finishTime; int reward = race ? Profile.RaceReward(e.position, RaceLaps) : 1500; Record(race ? "Yarış" : "Zamana karşı", e.position, e.finishTime, e.bestLap, reward);
            GameRoot.Instance.Ui.Hud.Result(race ? $"{e.position}. OLDUN" : "SÜRE TAMAM", new[] { ("Toplam süre", Format.Time(e.finishTime)), ("En iyi tur", Format.Time(e.bestLap)), ("Ödül", $"+{reward:N0} ₺") }); AudioHub.Ui("ui_reward");
        }

        private void OnPolice(PoliceState s)
        {
            if (Over || s != PoliceState.Escaped && s != PoliceState.Busted) return; Over = true; bool won = s == PoliceState.Escaped; int reward = won ? Mathf.RoundToInt(Mathf.Min(2500f + Elapsed * 35f, 9000f) / 50f) * 50 : 0; if (won) GameRoot.Instance.Profile.escapes++; Record("Polis kaçışı", won ? 1 : 2, Elapsed, 0f, reward);
            GameRoot.Instance.Ui.Hud.Result(won ? "İZİNİ KAYBETTİRDİN" : "YAKALANDIN", new[] { ("Süre", Format.Time(Elapsed)), ("Ödül", $"+{reward:N0} ₺") }); AudioHub.Ui(won ? "ui_reward" : "ui_error");
        }

        private static void Record(string mode, int position, float time, float bestLap, int reward)
        {
            var root = GameRoot.Instance; root.Profile.AddResult(new RaceResult { mode = mode, car = root.Profile.selected, position = position, time = time, bestLap = bestLap, reward = reward, date = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }); root.Save();
        }

        // ------------------------------------------------ running

        private void FixedUpdate()
        {
            if (Session == null) return; float dt = Time.fixedDeltaTime; Session.Tick(dt); var player = _city.Player; Session.Report(Me, player.Body.position, player.Body.linearVelocity, dt);
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i]; Session.Report(r.entry, r.car.Body.position, r.car.Body.linearVelocity, dt); if (Session.Phase == RacePhase.Countdown) continue; _poses.Clear(); _poses.Add(player.Pose); for (int k = 0; k < _rivals.Count; k++) if (k != i) _poses.Add(_rivals[k].car.Pose);
                // Gentle spacing: rivals far ahead lift a little, those far behind push a little. Never above the car's own limits.
                float gap = r.entry.progress - Me.progress; r.bias = MX.Damp(r.bias, Mathf.Clamp(1f - gap * 0.00035f, 0.94f, 1.03f), 0.5f, dt); r.car.Input = r.ai.Update(dt, r.car.Sim, r.car.Pose, _poses, r.entry.finished ? 0.6f : r.bias); r.car.Input.nitro = r.car.Input.throttle > 0.95f && Mathf.Abs(r.car.Sim.SteerInput) < 0.08f && gap < -15f;
                if (r.ai.WantsReset || r.car.Body.position.y < -12f || r.car.transform.up.y < 0.2f && r.car.Body.linearVelocity.sqrMagnitude < 1f) { var t = CityPlan.Shared.Track; r.car.Place(t.At(r.entry.s, t.LineOffsetAt(r.entry.s)), t.DirAt(r.entry.s)); r.ai.Restart(); }
            }
            Session.Rank(); if (Over) player.Input = new DriveInput { brake = player.Sim.ForwardSpeed > 1f ? 0.7f : 0f, handbrake = player.Sim.ForwardSpeed <= 1f };
        }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; var hud = GameRoot.Instance.Ui.Hud; if (Current == Activity.None) { Markers(hud); return; }
            if (!Over) Elapsed += dt; if (Current == Activity.Police || Session == null) return;
            if (Session.Phase == RacePhase.Countdown) { int n = Mathf.CeilToInt(Session.Countdown); if (n != _count && n <= 3) { _count = n; if (n > 0) { hud.Big(n.ToString(), "", 0.8f); AudioHub.Ui("ui_count"); } } }
            if (_gate != null) { bool on = !Over && Session.Phase == RacePhase.Running; _gate.SetActive(on); if (on) { float s = Session.Course.Checkpoints[Me.next]; _gate.transform.SetPositionAndRotation(Session.NextCheckpoint(Me), MX.Yaw(MX.XZ(Session.Course.DirAt(s)))); _gate.transform.localScale = new Vector3(Session.Course.HalfAt(s) * 2f, 1f, 1f); } }
            _wrongShown -= dt; if (Me.wrongWay && _wrongShown <= 0f && !Over) { _wrongShown = 1.5f; hud.Big("TERS YÖN", "", 1.2f); AudioHub.Ui("ui_error"); }
        }

        private void Markers(HudView hud)
        {
            Vector3 p = _city.Player.Body.position; bool wanted = _city.Police.Brain.Active; ActivityMarker near = null; foreach (var m in CityPlan.Shared.Markers) if ((m.pos - p).sqrMagnitude < 5.5f * 5.5f) near = m; foreach (var g in _rings) g.transform.Rotate(0f, Time.deltaTime * 14f, 0f);
            if (near == null || _city.Player.Body.linearVelocity.magnitude > 6f) { hud.Prompt(null); return; }
            if (wanted) { hud.Prompt("Önce polisten kurtul"); return; }
            hud.Prompt(near.kind == MarkerKind.Garage ? "F / Y: Garaja gir" : $"F / Y: {near.title}"); if (!GameRoot.Instance.Controls.InteractPressed || GameRoot.Instance.Paused) return; AudioHub.Ui("ui_confirm"); hud.Prompt(null);
            if (near.kind == MarkerKind.Garage) _city.ToGarage(); else Begin(near.kind == MarkerKind.Race ? Activity.Race : near.kind == MarkerKind.TimeTrial ? Activity.TimeTrial : Activity.Police);
        }

        /// <summary>Where a stranded player is put back during an event.</summary>
        public bool ResetPoint(out Vector3 pos, out Vector2 dir)
        {
            pos = default; dir = default; if (Session == null) return false; var t = Session.Course; pos = t.At(Me.s, 0f); dir = t.DirAt(Me.s); return true;
        }
    }

    public static class Format
    {
        public static string Time(float s) { if (s <= 0f || s > 35999f) return "--:--.--"; int m = (int)(s / 60f); float r = s - m * 60f; return $"{m:00}:{r:00.00}"; }
    }
}
