using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum RoadKind { Boulevard, Street, Alley, Industrial, Bridge, Tunnel }

    public sealed class RoadNode
    {
        public int id; public string name = ""; public Vector2 pos; public float radius; public bool signal;
        /// <summary>Outgoing half edges sorted counter-clockwise (seen from above).</summary>
        public readonly List<HalfEdge> arms = new List<HalfEdge>();
    }

    /// <summary>A road edge seen from one of its ends.</summary>
    public readonly struct HalfEdge
    {
        public readonly RoadEdge edge; public readonly bool forward;
        public HalfEdge(RoadEdge e, bool f) { edge = e; forward = f; }
        public RoadNode From => forward ? edge.a : edge.b;
        public RoadNode To => forward ? edge.b : edge.a;
        public HalfEdge Twin => new HalfEdge(edge, !forward);
        /// <summary>Distance along travel (0..Length) to a sample.</summary>
        public RoadSample At(float s)
        {
            var r = edge.Sample(forward ? s : edge.length - s);
            if (!forward) r.dir = -r.dir;
            return r;
        }
        public float Start => forward ? edge.trimA : edge.trimB;
        public float End => edge.length - (forward ? edge.trimB : edge.trimA);
        public bool Same(HalfEdge o) => edge == o.edge && forward == o.forward;
    }

    public struct RoadSample { public Vector2 pos, dir; public float y; public Vector3 World => new Vector3(pos.x, y, pos.y); }

    public sealed class RoadEdge
    {
        public int id; public RoadNode a, b; public RoadKind kind; public float half; public string name = "";
        public Vector2[] pts; public float[] dist; public float length;
        public float trimA, trimB;
        public int LanesPerSide => kind == RoadKind.Boulevard || kind == RoadKind.Bridge || kind == RoadKind.Tunnel ? 2 : kind == RoadKind.Alley ? 0 : 1;
        public float LaneOffset(int lane) => LanesPerSide == 2 ? 2.1f + lane * 3.5f : 2.0f;
        public float SpeedLimit => kind == RoadKind.Boulevard || kind == RoadKind.Bridge || kind == RoadKind.Tunnel ? 15f : 11f;

        public const float BridgeRise = 2.4f, TunnelDip = 4.6f, TunnelRamp = 78f;

        /// <summary>Road height along the edge. Nodes are always at zero.</summary>
        public float Height(float s)
        {
            float from = trimA, to = length - trimB, len = to - from;
            float t = Mathf.Clamp(s - from, 0f, len);
            if (kind == RoadKind.Bridge) { float w = (float)Math.Sin(Math.PI * t / len); return BridgeRise * w * w; }
            if (kind == RoadKind.Tunnel) return -TunnelDip * Math.Min(MX.Smooth(0f, TunnelRamp, t), MX.Smooth(0f, TunnelRamp, len - t));
            return 0f;
        }

        public RoadSample Sample(float s)
        {
            s = Mathf.Clamp(s, 0f, length);
            int lo = 0, hi = dist.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (dist[m] <= s) lo = m; else hi = m; }
            float t = (s - dist[lo]) / Math.Max(1e-5f, dist[hi] - dist[lo]);
            Vector2 d = (pts[hi] - pts[lo]).normalized;
            // Blend tangents so ribbons and traffic turn smoothly.
            Vector2 d0 = lo > 0 ? ((pts[lo] - pts[lo - 1]).normalized + d).normalized : d;
            Vector2 d1 = hi < pts.Length - 1 ? ((pts[hi + 1] - pts[hi]).normalized + d).normalized : d;
            return new RoadSample { pos = pts[lo] + (pts[hi] - pts[lo]) * t, dir = (d0 + (d1 - d0) * t).normalized, y = Height(s) };
        }
    }

    public struct BoundaryPoint { public Vector2 p; public float roadY; public RoadEdge edge; public Vector2 outward; }

    /// <summary>Area enclosed by roads. The boundary runs counter-clockwise along the kerb.</summary>
    public sealed class RoadFace
    {
        public readonly List<BoundaryPoint> boundary = new List<BoundaryPoint>();
        public readonly List<RoadNode> nodes = new List<RoadNode>();
        public float area; public bool outer; public Vector2 centre;
        public bool Contains(Vector2 q)
        {
            bool inside = false;
            for (int i = 0, j = boundary.Count - 1; i < boundary.Count; j = i++)
            {
                Vector2 a = boundary[i].p, b = boundary[j].p;
                if (a.y > q.y != b.y > q.y && q.x < (b.x - a.x) * (q.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
    }

    /// <summary>Planar road graph. Junction shapes, kerbs and blocks are all derived from nodes and edges.</summary>
    public sealed class RoadNetwork
    {
        public readonly List<RoadNode> nodes = new List<RoadNode>();
        public readonly List<RoadEdge> edges = new List<RoadEdge>();
        private readonly Dictionary<string, RoadNode> _byName = new Dictionary<string, RoadNode>();

        public RoadNode this[string name] => _byName[name];

        public RoadNode Node(string name, float x, float z, float radius = 7f, bool signal = false)
        {
            var n = new RoadNode { id = nodes.Count, name = name, pos = new Vector2(x, z), radius = radius, signal = signal };
            nodes.Add(n); _byName[name] = n;
            return n;
        }

        /// <param name="bow">Sideways offset of the middle control point; positive bends to the right of a→b.</param>
        public RoadEdge Edge(string a, string b, RoadKind kind, string name, float bow = 0f)
        {
            var e = new RoadEdge { id = edges.Count, a = _byName[a], b = _byName[b], kind = kind, name = name, half = HalfWidth(kind) };
            Vector2 p0 = e.a.pos, p2 = e.b.pos, d = (p2 - p0).normalized;
            Vector2 c = (p0 + p2) * 0.5f + MX.Right(d) * (bow * 2f);
            int n = Math.Max(4, (int)((p2 - p0).magnitude / 4f));
            e.pts = new Vector2[n + 1]; e.dist = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                e.pts[i] = bow == 0f ? p0 + (p2 - p0) * t : p0 * (u * u) + c * (2f * u * t) + p2 * (t * t);
                if (i > 0) e.dist[i] = e.dist[i - 1] + (e.pts[i] - e.pts[i - 1]).magnitude;
            }
            e.length = e.dist[n];
            edges.Add(e);
            return e;
        }

        public static float HalfWidth(RoadKind k)
        {
            switch (k)
            {
                case RoadKind.Boulevard: return 10f;
                case RoadKind.Bridge: case RoadKind.Tunnel: return 8.5f;
                case RoadKind.Industrial: return 8f;
                case RoadKind.Alley: return 4f;
                default: return 6.6f;
            }
        }

        public RoadEdge Find(string a, string b)
        {
            RoadNode na = _byName[a], nb = _byName[b];
            foreach (var e in edges) if (e.a == na && e.b == nb || e.a == nb && e.b == na) return e;
            throw new ArgumentException("No road between " + a + " and " + b);
        }

        /// <summary>Call after all nodes and edges are added.</summary>
        public void Build()
        {
            foreach (var n in nodes) n.arms.Clear();
            foreach (var e in edges) { e.a.arms.Add(new HalfEdge(e, true)); e.b.arms.Add(new HalfEdge(e, false)); }
            foreach (var n in nodes)
            {
                n.arms.Sort((x, y) => Angle(x).CompareTo(Angle(y)));
                int c = n.arms.Count;
                for (int i = 0; i < c; i++)
                {
                    var arm = n.arms[i];
                    float trim = 5f;
                    if (c > 1)
                    {
                        var next = n.arms[(i + 1) % c]; var prev = n.arms[(i + c - 1) % c];
                        trim = Math.Max(trim, Trim(arm, next, Gap(arm, next), n.radius));
                        trim = Math.Max(trim, Trim(arm, prev, Gap(prev, arm), n.radius));
                    }
                    if (arm.forward) arm.edge.trimA = trim; else arm.edge.trimB = trim;
                }
            }
        }

        private static float Angle(HalfEdge h) { var d = h.At(6f).dir; return (float)Math.Atan2(d.y, d.x); }
        private static float Gap(HalfEdge from, HalfEdge to) { float g = Angle(to) - Angle(from); return g <= 0f ? g + 2f * Mathf.PI : g; }

        private static float Trim(HalfEdge self, HalfEdge other, float gap, float radius)
        {
            if (gap > Mathf.PI * 0.94f) return 4f;
            float sin = (float)Math.Sin(gap), cos = (float)Math.Cos(gap);
            float corner = (other.edge.half + self.edge.half * cos) / sin;
            return corner + radius;
        }

        /// <summary>Kerb point of an arm where it meets the junction. side +1 = right, -1 = left, looking away from the node.</summary>
        public static Vector2 Mouth(HalfEdge arm, int side)
        {
            var s = arm.At(arm.Start);
            return s.pos + MX.Right(s.dir) * (side * arm.edge.half);
        }

        /// <summary>Rounded kerb from the left side of one arm to the right side of the next one counter-clockwise.</summary>
        public static void Corner(HalfEdge from, HalfEdge to, List<Vector2> into)
        {
            Vector2 p0 = Mouth(from, -1), p2 = Mouth(to, 1);
            Vector2 d0 = -from.At(from.Start).dir, d2 = -to.At(to.Start).dir;
            Vector2 c = (p0 + p2) * 0.5f;
            float cr = MX.Cross(d0, d2);
            if (Math.Abs(cr) > 0.2f)
            {
                float t = MX.Cross(p2 - p0, d2) / cr;
                if (t > 0f && t < 80f) c = p0 + d0 * t;
            }
            const int n = 7;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                into.Add(p0 * (u * u) + c * (2f * u * t) + p2 * (t * t));
            }
        }

        /// <summary>Junction outline, counter-clockwise.</summary>
        public static List<Vector2> Outline(RoadNode n)
        {
            var list = new List<Vector2>();
            int c = n.arms.Count;
            for (int i = 0; i < c; i++)
            {
                list.Add(Mouth(n.arms[i], 1));
                Corner(n.arms[i], n.arms[(i + 1) % c], list);
            }
            return list;
        }

        public List<RoadFace> Faces()
        {
            var faces = new List<RoadFace>();
            var used = new HashSet<int>();
            var tmp = new List<Vector2>();
            foreach (var e in edges)
                for (int side = 0; side < 2; side++)
                {
                    var start = new HalfEdge(e, side == 0);
                    if (used.Contains(Key(start))) continue;
                    var f = new RoadFace();
                    var h = start;
                    do
                    {
                        used.Add(Key(h));
                        f.nodes.Add(h.From);
                        // Left kerb of the edge
                        float s0 = h.Start, s1 = h.End;
                        int n = Math.Max(2, (int)((s1 - s0) / (h.edge.kind == RoadKind.Tunnel || h.edge.kind == RoadKind.Bridge ? 4f : 8f)));
                        for (int i = 0; i <= n; i++)
                        {
                            var p = h.At(Mathf.Lerp(s0, s1, i / (float)n));
                            Vector2 left = -MX.Right(p.dir);
                            f.boundary.Add(new BoundaryPoint { p = p.pos + left * h.edge.half, roadY = p.y, edge = h.edge, outward = left });
                        }
                        var arms = h.To.arms;
                        int idx = arms.FindIndex(x => x.Same(h.Twin));
                        var next = arms[(idx + arms.Count - 1) % arms.Count];
                        // Corner is stored from next.left to twin.right, so walk it backwards.
                        tmp.Clear(); Corner(next, h.Twin, tmp);
                        for (int i = tmp.Count - 2; i >= 1; i--)
                        {
                            Vector2 t = (tmp[i - 1] - tmp[i + 1]).normalized;
                            f.boundary.Add(new BoundaryPoint { p = tmp[i], roadY = 0f, edge = null, outward = -MX.Right(t) });
                        }
                        h = next;
                    } while (!h.Same(start));
                    float area = 0f; Vector2 c = Vector2.zero;
                    for (int i = 0; i < f.boundary.Count; i++)
                    {
                        Vector2 a = f.boundary[i].p, b = f.boundary[(i + 1) % f.boundary.Count].p;
                        float cr = MX.Cross(a, b); area += cr; c += (a + b) * cr;
                    }
                    f.area = area * 0.5f; f.outer = f.area < 0f; f.centre = c / (3f * area);
                    faces.Add(f);
                }
            return faces;
        }

        private static int Key(HalfEdge h) => h.edge.id * 2 + (h.forward ? 0 : 1);

        /// <summary>Nearest road point. Used for respawn, routing and map logic, not per frame per wheel.</summary>
        public HalfEdge Nearest(Vector2 p, Vector2 heading, out float s, out float lateral)
        {
            RoadEdge best = null; float bestD = float.MaxValue; s = 0f; lateral = 0f; Vector2 dir = Vector2.up;
            foreach (var e in edges)
                for (int i = 1; i < e.pts.Length; i++)
                {
                    Vector2 a = e.pts[i - 1], ab = e.pts[i] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector2 q = a + ab * t; float d = (p - q).sqrMagnitude;
                    if (d >= bestD) continue;
                    bestD = d; best = e; s = e.dist[i - 1] + ab.magnitude * t; dir = ab.normalized; lateral = Vector2.Dot(p - q, MX.Right(dir));
                }
            bool fwd = Vector2.Dot(heading, dir) >= 0f;
            if (!fwd) { s = best.length - s; lateral = -lateral; }
            return new HalfEdge(best, fwd);
        }

        /// <summary>Shortest node path (Dijkstra; the graph is tiny).</summary>
        public List<RoadNode> Route(RoadNode from, RoadNode to, bool alleys = true)
        {
            var d = new float[nodes.Count]; var prev = new RoadNode[nodes.Count]; var done = new bool[nodes.Count];
            for (int i = 0; i < d.Length; i++) d[i] = float.MaxValue;
            d[from.id] = 0f;
            for (int k = 0; k < nodes.Count; k++)
            {
                int u = -1;
                for (int i = 0; i < d.Length; i++) if (!done[i] && d[i] < float.MaxValue && (u < 0 || d[i] < d[u])) u = i;
                if (u < 0 || u == to.id) break;
                done[u] = true;
                foreach (var arm in nodes[u].arms)
                {
                    if (!alleys && arm.edge.kind == RoadKind.Alley) continue;
                    float c = d[u] + arm.edge.length;
                    if (c < d[arm.To.id]) { d[arm.To.id] = c; prev[arm.To.id] = nodes[u]; }
                }
            }
            var path = new List<RoadNode>();
            for (var n = to; n != null; n = prev[n.id]) { path.Insert(0, n); if (n == from) break; }
            return path;
        }
    }
}
