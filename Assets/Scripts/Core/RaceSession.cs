using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum RacePhase { Countdown, Running, Finished }

    public sealed class RaceEntry
    {
        public string name = ""; public bool player;
        public float s, lateral; public int lap, next; public bool started, finished, wrongWay;
        public float lapStart, finishTime, bestLap = float.MaxValue, lastLap; public int position; public float progress;
        internal float prev = -1f, wrongTime;
    }

    /// <summary>Checkpoints, laps, positions and timing for races and time trials. Knows nothing about rendering or physics.</summary>
    public sealed class RaceSession
    {
        public readonly Course Course; public readonly int Laps; public readonly List<RaceEntry> Entries = new List<RaceEntry>();
        public RacePhase Phase { get; private set; } = RacePhase.Countdown;
        public float Countdown { get; private set; } = 3.6f;
        public float Time { get; private set; }
        public event Action<RaceEntry, int> OnCheckpoint; public event Action<RaceEntry, float> OnLap; public event Action<RaceEntry> OnFinish; public event Action OnStart;
        private readonly List<RaceEntry> _order = new List<RaceEntry>(); private int _finished;

        public RaceSession(Course course, int laps) { Course = course; Laps = laps; }

        public RaceEntry Add(string name, bool player)
        {
            var e = new RaceEntry { name = name, player = player, next = Course.Checkpoints.Length - 1, position = Entries.Count + 1 };
            Entries.Add(e); _order.Add(e);
            return e;
        }

        /// <summary>Two-wide staggered grid behind the start line.</summary>
        public void GridSlot(int index, out Vector3 pos, out Vector2 dir)
        {
            float s = Course.Length - 7f - index * 6.5f; pos = Course.At(s, (index & 1) == 0 ? -2.6f : 2.6f); dir = Course.DirAt(s);
        }

        public void Tick(float dt)
        {
            if (Phase == RacePhase.Countdown) { Countdown -= dt; if (Countdown <= 0f) { Phase = RacePhase.Running; OnStart?.Invoke(); } return; }
            Time += dt;
        }

        public void Report(RaceEntry e, Vector3 pos, Vector3 vel, float dt)
        {
            e.s = Course.Project(pos, e.prev, out e.lateral); if (e.prev < 0f) e.prev = e.s;
            float L = Course.Length, d = MX.LoopDelta(e.s, e.prev, L);
            Vector2 dir = Course.DirAt(e.s); float along = vel.x * dir.x + vel.z * dir.y;
            e.wrongTime = along < -4f ? e.wrongTime + dt : 0f; e.wrongWay = e.wrongTime > 0.9f;
            if (Phase == RacePhase.Running && !e.finished)
            {
                float to = MX.LoopDelta(Course.Checkpoints[e.next], e.prev, L);
                if (d > 0f && d < 60f && to >= 0f && to <= d && Math.Abs(e.lateral) < Course.HalfAt(e.s) + 7f) Pass(e);
            }
            e.prev = e.s;
            e.progress = e.finished ? 1e6f - e.finishTime : (e.lap - 1) * L + e.s;
            // Just before the first crossing s is close to L while lap is 0, giving a small negative value: correct order on the grid.
        }

        private void Pass(RaceEntry e)
        {
            int n = Course.Checkpoints.Length; bool line = e.next == n - 1; e.next = (e.next + 1) % n;
            if (!line) { OnCheckpoint?.Invoke(e, e.next); return; }
            if (e.started)
            {
                e.lastLap = Time - e.lapStart; e.bestLap = Math.Min(e.bestLap, e.lastLap); OnLap?.Invoke(e, e.lastLap);
                if (e.lap >= Laps) { e.finished = true; e.finishTime = Time; _finished++; if (e.player) Phase = RacePhase.Finished; Rank(); OnFinish?.Invoke(e); return; }
            }
            e.started = true; e.lap++; e.lapStart = Time;
        }

        public void Rank()
        {
            _order.Sort(ByProgress); for (int i = 0; i < _order.Count; i++) _order[i].position = i + 1;
        }

        private static readonly Comparison<RaceEntry> ByProgress = (a, b) =>
        {
            if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
            if (a.finished != b.finished) return a.finished ? -1 : 1;
            return b.progress.CompareTo(a.progress);
        };

        public IReadOnlyList<RaceEntry> Order => _order;
        public Vector3 NextCheckpoint(RaceEntry e) => Course.At(Course.Checkpoints[e.next], 0f);
        public float CurrentLapTime(RaceEntry e) => e.started && !e.finished ? Time - e.lapStart : e.lastLap;
    }
}
