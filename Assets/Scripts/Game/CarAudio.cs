using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Engine, turbo, nitro and tyre sound of one car. Three engine loops are crossfaded by revs and shaped by load.</summary>
    public sealed class CarAudio : MonoBehaviour
    {
        private Vehicle _car; private bool _full, _nitro; private float _turbo, _load, _rpm, _scrape; private int _backfires;
        private AudioSource _idle, _low, _high, _turboLoop, _skid, _roll, _wet, _nitroLoop, _siren; private float _highRpm = 6200f;
        /// <summary>1 = heard from inside the cabin.</summary>
        public static float Cabin;

        /// <param name="full">Player car: all layers. Others get engine and skid only.</param>
        public void Init(Vehicle car, bool full)
        {
            _car = car; _full = full; string id = car.Spec.id == "lodos_rs" ? "lodos" : car.Spec.id == "karayel_v12" ? "karayel" : "poyraz";
            _highRpm = id == "lodos" ? 6600f : id == "karayel" ? 7400f : 6200f;
            _idle = Loop(id + "_idle", Bus.Engine); _low = Loop(id + "_low", Bus.Engine); _high = Loop(id + "_high", Bus.Engine); _skid = Loop("tire_skid_loop", Bus.Effects);
            if (full) { _turboLoop = Loop("turbo_loop", Bus.Engine); _roll = Loop("tire_roll_loop", Bus.Effects); _wet = Loop("tire_wet_loop", Bus.Effects); _nitroLoop = Loop("nitro_loop", Bus.Effects); }
            if (car.Spec.id == "polis") _siren = Loop("siren_wail_loop", Bus.Effects);
            _backfires = car.Sim.BackfireCount;
            car.Impact += OnImpact;
        }

        private void OnDestroy() { if (_car != null) _car.Impact -= OnImpact; }

        private void OnImpact(float dv, Vector3 at, Collider other)
        {
            if (dv < 0.8f) return; bool heavy = dv > 5f;
            AudioHub.At(heavy ? "impact_heavy" : "impact_light", at, Mathf.Clamp01(0.25f + dv * 0.08f), Random.Range(0.9f, 1.1f), 0.12f);
        }

        private AudioSource Loop(string clip, Bus bus)
        {
            var c = GameAssets.Instance.Clip(clip); if (c == null) return null;
            var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = 0f; s.spatialBlend = _full ? 0.55f : 1f; s.dopplerLevel = _full ? 0f : 0.7f; s.minDistance = _full ? 8f : 5f; s.maxDistance = 160f; s.priority = _full ? 32 : 140;
            s.outputAudioMixerGroup = AudioHub.Group(bus); s.Play(); s.time = Random.value * c.length * 0.9f; return s;
        }

        private static void Set(AudioSource s, float volume, float pitch) { if (s == null) return; s.volume = volume; s.pitch = Mathf.Clamp(pitch, 0.3f, 2.6f); }

        public void Siren(bool on) => Set(_siren, on ? 0.5f * AudioHub.Volume(Bus.Effects) : 0f, 1f);

        private void Update()
        {
            if (_car == null) return; float dt = Time.deltaTime; var sim = _car.Sim; if (dt <= 0f) return;
            float target = _car.Hold ? Mathf.Lerp(sim.Spec.idleRpm, sim.Spec.redline * 0.8f, _car.Input.throttle) : sim.Rpm;
            _rpm = MX.Damp(_rpm, target, 18f, dt); _load = MX.Damp(_load, _car.Hold ? _car.Input.throttle : sim.Throttle, 9f, dt);
            float ev = AudioHub.Volume(Bus.Engine), fx = AudioHub.Volume(Bus.Effects), cab = _full ? Mathf.Lerp(1f, 0.72f, Cabin) : 1f, tone = sim.Spec.soundPitch;

            float idle = 1f - Mathf.InverseLerp(1100f, 2100f, _rpm), high = Mathf.InverseLerp(3000f, 5600f, _rpm), low = (1f - idle) * (1f - high);
            float gain = Mathf.Lerp(0.34f, 0.75f, _load) * ev * cab;
            Set(_idle, Mathf.Sqrt(idle) * 0.5f * ev * cab, _rpm / 950f * tone); Set(_low, Mathf.Sqrt(low) * gain, _rpm / 2600f * tone); Set(_high, Mathf.Sqrt(high) * gain, _rpm / _highRpm * tone);

            float slip = 0f; for (int i = 0; i < 4; i++) if (sim.Wheels[i].grounded) slip = Mathf.Max(slip, sim.Wheels[i].slip);
            float speed = Mathf.Abs(sim.ForwardSpeed), squeal = Mathf.Clamp01((slip - 1.05f) * 0.7f) * Mathf.Clamp01(speed / 5f + (slip > 2f ? 0.5f : 0f)) * Mathf.Lerp(1f, 0.35f, CarEffects.Wetness);
            Set(_skid, squeal * 0.55f * fx * cab, 0.88f + Mathf.Clamp01(speed / 50f) * 0.25f);
            if (!_full) return;

            Set(_roll, Mathf.Clamp01(speed / 55f) * 0.4f * fx, 0.7f + speed / 80f); Set(_wet, CarEffects.Wetness * Mathf.Clamp01(speed / 40f) * 0.38f * fx * cab, 0.85f + speed / 120f);
            float boost = _load * Mathf.InverseLerp(2200f, 5200f, _rpm); bool turbo = _car.Spec.cylinders < 12;
            if (turbo && _turbo > 0.55f && _load < 0.35f) { AudioHub.At("turbo_blowoff", transform.position, 0.35f * cab, 1f, 0.7f); _turbo = 0f; }
            _turbo = MX.Damp(_turbo, turbo ? boost : 0f, boost > _turbo ? 2.6f : 6f, dt); Set(_turboLoop, _turbo * 0.12f * ev, 0.6f + _turbo * 0.75f);
            if (sim.NitroActive && !_nitro) AudioHub.At("nitro_start", transform.position, 0.8f); _nitro = sim.NitroActive; Set(_nitroLoop, _nitro ? 0.5f * fx : 0f, 1f);
            if (sim.BackfireCount != _backfires) { _backfires = sim.BackfireCount; AudioHub.At("exhaust_pop", transform.position, 0.5f, Random.Range(0.85f, 1.2f), 0.06f); }
            if (Time.time - _car.Scraping < 0.05f) AudioHub.At("impact_scrape", transform.position, 0.35f, Random.Range(0.9f, 1.1f), 0.4f);
        }
    }
}
