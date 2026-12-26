using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    /// <summary>One material group of a city chunk. Chunks keep culling and collider cooking local.</summary>
    public sealed class CityMesh
    {
        public string chunk = "", material = ""; public bool collide; public bool detail; public readonly MeshData data = new MeshData();
    }

    /// <summary>Turns a CityPlan into meshes. Runs in the Unity scene builder and in the headless preview tool.</summary>
    public sealed class CityGeometry
    {
        public readonly List<CityMesh> Meshes = new List<CityMesh>();
        private readonly Dictionary<string, CityMesh> _map = new Dictionary<string, CityMesh>();
        private readonly CityPlan _plan;
        private const float Kerb = CityPlan.KerbHeight, MarkY = 0.012f;

        public CityGeometry(CityPlan plan)
        {
            _plan = plan;
            Roads(); Markings(); Blocks(); Outside(); Canal(); Tunnel(); Bridges(); Buildings(); ParkingDeck(); Workshop(); ParkingLines(); Skyline();
        }

        private MeshData M(string chunk, string mat, bool collide = false, bool detail = false)
        {
            string k = chunk + "|" + mat;
            if (!_map.TryGetValue(k, out var m)) { m = new CityMesh { chunk = chunk, material = mat, collide = collide, detail = detail }; _map[k] = m; Meshes.Add(m); }
            return m.data;
        }

        private static string Cell(Vector2 p) => "c" + (int)Math.Floor((p.x + 400f) / 200f) + "_" + (int)Math.Floor((p.y + 420f) / 200f);
        private static Vector2 W(Vector2 p, float size) => p / size;

        private static void Ribbon(MeshData m, RoadEdge e, float from, float to, float left, float right, float lift, float uvSize, float step = 4f)
        {
            int n = Math.Max(1, (int)Math.Ceiling((to - from) / step)); int prev = -1;
            for (int i = 0; i <= n; i++)
            {
                var s = e.Sample(Mathf.Lerp(from, to, i / (float)n)); Vector2 r = MX.Right(s.dir);
                float dy = (e.Height(Mathf.Lerp(from, to, i / (float)n) + 0.5f) - e.Height(Mathf.Lerp(from, to, i / (float)n) - 0.5f));
                Vector3 nrm = (Vector3.up - MX.XZ(s.dir) * dy).normalized;
                Vector2 a = s.pos + r * left, b = s.pos + r * right;
                int k = m.Add(MX.XZ(a, s.y + lift), nrm, W(a, uvSize)); m.Add(MX.XZ(b, s.y + lift), nrm, W(b, uvSize));
                if (prev >= 0) { m.Tri(prev, prev + 1, k + 1); m.Tri(prev, k + 1, k); }
                prev = k;
            }
        }

        private void Roads()
        {
            foreach (var e in _plan.Roads.edges)
            {
                string mat = e.kind == RoadKind.Industrial ? "RoadWorn" : "Road";
                Ribbon(M("road_" + Cell(e.Sample(e.length / 2).pos), mat, true), e, e.trimA, e.length - e.trimB, -e.half, e.half, 0f, 7f, e.kind == RoadKind.Bridge || e.kind == RoadKind.Tunnel ? 3f : 6f);
            }
            foreach (var n in _plan.Roads.nodes)
            {
                var o = RoadNetwork.Outline(n); var m = M("road_" + Cell(n.pos), "Road", true);
                int c = m.Add(MX.XZ(n.pos), Vector3.up, W(n.pos, 7f)); int first = c + 1;
                foreach (var p in o) m.Add(MX.XZ(p), Vector3.up, W(p, 7f));
                for (int i = 0; i < o.Count; i++) m.Tri(c, first + i, first + (i + 1) % o.Count);
            }
        }

        private void Markings()
        {
            foreach (var e in _plan.Roads.edges)
            {
                if (e.kind == RoadKind.Alley) continue;
                var m = M("marks_" + Cell(e.Sample(e.length / 2).pos), "Marking");
                float a = e.trimA + 1f, b = e.length - e.trimB - 1f;
                if (e.LanesPerSide == 2)
                {
                    Ribbon(m, e, a, b, -0.24f, -0.1f, MarkY, 1f); Ribbon(m, e, a, b, 0.1f, 0.24f, MarkY, 1f);
                    for (float s = a + 1f; s < b - 3f; s += 9f) { Ribbon(m, e, s, s + 3f, 3.78f, 3.92f, MarkY, 1f); Ribbon(m, e, s, s + 3f, -3.92f, -3.78f, MarkY, 1f); }
                    Ribbon(m, e, a, b, 7.5f, 7.62f, MarkY, 1f); Ribbon(m, e, a, b, -7.62f, -7.5f, MarkY, 1f);
                }
                else for (float s = a + 1f; s < b - 2f; s += 6f) Ribbon(m, e, s, s + 2.4f, -0.07f, 0.07f, MarkY, 1f);
                foreach (bool fwd in new[] { true, false })
                {
                    var h = new HalfEdge(e, fwd); var to = h.To; if (!to.signal) continue;
                    // Stop line and zebra crossing at signalled junctions
                    float stop = fwd ? h.End - 5.2f : e.length - h.End + 5.2f;
                    Ribbon(m, e, stop - 0.25f, stop + 0.25f, fwd ? 0.3f : -e.half + 0.4f, fwd ? e.half - 0.4f : -0.3f, MarkY, 1f);
                    float z0 = fwd ? h.End - 4f : e.length - h.End + 1f;
                    for (float x = -e.half + 0.7f; x < e.half - 0.9f; x += 1.15f) Ribbon(m, e, z0, z0 + 3f, x, x + 0.55f, MarkY, 1f);
                }
            }
            // Start line: chequered band
            var t = _plan.Track; var sm = M("startline", "Marking"); Vector2 d = t.DirAt(0f), r = MX.Right(d); Vector2 c = MX.XZ(t.At(0f, 0f)); float half = t.HalfAt(0f) - 0.3f;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i * 0.8f < half * 2f - 0.8f; i++)
                    if (((i + row) & 1) == 0)
                    {
                        Vector2 p = c + r * (-half + i * 0.8f) + d * (row * 0.8f);
                        sm.Quad(MX.XZ(p, MarkY + 0.004f), MX.XZ(p + r * 0.8f, MarkY + 0.004f), MX.XZ(p + r * 0.8f + d * 0.8f, MarkY + 0.004f), MX.XZ(p + d * 0.8f, MarkY + 0.004f), Vector3.up, new Rect(0, 0, 1, 1));
                    }
        }

        private void Kerbs(MeshData m, List<BoundaryPoint> b, float top, float sign)
        {
            for (int i = 0; i < b.Count; i++)
            {
                BoundaryPoint p = b[i], q = b[(i + 1) % b.Count]; if ((p.p - q.p).sqrMagnitude < 1e-4f) continue;
                if (p.edge != null && p.edge.kind == RoadKind.Bridge && q.edge == p.edge) continue;
                Vector2 dir = (q.p - p.p).normalized; Vector3 nrm = MX.XZ(MX.Right(dir)); float len = (q.p - p.p).magnitude;
                m.Quad(MX.XZ(p.p, p.roadY - 0.05f), MX.XZ(q.p, q.roadY - 0.05f), MX.XZ(q.p, top), MX.XZ(p.p, top), nrm, new Rect(0, 0, len / 2f, 1));
                // Kerb stone strip on top
                Vector2 inn = -MX.Right(dir) * 0.32f;
                m.Quad(MX.XZ(p.p, top + 0.004f), MX.XZ(q.p, top + 0.004f), MX.XZ(q.p + inn, top + 0.004f), MX.XZ(p.p + inn, top + 0.004f), Vector3.up, new Rect(0, 0, len / 2f, 0.4f));
            }
        }

        private void Blocks()
        {
            foreach (var f in _plan.Blocks)
            {
                string chunk = "block_" + Cell(f.centre); var pts = new List<Vector2>(); foreach (var b in f.boundary) pts.Add(b.p);
                var m = M(chunk, _plan.Industrial(f.centre) ? "Yard" : "Sidewalk", true); var tris = Triangulator.EarClip(pts); int first = m.v.Count;
                foreach (var p in pts) m.Add(MX.XZ(p, Kerb), Vector3.up, W(p, 4f));
                for (int i = 0; i < tris.Count; i += 3) m.Tri(first + tris[i], first + tris[i + 1], first + tris[i + 2]);
                Kerbs(M(chunk, "Kerb", true), f.boundary, Kerb, 1f);
            }
        }

        /// <summary>Promenade around the district with a railing and a quay wall down to the water.</summary>
        private void Outside()
        {
            var b = _plan.Outside.boundary; int n = b.Count; var outer = new Vector2[n]; var width = new float[n];
            for (int i = 0; i < n; i++) width[i] = b[i].p.y > 300f ? 30f : 8f;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = ((b[(i + 1) % n].p - b[i].p).normalized + (b[i].p - b[(i + n - 1) % n].p).normalized).normalized;
                float w = 0f; int c = 0; for (int k = -3; k <= 3; k++) { w += width[(i + k + n) % n]; c++; }
                outer[i] = b[i].p - MX.Right(d) * (w / c); // the outer face runs clockwise, so left is outside
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; BoundaryPoint p = b[i], q = b[j]; if ((p.p - q.p).sqrMagnitude < 1e-4f) continue;
                if (p.edge != null && p.edge == q.edge && p.edge.kind == RoadKind.Bridge) continue;
                string chunk = "quay_" + Cell(p.p); var m = M(chunk, "Sidewalk", true);
                m.Quad(MX.XZ(p.p, Kerb), MX.XZ(q.p, Kerb), MX.XZ(outer[j], Kerb), MX.XZ(outer[i], Kerb), Vector3.up, W(p.p, 4f), W(q.p, 4f), W(outer[j], 4f), W(outer[i], 4f));
                Wall(M(chunk, "QuayWall", true), outer[i], outer[j], CityPlan.WaterY - 1.5f, Kerb, 4f, true);
                Railing(chunk, outer[i], outer[j], Kerb);
            }
            Kerbs(M("quay_kerb", "Kerb", true), b, Kerb, -1f);
        }

        private static void Wall(MeshData m, Vector2 a, Vector2 b, float y0, float y1, float uv, bool twoSided = false)
        {
            float len = (b - a).magnitude; if (len < 0.01f) return; Vector3 nrm = MX.XZ(MX.Right((b - a) / len));
            for (int s = 0; s < (twoSided ? 2 : 1); s++, nrm = -nrm)
                m.Quad(MX.XZ(a, y0), MX.XZ(b, y0), MX.XZ(b, y1), MX.XZ(a, y1), nrm, new Rect(0, y0 / uv, len / uv, (y1 - y0) / uv));
        }

        /// <summary>Solid low parapet (collides) with a metal rail on top.</summary>
        private void Railing(string chunk, Vector2 a, Vector2 b, float y, float yb = float.NaN)
        {
            if (float.IsNaN(yb)) yb = y; Vector2 d = b - a; float len = d.magnitude; if (len < 0.05f) return; d /= len;
            Vector2 r = MX.Right(d) * 0.16f; var m = M(chunk, "Concrete", true);
            Vector3 up = Vector3.up * 0.75f, a0 = MX.XZ(a - r, y), a1 = MX.XZ(a + r, y), b0 = MX.XZ(b - r, yb), b1 = MX.XZ(b + r, yb);
            var rect = new Rect(0, 0, len / 3f, 0.25f);
            m.Quad(a0, b0, b0 + up, a0 + up, MX.XZ(-r).normalized, rect); m.Quad(a1, b1, b1 + up, a1 + up, MX.XZ(r).normalized, rect); m.Quad(a0 + up, b0 + up, b1 + up, a1 + up, Vector3.up, rect);
            var rail = M(chunk, "Metal"); Vector3 h = Vector3.up * 1.05f, t = Vector3.up * 0.07f;
            rail.Quad(a0 + h, b0 + h, b0 + h + t, a0 + h + t, MX.XZ(-r).normalized, rect); rail.Quad(a1 + h, b1 + h, b1 + h + t, a1 + h + t, MX.XZ(r).normalized, rect); rail.Quad(a0 + h + t, b0 + h + t, b1 + h + t, a1 + h + t, Vector3.up, rect);
        }

        private void Canal()
        {
            var b = _plan.Canal.boundary; int n = b.Count;
            for (int i = 0; i < n; i++)
            {
                BoundaryPoint p = b[i], q = b[(i + 1) % n]; if ((p.p - q.p).sqrMagnitude < 1e-4f) continue;
                if (p.edge != null && p.edge == q.edge && p.edge.kind == RoadKind.Bridge) continue;
                Vector2 d = (q.p - p.p).normalized, inn = -MX.Right(d) * 2.2f; string chunk = "canal_" + Cell(p.p);
                // Narrow footpath, then the wall down to the water
                M(chunk, "Sidewalk", true).Quad(MX.XZ(p.p, Kerb), MX.XZ(q.p, Kerb), MX.XZ(q.p + inn, Kerb), MX.XZ(p.p + inn, Kerb), Vector3.up, W(p.p, 4f), W(q.p, 4f), W(q.p + inn, 4f), W(p.p + inn, 4f));
                Wall(M(chunk, "QuayWall", true), p.p + inn, q.p + inn, CityPlan.WaterY - 1.5f, Kerb, 4f, true); Railing(chunk, p.p + inn, q.p + inn, Kerb);
            }
            Kerbs(M("canal_kerb", "Kerb", true), b, Kerb, 1f);
            // One water sheet under and around the whole district
            var w = M("water", "Water"); const float e = 1900f, y = CityPlan.WaterY; const int g = 12;
            for (int x = 0; x < g; x++) for (int z = 0; z < g; z++)
                {
                    float x0 = -e + x * 2f * e / g, z0 = -e + z * 2f * e / g, s = 2f * e / g;
                    w.Quad(new Vector3(x0, y, z0), new Vector3(x0 + s, y, z0), new Vector3(x0 + s, y, z0 + s), new Vector3(x0, y, z0 + s), Vector3.up, new Rect(x0 / 18f, z0 / 18f, s / 18f, s / 18f));
                }
        }

        private void Tunnel()
        {
            var e = _plan.Roads.Find("D0", "B0"); var wall = M("tunnel", "TunnelWall", true); var conc = M("tunnel", "Concrete", true); var glow = M("tunnel", "TunnelStrip");
            const float step = 3f; const float ceil = CityPlan.TunnelCeiling, roof = CityPlan.TunnelRoof; bool was = false;
            for (float s = e.trimA; s < e.length - e.trimB; s += step)
            {
                float s2 = Math.Min(s + step, e.length - e.trimB); var a = e.Sample(s); var b = e.Sample(s2);
                bool covered = CityPlan.TunnelCovered(a.y) && CityPlan.TunnelCovered(b.y);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 ra = a.pos + MX.Right(a.dir) * (side * (e.half - 0.06f)), rb = b.pos + MX.Right(b.dir) * (side * (e.half - 0.06f)); Vector3 nrm = MX.XZ(MX.Right(a.dir)) * -side; float len = (rb - ra).magnitude;
                    float ta = covered ? ceil : Kerb + 0.85f;
                    if (a.y < -0.15f || b.y < -0.15f)
                    {
                        wall.Quad(MX.XZ(ra, a.y - 0.1f), MX.XZ(rb, b.y - 0.1f), MX.XZ(rb, ta), MX.XZ(ra, ta), nrm, new Vector2(s / 6f, 0f), new Vector2(s2 / 6f, 0f), new Vector2(s2 / 6f, (ta - b.y) / 5f), new Vector2(s / 6f, (ta - a.y) / 5f));
                        if (!covered)
                        {
                            // Parapet on the street side of the ramp
                            Vector2 oa = ra + MX.Right(a.dir) * (side * 0.35f), ob = rb + MX.Right(b.dir) * (side * 0.35f);
                            conc.Quad(MX.XZ(oa, Kerb - 0.1f), MX.XZ(ob, Kerb - 0.1f), MX.XZ(ob, ta), MX.XZ(oa, ta), -nrm, new Rect(0, 0, len / 3f, 0.3f)); conc.Quad(MX.XZ(ra, ta), MX.XZ(rb, ta), MX.XZ(ob, ta), MX.XZ(oa, ta), Vector3.up, new Rect(0, 0, len / 3f, 0.1f));
                        }
                    }
                    if (covered) glow.Quad(MX.XZ(ra, a.y + 1.05f) + nrm * 0.03f, MX.XZ(rb, b.y + 1.05f) + nrm * 0.03f, MX.XZ(rb, b.y + 1.17f) + nrm * 0.03f, MX.XZ(ra, a.y + 1.17f) + nrm * 0.03f, nrm, new Rect(0, 0, 1, 1));
                }
                if (covered)
                {
                    Vector2 r0 = MX.Right(a.dir) * (e.half + 0.4f), r1 = MX.Right(b.dir) * (e.half + 0.4f);
                    conc.Quad(MX.XZ(a.pos - r0, ceil), MX.XZ(a.pos + r0, ceil), MX.XZ(b.pos + r1, ceil), MX.XZ(b.pos - r1, ceil), Vector3.down, new Rect(0, s / 4f, 4f, step / 4f));
                    conc.Quad(MX.XZ(a.pos - r0, roof), MX.XZ(a.pos + r0, roof), MX.XZ(b.pos + r1, roof), MX.XZ(b.pos - r1, roof), Vector3.up, new Rect(0, s / 4f, 4f, step / 4f));
                    foreach (int side in new[] { -1, 1 }) Slab(conc, a.pos + r0 * side, b.pos + r1 * side, Kerb - 0.1f, roof, MX.XZ(r0).normalized * side);
                }
                if (covered != was) { Vector2 r = MX.Right(a.dir) * (e.half + 0.4f); Vector3 nrm = MX.XZ(a.dir) * (covered ? -1f : 1f); M("tunnel", "Portal", true).Quad(MX.XZ(a.pos - r, ceil), MX.XZ(a.pos + r, ceil), MX.XZ(a.pos + r, roof + 0.7f), MX.XZ(a.pos - r, roof + 0.7f), nrm, new Rect(0, 0, 1, 1)); M("tunnel", "Portal", true).Quad(MX.XZ(a.pos - r, roof), MX.XZ(a.pos + r, roof), MX.XZ(a.pos + r, roof + 0.7f), MX.XZ(a.pos - r, roof + 0.7f), -nrm, new Rect(0, 0, 1, 0.1f)); was = covered; }
            }
        }

        private static void Slab(MeshData m, Vector2 a, Vector2 b, float y0, float y1, Vector3 nrm)
            => m.Quad(MX.XZ(a, y0), MX.XZ(b, y0), MX.XZ(b, y1), MX.XZ(a, y1), nrm, new Rect(0, 0, (b - a).magnitude / 3f, (y1 - y0) / 3f));

        private void Bridges()
        {
            foreach (var e in _plan.Roads.edges)
            {
                if (e.kind != RoadKind.Bridge) continue;
                string chunk = "bridge_" + e.a.name; var c = M(chunk, "Concrete", true); var metal = M(chunk, "Metal"); var neon = M(chunk, e.a.name == "D3" ? "NeonPink" : "NeonCyan");
                float s0 = e.trimA, s1 = e.length - e.trimB; const float step = 3f; var walk = M(chunk, "Sidewalk", true);
                for (float s = s0; s < s1 - 0.01f; s += step)
                {
                    float s2 = Math.Min(s + step, s1); var a = e.Sample(s); var b = e.Sample(s2); Vector2 ra = MX.Right(a.dir), rb = MX.Right(b.dir); const float edge = 2.2f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector2 ia = a.pos + ra * (side * e.half), ib = b.pos + rb * (side * e.half), oa = a.pos + ra * (side * (e.half + edge)), ob = b.pos + rb * (side * (e.half + edge));
                        walk.Quad(MX.XZ(ia, a.y + Kerb), MX.XZ(ib, b.y + Kerb), MX.XZ(ob, b.y + Kerb), MX.XZ(oa, a.y + Kerb), Vector3.up, W(ia, 4f), W(ib, 4f), W(ob, 4f), W(oa, 4f));
                        c.Quad(MX.XZ(ia, a.y - 0.05f), MX.XZ(ib, b.y - 0.05f), MX.XZ(ib, b.y + Kerb), MX.XZ(ia, a.y + Kerb), MX.XZ(ra) * -side, new Rect(0, 0, 1, 0.1f));
                        c.Quad(MX.XZ(oa, a.y - 1.1f), MX.XZ(ob, b.y - 1.1f), MX.XZ(ob, b.y + Kerb), MX.XZ(oa, a.y + Kerb), MX.XZ(ra) * side, new Rect(s / 3f, 0, step / 3f, 0.4f));
                        neon.Quad(MX.XZ(oa + ra * (side * 0.03f), a.y - 0.5f), MX.XZ(ob + rb * (side * 0.03f), b.y - 0.5f), MX.XZ(ob + rb * (side * 0.03f), b.y - 0.38f), MX.XZ(oa + ra * (side * 0.03f), a.y - 0.38f), MX.XZ(ra) * side, new Rect(0, 0, 1, 1));
                        Railing(chunk, oa, ob, a.y + Kerb, b.y + Kerb);
                        // Suspension cable: parabola between the two towers, straight to the anchors
                        Vector3 ca = MX.XZ(oa, a.y + Cable(s / e.length)), cb = MX.XZ(ob, b.y + Cable(s2 / e.length)); Tube(metal, ca, cb, 0.11f);
                        if ((int)((s - s0) / step) % 2 == 0) Tube(metal, ca, MX.XZ(oa, a.y + 0.9f), 0.03f);
                    }
                    Vector2 fa = ra * (e.half + edge), fb = rb * (e.half + edge);
                    c.Quad(MX.XZ(a.pos - fa, a.y - 1.1f), MX.XZ(a.pos + fa, a.y - 1.1f), MX.XZ(b.pos + fb, b.y - 1.1f), MX.XZ(b.pos - fb, b.y - 1.1f), Vector3.down, new Rect(0, 0, 4, 1));
                }
                // Abutments close the gap between quay and deck
                foreach (float s in new[] { s0, s1 }) { var a = e.Sample(s); Vector2 r = MX.Right(a.dir) * (e.half + 2.2f); c.Quad(MX.XZ(a.pos - r, CityPlan.WaterY - 1f), MX.XZ(a.pos + r, CityPlan.WaterY - 1f), MX.XZ(a.pos + r, a.y), MX.XZ(a.pos - r, a.y), MX.XZ(a.dir) * (s == s0 ? 1f : -1f), new Rect(0, 0, 6, 1.5f)); }
            }
        }

        private static float Cable(float t)
        {
            const float top = 15f;
            if (t < 0.24f) return Mathf.Lerp(1.2f, top, t / 0.24f);
            if (t > 0.76f) return Mathf.Lerp(1.2f, top, (1f - t) / 0.24f);
            float x = (t - 0.5f) / 0.26f; return Mathf.Lerp(3.2f, top, x * x);
        }

        private static void Tube(MeshData m, Vector3 a, Vector3 b, float r)
        {
            Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Math.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(d, x);
            Vector3[] o = { x, y, -x, -y };
            for (int i = 0; i < 4; i++) { Vector3 p = o[i] * r, q = o[(i + 1) % 4] * r; m.Quad(a + p, b + p, b + q, a + q, (p + q).normalized, new Rect(0, 0, 1, 1)); }
        }

        // ---------------------------------------------------------------- buildings

        private void Buildings()
        {
            foreach (var b in _plan.Buildings)
            {
                var rng = new Rng(b.seed * 97 + 13); string chunk = "bld_" + Cell(b.centre); Vector3 x = MX.XZ(b.axis), front = MX.XZ(b.Front);
                string facade = "Facade" + b.style; float y0 = Kerb - 0.1f, shopTop = b.shop ? 4.2f : 0f;
                float ox = rng.Int(8) / 8f, oy = rng.Int(8) / 8f; const float ty = 25.6f;
                Vector3 c = MX.XZ(b.centre); Vector3 hx = x * (b.width / 2), hz = front * (b.depth / 2);
                var sides = new[] { (front, x, b.width, hz), (-front, -x, b.width, -hz), (x, -front, b.depth, hx), (-x, front, b.depth, -hx) };
                float baseY = b.shop ? shopTop : y0;
                for (int i = 0; i < 4; i++)
                {
                    var (nrm, tan, w, off) = sides[i]; Vector3 l = c + off - tan * (w / 2), r = c + off + tan * (w / 2);
                    // Whole window bays only, so windows are never cut at corners
                    float bays = Math.Max(1f, (float)Math.Round(w / 3f)) / 8f;
                    M(chunk, facade, true).Quad(l + Vector3.up * baseY, r + Vector3.up * baseY, r + Vector3.up * b.height, l + Vector3.up * b.height, nrm, new Rect(ox + i * 0.25f, oy, bays, (float)Math.Round((b.height - baseY) / 3.2f) * 3.2f / ty));
                    if (!b.shop) continue;
                    var sm = M(chunk, i == 0 ? "Shopfront" : "ShopSide", true);
                    sm.Quad(l + Vector3.up * y0, r + Vector3.up * y0, r + Vector3.up * shopTop, l + Vector3.up * shopTop, nrm, new Rect(ox * 2f, 0f, (float)Math.Round(w / 6f) / 4f, 1f));
                }
                // Cornice, parapet and roof: small depth that catches light at the skyline
                M(chunk, "Roof", true).Quad(c - hx - hz + Vector3.up * b.height, c + hx - hz + Vector3.up * b.height, c + hx + hz + Vector3.up * b.height, c - hx + hz + Vector3.up * b.height, Vector3.up, new Rect(0, 0, b.width / 6f, b.depth / 6f));
                var trim = M(chunk, "Trim", false, true);
                trim.Box(c + Vector3.up * (b.height - 0.35f) + hz, b.axis, b.width + 0.5f, 1.05f, 0.5f, 3f); trim.Box(c + Vector3.up * (b.height - 0.35f) - hz, b.axis, b.width + 0.5f, 1.05f, 0.5f, 3f);
                trim.Box(c + Vector3.up * (b.height - 0.35f) + hx, b.axis, 0.5f, 1.05f, b.depth, 3f); trim.Box(c + Vector3.up * (b.height - 0.35f) - hx, b.axis, 0.5f, 1.05f, b.depth, 3f);
                if (b.shop) trim.Box(c + hz + front * 0.3f + Vector3.up * (shopTop - 0.12f), b.axis, b.width, 0.3f, 0.95f, 3f, true);
                if (b.landmark)
                {
                    // Vertical light fins make the towers landmarks
                    string glow = b.height > 110f ? "NeonCyan" : b.height > 90f ? "NeonPink" : "NeonAmber";
                    foreach (var (nrm, tan, w, off) in sides) for (int k = -1; k <= 1; k += 2) { Vector3 p = c + off + tan * (k * (w / 2 - 0.5f)) + nrm * 0.12f; M(chunk, glow).Quad(p - tan * 0.12f + Vector3.up * 6f, p + tan * 0.12f + Vector3.up * 6f, p + tan * 0.12f + Vector3.up * (b.height + 1.5f), p - tan * 0.12f + Vector3.up * (b.height + 1.5f), nrm, new Rect(0, 0, 1, 1)); }
                    continue;
                }
                if (b.style == 2) { if (rng.Chance(0.6f)) Decal(M(chunk, "Graffiti", false, true), c + hz + front * 0.04f + x * rng.Range(-0.25f, 0.25f) * b.width, x, 5f, 2.5f, 0.8f, front, rng.Int(8), 2, 4); continue; }
                Signs(b, rng, chunk, c, x, front, hz, hx);
            }
        }

        private void Signs(Building b, Rng rng, string chunk, Vector3 c, Vector3 x, Vector3 front, Vector3 hz, Vector3 hx)
        {
            var neon = M(chunk, "NeonAtlas", false, true); var trim = M(chunk, "Trim", false, true);
            // Horizontal shop sign over the canopy
            int shops = Math.Max(1, (int)(b.width / 9f));
            for (int i = 0; i < shops; i++)
            {
                if (rng.Chance(0.25f)) continue;
                Vector3 p = c + hz + front * 0.82f + x * ((i + 0.5f) / shops - 0.5f) * b.width; int cell = rng.Int(8); float w = 4.6f, h = w / 4f;
                trim.Box(p - front * 0.06f + Vector3.up * 4.28f, b.axis, w + 0.2f, h + 0.16f, 0.1f, 3f);
                Decal(neon, p + front * 0.02f, x, w, h, 4.36f, front, cell, 2, 8, 0.5f);
            }
            // Vertical blade sign, readable by drivers in both directions
            if (rng.Chance(0.62f) && b.height > 16f)
            {
                float side = rng.Chance(0.5f) ? 1f : -1f; float h = rng.Range(6f, 9f), w = h / 4f; Vector3 p = c + hz + x * (side * (b.width / 2 - 1.2f)) + front * (w / 2 + 0.35f); int cell = rng.Int(8); float y = rng.Range(6f, 8f);
                trim.Box(p + Vector3.up * (y - 0.1f), MX.XZ(front), w + 0.2f, h + 0.2f, 0.16f, 3f, true);
                foreach (int s in new[] { -1, 1 }) VDecal(neon, p + x * (s * 0.1f), front * -s, w, h, y, x * s, cell);
            }
            if (rng.Chance(0.16f) && b.height < 40f)
            {
                var board = M(chunk, "Billboard", false, true); float w = 11f; Vector3 p = c + hz * 0.6f; trim.Box(p + Vector3.up * (b.height + 2f), b.axis, w + 0.4f, w / 2 + 0.4f, 0.3f, 3f, true);
                foreach (int k in new[] { -1, 1 }) trim.Box(p + x * (k * 3.5f) + Vector3.up * b.height, b.axis, 0.25f, 2.1f, 0.25f, 3f);
                Decal(board, p + front * 0.17f, x, w, w / 2f, b.height + 2.2f, front, rng.Int(8), 2, 4);
            }
            if (rng.Chance(0.22f)) Decal(M(chunk, "Graffiti", false, true), c + hx + x * 0.04f, -front, 5f, 2.5f, 0.6f, x, rng.Int(8), 2, 4);
        }

        /// <summary>Atlas quad. cols/rows describe the grid; vTop limits it to the upper part of the sheet.</summary>
        private static void Decal(MeshData m, Vector3 centreBottom, Vector3 tan, float w, float h, float y, Vector3 nrm, int cell, int cols, int rows, float vBase = 0f)
        {
            // Text must read left to right for somebody facing the wall.
            Vector3 right = Vector3.Cross(Vector3.up, -nrm); if (Vector3.Dot(right, tan) < 0f) tan = -tan;
            int perCol = vBase > 0f ? rows / 2 : rows; float u = 1f / cols, v = 1f / rows; var r = new Rect(cell % cols * u, vBase + cell / cols % perCol * v, u, v);
            Vector3 a = centreBottom - tan * (w / 2) + Vector3.up * y, b = a + tan * w; m.Quad(a, b, b + Vector3.up * h, a + Vector3.up * h, nrm, r);
        }

        private static void VDecal(MeshData m, Vector3 centreBottom, Vector3 tan, float w, float h, float y, Vector3 nrm, int cell)
        {
            Vector3 right = Vector3.Cross(Vector3.up, -nrm); if (Vector3.Dot(right, tan) < 0f) tan = -tan;
            Vector3 a = centreBottom - tan * (w / 2) + Vector3.up * y, b = a + tan * w; m.Quad(a, b, b + Vector3.up * h, a + Vector3.up * h, nrm, new Rect(cell / 8f, 0f, 1f / 8f, 0.5f));
        }

        private void ParkingDeck()
        {
            const string ch = "deck"; Vector2 o = CityPlan.DeckCentre; float w = CityPlan.DeckW, d = CityPlan.DeckD, h = CityPlan.DeckH; var c = M(ch, "Concrete", true); var floor = M(ch, "DeckFloor", true);
            // Drop kerb: two gentle ramps from the street onto the forecourt
            foreach (float x in new[] { o.x - 12f, o.x + w / 2 + CityPlan.RampW / 2 }) { float z = 40f + RoadNetwork.HalfWidth(RoadKind.Street); floor.Quad(new Vector3(x - 4f, 0.005f, z - 1.6f), new Vector3(x + 4f, 0.005f, z - 1.6f), new Vector3(x + 4f, Kerb + 0.01f, z + 0.1f), new Vector3(x - 4f, Kerb + 0.01f, z + 0.1f), Vector3.up, new Rect(0, 0, 2, 0.4f)); }
            Vector3 l = MX.XZ(o, Kerb + 0.012f); floor.Quad(l + new Vector3(-w / 2, 0, -d / 2), l + new Vector3(w / 2, 0, -d / 2), l + new Vector3(w / 2, 0, d / 2), l + new Vector3(-w / 2, 0, d / 2), Vector3.up, new Rect(0, 0, w / 5f, d / 5f));
            // Upper deck, open where the ramp arrives
            c.Box(MX.XZ(o, h - 0.35f), Vector2.right, w, 0.33f, d, 5f, true); Vector3 t = MX.XZ(o, h); floor.Quad(t + new Vector3(-w / 2, 0, -d / 2), t + new Vector3(w / 2, 0, -d / 2), t + new Vector3(w / 2, 0, d / 2), t + new Vector3(-w / 2, 0, d / 2), Vector3.up, new Rect(0, 0, w / 5f, d / 5f));
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) c.Box(MX.XZ(o + new Vector2(-w / 2 + 0.6f + i * (w - 1.2f) / 4f, -d / 2 + 0.6f + j * (d - 1.2f) / 3f), Kerb), Vector2.right, 0.6f, h - 0.4f, 0.6f, 3f);
            Wall(c, o + new Vector2(-w / 2, d / 2), o + new Vector2(w / 2, d / 2), Kerb, h, 3f, true); Wall(c, o + new Vector2(-w / 2, -d / 2), o + new Vector2(-w / 2, d / 2), Kerb, h, 3f, true);
            // Ramp along the east side, rising north
            float rx = o.x + w / 2, r2 = rx + CityPlan.RampW, z0 = o.y - d / 2, z1 = o.y + d / 2 - 8f, zt = o.y + d / 2; const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1) / (float)n, ya = Mathf.Lerp(Kerb + 0.012f, h, a * a * (3 - 2 * a)), yb = Mathf.Lerp(Kerb + 0.012f, h, b * b * (3 - 2 * b)), za = Mathf.Lerp(z0, z1, a), zb = Mathf.Lerp(z0, z1, b);
                Vector3 nm = new Vector3(0, zb - za, ya - yb).normalized; floor.Quad(new Vector3(rx, ya, za), new Vector3(r2, ya, za), new Vector3(r2, yb, zb), new Vector3(rx, yb, zb), nm, new Rect(0, za / 5f, 1.4f, (zb - za) / 5f));
                Railing(ch, new Vector2(r2, za), new Vector2(r2, zb), ya, yb); c.Quad(new Vector3(r2, Kerb, za), new Vector3(r2, Kerb, zb), new Vector3(r2, yb, zb), new Vector3(r2, ya, za), Vector3.right, new Rect(0, 0, 1, 1)); c.Quad(new Vector3(rx, Kerb, za), new Vector3(rx, Kerb, zb), new Vector3(rx, yb, zb), new Vector3(rx, ya, za), Vector3.left, new Rect(0, 0, 1, 1));
            }
            floor.Quad(new Vector3(rx, h, z1), new Vector3(r2, h, z1), new Vector3(r2, h, zt), new Vector3(rx, h, zt), Vector3.up, new Rect(0, 0, 1.4f, 1.6f)); c.Quad(new Vector3(rx, h - 0.3f, z1), new Vector3(r2, h - 0.3f, z1), new Vector3(r2, h - 0.3f, zt), new Vector3(rx, h - 0.3f, zt), Vector3.down, new Rect(0, 0, 1, 1));
            Railing(ch, new Vector2(r2, z1), new Vector2(r2, zt), h); Railing(ch, new Vector2(r2, zt), new Vector2(o.x - w / 2, zt), h); Railing(ch, new Vector2(o.x - w / 2, zt), new Vector2(o.x - w / 2, z0), h); Railing(ch, new Vector2(o.x - w / 2, z0), new Vector2(rx, z0), h); Railing(ch, new Vector2(rx, z0), new Vector2(rx, z1), h);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) M(ch, "TunnelStrip").Box(MX.XZ(o + new Vector2(-15f + i * 10f, -8f + j * 14f), h - 0.42f), Vector2.right, 3f, 0.06f, 0.2f, 1f, true);
            Decal(M(ch, "GarageSigns"), new Vector3(o.x, 0f, z0 - 0.2f), Vector3.right, 10f, 1.25f, h + 0.95f, Vector3.back, 0, 1, 4);
        }

        private void Workshop()
        {
            const string ch = "workshop"; Vector2 o = CityPlan.WorkshopCentre; const float w = 22f, d = 15f, h = 5.6f; var m = M(ch, "Facade2", true); var c = M(ch, "Concrete", true);
            Vector2 a = o + new Vector2(-w / 2, -d / 2), b = o + new Vector2(w / 2, -d / 2), e = o + new Vector2(w / 2, d / 2), f = o + new Vector2(-w / 2, d / 2);
            Wall(m, a, b, Kerb, h, 12f, true); Wall(m, b, e, Kerb, h, 12f, true); Wall(m, f, a, Kerb, h, 12f, true);
            Wall(m, e, o + new Vector2(5f, d / 2), Kerb, h, 12f, true); Wall(m, o + new Vector2(-5f, d / 2), f, Kerb, h, 12f, true); Wall(m, o + new Vector2(5f, d / 2), o + new Vector2(-5f, d / 2), 4.1f, h, 12f, true);
            c.Box(MX.XZ(o, h), Vector2.right, w + 0.6f, 0.4f, d + 0.6f, 4f, true); Vector3 p = MX.XZ(o, Kerb + 0.01f); M(ch, "DeckFloor", true).Quad(p + new Vector3(-w / 2, 0, -d / 2), p + new Vector3(w / 2, 0, -d / 2), p + new Vector3(w / 2, 0, d / 2), p + new Vector3(-w / 2, 0, d / 2), Vector3.up, new Rect(0, 0, 4, 3));
            for (int i = -1; i <= 1; i++) M(ch, "TunnelStrip").Box(MX.XZ(o + new Vector2(i * 6f, 0f), h - 0.2f), Vector2.up, 6f, 0.08f, 0.22f, 1f, true);
            Decal(M(ch, "GarageSigns"), MX.XZ(o + new Vector2(0f, d / 2 + 0.12f)), Vector3.right, 9f, 1.125f, 4.3f, Vector3.forward, 1, 1, 4);
            // Drop kerb to Sanayi Caddesi
            float z = -218f - RoadNetwork.HalfWidth(RoadKind.Street); M(ch, "DeckFloor", true).Quad(new Vector3(o.x - 5f, 0.005f, z + 1.6f), new Vector3(o.x + 5f, 0.005f, z + 1.6f), new Vector3(o.x + 5f, Kerb + 0.01f, z - 0.1f), new Vector3(o.x - 5f, Kerb + 0.01f, z - 0.1f), Vector3.up, new Rect(0, 0, 2, 0.4f));
        }

        private void ParkingLines()
        {
            foreach (var s in _plan.Parking)
            {
                var m = M("parking", "Marking"); Vector2 d = s.dir, r = MX.Right(d), c = MX.XZ(s.pos); float y = s.pos.y + MarkY; const float t = 0.12f;
                void Bar(Vector2 p, float w, float l) => m.Quad(MX.XZ(p - r * (w / 2) - d * (l / 2), y), MX.XZ(p + r * (w / 2) - d * (l / 2), y), MX.XZ(p + r * (w / 2) + d * (l / 2), y), MX.XZ(p - r * (w / 2) + d * (l / 2), y), Vector3.up, new Rect(0, 0, 1, 1));
                Bar(c - r * (s.width / 2), t, s.length); Bar(c + r * (s.width / 2), t, s.length); Bar(c + d * (s.length / 2), s.width, t); Bar(c - d * (s.length / 2), s.width, t);
            }
        }

        /// <summary>Three rings of far buildings across the water. They fade with fog and close the horizon.</summary>
        private void Skyline()
        {
            var rng = new Rng(9001);
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = 760f + ring * 260f; int n = 46 + ring * 16;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + rng.Range(-0.3f, 0.3f)) / n * Mathf.PI * 2f; Vector2 dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)); Vector2 p = dir * (radius + rng.Range(-60f, 60f)) + new Vector2(-30f, -20f);
                    float w = rng.Range(26f, 60f), h = rng.Range(24f, 70f) * (1f + ring * 0.55f) * (rng.Chance(0.12f) ? 1.7f : 1f); Vector2 ax = MX.Right(dir); var m = M("skyline" + ring, "Skyline"); float u = rng.Int(8) / 8f;
                    Vector3 x = MX.XZ(ax) * (w / 2), z = MX.XZ(-dir) * (w * 0.3f), c = MX.XZ(p, CityPlan.WaterY - 1f); var top = Vector3.up * h;
                    m.Quad(c - x + z, c + x + z, c + x + z + top, c - x + z + top, z.normalized, new Rect(u, 0, w / 48f, h / 51.2f)); m.Quad(c - x - z, c - x + z, c - x + z + top, c - x - z + top, -x.normalized, new Rect(u, 0, w * 0.6f / 48f, h / 51.2f)); m.Quad(c + x - z, c + x + z, c + x + z + top, c + x - z + top, x.normalized, new Rect(u, 0, w * 0.6f / 48f, h / 51.2f));
                }
                // Low land strip so the towers do not grow out of the water
                var land = M("skyline" + ring, "Concrete"); for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2f, b = (i + 1) / 48f * Mathf.PI * 2f; Vector2 p = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (radius - 90f), q = new Vector2((float)Math.Cos(b), (float)Math.Sin(b)) * (radius - 90f); land.Quad(MX.XZ(p, CityPlan.WaterY - 1f), MX.XZ(q, CityPlan.WaterY - 1f), MX.XZ(q, CityPlan.WaterY + 1.6f), MX.XZ(p, CityPlan.WaterY + 1.6f), MX.XZ(-p).normalized, new Rect(0, 0, 8, 0.3f)); }
            }
        }
    }
}
