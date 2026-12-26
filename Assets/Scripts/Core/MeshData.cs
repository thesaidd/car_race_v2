using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    /// <summary>Engine independent mesh buffer. Triangle order is fixed from the wanted normal, so callers cannot get winding wrong.</summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        public int Add(Vector3 p, Vector3 normal, Vector2 tex) { v.Add(p); n.Add(normal); uv.Add(tex); return v.Count - 1; }

        public void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) { int s = b; b = c; c = s; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = Add(a, normal, ua); Add(b, normal, ub); Add(c, normal, uc); Add(d, normal, ud);
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        /// <summary>Quad a,b,c,d with the normal from its own plane, flipped towards a hint, and uv rect.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Rect r)
            => Quad(a, b, c, d, normal, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax));

        /// <summary>Box from centre of its bottom face. Sides use metres / uvSize as texture coordinates.</summary>
        public void Box(Vector3 bottom, Vector2 axisX, float w, float h, float d, float uvSize, bool underside = false)
        {
            Vector3 x = MX.XZ(axisX), z = MX.XZ(-MX.Right(axisX)), u = Vector3.up * h;
            Vector3 a = bottom - x * (w / 2) - z * (d / 2), b = a + x * w, c = b + z * d, e = a + z * d;
            float k = 1f / uvSize;
            Quad(a, b, b + u, a + u, -z, new Rect(0, 0, w * k, h * k));
            Quad(b, c, c + u, b + u, x, new Rect(0, 0, d * k, h * k));
            Quad(c, e, e + u, c + u, z, new Rect(0, 0, w * k, h * k));
            Quad(e, a, a + u, e + u, -x, new Rect(0, 0, d * k, h * k));
            Quad(a + u, b + u, c + u, e + u, Vector3.up, new Rect(0, 0, w * k, d * k));
            if (underside) Quad(a, b, c, e, Vector3.down, new Rect(0, 0, w * k, d * k));
        }
    }

    public static class Triangulator
    {
        /// <summary>Ear clipping for a simple counter-clockwise polygon.</summary>
        public static List<int> EarClip(IReadOnlyList<Vector2> p)
        {
            var idx = new List<int>(p.Count); var tris = new List<int>();
            for (int i = 0; i < p.Count; i++) if ((p[i] - p[(i + 1) % p.Count]).sqrMagnitude > 1e-4f) idx.Add(i);
            int guard = idx.Count * idx.Count;
            int k = 0;
            while (idx.Count > 3 && guard-- > 0)
            {
                int n = idx.Count; k %= n;
                int ia = idx[(k + n - 1) % n], ib = idx[k], ic = idx[(k + 1) % n];
                Vector2 a = p[ia], b = p[ib], c = p[ic];
                float cross = MX.Cross(b - a, c - b);
                bool ear = cross > 1e-6f;
                if (ear)
                    foreach (int q in idx)
                        if (q != ia && q != ib && q != ic && Inside(p[q], a, b, c)) { ear = false; break; }
                if (ear) { tris.Add(ia); tris.Add(ib); tris.Add(ic); idx.RemoveAt(k); }
                else if (System.Math.Abs(cross) <= 1e-6f) idx.RemoveAt(k);
                else k++;
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
            return tris;
        }

        private static bool Inside(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
            => MX.Cross(b - a, q - a) >= 0f && MX.Cross(c - b, q - b) >= 0f && MX.Cross(a - c, q - c) >= 0f;
    }
}
