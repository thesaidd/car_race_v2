using System;
using UnityEngine;
using GeceHatti.Core;
public static partial class Program
{
    /// <summary>The headless world has no wall contacts, so the quay line acts as the railing: the car bounces back at low speed.</summary>
    static bool Open(Vector3 p) { var q = MX.XZ(p); if (Plan.OnRoad(q)) return true; foreach (var b in Plan.Blocks) if (b.Contains(q)) return true; return false; }
    static void StepWithRailing(Car c, DriveInput i)
    {
        Vector3 before = c.B.P; bool inside = Open(before); c.Step(i); if (inside && !Open(c.B.P)) { c.B.P = new Vector3(before.x, c.B.P.y, before.z); c.B.V = new Vector3(-0.2f * c.B.V.x, c.B.V.y, -0.2f * c.B.V.z); }
    }

    /// <summary>Police cars must find their way over the real streets and be able to follow a fleeing car without cheating.</summary>
    static void Police()
    {
        int TRACE = int.TryParse(Environment.GetEnvironmentVariable("GH_TRACE"), out int tr) ? tr : -1;
        var rnd = new Rng(9); int ok = 0; float worst = 0; var c = new Car(CarCatalog.Police, HandlingMode.Balanced, World); var net = Plan.Roads; var pilot = new RoadPilot(net, 1); var e0 = net.Find("B1", "V"); c.Place(TrafficSim.LanePoint(new HalfEdge(e0, true), 0, 30f), e0.Sample(30f).dir); float below = 0;
        for (int g = 0; g < 14; g++)
        {
            var e = net.edges[rnd.Int(net.edges.Count)]; if (e.LanesPerSide == 0) { g--; continue; } var h = new HalfEdge(e, rnd.Chance(.5f)); Vector3 goal = TrafficSim.LanePoint(h, 0, rnd.Range(h.Start + 5, h.End - 5)); pilot.Forget(); float t = 0; for (; t < 75f; t += Car.Dt) { StepWithRailing(c, pilot.Goto(Car.Dt, c.Sim, new CarPose(c.B.P, c.B.V, c.B.Q), goal, 45f, .9f, 1f, 1.5f)); if ((c.B.P - goal).magnitude < 9f) break; if (c.B.P.y < -9f) { Console.WriteLine($"  fell at {c.B.P} going to {e.a.name}-{e.b.name}"); c.Place(TrafficSim.LanePoint(new HalfEdge(e0, true), 0, 30f), e0.Sample(30f).dir); break; } below = Math.Min(below, c.B.P.y); if (g == TRACE && (int)(t * 100) % 50 == 0) Console.WriteLine($"   t{t:0.0} {c.B.P} v{c.Sim.ForwardSpeed:0.0} drift{c.Sim.DriftAngle:0.00} lim{pilot.Limit:0.0} steer{c.Sim.SteerInput:0.00}"); }
            if (t < 75f && (c.B.P - goal).magnitude < 9f) ok++; else Console.WriteLine($"  did not reach {goal} on {e.a.name}-{e.b.name}, stands at {c.B.P}"); worst = Math.Max(worst, t);
        }
        Console.WriteLine($"police: {ok}/14 goals reached, slowest {worst:0}s"); Check(ok == 14, "police cars reach every goal on the road graph");
        // Pursuit of a car driving the course at a moderate pace: starts 120 m behind.
        var run = new Car(CarCatalog.Poyraz, HandlingMode.Balanced, World); var ai = new AiDriver(Plan.Track, run.Sim.Spec, run.Sim.Assists.grip, 0.62f); run.Place(Plan.Track.At(130, 0), Plan.Track.DirAt(130)); c.Place(Plan.Track.At(10, 0), Plan.Track.DirAt(10)); pilot.Forget(); int falls = 0; float near = 0, best = 999; var none = new System.Collections.Generic.List<CarPose>(); float T = 60;
        for (float t = 0; t < T; t += Car.Dt)
        {
            var me = new CarPose(c.B.P, c.B.V, c.B.Q); var him = new CarPose(run.B.P, run.B.V, run.B.Q); run.Step(ai.Update(Car.Dt, run.Sim, him, none)); float d = (me.pos - him.pos).magnitude; StepWithRailing(c, d < 45f ? pilot.Pursue(Car.Dt, c.Sim, me, him, .95f) : pilot.Goto(Car.Dt, c.Sim, me, him.pos, 52f, .95f, 1f, .8f)); best = Math.Min(best, d); if (c.B.P.y < -9f) { Console.WriteLine($"  pursuit car fell at t={t:0} {c.B.P}, target {run.B.P} v {run.Sim.SpeedKmh:0}"); c.Place(Plan.Track.At(ai.S - 100, 0), Plan.Track.DirAt(ai.S - 100)); falls++; } if (d < 40f) near += Car.Dt;
        }
        Console.WriteLine($"pursuit: closest {best:0}m, within 40 m for {near:0}s of {T:0}s, left the road {falls} times"); Check(best < 25f && near > 15f && falls == 0, "a unit can catch up with a slower driver");
    }
}
