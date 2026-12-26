using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public struct CarPose
    {
        public Vector3 pos, vel; public Quaternion rot;
        public Vector3 Forward => rot * Vector3.forward;
        public CarPose(Vector3 p, Vector3 v, Quaternion r) { pos = p; vel = v; rot = r; }
    }

    /// <summary>Low level driving: steer to a point and hold a speed. Shared by racers and police.</summary>
    public static class Pilot
    {
        public static DriveInput Drive(VehicleSim sim, in CarPose me, Vector3 target, float speed, float caution = 1f)
        {
            Vector3 local = MX.Conj(me.rot) * (target - me.pos);
            float dist = Math.Max(2f, (float)Math.Sqrt(local.x * local.x + local.z * local.z));
            float angle = (float)Math.Atan2(local.x, local.z);
            float v = sim.ForwardSpeed;
            float lockNow = Math.Max(0.02f, sim.UsefulLock(Math.Abs(v)));
            // Pure pursuit curvature, plus the slip the tyres need at speed
            float curve = 2f * (float)Math.Sin(Mathf.Clamp(angle, -1.5f, 1.5f)) / dist;
            float wheel = (float)Math.Atan(curve * sim.Spec.wheelbase) + curve * v * v / (MX.G * 14f);
            var input = new DriveInput { steer = Mathf.Clamp(wheel / lockNow, -1f, 1f) };
            if (Math.Abs(angle) > 0.9f && v < 9f) input.steer = Math.Sign(angle);

            float error = speed - v;
            if (error > 0f) input.throttle = Mathf.Clamp01(0.25f + error * 0.45f);
            else input.brake = Mathf.Clamp01((-error - 0.6f) * 0.3f);
            // Ease off while the car is sliding or steering hard
            float slide = Math.Abs(sim.DriftAngle);
            if (slide > 0.12f) input.throttle *= Mathf.Lerp(1f, 0.25f, Mathf.Clamp01((slide - 0.12f) * 4f * caution));
            input.throttle *= 1f - 0.35f * caution * Math.Abs(input.steer) * MX.Smooth(8f, 20f, v);
            return input;
        }
    }

    /// <summary>Follows the racing line, brakes for corners, overtakes and frees itself when stuck.</summary>
    public sealed class AiDriver
    {
        public readonly Course Course;
        public float S { get; private set; }
        public float Lateral { get; private set; }
        /// <summary>Set when the car cannot free itself; the owner should place it back on the course.</summary>
        public bool WantsReset { get; private set; }
        public float TargetSpeed { get; private set; }

        private readonly float[] _profile; private readonly float _pace;
        private float _avoid, _stuck, _reverse, _stuckTotal; private bool _known;

        /// <param name="pace">Share of the theoretical corner speed the driver uses: 0.8 easy, 0.97 expert.</param>
        public AiDriver(Course course, CarSpec spec, float grip, float pace)
        {
            Course = course; _profile = course.SpeedProfile(spec, grip); _pace = pace;
        }

        public void Restart() { _known = false; _avoid = _stuck = _reverse = _stuckTotal = 0f; WantsReset = false; }

        public DriveInput Update(float dt, VehicleSim sim, in CarPose me, IReadOnlyList<CarPose> others, float speedBias = 1f)
        {
            S = Course.Project(me.pos, _known ? S : -1f, out float lat); Lateral = lat; _known = true;
            float v = Math.Max(0f, sim.ForwardSpeed);
            Vector2 dir = Course.DirAt(S);

            float limit = float.MaxValue; float wantAvoid = 0f;
            for (int i = 0; i < others.Count; i++)
            {
                Vector3 rel = others[i].pos - me.pos; float ahead = rel.x * dir.x + rel.z * dir.y;
                if (ahead < 1f || ahead > 9f + v * 0.95f || Math.Abs(rel.y) > 3f) continue;
                Vector2 r = MX.Right(dir); float side = rel.x * r.x + rel.z * r.y;
                float otherV = others[i].vel.x * dir.x + others[i].vel.z * dir.y;
                if (otherV > v + 1.5f || Math.Abs(side) > 3f) continue;
                // Pass on the side with more road left
                float room = Course.HalfAt(S + ahead) - 1.7f, theirs = lat + side;
                float go = theirs > 0f ? theirs - 2.9f : theirs + 2.9f;
                if (Math.Abs(go) > room) go = theirs > 0f ? -room : room;
                wantAvoid = go - Course.LineOffsetAt(S + ahead);
                if (Math.Abs(side) < 1.9f && ahead < 5.5f + v * 0.25f) limit = Math.Min(limit, Math.Max(3f, otherV + (ahead - 5.5f) * 0.6f));
            }
            _avoid = MX.Damp(_avoid, wantAvoid, wantAvoid == 0f ? 0.7f : 2.6f, dt);

            float look = 6.5f + v * 0.36f; float at = S + look;
            float max = Course.HalfAt(at) - 1.6f;
            Vector3 target = Course.At(at, Mathf.Clamp(Course.LineOffsetAt(at) + _avoid, -max, max));

            float corner = Math.Min(Course.Read(_profile, S + v * 0.1f), Course.Read(_profile, S + v * 0.3f + 2f));
            float offLine = Math.Abs(lat - Course.LineOffsetAt(S));
            TargetSpeed = Math.Min(corner * _pace * speedBias * Mathf.Lerp(1f, 0.88f, Mathf.Clamp01((offLine - 2f) / 6f)), limit);

            var input = Pilot.Drive(sim, me, target, TargetSpeed);
            return Unstick(dt, input, v, sim);
        }

        private DriveInput Unstick(float dt, DriveInput input, float v, VehicleSim sim)
        {
            if (_reverse > 0f)
            {
                _reverse -= dt;
                return new DriveInput { brake = 0.8f, steer = -input.steer };
            }
            bool slow = Math.Abs(sim.ForwardSpeed) < 1.2f && input.throttle > 0.2f;
            _stuck = slow ? _stuck + dt : Math.Max(0f, _stuck - dt * 2f);
            _stuckTotal = v > 7f ? 0f : _stuckTotal + dt;
            if (_stuck > 1.4f) { _stuck = 0f; _reverse = 1.3f; }
            WantsReset = _stuckTotal > 9f;
            return input;
        }
    }
}
