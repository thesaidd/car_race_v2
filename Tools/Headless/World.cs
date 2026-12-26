using System;
using System.Collections.Generic;
using UnityEngine;
using GeceHatti.Core;

/// <summary>Triangle grid raycaster over the generated city colliders, so tests drive on the geometry players get.</summary>
public sealed class TriWorld
{
    const float Cell = 6f; readonly Dictionary<long, List<int>> _grid = new(); readonly List<Vector3> _p = new(); readonly List<float> _grip = new();
    static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
    public TriWorld(CityGeometry g)
    {
        foreach (var m in g.Meshes) if (m.collide) for (int i = 0; i < m.data.t.Count; i += 3)
                {
                    Vector3 a = m.data.v[m.data.t[i]], b = m.data.v[m.data.t[i + 1]], c = m.data.v[m.data.t[i + 2]]; int id = _grip.Count; _p.Add(a); _p.Add(b); _p.Add(c); _grip.Add(m.material.StartsWith("Road") ? 1f : 0.94f);
                    int x0 = F(Math.Min(a.x, Math.Min(b.x, c.x))), x1 = F(Math.Max(a.x, Math.Max(b.x, c.x))), z0 = F(Math.Min(a.z, Math.Min(b.z, c.z))), z1 = F(Math.Max(a.z, Math.Max(b.z, c.z)));
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { if (!_grid.TryGetValue(Key(x, z), out var l)) _grid[Key(x, z)] = l = new List<int>(); l.Add(id); }
                }
    }
    static int F(float v) => (int)Math.Floor(v / Cell);
    /// <summary>Short, mostly vertical rays: looks in the cells of both ray ends. Back faces are ignored like PhysX does.</summary>
    public bool Ray(Vector3 o, Vector3 d, float len, out GroundHit hit)
    {
        hit = default; float best = len; bool ok = false; Vector3 e = o + d * len; long k1 = Key(F(o.x), F(o.z)), k2 = Key(F(e.x), F(e.z));
        for (int pass = 0; pass < (k1 == k2 ? 1 : 2); pass++)
        {
            if (!_grid.TryGetValue(pass == 0 ? k1 : k2, out var l)) continue;
            foreach (int id in l)
            {
                Vector3 a = _p[id * 3], ab = _p[id * 3 + 1] - a, ac = _p[id * 3 + 2] - a; Vector3 n = Vector3.Cross(ab, ac); float den = Vector3.Dot(d, n); if (den >= -1e-9f) continue;
                float t = Vector3.Dot(a - o, n) / den; if (t < 0f || t > best) continue; Vector3 q = o + d * t - a; float n2 = n.sqrMagnitude;
                float u = Vector3.Dot(Vector3.Cross(q, ac), n) / n2, v = Vector3.Dot(Vector3.Cross(ab, q), n) / n2; if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                best = t; ok = true; hit = new GroundHit { distance = t, point = o + d * t, normal = n.normalized, grip = _grip[id] };
            }
        }
        return ok;
    }
}

/// <summary>Rigid body integrated like PhysX: semi-implicit Euler at the fixed step.</summary>
public sealed class Body : IVehicleBody
{
    public Vector3 P, V, W; public Quaternion Q = Quaternion.identity; public Vector3 I; public float M; public TriWorld World; Vector3 _f, _t;
    public Vector3 Position => P; public Quaternion Rotation => Q; public Vector3 Velocity => V; public Vector3 AngularVelocity => W;
    public void AddForceAt(Vector3 f, Vector3 p) { _f += f; _t += Vector3.Cross(p - P, f); }
    public void AddTorque(Vector3 t) => _t += t;
    public bool Raycast(Vector3 o, Vector3 d, float l, out GroundHit h)
    {
        if (World != null) return World.Ray(o, d, l, out h);
        h = default; if (d.y >= 0) return false; float t = -o.y / d.y; if (t < 0 || t > l) return false; h = new GroundHit { distance = t, point = o + d * t, normal = Vector3.up, grip = 1f }; return true;
    }
    public void Integrate(float dt)
    {
        V += (_f / M + Vector3.down * MX.G) * dt; Vector3 l = MX.Conj(Q) * _t; W += Q * new Vector3(l.x / I.x, l.y / I.y, l.z / I.z) * dt; W *= 1f - 0.05f * dt; _f = _t = Vector3.zero;
        P += V * dt; float a = W.magnitude; if (a > 1e-6f) Q = MX.Normalized(MX.AxisAngle(W / a, a * dt) * Q);
    }
}

public sealed class Car
{
    public readonly VehicleSim Sim; public readonly Body B; public const float Dt = 0.01f;
    public Car(CarSpec s, HandlingMode m, TriWorld w = null) { Sim = new VehicleSim(s, m); B = new Body { M = s.mass, I = Sim.InertiaTensor(), World = w, P = new Vector3(0, s.comHeight, 0) }; }
    public void Place(Vector3 road, Vector2 dir) { B.P = road + Vector3.up * (Sim.Spec.comHeight + 0.02f); B.Q = MX.Yaw(MX.XZ(dir)); B.V = B.W = Vector3.zero; Sim.Reset(); }
    public void Step(DriveInput i) { Sim.Step(Dt, B, i); B.Integrate(Dt); }
}
