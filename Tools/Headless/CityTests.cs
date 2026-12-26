using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using GeceHatti.Core;
public static partial class Program
{
    static CityPlan _plan; static CityGeometry _geo; static TriWorld _world;
    static CityPlan Plan => _plan ??= CityPlan.Shared; static CityGeometry Geo => _geo ??= new CityGeometry(Plan); static TriWorld World => _world ??= new TriWorld(Geo);
    static void CityChecks()
    {
        var sw = Stopwatch.StartNew(); var p = Plan; var g = Geo; Console.WriteLine($"plan+geometry {sw.ElapsedMilliseconds} ms, track {p.Track.Length:0} m, {p.Blocks.Count} blocks, {p.Buildings.Count} buildings, {p.Props.Count} props, {g.Meshes.Count} meshes, {g.Meshes.Sum(m => m.data.t.Count / 3)} tris, max verts {g.Meshes.Max(m => m.data.v.Count)}");
        int V = p.Roads.nodes.Count, E = p.Roads.edges.Count; Check(p.Blocks.Count + 2 == E - V + 2, "planar graph: every face found (Euler)"); Check(p.Outside != null && p.Canal != null, "canal and outside faces found");
        Check(p.Roads.edges.All(e => e.length - e.trimA - e.trimB > 15f), "every road keeps a straight part: " + string.Join(",", p.Roads.edges.Where(e => e.length - e.trimA - e.trimB <= 15f).Select(e => e.a.name + e.b.name)));
        foreach (var f in p.Blocks) { var pts = f.boundary.Select(b => b.p).ToList(); var t = Triangulator.EarClip(pts); float a = 0; for (int i = 0; i < t.Count; i += 3) a += Math.Abs(MX.Cross(pts[t[i + 1]] - pts[t[i]], pts[t[i + 2]] - pts[t[i]])) / 2; if (Math.Abs(a - f.area) > f.area * 0.01f) Check(false, $"block at {f.centre} area {f.area:0} triangulated {a:0}"); }
        int bad = 0; foreach (var b in p.Buildings) for (int i = 0; i < 4; i++) { var c = b.centre + b.axis * (b.width / 2 * (i % 2 * 2 - 1)) + b.Front * (b.depth / 2 * (i / 2 * 2 - 1)); if (p.OnRoad(c)) { bool strip = c.y > 330f; if (!strip) bad++; } }
        Check(bad == 0, $"no building corner on a road ({bad})");
        int away = p.Buildings.Count(b => { var q = b.centre + b.Front * (b.depth / 2 + 6.5f); var h = p.Roads.Nearest(b.centre, Vector2.up, out _, out _); var h1 = p.Roads.Nearest(q, Vector2.up, out _, out float l1); p.Roads.Nearest(b.centre - b.Front * (b.depth / 2 + 6.5f), Vector2.up, out _, out float l2); return !b.landmark && Math.Abs(l1) > Math.Abs(l2) + 2f; }); Check(away <= p.Buildings.Count / 20, $"facades face the street ({away} exceptions)");
        // Drive-over check: every 2 m across the course there is ground close to the planned height.
        int holes = 0, steps = 0; for (float s = 0; s < p.Track.Length; s += 2f) for (int k = -2; k <= 2; k++) { float w = p.Track.HalfAt(s) - 1f; var q = p.Track.At(s, k * w / 2); if (!World.Ray(q + Vector3.up * 1.5f, Vector3.down, 4f, out var h)) holes++; else if (Math.Abs(h.point.y - q.y) > 0.12f) steps++; }
        Check(holes == 0, $"no holes in the course ({holes})"); Check(steps == 0, $"no steps in the course ({steps})");
        int rh = 0; foreach (var e in p.Roads.edges) for (float s = 1; s < e.length; s += 2) { var q = e.Sample(s); if (!World.Ray(q.World + Vector3.up * 1.5f, Vector3.down, 4f, out _)) rh++; } Check(rh == 0, $"no holes in any road ({rh})");
        float clear = 99; var tun = p.Roads.Find("D0", "B0"); for (float s = tun.trimA; s < tun.length - tun.trimB; s += 1) { float y = tun.Height(s); if (CityPlan.TunnelCovered(y)) clear = Math.Min(clear, CityPlan.TunnelCeiling - y); } Check(clear > 4.3f && clear < 90, $"tunnel clearance {clear:0.0} m");
        foreach (var s in p.Parking) if (!World.Ray(s.pos + Vector3.up, Vector3.down, 2f, out var h) || Math.Abs(h.point.y - s.pos.y) > 0.05f) Check(false, $"parking spot {s.id} {s.area} not on the ground");
        foreach (var m in g.Meshes) for (int i = 0; i < m.data.v.Count; i++) { var v = m.data.v[i]; if (float.IsNaN(v.x + v.y + v.z)) { Check(false, "NaN in " + m.chunk); break; } }
        Export(Path.Combine(Path.GetTempPath(), "gh_city"));
    }
    static void Export(string dir)
    {
        Directory.CreateDirectory(dir); using var w = new StreamWriter(Path.Combine(dir, "city.obj")); int o = 1;
        foreach (var m in Geo.Meshes) { w.WriteLine("o " + m.chunk + "__" + m.material); w.WriteLine("usemtl " + m.material); foreach (var v in m.data.v) w.WriteLine($"v {v.x:0.###} {v.y:0.###} {v.z:0.###}"); foreach (var v in m.data.uv) w.WriteLine($"vt {v.x:0.####} {v.y:0.####}"); for (int i = 0; i < m.data.t.Count; i += 3) { int a = m.data.t[i] + o, b = m.data.t[i + 1] + o, c = m.data.t[i + 2] + o; w.WriteLine($"f {a}/{a} {b}/{b} {c}/{c}"); } o += m.data.v.Count; }
        using var pw = new StreamWriter(Path.Combine(dir, "props.csv")); foreach (var q in Plan.Props) pw.WriteLine($"{q.kind},{q.pos.x:0.##},{q.pos.y:0.##},{q.pos.z:0.##},{q.yaw:0.#},{q.scale:0.##},{q.variant}");
        using var lw = new StreamWriter(Path.Combine(dir, "line.csv")); var t = Plan.Track; var vp = t.SpeedProfile(CarCatalog.Poyraz, 0.85f); for (int i = 0; i < t.Count; i++) lw.WriteLine($"{t.Line[i].x:0.##},{t.Line[i].y:0.##},{t.Line[i].z:0.##},{t.Centre[i].x:0.##},{t.Centre[i].z:0.##},{vp[i]:0.#}");
    }
}
