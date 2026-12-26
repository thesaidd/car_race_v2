using System;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum LightColor { Red, Amber, Green }

    /// <summary>Two-phase traffic lights. State is a pure function of time, so cars, lamps and police agree without messages.</summary>
    public static class Signals
    {
        public const float Green = 9f, Amber = 2f, AllRed = 1.4f, Half = Green + Amber + AllRed, Cycle = Half * 2f;

        public static int PhaseOf(RoadNode n, HalfEdge arm)
        {
            Vector2 a = n.arms[0].At(6f).dir, d = arm.At(6f).dir;
            return Math.Abs(Vector2.Dot(a, d)) > 0.7f ? 0 : 1;
        }

        public static LightColor State(int node, int phase, float time)
        {
            float t = MX.Wrap(time + node * 3.7f - phase * Half, Cycle);
            return t < Green ? LightColor.Green : t < Green + Amber ? LightColor.Amber : LightColor.Red;
        }
    }
}
