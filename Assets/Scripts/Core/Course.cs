using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    /// <summary>Closed race course laid over city streets, with a racing line and a speed profile.</summary>
    public sealed class Course
    {
        public const float Step = 3f;
        public readonly int Count;
        public readonly float Length, Spacing;
        /// <summary>Centre line, travel direction and drivable half width.</summary>
        public readonly Vector3[] Centre;
        public readonly Vector2[] Dir;
        public readonly float[] Half;
        /// <summary>Racing line offset to the right of centre, its world points, and signed curvature (positive = right).</summary>
        public readonly float[] Offset;
        public readonly Vector3[] Line;
        public readonly float[] Curvature;
        public readonly List<RoadNode> Nodes;
        public readonly float[] Checkpoints;

        public Course(RoadNetwork net, IReadOnlyList<string> loop, float startOffset, int checkpoints)
        {
            Nodes = new List<RoadNode>();
            foreach (var n in loop) Nodes.Add(net[n]);
            var raw = new List<Vector3>(); var width = new List<float>();
            for (int i = 0; i < loop.Count; i++)
            {
                var a = Nodes[i]; var b = Nodes[(i + 1) % loop.Count]; var c = Nodes[(i + 2) % loop.Count];
                var h = Arm(a, b); var h2 = Arm(b, c);
                float s0 = h.Start, s1 = h.End; int n = Math.Max(2, (int)((s1 - s0) / Step));
                for (int k = 0; k < n; k++) { raw.Add(h.At(Mathf.Lerp(s0, s1, k / (float)n)).World); width.Add(h.edge.half); }
                var p0 = h.At(s1); var p2 = h2.At(h2.Start);
                Vector2 ctrl = (p0.pos + p2.pos) * 0.5f; float cr = MX.Cross(p0.dir, p2.dir);
                if (Math.Abs(cr) > 0.15f) { float t = MX.Cross(p2.pos - p0.pos, p2.dir) / cr; if (t > 0f) ctrl = p0.pos + p0.dir * t; }
                int m = Math.Max(2, (int)((p2.pos - p0.pos).magnitude / Step));
                for (int k = 0; k < m; k++)
                {
                    float t = k / (float)m, u = 1f - t;
                    raw.Add(MX.XZ(p0.pos * (u * u) + ctrl * (2f * u * t) + p2.pos * (t * t))); width.Add(Mathf.Lerp(h.edge.half, h2.edge.half, t));
                }
            }
            // Uniform resampling, starting at the start line.
            int rc = raw.Count; var acc = new float[rc + 1];
            for (int i = 0; i < rc; i++) acc[i + 1] = acc[i] + (raw[(i + 1) % rc] - raw[i]).magnitude;
            Length = acc[rc]; Count = (int)(Length / Step); Spacing = Length / Count;
            Centre = new Vector3[Count]; Half = new float[Count]; Dir = new Vector2[Count]; Offset = new float[Count]; Line = new Vector3[Count]; Curvature = new float[Count];
            int j = 0;
            for (int i = 0; i < Count; i++)
            {
                float s = MX.Wrap(i * Spacing + startOffset, Length);
                if (acc[j] > s) j = 0;
                while (acc[j + 1] < s) j++;
                float t = (s - acc[j]) / Math.Max(1e-5f, acc[j + 1] - acc[j]);
                Centre[i] = Vector3.Lerp(raw[j], raw[(j + 1) % rc], t);
                Half[i] = Mathf.Lerp(width[j], width[(j + 1) % rc], t);
            }
            for (int i = 0; i < Count; i++) Dir[i] = (MX.XZ(Centre[I(i + 1)]) - MX.XZ(Centre[I(i - 1)])).normalized;
            Optimise();
            Checkpoints = new float[checkpoints];
            for (int i = 0; i < checkpoints; i++) Checkpoints[i] = Length * (i + 1) / checkpoints % Length;
        }

        private int I(int i) { i %= Count; return i < 0 ? i + Count : i; }

        private static HalfEdge Arm(RoadNode a, RoadNode b)
        {
            foreach (var x in a.arms) if (x.To == b) return x;
            throw new ArgumentException("Course uses a missing road " + a.name + "-" + b.name);
        }

        /// <summary>Minimum curvature line: relaxes the fourth difference of the path inside the road limits.</summary>
        private void Optimise()
        {
            const float margin = 2.1f;
            var p = new Vector2[Count]; var c = new Vector2[Count]; var nrm = new Vector2[Count];
            for (int i = 0; i < Count; i++) { c[i] = MX.XZ(Centre[i]); nrm[i] = MX.Right(Dir[i]); p[i] = c[i]; }
            // Coarse to fine: long wavelengths converge first.
            foreach (int stride in new[] { 8, 4, 2, 1 })
                for (int it = 0; it < (stride == 1 ? 500 : 900); it++)
                    for (int i = 0; i < Count; i++)
                    {
                        Vector2 t = (4f * (p[I(i - stride)] + p[I(i + stride)]) - p[I(i - 2 * stride)] - p[I(i + 2 * stride)]) / 6f;
                        float lim = Half[i] - margin;
                        float o = Mathf.Clamp(Offset[i] + Vector2.Dot(t - p[i], nrm[i]) * 0.6f, -lim, lim);
                        Offset[i] = o; p[i] = c[i] + nrm[i] * o;
                    }
            for (int i = 0; i < Count; i++) Line[i] = new Vector3(p[i].x, Centre[i].y, p[i].y);
            var raw = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                Vector2 a = p[I(i)] - p[I(i - 2)], b = p[I(i + 2)] - p[I(i)];
                float ang = -(float)Math.Atan2(MX.Cross(a, b), Vector2.Dot(a, b));
                raw[i] = ang / (0.5f * (a.magnitude + b.magnitude));
            }
            for (int i = 0; i < Count; i++) Curvature[i] = (raw[I(i - 1)] + 2f * raw[i] + raw[I(i + 1)]) * 0.25f;
        }

        /// <summary>Fastest speed at every sample for a car with the given grip, braking and power.</summary>
        public float[] SpeedProfile(CarSpec spec, float grip)
        {
            var v = new float[Count];
            float mu = Math.Min(spec.gripFront, spec.gripRear) * grip * 0.93f;
            float down = 0.6125f * (spec.downforceFront + spec.downforceRear) / spec.mass;
            for (int i = 0; i < Count; i++)
            {
                float k = Math.Abs(Curvature[i]);
                float den = k - mu * down;
                float lat = den > 1e-4f ? (float)Math.Sqrt(mu * MX.G / den) : 95f;
                float crest = -(Centre[I(i + 3)].y - 2f * Centre[i].y + Centre[I(i - 3)].y) / (9f * Spacing * Spacing);
                if (crest > 1e-4f) lat = Math.Min(lat, (float)Math.Sqrt(0.8f * MX.G / crest));
                v[i] = Math.Min(lat, 95f);
            }
            float brake = mu * MX.G * 0.8f;
            for (int pass = 0; pass < 2; pass++)
                for (int i = Count - 1; i >= 0; i--)
                {
                    float n = v[I(i + 1)];
                    float used = n * n * Math.Abs(Curvature[i]) / (mu * MX.G);
                    float left = (float)Math.Sqrt(Math.Max(0.06f, 1f - used * used));
                    v[i] = Math.Min(v[i], (float)Math.Sqrt(n * n + 2f * brake * left * Spacing));
                }
            return v;
        }

        public Vector3 At(float s, float lateral)
        {
            Interp(s, out int a, out int b, out float t);
            Vector2 d = (Dir[a] + (Dir[b] - Dir[a]) * t).normalized;
            Vector3 c = Vector3.Lerp(Centre[a], Centre[b], t);
            return c + MX.XZ(MX.Right(d)) * lateral;
        }

        public Vector2 DirAt(float s) { Interp(s, out int a, out int b, out float t); return (Dir[a] + (Dir[b] - Dir[a]) * t).normalized; }
        public float LineOffsetAt(float s) { Interp(s, out int a, out int b, out float t); return Mathf.Lerp(Offset[a], Offset[b], t); }
        public float HalfAt(float s) { Interp(s, out int a, out int b, out float t); return Mathf.Lerp(Half[a], Half[b], t); }
        public float Read(float[] v, float s) { Interp(s, out int a, out int b, out float t); return Mathf.Lerp(v[a], v[b], t); }

        private void Interp(float s, out int a, out int b, out float t)
        {
            float f = MX.Wrap(s, Length) / Spacing; a = Math.Min((int)f, Count - 1); t = f - a; b = a + 1 == Count ? 0 : a + 1;
        }

        /// <summary>Projects a position on the centre line. Pass the previous distance as hint; a negative hint searches everything.</summary>
        public float Project(Vector3 p, float hint, out float lateral)
        {
            int from = 0, n = Count;
            if (hint >= 0f) { from = (int)(MX.Wrap(hint, Length) / Spacing) - 12; n = 28; }
            float best = float.MaxValue; float s = 0f; lateral = 0f; Vector2 q = MX.XZ(p);
            for (int k = 0; k < n; k++)
            {
                int i = I(from + k); Vector2 a = MX.XZ(Centre[i]), ab = MX.XZ(Centre[I(i + 1)]) - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                Vector2 c = a + ab * t; float d = (q - c).sqrMagnitude + Sq(p.y - Centre[i].y) * 0.5f;
                if (d >= best) continue;
                best = d; s = (i + t) * Spacing; lateral = Vector2.Dot(q - c, MX.Right(ab.normalized));
            }
            // Lost (teleport or far off the road): search the whole course once.
            if (hint >= 0f && best > 45f * 45f) return Project(p, -1f, out lateral);
            return MX.Wrap(s, Length);
        }

        private static float Sq(float x) => x * x;
    }
}
