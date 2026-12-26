using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public sealed class TrafficCar
    {
        public int id; public HalfEdge road, next; public int lane, nextLane; public float s, speed, cruise; public bool turning; public bool off;
        public Vector3 pos; public Vector2 dir; public float brakeLight, waited, patience;
        internal Vector2 p0, p1, p2; internal float turnLength;
        /// <summary>-1 left, 0 straight, 1 right: used by turn indicators.</summary>
        public int Signal { get { float c = MX.Cross(road.At(road.End).dir, next.At(next.Start).dir); return Math.Abs(c) < 0.4f ? 0 : c > 0f ? -1 : 1; } }
    }

    /// <summary>Lane following city traffic: car following, traffic lights, junction give-way. Right-hand traffic.</summary>
    public sealed class TrafficSim
    {
        public readonly List<TrafficCar> Cars = new List<TrafficCar>();
        private readonly RoadNetwork _net; private readonly Rng _rng; private readonly List<HalfEdge> _lanes = new List<HalfEdge>();
        private const float CarLength = 4.6f;

        public TrafficSim(RoadNetwork net, uint seed)
        {
            _net = net; _rng = new Rng(seed);
            foreach (var e in net.edges) if (e.LanesPerSide > 0) { _lanes.Add(new HalfEdge(e, true)); _lanes.Add(new HalfEdge(e, false)); }
        }

        public TrafficCar Spawn(Func<Vector3, bool> allowed)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                var h = _lanes[_rng.Int(_lanes.Count)]; float s = _rng.Range(h.Start + 4f, h.End - 8f); int lane = _rng.Int(h.edge.LanesPerSide);
                Vector3 p = LanePoint(h, lane, s); if (!allowed(p)) continue;
                bool free = true; foreach (var o in Cars) if (!o.off && (o.pos - p).sqrMagnitude < 13f * 13f) { free = false; break; }
                if (!free) continue;
                var c = new TrafficCar { id = Cars.Count, road = h, lane = lane, s = s, cruise = _rng.Range(0.82f, 1.08f) }; Cars.Add(c); Place(c); c.speed = 7f; Choose(c);
                return c;
            }
            return null;
        }

        /// <summary>Moves a car that left the player's surroundings to a new allowed place.</summary>
        public bool Recycle(TrafficCar c, Func<Vector3, bool> allowed)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                var h = _lanes[_rng.Int(_lanes.Count)]; float s = _rng.Range(h.Start + 4f, h.End - 8f); int lane = _rng.Int(h.edge.LanesPerSide); Vector3 p = LanePoint(h, lane, s);
                if (!allowed(p)) continue; bool free = true; foreach (var o in Cars) if (o != c && !o.off && (o.pos - p).sqrMagnitude < 14f * 14f) { free = false; break; }
                if (!free) continue;
                c.road = h; c.lane = lane; c.s = s; c.turning = false; c.off = false; c.speed = 7f; c.waited = c.patience = 0f; Place(c); Choose(c); return true;
            }
            return false;
        }

        public static Vector3 LanePoint(HalfEdge h, int lane, float s) { var r = h.At(s); return MX.XZ(r.pos + MX.Right(r.dir) * h.edge.LaneOffset(lane), r.y); }

        private void Choose(TrafficCar c)
        {
            var arms = c.road.To.arms; int n = 0; HalfEdge pick = c.road.Twin; Vector2 d = c.road.At(c.road.End).dir;
            foreach (var a in arms)
            {
                if (a.edge == c.road.edge || a.edge.LanesPerSide == 0) continue;
                // Outer lane turns right or goes straight, inner lane turns left or goes straight.
                float cr = MX.Cross(d, a.At(a.Start).dir); if (c.road.edge.LanesPerSide == 2 && arms.Count > 2 && (c.lane == 0 && cr < -0.5f || c.lane == 1 && cr > 0.5f)) continue;
                n++; if (_rng.Int(n) == 0) pick = a;
            }
            if (n == 0) foreach (var a in arms) if (a.edge != c.road.edge && a.edge.LanesPerSide > 0) { pick = a; break; }
            c.next = pick; c.nextLane = Math.Min(c.lane, pick.edge.LanesPerSide - 1);
            if (c.road.edge.LanesPerSide == 1 && pick.edge.LanesPerSide == 2) c.nextLane = MX.Cross(d, pick.At(pick.Start).dir) < -0.4f ? 1 : 0;
            c.p0 = MX.XZ(LanePoint(c.road, c.lane, c.road.End)); c.p2 = MX.XZ(LanePoint(pick, c.nextLane, pick.Start));
            Vector2 d2 = pick.At(pick.Start).dir; float k = MX.Cross(d, d2); c.p1 = (c.p0 + c.p2) * 0.5f;
            if (Math.Abs(k) > 0.15f) { float t = MX.Cross(c.p2 - c.p0, d2) / k; if (t > 0f && t < 60f) c.p1 = c.p0 + d * t; }
            c.turnLength = 0f; Vector2 last = c.p0; for (int i = 1; i <= 8; i++) { Vector2 q = Turn(c, i / 8f); c.turnLength += (q - last).magnitude; last = q; }
        }

        private static Vector2 Turn(TrafficCar c, float t) { float u = 1f - t; return c.p0 * (u * u) + c.p1 * (2f * u * t) + c.p2 * (t * t); }

        /// <summary>Point on the planned path, a distance ahead of the car.</summary>
        private static Vector3 Ahead(TrafficCar c, float d)
        {
            if (!c.turning)
            {
                float left = c.road.End - c.s; if (d <= left) return LanePoint(c.road, c.lane, c.s + d);
                d -= left;
                if (d <= c.turnLength) return MX.XZ(Turn(c, d / c.turnLength)); return LanePoint(c.next, c.nextLane, c.next.Start + d - c.turnLength);
            }
            float rest = c.turnLength - c.s; return d <= rest ? MX.XZ(Turn(c, (c.s + d) / c.turnLength)) : LanePoint(c.next, c.nextLane, c.next.Start + d - rest);
        }

        private static void Place(TrafficCar c)
        {
            if (c.turning) { float t = c.s / c.turnLength; c.pos = MX.XZ(Turn(c, t)); c.dir = (Turn(c, Math.Min(1f, t + 0.02f)) - Turn(c, Math.Max(0f, t - 0.02f))).normalized; }
            else { c.pos = LanePoint(c.road, c.lane, c.s); c.dir = c.road.At(c.s).dir; }
        }

        /// <param name="obstacles">Other vehicles that traffic must not run into (player, racers, police).</param>
        public void Tick(float dt, float time, IReadOnlyList<Vector3> obstacles)
        {
            for (int i = 0; i < Cars.Count; i++)
            {
                var c = Cars[i]; if (c.off) continue;
                float limit = (c.turning ? Mathf.Clamp(c.turnLength * 0.42f, 5f, 9f) : c.road.edge.SpeedLimit) * c.cruise;
                float gap = float.MaxValue; float reach = 7f + c.speed * 1.7f;
                if (!c.turning)
                {
                    float toEnd = c.road.End - c.s; float slow = Mathf.Clamp(c.turnLength * 0.42f, 5f, 9f);
                    if (c.Signal != 0) limit = Math.Min(limit, (float)Math.Sqrt(slow * slow + 2f * 2.2f * Math.Max(0f, toEnd)));
                    float line = toEnd - (c.road.To.signal ? 6.5f : 1.5f);
                    if (line > -2.5f && line < reach + 8f && MustStop(c, time, line)) gap = Math.Min(gap, line + CarLength * 0.5f);
                }
                if (c.patience <= 0f)
                    for (float d = 3f; d < reach; d += 1.8f)
                    {
                        Vector3 p = Ahead(c, d); bool hit = false;
                        for (int k = 0; k < Cars.Count && !hit; k++) { var o = Cars[k]; if (k != i && !o.off && Near(o.pos, p, 1.75f)) hit = true; }
                        for (int k = 0; k < obstacles.Count && !hit; k++) if (Near(obstacles[k], p, 1.95f)) hit = true;
                        if (hit) { gap = Math.Min(gap, d - 0.6f); break; }
                    }
                // Intelligent-driver style acceleration
                float want = 2.2f + c.speed * 1.1f; float acc = 2.6f * (1f - (float)Math.Pow(c.speed / Math.Max(1f, limit), 4));
                if (gap < float.MaxValue) { float free = Math.Max(0.1f, gap - CarLength * 0.5f); float brakeTo = c.speed * c.speed / (2f * free); acc = Math.Min(acc, free < want ? -Math.Min(8.5f, brakeTo + (want - free) * 1.2f) : acc - (brakeTo > 1.8f ? brakeTo : 0f)); }
                c.speed = Mathf.Clamp(c.speed + Mathf.Clamp(acc, -9f, 2.6f) * dt, 0f, 25f); c.brakeLight = MX.Damp(c.brakeLight, acc < -0.8f || c.speed < 0.2f ? 1f : 0f, 12f, dt);
                // Break rare mutual blocks after a long wait
                c.patience -= dt; c.waited = c.speed < 0.3f ? c.waited + dt : 0f; if (c.waited > (c.turning ? 6f : 38f)) { c.waited = 0f; c.patience = 2.5f; }
                c.s += c.speed * dt;
                if (!c.turning && c.s >= c.road.End) { c.s -= c.road.End; c.turning = true; }
                else if (c.turning && c.s >= c.turnLength) { c.s = c.next.Start + c.s - c.turnLength; c.road = c.next; c.lane = c.nextLane; c.turning = false; Choose(c); }
                Place(c);
            }
        }

        private static bool Near(Vector3 a, Vector3 p, float r) { float x = a.x - p.x, z = a.z - p.z; return x * x + z * z < r * r && Math.Abs(a.y - p.y) < 2.5f; }

        private bool MustStop(TrafficCar c, float time, float line)
        {
            var node = c.road.To;
            if (node.signal)
            {
                var light = Signals.State(node.id, Signals.PhaseOf(node, c.road.Twin), time);
                if (light == LightColor.Red) return line > -1f;
                if (light == LightColor.Amber && line > c.speed * c.speed / 9f) return true;
            }
            if (line > 9f || c.patience > 0f) return false;
            // Give way to cars already crossing on a conflicting path
            for (int k = 0; k < Cars.Count; k++)
            {
                var o = Cars[k]; if (o == c || o.off || !o.turning || o.road.To != node || o.road.Same(c.road)) continue;
                for (int i = 1; i < 8; i++) for (int j = (int)(o.s / o.turnLength * 8f); j <= 8; j++) if ((Turn(c, i / 8f) - Turn(o, j / 8f)).sqrMagnitude < 2.7f * 2.7f) return true;
            }
            return false;
        }
    }
}
