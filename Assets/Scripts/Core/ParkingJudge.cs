using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum ParkState { None, TooFast, Crooked, Outside, Hold, Parked }

    /// <summary>Street parking rules: enter slowly, line up, stay inside the bay, then stand still.</summary>
    public sealed class ParkingJudge
    {
        public const float EntrySpeed = 5f, StandSpeed = 0.4f, MaxAngle = 11f, HoldTime = 1.2f;
        public ParkingSpot Spot { get; private set; }
        public ParkState State { get; private set; }
        public float Hold { get; private set; }
        public float AngleError { get; private set; }
        private bool _tooFast;

        public ParkState Tick(float dt, IReadOnlyList<ParkingSpot> spots, Vector3 pos, Vector2 forward, float speed, Vector3 size)
        {
            ParkingSpot near = null; float best = 6.5f * 6.5f;
            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 d = pos - spots[i].pos; if (Math.Abs(d.y) > 2f) continue;
                float q = d.x * d.x + d.z * d.z; if (q < best) { best = q; near = spots[i]; }
            }
            if (near != Spot) { Spot = near; Hold = 0f; _tooFast = false; State = ParkState.None; }
            if (near == null) return State = ParkState.None;

            Vector2 right = MX.Right(near.dir), rel = MX.XZ(pos - near.pos), fr = MX.Right(forward);
            bool touching = Math.Abs(Vector2.Dot(rel, near.dir)) < near.length * 0.5f && Math.Abs(Vector2.Dot(rel, right)) < near.width * 0.5f + 0.4f;
            if (!touching) { Hold = 0f; _tooFast = false; return State = ParkState.None; }
            if (speed > EntrySpeed) _tooFast = true;
            // A bay entered too fast stays failed until the car leaves it.
            if (_tooFast) { Hold = 0f; return State = ParkState.TooFast; }

            float cos = Math.Min(1f, Math.Abs(Vector2.Dot(forward, near.dir))); AngleError = (float)Math.Acos(cos) * 57.29578f;
            bool inside = true;
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = rel + forward * (size.z * 0.5f * ((i & 1) * 2 - 1)) + fr * (size.x * 0.5f * ((i >> 1) * 2 - 1));
                if (Math.Abs(Vector2.Dot(c, near.dir)) > near.length * 0.5f + 0.1f || Math.Abs(Vector2.Dot(c, right)) > near.width * 0.5f + 0.1f) inside = false;
            }
            if (AngleError > MaxAngle) { Hold = 0f; return State = ParkState.Crooked; }
            if (!inside) { Hold = 0f; return State = ParkState.Outside; }
            if (speed > StandSpeed) { if (State != ParkState.Parked) Hold = 0f; return State = State == ParkState.Parked && speed < 1f ? ParkState.Parked : ParkState.Hold; }
            Hold = Math.Min(HoldTime, Hold + dt);
            return State = Hold >= HoldTime ? ParkState.Parked : ParkState.Hold;
        }
    }
}
