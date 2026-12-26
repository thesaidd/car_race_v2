using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeceHatti
{
    /// <summary>Everything drawn over the driving view.</summary>
    public sealed class HudView
    {
        public readonly VisualElement Root; public bool ResultOpen { get; private set; }
        private static readonly string[] Gears = { "R", "N", "1", "2", "3", "4", "5", "6", "7", "8" };
        private readonly GaugeView _gauge; private readonly Label _speed, _unit, _gear, _abs, _tc, _cash, _distance, _big, _bigSub, _prompt, _parkText, _policeText, _position, _lap, _best, _cond; private readonly VisualElement _damage, _parkFill, _policeFill, _policeBar, _checkpoint, _parkBox, _promptBox, _policeBox, _raceBox, _arrow, _bigBox, _toastBox, _result, _raceRow, _standings; private readonly VisualElement[] _heat = new VisualElement[5];
        private readonly MinimapView _map; private readonly TimerView _timer; private readonly Label[] _toasts = new Label[4], _names = new Label[6]; private readonly float[] _toastEnd = new float[4]; private int _toastAt; private float _bigEnd; private int _shownCash = -1, _shownLap = -1; private Activity _mode; private PoliceState _policeShown = (PoliceState)(-1); private float _bestShown = -1f; private int _condShown = -1;

        public HudView(VisualElement parent)
        {
            Root = UiKit.Box(parent, "gh-fill"); _map = new MinimapView(); Root.Add(_map); _map.Course(false);
            _gauge = new GaugeView(); Root.Add(_gauge); _gear = UiKit.Text(_gauge, "N", "gh-gear"); _speed = UiKit.Text(_gauge, "0", "gh-speed"); _unit = UiKit.Text(_gauge, "km/sa", "gh-dim", "gh-small");
            var lamps = UiKit.Box(_gauge, "gh-row"); _abs = UiKit.Text(lamps, "ABS", "gh-lamp"); _tc = UiKit.Text(lamps, "TC", "gh-lamp"); var db = UiKit.Bar(_gauge, UiKit.Green, out _damage); db.style.width = 90f; db.style.height = 5f; db.style.marginTop = 6f;

            _raceBox = UiKit.Box(Root, "gh-race", "gh-hud-panel"); _raceRow = UiKit.Box(_raceBox, "gh-between"); _position = UiKit.Text(_raceRow, "", "gh-title"); _position.style.marginBottom = 0f; _lap = UiKit.Text(_raceRow, "", "gh-bold"); _timer = new TimerView(); _raceBox.Add(_timer); _best = UiKit.Text(_raceBox, "", "gh-dim", "gh-small"); _standings = UiKit.Box(_raceBox); for (int i = 0; i < _names.Length; i++) _names[i] = UiKit.Text(_standings, "", "gh-small");

            _policeBox = UiKit.Box(Root, "gh-police", "gh-hud-panel"); _policeText = UiKit.Text(_policeBox, "", "gh-bold"); var hr = UiKit.Box(_policeBox, "gh-row"); hr.style.marginTop = hr.style.marginBottom = 8f; for (int i = 0; i < 5; i++) _heat[i] = UiKit.Box(hr, "gh-heat"); _policeBar = UiKit.Bar(_policeBox, UiKit.Red, out _policeFill);
            var info = UiKit.Box(Root); info.style.position = Position.Absolute; info.style.left = 330f; info.style.bottom = 48f; _cash = UiKit.Text(info, "", "gh-bold", "gh-shadow"); _cond = UiKit.Text(info, "", "gh-dim", "gh-small", "gh-shadow");

            _checkpoint = UiKit.Box(Root, "gh-centre"); _checkpoint.style.top = 34f; _arrow = new ArrowView(); _checkpoint.Add(_arrow); _distance = UiKit.Text(_checkpoint, "", "gh-bold", "gh-shadow");
            _bigBox = UiKit.Box(Root, "gh-centre"); _bigBox.style.top = Length.Percent(24f); _big = UiKit.Text(_bigBox, "", "gh-big", "gh-shadow"); _bigSub = UiKit.Text(_bigBox, "", "gh-big-sub", "gh-shadow");
            _toastBox = UiKit.Box(Root, "gh-centre"); _toastBox.style.top = Length.Percent(15f); for (int i = 0; i < _toasts.Length; i++) { _toasts[i] = UiKit.Text(_toastBox, "", "gh-toast", "gh-shadow"); _toasts[i].Show(false); }
            var low = UiKit.Box(Root, "gh-centre"); low.style.bottom = 60f; _parkBox = UiKit.Box(low, "gh-hud-panel"); _parkBox.style.width = 420f; _parkBox.style.marginBottom = 10f; _parkText = UiKit.Text(_parkBox, "", "gh-bold"); _parkText.style.unityTextAlign = TextAnchor.MiddleCenter; UiKit.Bar(_parkBox, UiKit.Green, out _parkFill); _promptBox = UiKit.Box(low, "gh-hud-panel"); _prompt = UiKit.Text(_promptBox, "", "gh-bold");
            _result = new VisualElement().Add(Root, "gh-fill"); _result.style.alignItems = Align.Center; _result.style.justifyContent = Justify.Center; Clear();
        }

        public void Clear() { _bigEnd = 0f; for (int i = 0; i < 4; i++) _toastEnd[i] = 0f; _parkBox.Show(false); _promptBox.Show(false); CloseResult(); Mode(Activity.None); }

        // ------------------------------------------------ messages

        public void Big(string text, string sub, float seconds) { _big.text = text; _bigSub.text = sub; _bigEnd = Time.time + seconds; _bigBox.Show(true); }
        public void Toast(string text, Color color) { var l = _toasts[_toastAt]; l.text = text; l.style.color = color; l.Show(true); l.BringToFront(); _toastEnd[_toastAt] = Time.time + 3f; _toastAt = (_toastAt + 1) % _toasts.Length; }
        public void Prompt(string text) { _promptBox.Show(text != null); if (text != null) _prompt.text = text; }
        public void Parking(string text, Color color, float progress) { _parkBox.Show(text != null); if (text == null) return; if (_parkText.text != text) _parkText.text = text; _parkText.style.color = color; _parkFill.style.backgroundColor = color; UiKit.Fill(_parkFill, progress); }

        public void Mode(Activity a) { _mode = a; bool race = a == Activity.Race || a == Activity.TimeTrial; _raceBox.Show(a != Activity.None); _raceRow.Show(race); _position.Show(a == Activity.Race); _standings.Show(a == Activity.Race); _best.Show(race); _checkpoint.Show(race); _map.Course(race); _shownLap = -1; _bestShown = -1f; if (a != Activity.None) { CloseResult(); Prompt(null); Parking(null, Color.white, 0f); } }

        /// <summary>End-of-activity panel. Driving goes on behind it without input.</summary>
        public void Result(string title, (string name, string value)[] rows)
        {
            _result.Clear(); var p = new VisualElement().Add(_result, "gh-panel"); p.style.width = 520f; UiKit.Text(p, title, "gh-title"); foreach (var (n, v) in rows) { var r = UiKit.Box(p, "gh-between"); r.style.height = 34f; UiKit.Text(r, n, "gh-dim"); UiKit.Text(r, v, "gh-bold"); }
            void Do(Action a) { CloseResult(); a(); } var city = CityScene.Current; var again = UiKit.Button(p, "Tekrar", () => Do(city.Activities.Restart), "gh-primary"); again.style.marginTop = 16f;
            UiKit.Button(p, "Serbest sürüş", () => Do(() => city.Activities.Stop(true))); UiKit.Button(p, "Garaja dön", () => Do(city.ToGarage)); ResultOpen = true; _result.Show(true); GameUi.Cursor(true); again.schedule.Execute(again.Focus).StartingIn(120);
        }
        public void CloseResult() { if (ResultOpen) GameUi.Cursor(false); ResultOpen = false; _result.Show(false); _result.Clear(); }

        // ------------------------------------------------ per frame

        public void Tick(CityScene city)
        {
            var v = city.Player; if (v == null) return; var sim = v.Sim; var s = GameRoot.Settings; float now = Time.time;
            _speed.text = UiKit.Numbers[Mathf.Clamp(Mathf.RoundToInt(s.mph ? sim.SpeedKmh * 0.6214f : sim.SpeedKmh), 0, 999)]; _unit.text = s.mph ? "mil/sa" : "km/sa"; _gear.text = Gears[Mathf.Clamp(sim.Gear + 1, 0, Gears.Length - 1)];
            _gauge.Set(sim.Rpm, v.Spec.redline, sim.Nitro, sim.NitroActive); _gauge.Show(city.Rig.Mode != CameraMode.Cockpit || GameAssets.Instance.cockpit == null);
            _abs.style.opacity = sim.AbsActive ? 1f : 0.18f; _tc.style.opacity = sim.TractionActive ? 1f : 0.18f; UiKit.Fill(_damage, 1f - v.Damage); _damage.style.backgroundColor = v.Damage > 0.6f ? UiKit.Red : v.Damage > 0.3f ? UiKit.Amber : UiKit.Green;
            int cash = GameRoot.Instance.Profile.cash; if (cash != _shownCash) { _shownCash = cash; _cash.text = cash.ToString("N0") + " ₺"; } int cond = s.weather; if (cond != _condShown) { _condShown = cond; _cond.text = WeatherController.WeatherNames[cond]; }
            if (_bigEnd > 0f && now > _bigEnd) { _bigEnd = 0f; _bigBox.Show(false); } for (int i = 0; i < 4; i++) if (_toastEnd[i] > 0f) { float left = _toastEnd[i] - now; if (left <= 0f) { _toastEnd[i] = 0f; _toasts[i].Show(false); } else _toasts[i].style.opacity = Mathf.Clamp01(left * 2f); }
            Race(city); Police(city.Police); Map(city);
        }

        private void Race(CityScene city)
        {
            var a = city.Activities; if (_mode == Activity.None) return; if (_mode == Activity.Police) { _timer.Set(a.Elapsed); return; } var se = a.Session; var me = a.Me; if (se == null) return;
            _timer.Set(_mode == Activity.TimeTrial && me.started ? se.CurrentLapTime(me) : me.finished ? me.finishTime : se.Time); int lap = Mathf.Clamp(me.lap + 1, 1, se.Laps); int key = lap * 100 + me.position;
            if (key != _shownLap) { _shownLap = key; _lap.text = $"Tur {lap}/{se.Laps}"; _position.text = $"{me.position}/{se.Entries.Count}"; for (int i = 0; i < _names.Length; i++) { bool on = i < se.Order.Count; _names[i].Show(on); if (on) { var e = se.Order[i]; _names[i].text = (i + 1) + "  " + e.name; _names[i].style.color = e.player ? UiKit.Amber : UiKit.White; } } }
            float best = GameRoot.Instance.Profile.bestLap; if (best != _bestShown) { _bestShown = best; _best.text = "En iyi tur " + Format.Time(best); }
            bool show = !a.Over; _checkpoint.Show(show); if (!show) return; Vector3 to = se.NextCheckpoint(me) - city.Player.Body.position, f = city.Player.transform.forward; to.y = f.y = 0f; _arrow.style.rotate = new Rotate(Angle.Degrees(Vector3.SignedAngle(f, to, Vector3.up))); int d = Mathf.Clamp(Mathf.RoundToInt(to.magnitude / 5f) * 5, 0, 999); _distance.text = Metres(d / 5);
        }

        private static readonly string[] MetreText = new string[200];
        private static string Metres(int i) => MetreText[i] ??= i * 5 + " m";

        private void Police(PoliceManager p)
        {
            var b = p.Brain; bool show = b.State != PoliceState.Calm || b.Suspicion > 0.05f; _policeBox.Show(show); if (!show) return;
            if (b.State != _policeShown) { _policeShown = b.State; _policeText.text = b.State switch { PoliceState.Chase => "TAKİP", PoliceState.Search => "ARIYORLAR", PoliceState.Busted => "YAKALANDIN", PoliceState.Escaped => "KURTULDUN", _ => "Polis seni izliyor" }; _policeText.style.color = b.State == PoliceState.Chase || b.State == PoliceState.Busted ? UiKit.Red : b.State == PoliceState.Escaped ? UiKit.Green : UiKit.Amber; }
            bool flash = Mathf.Repeat(Time.time, 0.6f) < 0.3f; for (int i = 0; i < 5; i++) _heat[i].style.backgroundColor = i < b.Level ? (b.State == PoliceState.Chase && flash ? UiKit.Blue : UiKit.Red) : new Color(1f, 1f, 1f, 0.16f);
            // Bar: suspicion before a chase, arrest progress during it, remaining search time after contact is lost.
            float v = b.State == PoliceState.Chase ? b.Bust : b.State == PoliceState.Search ? Mathf.Clamp01(b.SearchLeft / 25f) : b.State == PoliceState.Suspicious || b.State == PoliceState.Calm ? b.Suspicion : 0f; UiKit.Fill(_policeFill, v); _policeFill.style.backgroundColor = b.State == PoliceState.Chase ? UiKit.Red : UiKit.Amber;
        }

        private void Map(CityScene city)
        {
            var me = city.Player; _map.Begin(me.Body.position, me.transform.forward); var a = city.Activities;
            if (_mode == Activity.None) { var marks = CityPlan.Shared.Markers; for (int i = 0; i < marks.Count; i++) _map.Dot(marks[i].pos, marks[i].kind == MarkerKind.Garage ? UiKit.Amber : marks[i].kind == MarkerKind.Police ? UiKit.Blue : new Color(1f, 0.45f, 0.75f), 1f, marks[i].kind == MarkerKind.Garage); }
            else if (a.Session != null && !a.Over) _map.Dot(a.Session.NextCheckpoint(a.Me), UiKit.Blue, 1.1f, true);
            var all = Vehicle.All; for (int i = 0; i < all.Count; i++) if (all[i] != me) { bool police = all[i].Spec.id == "polis"; _map.Dot(all[i].Body.position, police ? UiKit.Red : UiKit.White, police ? 0.95f : 0.8f, police && city.Police.Brain.Active); }
            var brain = city.Police.Brain; if (brain.State == PoliceState.Search) _map.Dot(brain.LastSeen, new Color(1f, 0.6f, 0.1f, 0.7f), 1.6f, true); if (city.Police.HasRoadblock) _map.Dot(city.Police.RoadblockPos, new Color(1f, 0.15f, 0.8f), 1.2f, true); _map.End();
        }
    }
}
