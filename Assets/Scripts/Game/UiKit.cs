using System;
using GeceHatti.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeceHatti
{
    /// <summary>Small helpers for building the interface in code. Styles live in Assets/UI/GeceHatti.uss.</summary>
    public static class UiKit
    {
        /// <summary>Cached strings, so counters that change every frame do not allocate.</summary>
        public static readonly string[] Two = Make(100, "00"), Numbers = Make(1000, "0");
        private static string[] Make(int n, string f) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(f); return a; }

        public static readonly Color Amber = new Color(1f, 0.72f, 0.32f), Red = new Color(1f, 0.3f, 0.27f), Green = new Color(0.3f, 1f, 0.53f), Blue = new Color(0.3f, 0.76f, 1f), White = new Color(0.93f, 0.94f, 0.96f);

        public static T Add<T>(this T e, VisualElement parent, params string[] classes) where T : VisualElement { foreach (var c in classes) e.AddToClassList(c); parent.Add(e); return e; }
        public static VisualElement Box(VisualElement parent, params string[] classes) => new VisualElement { pickingMode = PickingMode.Ignore }.Add(parent, classes);
        public static Label Text(VisualElement parent, string text, params string[] classes) => new Label(text) { pickingMode = PickingMode.Ignore }.Add(parent, classes);
        public static void Show(this VisualElement e, bool on) { var want = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != want) e.style.display = want; }

        public static Button Button(VisualElement parent, string text, Action click, params string[] classes)
        {
            var b = new Button(() => { AudioHub.Ui("ui_confirm"); click(); }) { text = text }; b.ClearClassList(); b.AddToClassList("gh-button"); b.RegisterCallback<FocusInEvent>(_ => AudioHub.Ui("ui_move", 0.35f)); return b.Add(parent, classes);
        }

        public static VisualElement Bar(VisualElement parent, Color color, out VisualElement fill) { var b = Box(parent, "gh-bar"); fill = Box(b, "gh-bar-fill"); fill.style.backgroundColor = color; return b; }
        public static void Fill(VisualElement fill, float v) => fill.style.scale = new Scale(new Vector2(Mathf.Clamp01(v), 1f));
    }

    /// <summary>A settings line: name, value and two arrows. Works with mouse, arrow keys and gamepad.</summary>
    public sealed class Stepper : VisualElement
    {
        private readonly Label _value; private readonly Func<string> _read;
        public Stepper(string name, Func<string> read, Action<int> step)
        {
            focusable = true; AddToClassList("gh-step"); _read = read; UiKit.Text(this, name, "gh-step-name");
            void Go(int d) { step(d); _value.text = _read(); AudioHub.Ui("ui_move", 0.5f); }
            Arrow("<", () => Go(-1)); _value = UiKit.Text(this, read(), "gh-step-value"); Arrow(">", () => Go(1));
            RegisterCallback<NavigationMoveEvent>(e => { if (e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return; Go(e.direction == NavigationMoveEvent.Direction.Left ? -1 : 1); e.StopPropagation(); focusController?.IgnoreEvent(e); });
            RegisterCallback<NavigationSubmitEvent>(_ => Go(1));
        }
        private void Arrow(string text, Action go) { var b = new Button(go) { text = text, focusable = false }; b.ClearClassList(); b.AddToClassList("gh-step-arrow"); Add(b); }
        public void Refresh() => _value.text = _read();
    }

    /// <summary>mm:ss.cc display built from cached two-digit strings.</summary>
    public sealed class TimerView : VisualElement
    {
        private readonly Label _m, _s, _c;
        public TimerView() { pickingMode = PickingMode.Ignore; AddToClassList("gh-row"); _m = Part("00"); Part(":"); _s = Part("00"); Part("."); _c = Part("00"); foreach (var l in new[] { _m, _s, _c }) { l.style.width = 44f; l.style.unityTextAlign = TextAnchor.MiddleCenter; } }
        private Label Part(string t) => UiKit.Text(this, t, "gh-timer", "gh-shadow");
        public void Set(float t) { int cs = Mathf.Clamp((int)(t * 100f), 0, 599999); _m.text = UiKit.Two[cs / 6000 % 100]; _s.text = UiKit.Two[cs / 100 % 60]; _c.text = UiKit.Two[cs % 100]; }
    }

    /// <summary>Rev counter and nitro arc.</summary>
    public sealed class GaugeView : VisualElement
    {
        private float _rpm, _red = 0.85f, _nitro = 1f; private bool _boost; private int _marks = 8;
        private const float From = 135f, Sweep = 270f;
        public GaugeView() { pickingMode = PickingMode.Ignore; AddToClassList("gh-gauge"); generateVisualContent += Draw; }

        public void Set(float rpm, float redline, float nitro, bool boost)
        {
            float max = Mathf.Ceil(redline / 1000f + 0.4f) * 1000f, r = Mathf.Clamp01(rpm / max), red = redline * 0.93f / max;
            if (Mathf.Abs(r - _rpm) < 0.004f && Mathf.Abs(nitro - _nitro) < 0.004f && boost == _boost && Mathf.Abs(red - _red) < 0.001f) return;
            _rpm = r; _red = red; _nitro = nitro; _boost = boost; _marks = Mathf.RoundToInt(max / 1000f); MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; Vector2 c = contentRect.center; float r = contentRect.width * 0.5f - 12f; p.lineCap = LineCap.Butt;
            void Arc(float radius, float width, float a, float b, Color color) { if (b - a < 0.002f) return; p.BeginPath(); p.lineWidth = width; p.strokeColor = color; p.Arc(c, radius, Angle.Degrees(From + Sweep * a), Angle.Degrees(From + Sweep * b)); p.Stroke(); }
            p.BeginPath(); p.fillColor = new Color(0.03f, 0.04f, 0.06f, 0.55f); p.Arc(c, r + 10f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Fill();
            Arc(r, 12f, 0f, 1f, new Color(1f, 1f, 1f, 0.13f)); Arc(r, 12f, _red, 1f, new Color(1f, 0.25f, 0.2f, 0.45f)); Arc(r, 12f, 0f, _rpm, _rpm > _red ? UiKit.Red : UiKit.White);
            Arc(r - 18f, 7f, 0.02f, 0.98f, new Color(0.3f, 0.76f, 1f, 0.16f)); Arc(r - 18f, 7f, 0.02f, 0.02f + 0.96f * _nitro, _boost ? Color.white : UiKit.Blue);
            for (int i = 0; i <= _marks; i++) { float a = (From + Sweep * i / _marks) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); p.BeginPath(); p.lineWidth = 2.5f; p.strokeColor = new Color(0f, 0f, 0f, 0.8f); p.MoveTo(c + d * (r - 6f)); p.LineTo(c + d * (r + 6f)); p.Stroke(); }
        }
    }

    /// <summary>Arrow that points at the next checkpoint.</summary>
    public sealed class ArrowView : VisualElement
    {
        public ArrowView() { pickingMode = PickingMode.Ignore; style.width = 54f; style.height = 54f; generateVisualContent += Draw; }
        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float w = contentRect.width, h = contentRect.height; p.fillColor = UiKit.Blue; p.strokeColor = new Color(0f, 0f, 0f, 0.7f); p.lineWidth = 3f; p.lineJoin = LineJoin.Round;
            p.BeginPath(); p.MoveTo(new Vector2(w * 0.5f, 4f)); p.LineTo(new Vector2(w - 8f, h - 6f)); p.LineTo(new Vector2(w * 0.5f, h * 0.72f)); p.LineTo(new Vector2(8f, h - 6f)); p.ClosePath(); p.Fill(); p.Stroke();
        }
    }

    /// <summary>Heading-up map. The road picture is drawn once from the road graph; only transforms change while driving.</summary>
    public sealed class MinimapView : VisualElement
    {
        private const float World = 860f, PxPerMetre = 0.95f, Radius = 127f; private const int Res = 1024;
        private static Texture2D _picture; private readonly VisualElement _map, _course; private readonly VisualElement[] _dots = new VisualElement[24]; private int _used; private Vector3 _at; private float _sin, _cos;

        public MinimapView()
        {
            pickingMode = PickingMode.Ignore; AddToClassList("gh-map"); _map = UiKit.Box(this); _map.style.position = Position.Absolute; _map.style.width = _map.style.height = World * PxPerMetre; if (_picture == null) _picture = Paint(); _map.style.backgroundImage = _picture;
            _course = UiKit.Box(_map, "gh-fill"); _course.generateVisualContent += DrawCourse; for (int i = 0; i < _dots.Length; i++) { _dots[i] = UiKit.Box(this, "gh-dot"); _dots[i].Show(false); }
            var me = UiKit.Box(this, "gh-me"); var arrow = GameAssets.Instance.Tex("MapArrow"); if (arrow != null) me.style.backgroundImage = arrow; else me.style.backgroundColor = Color.white;
        }

        private static Vector2 Px(float x, float z) => new Vector2((x + World * 0.5f) * PxPerMetre, (World * 0.5f - z) * PxPerMetre);
        public void Course(bool on) => _course.Show(on);

        public void Begin(Vector3 player, Vector3 forward)
        {
            _at = player; float h = Mathf.Atan2(forward.x, forward.z); _sin = Mathf.Sin(h); _cos = Mathf.Cos(h); Vector2 p = Px(player.x, player.z);
            _map.style.transformOrigin = new TransformOrigin(p.x, p.y); _map.style.translate = new Translate(Radius - p.x, Radius - p.y); _map.style.rotate = new Rotate(Angle.Degrees(-h * Mathf.Rad2Deg)); _used = 0;
        }

        public void Dot(Vector3 pos, Color color, float size, bool clamp)
        {
            if (_used >= _dots.Length) return; float ux = (pos.x - _at.x) * PxPerMetre, uy = -(pos.z - _at.z) * PxPerMetre, x = ux * _cos + uy * _sin, y = -ux * _sin + uy * _cos, l = Mathf.Sqrt(x * x + y * y), limit = Radius - 10f;
            if (l > limit) { if (!clamp) return; x *= limit / l; y *= limit / l; }
            var d = _dots[_used++]; d.Show(true); d.style.backgroundColor = color; d.style.translate = new Translate(Radius + x - 7f, Radius + y - 7f); d.style.scale = new Scale(new Vector2(size, size));
        }

        public void End() { for (int i = _used; i < _dots.Length; i++) _dots[i].Show(false); }

        private static void DrawCourse(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; var t = CityPlan.Shared.Track; p.BeginPath(); p.lineWidth = 5f; p.strokeColor = new Color(1f, 0.72f, 0.32f, 0.9f); p.lineJoin = LineJoin.Round;
            for (float s = 0f; s < t.Length; s += 9f) { var w = t.At(s, 0f); var q = Px(w.x, w.z); if (s == 0f) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); p.Stroke();
        }

        private static Texture2D Paint()
        {
            var px = new Color32[Res * Res]; var land = new Color32(22, 27, 38, 255); for (int i = 0; i < px.Length; i++) px[i] = land; float k = Res / World;
            foreach (var e in CityPlan.Shared.Roads.edges)
            {
                byte v = e.kind == RoadKind.Boulevard || e.kind == RoadKind.Bridge ? (byte)150 : e.kind == RoadKind.Tunnel ? (byte)95 : e.kind == RoadKind.Alley ? (byte)78 : (byte)118; float r = Mathf.Max(e.half * 0.9f * k, 3f);
                for (float s = 0f; s <= e.length; s += 1.5f)
                {
                    var q = e.Sample(s).pos; float cx = (q.x + World * 0.5f) * k, cy = (q.y + World * 0.5f) * k; int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(Res - 1, (int)(cx + r) + 1), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(Res - 1, (int)(cy + r) + 1);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r) { int i = y * Res + x; if (px[i].r < v) px[i] = new Color32(v, (byte)(v + 6), (byte)(v + 16), 255); }
                }
            }
            var t = new Texture2D(Res, Res, TextureFormat.RGBA32, true) { name = "Minimap", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
