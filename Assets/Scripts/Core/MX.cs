using System;
using UnityEngine;

namespace GeceHatti.Core
{
    /// <summary>
    /// Pure managed math. The Core assembly avoids Unity calls implemented in native code
    /// (Quaternion.AngleAxis, Slerp, LookRotation, PerlinNoise...) so that it can run in plain .NET tests.
    /// </summary>
    public static class MX
    {
        public const float G = 9.81f;
        public const float Kmh = 3.6f;

        /// <summary>Frame-rate independent exponential approach. Higher rate = faster.</summary>
        public static float Damp(float from, float to, float rate, float dt) => from + (to - from) * (1f - (float)Math.Exp(-rate * dt));
        public static Vector3 Damp(Vector3 from, Vector3 to, float rate, float dt) => from + (to - from) * (1f - (float)Math.Exp(-rate * dt));

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static float MoveTo(float from, float to, float maxDelta)
            => Math.Abs(to - from) <= maxDelta ? to : from + Math.Sign(to - from) * maxDelta;

        public static float Wrap(float x, float length)
        {
            x %= length;
            return x < 0f ? x + length : x;
        }

        /// <summary>Signed shortest difference a - b on a loop.</summary>
        public static float LoopDelta(float a, float b, float length)
        {
            float d = Wrap(a - b, length);
            return d > length * 0.5f ? d - length : d;
        }

        public static Quaternion AxisAngle(Vector3 axis, float radians)
        {
            float h = radians * 0.5f, s = (float)Math.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, (float)Math.Cos(h));
        }

        /// <summary>Yaw only rotation facing a horizontal direction.</summary>
        public static Quaternion Yaw(Vector3 forward) => AxisAngle(Vector3.up, (float)Math.Atan2(forward.x, forward.z));

        public static Quaternion Conj(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

        public static Quaternion Normalized(Quaternion q)
        {
            float m = 1f / (float)Math.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x * m, q.y * m, q.z * m, q.w * m);
        }

        /// <summary>Rotates the up axis onto <paramref name="up"/> while keeping the heading of <paramref name="forward"/>.</summary>
        public static Quaternion Look(Vector3 forward, Vector3 up)
        {
            Vector3 z = forward.normalized;
            Vector3 x = Vector3.Cross(up, z).normalized;
            Vector3 y = Vector3.Cross(z, x);
            float tr = x.x + y.y + z.z;
            Quaternion q;
            if (tr > 0f)
            {
                float s = (float)Math.Sqrt(tr + 1f) * 2f;
                q = new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, 0.25f * s);
            }
            else if (x.x > y.y && x.x > z.z)
            {
                float s = (float)Math.Sqrt(1f + x.x - y.y - z.z) * 2f;
                q = new Quaternion(0.25f * s, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s);
            }
            else if (y.y > z.z)
            {
                float s = (float)Math.Sqrt(1f + y.y - x.x - z.z) * 2f;
                q = new Quaternion((y.x + x.y) / s, 0.25f * s, (z.y + y.z) / s, (z.x - x.z) / s);
            }
            else
            {
                float s = (float)Math.Sqrt(1f + z.z - x.x - y.y) * 2f;
                q = new Quaternion((z.x + x.z) / s, (z.y + y.z) / s, 0.25f * s, (x.y - y.x) / s);
            }
            return Normalized(q);
        }

        public static Vector3 XZ(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
        public static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
        /// <summary>Right hand side of a direction seen from above (x east, y north).</summary>
        public static Vector2 Right(Vector2 d) => new Vector2(d.y, -d.x);
        public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }

    /// <summary>Small deterministic generator: the same city is produced on every machine.</summary>
    public sealed class Rng
    {
        private uint _s;
        public Rng(uint seed) { _s = seed == 0 ? 0x9E3779B9u : seed; }

        public uint Next()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return _s;
        }

        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Int(int maxExclusive) => (int)(Next() % (uint)maxExclusive);
        public bool Chance(float p) => Value < p;
    }
}
