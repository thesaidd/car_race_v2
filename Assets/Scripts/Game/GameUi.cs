using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeceHatti
{
    /// <summary>Owns the UI document and switches between the HUD, pause menu, settings, garage and loading screens.</summary>
    public sealed class GameUi : MonoBehaviour
    {
        public HudView Hud { get; private set; }
        private VisualElement _root, _menu, _garage, _fade, _boot; private Label _fadeText; private CityScene _city; private GarageScene _bay; private bool _settings; private Action _back; private float _fadeTo, _fadeNow = 1f; private bool _tipShown;

        public static GameUi Create(Transform parent)
        {
            var g = new GameObject("UI"); g.transform.SetParent(parent, false); g.SetActive(false); var doc = g.AddComponent<UIDocument>(); var ui = g.AddComponent<GameUi>(); var panel = GameAssets.Instance.panel; doc.panelSettings = panel != null ? panel : ScriptableObject.CreateInstance<PanelSettings>(); g.SetActive(true); ui.Build(doc.rootVisualElement); return ui;
        }

        public static void Cursor(bool on) { UnityEngine.Cursor.visible = on; UnityEngine.Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Confined; }

        private void Build(VisualElement root)
        {
            _root = UiKit.Box(root, "gh-root", "gh-fill"); Hud = new HudView(_root); Hud.Root.Show(false); _garage = new VisualElement { pickingMode = PickingMode.Ignore }.Add(_root, "gh-fill"); _garage.Show(false); _menu = new VisualElement().Add(_root, "gh-fill"); _menu.style.backgroundColor = new Color(0.01f, 0.015f, 0.03f, 0.6f); _menu.Show(false);
            _boot = UiKit.Box(_root, "gh-fill"); _boot.style.justifyContent = Justify.Center; _boot.style.paddingLeft = 160f; _boot.Show(false); _fade = UiKit.Box(_root, "gh-fill"); _fade.style.backgroundColor = Color.black; _fade.style.alignItems = Align.Center; _fade.style.justifyContent = Justify.Center; _fadeText = UiKit.Text(_fade, "", "gh-title"); _fadeNow = 1f; _fadeTo = 0f;
        }

        public void Fade(bool on, string text) { _fadeTo = on ? 1f : 0f; if (on) _fadeText.text = text; }

        public void Boot(List<SelfCheck.Item> items)
        {
            _boot.Clear(); _boot.Show(true); UiKit.Text(_boot, "GECE HATTI", "gh-big"); foreach (var i in items) { var l = UiKit.Text(_boot, (i.ok ? "Hazır   " : i.required ? "Sorun   " : "Eksik   ") + i.name); l.style.color = i.ok ? new Color(0.6f, 0.65f, 0.72f) : i.required ? UiKit.Red : UiKit.Amber; }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; if (_fadeNow != _fadeTo) { _fadeNow = Mathf.MoveTowards(_fadeNow, _fadeTo, dt * 3.5f); _fade.style.opacity = _fadeNow; _fade.Show(_fadeNow > 0f); }
            var root = GameRoot.Instance; if (root.Loading) return; if (_city != null) { Hud.Tick(_city); return; }
            if (_bay == null) return; if (_settings) { if (root.Controls.PausePressed) _back?.Invoke(); return; } if (root.Controls.ShiftUpPressed) Browse(1); if (root.Controls.ShiftDownPressed) Browse(-1);
        }

        // ------------------------------------------------ scenes

        public void EnterCity(CityScene city)
        {
            _city = city; _bay = null; _boot.Show(false); _garage.Show(false); _menu.Show(false); Hud.Clear(); Hud.Root.Show(true); Cursor(false); if (_tipShown) return; _tipShown = true;
            Hud.Toast("W A S D: sür    Boşluk: el freni    Shift: nitro", Color.white); Hud.Toast("C: kamera    R: aracı yola koy    Esc: menü", Color.white);
        }

        public void EnterGarage(GarageScene bay) { _bay = bay; _city = null; _boot.Show(false); Hud.Root.Show(false); _menu.Show(false); _garage.Show(true); Cursor(true); BuildGarage(true); }

        // ------------------------------------------------ pause and settings

        public void OpenPause()
        {
            var root = GameRoot.Instance; root.Pause(true); Cursor(true); AudioHub.Ui("ui_back"); var p = Page("Mola"); bool busy = _city.Activities.Current != Activity.None;
            var first = UiKit.Button(p, "Devam et", ClosePause, "gh-primary"); if (busy) { UiKit.Button(p, "Yeniden başlat", () => { ClosePause(); _city.Activities.Restart(); }); UiKit.Button(p, "Etkinliği bırak", () => { ClosePause(); _city.Activities.Stop(true); }); }
            else { UiKit.Text(p, "Hızlı başlat", "gh-heading"); foreach (var (name, a) in new[] { ("Şehir yarışı", Activity.Race), ("Zamana karşı", Activity.TimeTrial), ("Polis kaçışı", Activity.Police) }) UiKit.Button(p, name, () => { ClosePause(); _city.Activities.Begin(a); }).SetEnabled(!_city.Police.Brain.Active); UiKit.Text(p, "", "gh-small"); }
            UiKit.Button(p, "Ayarlar", () => OpenSettings(OpenPause)); UiKit.Button(p, "Garaja dön", () => { ClosePause(); _city.ToGarage(); }).SetEnabled(!_city.Police.Brain.Active); UiKit.Button(p, "Oyundan çık", Quit); Focus(first);
        }

        /// <summary>Also handles Esc inside the settings page: one step back.</summary>
        public void ClosePause() { if (_settings) { _back?.Invoke(); return; } _menu.Show(false); Cursor(false); GameRoot.Instance.Pause(false); }

        private VisualElement Page(string title) { _settings = false; _menu.Clear(); _menu.Show(true); _menu.style.justifyContent = Justify.Center; _menu.style.paddingLeft = 140f; var p = new VisualElement().Add(_menu, "gh-panel"); p.style.width = 440f; UiKit.Text(p, title, "gh-title"); return p; }
        private static void Focus(VisualElement e) => e.schedule.Execute(e.Focus).StartingIn(30);
        private static void Quit()
        {
            GameRoot.Instance.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OpenSettings(Action back)
        {
            var root = GameRoot.Instance; var s = root.Profile.settings; var p = Page("Ayarlar"); p.style.width = 1240f; _settings = true; _back = () => { _settings = false; root.Save(); AudioHub.Ui("ui_back"); back(); };
            var cols = new VisualElement().Add(p, "gh-row"); cols.style.alignItems = Align.FlexStart; VisualElement Col(float right) { var c = UiKit.Box(cols); c.style.flexGrow = 1f; c.style.flexBasis = 0f; c.style.marginRight = right; return c; } var a = Col(40f); var b = Col(0f); VisualElement first = null;
            void Row(VisualElement at, string name, Func<string> read, Action<int> step) { var r = new Stepper(name, read, d => { step(d); root.ApplySettings(); }); at.Add(r); if (first == null) first = r; }
            void Pick(VisualElement at, string name, string[] names, Func<int> get, Action<int> set) => Row(at, name, () => names[get()], d => set((get() + d + names.Length) % names.Length));
            void Toggle(VisualElement at, string name, Func<bool> get, Action<bool> set) => Row(at, name, () => get() ? "Açık" : "Kapalı", _ => set(!get()));
            void Range(VisualElement at, string name, float min, float max, float inc, Func<float> get, Action<float> set, Func<float, string> show) => Row(at, name, () => show(get()), d => set(Mathf.Clamp(Mathf.Round((get() + d * inc) / inc) * inc, min, max)));
            string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%"; string Deg(float v) => Mathf.RoundToInt(v) + "°";
            UiKit.Text(a, "Grafik", "gh-heading"); Pick(a, "Kalite", QualityManager.Names, () => s.quality, v => s.quality = v); Toggle(a, "Dikey eşitleme", () => s.vsync, v => s.vsync = v); Toggle(a, "Hareket bulanıklığı", () => s.motionBlur, v => s.motionBlur = v); Pick(a, "Hava", WeatherController.WeatherNames, () => s.weather, v => s.weather = v); Pick(a, "Saat", WeatherController.TimeNames, () => s.time, v => s.time = v);
            UiKit.Text(a, "Ses", "gh-heading"); Range(a, "Genel", 0f, 1f, 0.1f, () => s.master, v => s.master = v, Pct); Range(a, "Motor", 0f, 1f, 0.1f, () => s.engine, v => s.engine = v, Pct); Range(a, "Efektler", 0f, 1f, 0.1f, () => s.effects, v => s.effects = v, Pct); Range(a, "Ortam", 0f, 1f, 0.1f, () => s.ambience, v => s.ambience = v, Pct);
            UiKit.Text(b, "Sürüş", "gh-heading"); Pick(b, "Sürüş modeli", new[] { "Arcade", "Dengeli", "Simülasyon" }, () => s.handling, v => s.handling = v); Toggle(b, "Manuel vites", () => s.manual, v => s.manual = v); Range(b, "Direksiyon hassasiyeti", 0.5f, 1.5f, 0.1f, () => s.steering, v => s.steering = v, Pct); Pick(b, "Hız birimi", new[] { "km/sa", "mil/sa" }, () => s.mph ? 1 : 0, v => s.mph = v == 1);
            UiKit.Text(b, "Kamera", "gh-heading"); Pick(b, "Görünüm", CameraRig.Names, () => s.camera, v => s.camera = v); Range(b, "Takip görüş açısı", 50f, 80f, 2f, () => s.chaseFov, v => s.chaseFov = v, Deg); Range(b, "Kokpit görüş açısı", 50f, 82f, 2f, () => s.cockpitFov, v => s.cockpitFov = v, Deg); Range(b, "Kamera sarsıntısı", 0f, 1f, 0.1f, () => s.shake, v => s.shake = v, Pct); Toggle(b, "Geri bakışı ters çevir", () => s.invertRearLook, v => s.invertRearLook = v);
            var ok = UiKit.Button(p, "Geri", () => _back(), "gh-primary"); ok.style.marginTop = 18f; ok.style.alignSelf = Align.FlexStart; Focus(first);
        }

        // ------------------------------------------------ garage

        private void Browse(int step) { _bay.Next(step); BuildGarage(false); }

        private void BuildGarage(bool focus)
        {
            _garage.Clear(); var profile = GameRoot.Instance.Profile; var spec = _bay.Spec; var own = _bay.Owned; void Changed() { _bay.Refresh(); GameRoot.Instance.Save(); BuildGarage(true); }
            var head = UiKit.Box(_garage); head.style.position = Position.Absolute; head.style.left = 60f; head.style.top = 40f; UiKit.Text(head, "GARAJ", "gh-title", "gh-shadow"); UiKit.Text(head, profile.cash.ToString("N0") + " ₺", "gh-timer", "gh-shadow"); UiKit.Text(head, "En iyi tur " + Format.Time(profile.bestLap), "gh-dim", "gh-shadow"); for (int i = profile.results.Count - 1, n = 0; i >= 0 && n < 4; i--, n++) { var r = profile.results[i]; UiKit.Text(head, $"{r.mode}  {Format.Time(r.time)}  +{r.reward:N0} ₺", "gh-dim", "gh-small", "gh-shadow"); }

            var pick = UiKit.Box(_garage, "gh-row"); pick.style.position = Position.Absolute; pick.style.left = 60f; pick.style.bottom = 48f; UiKit.Button(pick, "<", () => Browse(-1), "gh-square"); var nameBox = UiKit.Box(pick); nameBox.style.width = 420f; nameBox.style.marginLeft = nameBox.style.marginRight = 14f; var nm = UiKit.Text(nameBox, spec.displayName, "gh-title", "gh-shadow"); nm.style.marginBottom = 0f; UiKit.Text(nameBox, spec.tagline, "gh-shadow"); UiKit.Button(pick, ">", () => Browse(1), "gh-square");

            var p = new VisualElement().Add(_garage, "gh-panel"); p.style.position = Position.Absolute; p.style.right = 50f; p.style.top = 40f; p.style.width = 500f; var shown = own != null ? CarCatalog.WithUpgrades(spec, own.engine, own.tires, own.brakes, own.nitro) : spec;
            void Stat(string n, string v, float f) { var r = UiKit.Box(p, "gh-between"); UiKit.Text(r, n, "gh-dim", "gh-small"); UiKit.Text(r, v, "gh-small"); UiKit.Bar(p, UiKit.White, out var fill).style.marginBottom = 5f; UiKit.Fill(fill, f); }
            Stat("Güç", Mathf.RoundToInt(shown.PeakPowerHp) + " bg", shown.PeakPowerHp / 850f); Stat("Ağırlık", Mathf.RoundToInt(shown.mass) + " kg", shown.mass / 2000f); Stat("Yol tutuş", ((shown.gripFront + shown.gripRear) * 0.5f).ToString("0.00"), (shown.gripFront + shown.gripRear) * 0.5f / 1.6f); Stat("Çekiş", shown.drivetrain == Drivetrain.Awd ? "Dört çeker" : shown.drivetrain == Drivetrain.Rwd ? "Arkadan itiş" : "Önden çekiş", shown.frontTorque);
            Button first;
            if (own == null)
            {
                first = UiKit.Button(p, $"Satın al: {spec.price:N0} ₺", () => { if (profile.Buy(spec.id)) { profile.Select(spec.id); AudioHub.Ui("ui_reward"); Changed(); } }, "gh-primary"); first.style.marginTop = 16f; first.SetEnabled(profile.cash >= spec.price); if (profile.cash < spec.price) UiKit.Text(p, $"{spec.price - profile.cash:N0} ₺ daha gerekiyor. Yarış ve kaçışlardan kazanabilirsin.", "gh-dim", "gh-small").style.whiteSpace = WhiteSpace.Normal;
            }
            else
            {
                first = UiKit.Button(p, "Şehre çık", () => _bay.Drive(StartWith.FreeRoam), "gh-primary"); first.style.marginTop = 12f; var ev = new VisualElement().Add(p, "gh-row"); foreach (var (n, w) in new[] { ("Yarış", StartWith.Race), ("Zamana karşı", StartWith.TimeTrial), ("Polis kaçışı", StartWith.Police) }) { var b = UiKit.Button(ev, n, () => _bay.Drive(w), "gh-small"); b.style.flexGrow = 1f; b.style.marginRight = 4f; }
                UiKit.Text(p, "Renk: " + Profile.PaintNames[own.color], "gh-heading"); var sw = new VisualElement().Add(p, "gh-row"); for (int i = 0; i < Profile.Paints.Length; i++) { int k = i; var b = UiKit.Button(sw, "", () => { own.color = k; Changed(); }, "gh-swatch"); b.tooltip = Profile.PaintNames[i]; b.style.backgroundColor = Profile.Paints[i].gamma; if (own.color == i) b.AddToClassList("gh-on"); }
                UiKit.Text(p, "Yükseltmeler", "gh-heading"); string[] parts = { "Motor", "Lastik", "Fren", "Nitro" };
                for (int i = 0; i < 4; i++) { int k = i, lv = own.Level(i); bool max = lv >= Profile.MaxLevel; int cost = Profile.UpgradeCost(lv); var b = UiKit.Button(p, $"{parts[i]}  {lv}/{Profile.MaxLevel}    {(max ? "en üst seviye" : cost.ToString("N0") + " ₺")}", () => { if (profile.Upgrade(spec.id, k)) Changed(); }); b.SetEnabled(!max && profile.cash >= cost); }
                int fix = Profile.RepairCost(own); var rep = UiKit.Button(p, own.damage > 0f ? $"Onar: hasar {Mathf.CeilToInt(own.damage * 100f)}%    {fix:N0} ₺" : "Araç hasarsız", () => { if (profile.Repair(spec.id)) Changed(); }); rep.SetEnabled(own.damage > 0f && profile.cash >= fix);
                UiKit.Text(p, "Park yeri", "gh-heading"); var slots = new VisualElement().Add(p, "gh-row"); for (int i = 0; i < Profile.Slots; i++) { int k = i; var b = UiKit.Button(slots, (i + 1).ToString(), () => { profile.MoveTo(spec.id, k); Changed(); }, "gh-square"); if (own.slot == i) b.AddToClassList("gh-on"); }
            }
            var foot = new VisualElement().Add(p, "gh-row"); foot.style.marginTop = 12f; UiKit.Button(foot, "Ayarlar", () => OpenSettings(() => { _menu.Show(false); BuildGarage(true); }), "gh-small").style.marginRight = 6f; UiKit.Button(foot, "Oyundan çık", Quit, "gh-small"); if (focus) Focus(first);
        }
    }
}
