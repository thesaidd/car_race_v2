using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Turns wheel and engine state into smoke, spray, skid marks, exhaust pops and nitro flames.</summary>
    public sealed class CarEffects : MonoBehaviour
    {
        private Vehicle _car; private readonly bool[] _on = new bool[4]; private readonly Vector3[] _l = new Vector3[4], _r = new Vector3[4]; private readonly byte[] _a = new byte[4]; private readonly float[] _acc = new float[4];
        private int _backfires; private float _flame, _pops;
        /// <summary>Set by the weather: 0 dry, 1 soaked.</summary>
        public static float Wetness;

        public void Init(Vehicle car) { _car = car; _backfires = car.Sim.BackfireCount; }

        private void Update()
        {
            if (_car == null || Time.timeScale == 0f) return;
            var sim = _car.Sim; float dt = Time.deltaTime; Vector3 vel = _car.Body.linearVelocity; float speed = vel.magnitude; Vector3 right = transform.right;
            for (int i = 0; i < 4; i++)
            {
                var w = sim.Wheels[i]; bool slide = w.grounded && w.slip > 1.15f && (speed > 2f || Mathf.Abs(w.spin) > 8f);
                float strength = slide ? Mathf.Clamp01((w.slip - 1.15f) * 0.45f) : 0f; Vector3 at = w.contact + w.normal * 0.022f; float half = _car.Spec.wheelWidth * 0.42f;
                if (slide && strength > 0.05f)
                {
                    Vector3 l = at - right * half, r = at + right * half; byte a = (byte)(strength * Mathf.Lerp(200f, 70f, Wetness));
                    if (!_on[i]) { _on[i] = true; _l[i] = l; _r[i] = r; _a[i] = 0; }
                    else if ((l - _l[i]).sqrMagnitude > 0.12f) { if ((l - _l[i]).sqrMagnitude < 9f) EffectsHub.Skid(_l[i], _r[i], l, r, _a[i], a); _l[i] = l; _r[i] = r; _a[i] = a; }
                    _acc[i] += dt * strength * Mathf.Lerp(46f, 10f, Wetness);
                }
                else _on[i] = false;
                if (_acc[i] >= 1f) { _acc[i] = Mathf.Min(_acc[i] - 1f, 1f); EffectsHub.Smoke(at, vel * 0.12f, strength); }
                if (Wetness > 0.25f && w.grounded && speed > 9f)
                {
                    float rate = Wetness * Mathf.Clamp01((speed - 9f) / 35f);
                    if (Random.value < rate * dt * 70f) EffectsHub.Spray(at - transform.forward * 0.25f, vel * 0.55f, rate);
                }
            }
            Exhaust(sim, vel, dt);
        }

        private void Exhaust(VehicleSim sim, Vector3 vel, float dt)
        {
            if (sim.BackfireCount != _backfires) { _backfires = sim.BackfireCount; _pops = 0.12f; }
            _pops -= dt; if (!sim.NitroActive && _pops <= 0f) return;
            _flame += dt * (sim.NitroActive ? 90f : 50f);
            while (_flame > 1f)
            {
                _flame -= 1f; float side = Random.value < 0.5f ? -0.58f : 0.58f;
                Vector3 p = transform.TransformPoint(new Vector3(side, -_car.Spec.comHeight + 0.35f, _car.Rig.back - 0.05f));
                EffectsHub.Flame(p, vel - transform.forward * (sim.NitroActive ? 7f : 3f), sim.NitroActive);
            }
        }
    }
}
