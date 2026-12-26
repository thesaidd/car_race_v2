using System;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum PoliceState { Calm, Suspicious, Chase, Search, Busted, Escaped }

    public struct PoliceSense
    {
        /// <summary>At least one unit has an unobstructed view of the player.</summary>
        public bool seen;
        public float nearest, playerSpeed, speedLimit;
        public Vector3 playerPos;
        public bool collided, ranRedLight, hitPolice;
        /// <summary>Player is parked inside a covered hiding place.</summary>
        public bool hidden;
    }

    /// <summary>Suspicion, wanted level, line-of-sight search and arrest rules. Units only read its state.</summary>
    public sealed class PoliceBrain
    {
        public PoliceState State { get; private set; } = PoliceState.Calm;
        public float Suspicion { get; private set; }
        /// <summary>Wanted level 0..5. The integer part is shown as stars.</summary>
        public float Heat { get; private set; }
        public int Level => State == PoliceState.Chase || State == PoliceState.Search ? Mathf.Clamp((int)Heat, 1, 5) : 0;
        public Vector3 LastSeen { get; private set; }
        public float SearchRadius { get; private set; }
        public float SearchLeft { get; private set; }
        public float Bust { get; private set; }
        public float ChaseTime { get; private set; }
        public bool Active => State == PoliceState.Chase || State == PoliceState.Search;

        private float _blind, _over;
        public event Action<PoliceState> OnState;

        private void Go(PoliceState s) { if (State == s) return; State = s; OnState?.Invoke(s); }

        public void Reset() { Suspicion = Heat = Bust = ChaseTime = _blind = 0f; Go(PoliceState.Calm); }

        public void ForceChase(Vector3 at, float heat) { Suspicion = 1f; Heat = heat; LastSeen = at; ChaseTime = 0f; Bust = 0f; _blind = 0f; Go(PoliceState.Chase); }

        /// <summary>Vehicles allowed on the chase. Few enough to stay fair on city streets.</summary>
        public int WantedUnits => Active ? new[] { 2, 2, 3, 4, 5 }[Level - 1] : 1;
        public bool Roadblocks => State == PoliceState.Chase && Level >= 3;
        /// <summary>Pace of pursuers relative to their physical limit. Never above what a clean player drive can beat.</summary>
        public float Pace => Mathf.Lerp(0.84f, 0.98f, Mathf.Clamp01((Heat - 1f) / 4f));

        public void Tick(float dt, in PoliceSense p)
        {
            switch (State)
            {
                case PoliceState.Calm:
                case PoliceState.Suspicious: Watch(dt, p); break;
                case PoliceState.Chase: Chase(dt, p); break;
                case PoliceState.Search: Search(dt, p); break;
                case PoliceState.Busted:
                case PoliceState.Escaped: _over -= dt; if (_over <= 0f) Reset(); break;
            }
        }

        private void Watch(float dt, in PoliceSense p)
        {
            float gain = 0f;
            if (p.seen)
            {
                float excess = p.playerSpeed / Math.Max(1f, p.speedLimit) - 1.35f;
                if (excess > 0f) gain += dt * Mathf.Lerp(0.12f, 0.5f, Mathf.Clamp01(excess));
                if (p.collided) gain += 0.3f;
                if (p.ranRedLight) gain += 0.28f;
            }
            if (p.hitPolice) gain += 0.6f;
            Suspicion = Mathf.Clamp01(Suspicion + (gain > 0f ? gain : -dt * 0.05f));
            if (Suspicion >= 1f) ForceChase(p.playerPos, 1f);
            else Go(Suspicion > 0.02f ? PoliceState.Suspicious : PoliceState.Calm);
        }

        private void Chase(float dt, in PoliceSense p)
        {
            ChaseTime += dt;
            Heat = Math.Min(5.99f, Heat + dt / 32f + (p.hitPolice ? 0.12f : 0f));
            if (p.seen) { LastSeen = p.playerPos; _blind = 0f; } else _blind += dt;
            // Arrest needs a slow car and a unit next to it; the meter drains quickly once moving.
            bool caught = p.playerSpeed < 2.6f && p.nearest < 9f;
            Bust = Mathf.Clamp01(Bust + (caught ? dt / 3f : -dt / 1.2f));
            if (Bust >= 1f) { _over = 4f; Go(PoliceState.Busted); return; }
            if (_blind > 2.6f || p.hidden && !p.seen)
            {
                SearchRadius = 70f; SearchLeft = 15f + Level * 4f; Bust = 0f; Go(PoliceState.Search);
            }
        }

        private void Search(float dt, in PoliceSense p)
        {
            ChaseTime += dt;
            if (p.seen && !p.hidden) { LastSeen = p.playerPos; _blind = 0f; Go(PoliceState.Chase); return; }
            SearchRadius = Math.Min(210f, SearchRadius + dt * 7f);
            // Leaving the circle or hiding makes the units give up sooner.
            Vector3 d = p.playerPos - LastSeen; bool outside = d.x * d.x + d.z * d.z > SearchRadius * SearchRadius;
            SearchLeft -= dt * (p.hidden ? 2.2f : outside ? 1.7f : 1f);
            if (SearchLeft <= 0f) { _over = 4f; Go(PoliceState.Escaped); }
        }
    }
}
