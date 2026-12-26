using System;
using UnityEngine;
using GeceHatti.Core;
public static partial class Program
{
    static void Driving()
    {
        foreach (var spec in CarCatalog.Playable)
            foreach (HandlingMode mode in Enum.GetValues(typeof(HandlingMode)))
            {
                var c = new Car(spec, mode); for (int i = 0; i < 100; i++) c.Step(default);
                float settle = Math.Abs(c.B.P.y - spec.comHeight), still = c.B.V.magnitude; float t = 0, t100 = 0, t200 = 0, top = 0, drift = -1;
                for (; t < 60f; t += Car.Dt) { c.Step(new DriveInput { throttle = 1 }); float k = c.Sim.SpeedKmh; if (t100 == 0 && k >= 100) t100 = t; if (t200 == 0 && k >= 200) t200 = t; top = Math.Max(top, k); if (drift < 0 && t >= 10f) drift = Math.Abs(c.B.P.x); }
                c = new Car(spec, mode); while (c.Sim.SpeedKmh < 100) c.Step(new DriveInput { throttle = 1 }); float z = c.B.P.z; float bt = 0; while (c.Sim.ForwardSpeed > 0.3f && bt < 10) { c.Step(new DriveInput { brake = 1 }); bt += Car.Dt; }
                float stop = c.B.P.z - z;
                // Steady corner with a held key: measure lateral g and body roll, must not roll over or spin in assisted modes.
                c = new Car(spec, mode); while (c.Sim.SpeedKmh < 80) c.Step(new DriveInput { throttle = 1 });
                float maxG = 0, roll = 0, drf = 0; for (int i = 0; i < 400; i++) { c.Step(new DriveInput { throttle = 0.45f, steer = 1, digitalSteer = true }); if (i > 100) maxG = Math.Max(maxG, Math.Abs(Vector3.Dot(c.B.W, Vector3.up)) * c.B.V.magnitude / 9.81f); roll = Math.Max(roll, 1f - (c.B.Q * Vector3.up).y); drf = Math.Max(drf, Math.Abs(c.Sim.DriftAngle)); }
                // Reverse
                var rv = new Car(spec, mode); for (int i = 0; i < 300; i++) rv.Step(new DriveInput { brake = 1 }); float rev = rv.Sim.ForwardSpeed;
                // Handbrake turn
                var hb = new Car(spec, mode); while (hb.Sim.SpeedKmh < 70) hb.Step(new DriveInput { throttle = 1 }); float ang = 0; for (int i = 0; i < 260; i++) { hb.Step(new DriveInput { throttle = i > 60 ? 0.9f : 0, steer = 1, handbrake = i < 60, digitalSteer = true }); ang = Math.Max(ang, Math.Abs(hb.Sim.DriftAngle)); }
                // Nitro gain
                var ni = new Car(spec, mode); while (ni.Sim.SpeedKmh < 120) ni.Step(new DriveInput { throttle = 1 }); float v0 = ni.Sim.SpeedKmh; for (int i = 0; i < 200; i++) ni.Step(new DriveInput { throttle = 1, nitro = true }); float gain = ni.Sim.SpeedKmh - v0;
                Console.WriteLine($"{spec.displayName,-12} {mode,-10} hp {spec.PeakPowerHp:0} 0-100 {t100:0.0}s 0-200 {t200:0.0}s top {top:0} km/h | 100-0 {stop:0} m | corner {maxG:0.00} g roll {Math.Acos(1 - roll) * 57.3:0.0}° slip {drf * 57.3f:0}° | reverse {rev * 3.6f:0} | handbrake {ang * 57.3f:0}° | nitro +{gain:0}");
                Check(settle < 0.03f && still < 0.02f, "rests at design height without creeping"); Check(drift < 1.5f, $"tracks straight ({drift:0.00} m)");
                Check(t100 > 2.4f && t100 < 6.5f && top > 240 && top < 370, "acceleration and top speed plausible"); Check(stop > 28 && stop < 52, "braking distance plausible");
                Check(roll < 0.05f, "does not roll over"); Check(rev < -4f, "reverses"); Check(maxG > 0.85f && maxG < 1.6f, "cornering grip plausible"); Check(gain > 20, "nitro works"); if (mode != HandlingMode.Simulation) Check(ang > 0.3f && ang < 1.35f, $"handbrake gives a drift, not a spin ({ang * 57.3f:0}°)"); if (mode != HandlingMode.Simulation) Check(drf < 0.6f, "assisted mode keeps a held key from spinning the car");
            }
    }
}
