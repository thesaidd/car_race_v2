using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>One civilian car. Follows the lane simulation through velocities, so contacts with players are physical; a hard hit releases it.</summary>
    public sealed class TrafficAgent : MonoBehaviour
    {
        public TrafficCar Car; public Rigidbody Body; public CarRig Rig; public float Released; private float _lastYaw;
        public event Action<TrafficAgent, Vehicle> Hit;

        public void Snap() { Vector3 p = Car.pos + Vector3.up * Rig.comHeight; var q = MX.Yaw(MX.XZ(Car.dir)); transform.SetPositionAndRotation(p, q); Body.position = p; Body.rotation = q; Body.linearVelocity = MX.XZ(Car.dir) * Car.speed; Body.angularVelocity = Vector3.zero; }

        public void Follow(float dt)
        {
            if (Car.off) { Released += dt; return; }
            Vector3 fwd = MX.XZ(Car.dir), error = Car.pos + Vector3.up * Rig.comHeight - Body.position;
            if (error.sqrMagnitude > 2.4f) { Release(); return; }
            Body.linearVelocity = fwd * Car.speed + error * 8f;
            Vector3 f = Body.rotation * Vector3.forward; float yaw = Mathf.Atan2(f.z * fwd.x - f.x * fwd.z, f.x * fwd.x + f.z * fwd.z); Vector3 up = Body.rotation * Vector3.up;
            Body.angularVelocity = new Vector3(0f, yaw * 8f, 0f) + Vector3.Cross(up, Vector3.up) * 6f; _lastYaw = yaw;
        }

        public void Release() { Car.off = true; Released = 0f; Body.useGravity = true; }
        public void Restore() { Body.useGravity = false; Released = 0f; Snap(); }

        private void Update()
        {
            Rig.Roll(Vector3.Dot(Body.linearVelocity, transform.forward), Mathf.Clamp(_lastYaw * 2f, -0.5f, 0.5f), Time.deltaTime); Rig.Tail(Car.off || Car.brakeLight > 0.5f);
            Rig.Indicator((Car.off || Car.Signal != 0 && (Car.turning || Car.road.End - Car.s < 35f)) && Mathf.Repeat(Time.time + Car.id * 0.13f, 0.8f) < 0.45f);
        }

        private void OnCollisionEnter(Collision c)
        {
            var v = c.rigidbody != null ? c.rigidbody.GetComponent<Vehicle>() : null; if (c.impulse.magnitude / Body.mass > 1.6f && !Car.off) Release(); if (v != null) Hit?.Invoke(this, v);
        }
    }

    /// <summary>Keeps a ring of civilian cars around the player. Cars that fall behind reappear further ahead, out of sight.</summary>
    public sealed class TrafficManager : MonoBehaviour
    {
        /// <summary>City clock used by all traffic lights.</summary>
        public static float Clock { get; private set; }
        private static readonly Color[] Paints = { new Color(0.55f, 0.56f, 0.58f), new Color(0.62f, 0.62f, 0.60f), new Color(0.03f, 0.03f, 0.035f), new Color(0.10f, 0.12f, 0.16f), new Color(0.28f, 0.03f, 0.03f), new Color(0.04f, 0.10f, 0.24f), new Color(0.75f, 0.52f, 0.03f) };

        public readonly List<TrafficAgent> Agents = new List<TrafficAgent>();
        private TrafficSim _sim; private readonly List<Vector3> _obstacles = new List<Vector3>(16); private Transform _player; private float _recycle; private int _cursor; private Func<Vector3, bool> _near, _far; private bool _active = true;
        public event Action PlayerHit;

        public void Init(Transform player)
        {
            _player = player; _sim = new TrafficSim(CityPlan.Shared.Roads, 11); _near = p => { float d = Distance(p); return d > 45f && d < 300f; }; _far = p => { float d = Distance(p); return d > 130f && d < 300f; }; Fill(_near);
        }

        private float Distance(Vector3 p) { float x = p.x - _player.position.x, z = p.z - _player.position.z; return Mathf.Sqrt(x * x + z * z); }

        public void SetPlayer(Transform player) => _player = player;

        /// <summary>Event streets are closed to traffic.</summary>
        public void SetActive(bool on)
        {
            if (on == _active) return; _active = on; foreach (var a in Agents) a.gameObject.SetActive(on);
            if (on) foreach (var a in Agents) if (_sim.Recycle(a.Car, _near)) a.Restore();
        }

        public void Resize()
        {
            if (_sim == null) return; while (Agents.Count > QualityManager.TrafficCars) { var a = Agents[Agents.Count - 1]; Agents.RemoveAt(Agents.Count - 1); _sim.Cars.Remove(a.Car); Destroy(a.gameObject); }
            Fill(_near);
        }

        private void Fill(Func<Vector3, bool> where)
        {
            while (Agents.Count < QualityManager.TrafficCars) { var c = _sim.Spawn(where); if (c == null) return; Make(c); }
        }

        private void Make(TrafficCar c)
        {
            bool van = c.id % 4 == 3; var spec = van ? CarCatalog.Van : CarCatalog.Sedan;
            var prefab = GameAssets.Instance.Car(spec.id); var rig = prefab != null ? Instantiate(prefab, transform).GetComponent<CarRig>() : CarAssembler.Assemble(null, spec, false); if (prefab == null) rig.transform.SetParent(transform, false);
            rig.name = "Traffic " + c.id; rig.Paint(Paints[c.id * 5 % Paints.Length]); rig.Head(false); rig.Indicator(false); rig.Tail(false);
            // Civilian cars have no suspension rays, so their collision box reaches almost to the ground.
            var box = rig.GetComponents<BoxCollider>()[0]; float bottom = -rig.comHeight + 0.07f, top = box.center.y + box.size.y * 0.5f; box.center = new Vector3(0f, (top + bottom) * 0.5f, box.center.z); box.size = new Vector3(box.size.x, top - bottom, box.size.z);
            var b = rig.gameObject.AddComponent<Rigidbody>(); b.mass = spec.mass; b.useGravity = false; b.interpolation = RigidbodyInterpolation.Interpolate; b.angularDamping = 0.8f; b.linearDamping = 0.15f;
            var a = rig.gameObject.AddComponent<TrafficAgent>(); a.Car = c; a.Body = b; a.Rig = rig; a.Snap(); a.Hit += (x, v) => { if (v.IsPlayer) PlayerHit?.Invoke(); }; Agents.Add(a); a.gameObject.SetActive(_active);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Clock += dt; if (_sim == null || !_active || _player == null) return;
            _obstacles.Clear(); for (int i = 0; i < Vehicle.All.Count; i++) { var v = Vehicle.All[i]; if (v.Body != null) _obstacles.Add(v.Body.position); }
            for (int i = 0; i < Agents.Count; i++) if (Agents[i].Car.off) _obstacles.Add(Agents[i].Body.position);
            _sim.Tick(dt, Clock, _obstacles); for (int i = 0; i < Agents.Count; i++) Agents[i].Follow(dt);

            _recycle -= dt; if (_recycle > 0f || Agents.Count == 0) return; _recycle = 0.1f; _cursor = (_cursor + 1) % Agents.Count; var a = Agents[_cursor]; float d = Distance(a.Body.position);
            if (d > 330f || a.Car.off && a.Released > 9f && d > 70f || a.Body.position.y < -12f) if (_sim.Recycle(a.Car, _far)) a.Restore();
        }
    }
}
