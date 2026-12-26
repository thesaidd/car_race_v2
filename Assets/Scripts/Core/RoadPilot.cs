using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    /// <summary>Drives a car along the road graph to a goal, or straight at a moving target. Used by police cars.</summary>
    public sealed class RoadPilot
    {
        public readonly List<Vector3> Path = new List<Vector3>(256);
        /// <summary>Speed the pilot currently aims for, m/s.</summary>
        public float Limit { get; private set; }
        private int _at; private float _replan, _stuck, _reverse; private readonly RoadNetwork _net; private readonly int _seat;

        public RoadPilot(RoadNetwork net, int seat) { _net = net; _seat = seat; _replan = seat % 5 * 0.15f; }
        public void Forget() { Path.Clear(); _at = 0; _replan = 0f; _stuck = _reverse = 0f; }

        /// <summary>Direct pursuit while the target is in view.</summary>
        public DriveInput Pursue(float dt, VehicleSim sim, in CarPose me, in CarPose target, float pace)
        {
            Vector3 to = target.pos - me.pos; float d = to.magnitude, theirs = target.vel.magnitude;
            // Units aim at different sides of the target, which boxes it in instead of queueing behind it.
            Vector3 side = target.rot * Vector3.right * ((_seat % 3 - 1) * Mathf.Clamp(d * 0.12f, 0f, 2.6f)); Vector3 aim = target.pos + target.vel * Mathf.Clamp(d / 45f, 0f, 0.8f) + side;
            float speed = Math.Min(theirs + Mathf.Clamp((d - 4f) * 0.4f, -2f, 14f), sim.Spec.gripFront * 62f * pace);
            speed = Math.Min(speed, TurnLimit(me, aim));
            if (theirs < 3f && d < 9f) speed = 0f; Path.Clear(); _replan = 0f; return Drive(dt, sim, me, aim, speed);
        }

        /// <param name="every">Seconds between route updates.</param>
        public DriveInput Goto(float dt, VehicleSim sim, in CarPose me, Vector3 goal, float cruise, float pace, float grip, float every)
        {
            _replan -= dt; if (_replan <= 0f || Path.Count == 0) { _replan = every; Plan(me, goal); }
            if (Path.Count < 2) return Drive(dt, sim, me, goal, Math.Min(cruise, 10f));
            while (_at < Path.Count - 2 && Flat(Path[_at + 1] - me.pos) < Flat(Path[_at] - me.pos) + 0.01f) _at++;
            float v = Math.Max(0f, sim.ForwardSpeed), look = 5f + v * 0.38f, run = Math.Max(0f, Len(Path[_at] - me.pos) - 3f); int k = _at; while (k < Path.Count - 1 && run < look) { run += Len(Path[k + 1] - Path[k]); k++; }
            float limit = cruise, dist = 0f;
            for (int i = _at; i < Path.Count - 4 && dist < 120f; i++)
            {
                Vector3 a = Path[i + 2] - Path[i], b = Path[i + 4] - Path[i + 2]; dist += Len(Path[i + 1] - Path[i]); float la = Len(a), lb = Len(b); if (la < 0.5f || lb < 0.5f) continue;
                float bend = (float)Math.Acos(Mathf.Clamp((a.x * b.x + a.z * b.z) / (la * lb), -1f, 1f)); if (bend < 0.1f) continue;
                float radius = Math.Max(8f, (la + lb) * 0.62f / bend), corner = (float)Math.Sqrt(radius * MX.G * 1.1f * grip) * pace; limit = Math.Min(limit, (float)Math.Sqrt(corner * corner + 2f * 6f * Math.Max(0f, dist - 8f)));
            }
            Vector3 end = Path[Path.Count - 1] - me.pos; limit = Math.Min(limit, 6f + Len(end) * 0.6f);
            return Drive(dt, sim, me, Path[k], Math.Min(limit, TurnLimit(me, Path[k])));
        }

        /// <summary>Slows down while the aim point is off to the side or behind, so that turning round fits the street.</summary>
        private static float TurnLimit(in CarPose me, Vector3 aim)
        {
            Vector3 f = me.Forward, to = aim - me.pos; float l = Len(f) * Len(to); if (l < 0.1f) return 8f; float turn = (float)Math.Acos(Mathf.Clamp((f.x * to.x + f.z * to.z) / l, -1f, 1f));
            return turn < 0.3f ? float.MaxValue : Mathf.Lerp(26f, 5.5f, (turn - 0.3f) / 0.9f);
        }

        private static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;
        private static float Len(Vector3 v) => (float)Math.Sqrt(Flat(v));

        private void Plan(in CarPose me, Vector3 goal)
        {
            Path.Clear(); _at = 0; Vector2 p = MX.XZ(me.pos), g = MX.XZ(goal), f = MX.XZ(me.Forward); var here = _net.Nearest(p, f, out float s, out _); var there = _net.Nearest(g, g - p, out float gs, out _);
            if (here.edge == there.edge)
            {
                bool ahead = Vector2.Dot(g - p, here.At(s).dir) > 0f; var use = ahead ? here : here.Twin; float from = ahead ? s : here.edge.length - s, to = there.forward == use.forward ? gs : there.edge.length - gs; Sample(use, from, to); Path.Add(goal); return;
            }
            // Leave the current road at whichever end gives the shorter way round.
            List<RoadNode> best = null; HalfEdge first = here; float cost = float.MaxValue;
            for (int turn = 0; turn < 2; turn++)
            {
                var h = turn == 0 ? here : here.Twin; float left = h.edge.length - (turn == 0 ? s : here.edge.length - s) + turn * (45f + me.vel.magnitude * 9f);
                foreach (var end in new[] { there.edge.a, there.edge.b })
                {
                    var r = _net.Route(h.To, end); if (r == null) continue; float c = left + (end.pos - g).magnitude; for (int i = 1; i < r.Count; i++) c += (r[i].pos - r[i - 1].pos).magnitude; if (r.Count > 1 && r[1] == h.From) c += 60f; if (c < cost) { cost = c; best = r; first = h; }
                }
            }
            if (best == null) { Path.Add(goal); return; }
            float at = first.forward == here.forward ? s : here.edge.length - s;
            // Standing beside a junction: go back through its middle, not across the corner.
            var near = first.From; if (at < first.Start + 12f && (p - near.pos).magnitude < near.radius + 16f && (p - first.At(Math.Max(at, first.Start)).pos).magnitude > first.edge.half) Path.Add(MX.XZ(near.pos));
            Sample(first, Math.Max(at, Path.Count > 0 ? first.Start : 0f), first.End); var node = first.To;
            for (int i = 1; i < best.Count; i++) { foreach (var arm in node.arms) if (arm.To == best[i]) { Bend(arm); Sample(arm, arm.Start, arm.End); break; } node = best[i]; }
            // Last stretch along the goal's own road
            var last = there.From == node ? there : there.Twin; float stop = last.forward == there.forward ? gs : there.edge.length - gs; Bend(last); Sample(last, last.Start, stop); Path.Add(goal);
        }

        /// <summary>Rounds the path through a junction towards the start of the next road.</summary>
        private void Bend(HalfEdge next)
        {
            if (Path.Count < 2) return; Vector2 a = MX.XZ(Path[Path.Count - 1]), d = (a - MX.XZ(Path[Path.Count - 2])).normalized; var r = next.At(next.Start); Vector2 b = r.pos + MX.Right(r.dir) * Offset(next), e = r.dir; float len = (b - a).magnitude; int n = (int)(len / 3f); float reach = len * 0.55f;
            for (int i = 1; i < n; i++) { float t = i / (float)n, u = 1f - t; Path.Add(MX.XZ(a * (u * u * u) + (a + d * reach * 0.6f) * (3f * u * u * t) + (b - e * reach * 0.6f) * (3f * u * t * t) + b * (t * t * t), r.y)); }
        }

        private static float Offset(HalfEdge h) => h.edge.LanesPerSide > 0 ? h.edge.LaneOffset(0) * 0.8f : 0f;
        private void Sample(HalfEdge h, float from, float to) { float off = Offset(h); for (float d = from; d < to; d += 3f) { var r = h.At(d); Path.Add(MX.XZ(r.pos + MX.Right(r.dir) * off, r.y)); } }

        private DriveInput Drive(float dt, VehicleSim sim, in CarPose me, Vector3 target, float speed)
        {
            Limit = speed; var i = Pilot.Drive(sim, me, target, speed);
            if (_reverse > 0f) { _reverse -= dt; return new DriveInput { brake = 0.9f, steer = -i.steer }; }
            _stuck = Math.Abs(sim.ForwardSpeed) < 1.2f && speed > 4f ? _stuck + dt : 0f; if (_stuck > 1.3f) { _stuck = 0f; _reverse = 1.4f; }
            return i;
        }
    }
}
