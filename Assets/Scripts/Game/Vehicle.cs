using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>
    /// Connects the managed <see cref="VehicleSim"/> to a Rigidbody. Suspension, tyres and drivetrain live in the simulation;
    /// PhysX integrates the body and resolves contacts.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Vehicle : MonoBehaviour, IVehicleBody
    {
        public static readonly List<Vehicle> All = new List<Vehicle>();

        public VehicleSim Sim { get; private set; }
        public CarSpec Spec { get; private set; }
        public CarRig Rig { get; private set; }
        public Rigidbody Body { get; private set; }
        public DriveInput Input;
        public bool IsPlayer;
        /// <summary>Holds the car still, e.g. on the starting grid. The engine still revs.</summary>
        public bool Hold;
        /// <summary>0 = pristine, 1 = wrecked.</summary>
        public float Damage { get; set; }
        /// <summary>Speed change of the hit in m/s, contact point, what was hit.</summary>
        public event Action<float, Vector3, Collider> Impact;

        private float _scrape;
        private static PhysicsMaterial _slippery;

        public static Vehicle Create(string id, CarSpec spec, HandlingMode mode, Color paint, Vector3 road, Vector2 dir, string name)
        {
            var prefab = GameAssets.Instance.Car(id);
            var rig = prefab != null ? Instantiate(prefab).GetComponent<CarRig>() : CarAssembler.Assemble(null, spec, false);
            rig.name = name;
            var v = rig.gameObject.AddComponent<Vehicle>(); v.Setup(rig, spec, mode); rig.Paint(paint); rig.Tail(false); rig.Head(false); rig.Indicator(false); rig.Siren(-1);
            v.Place(road, dir);
            return v;
        }

        private void Setup(CarRig rig, CarSpec spec, HandlingMode mode)
        {
            Rig = rig; Spec = spec; Sim = new VehicleSim(spec, mode);
            Body = GetComponent<Rigidbody>();
            Body.mass = spec.mass; Body.linearDamping = 0f; Body.angularDamping = 0.05f;
            Body.automaticCenterOfMass = false; Body.centerOfMass = Vector3.zero;
            Body.automaticInertiaTensor = false; Body.inertiaTensor = Sim.InertiaTensor(); Body.inertiaTensorRotation = Quaternion.identity;
            Body.interpolation = RigidbodyInterpolation.Interpolate; Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.maxAngularVelocity = 12f; Body.sleepThreshold = 0f;
            if (_slippery == null) _slippery = new PhysicsMaterial("Car body") { dynamicFriction = 0.12f, staticFriction = 0.12f, bounciness = 0.05f, frictionCombine = PhysicsMaterialCombine.Minimum, hideFlags = HideFlags.DontSave };
            foreach (var c in GetComponents<Collider>()) c.sharedMaterial = _slippery;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>Puts the car at rest on a road point.</summary>
        public void Place(Vector3 road, Vector2 dir)
        {
            Vector3 p = road + Vector3.up * (Spec.comHeight + 0.04f); var q = MX.Yaw(MX.XZ(dir));
            transform.SetPositionAndRotation(p, q); Body.position = p; Body.rotation = q;
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; Sim.Reset(); Input = default;
        }

        public CarPose Pose => new CarPose(Body.position, Body.linearVelocity, Body.rotation);

        private void FixedUpdate()
        {
            if (Sim == null) return;
            var input = Input;
            if (Hold)
            {
                var v = Body.linearVelocity; Body.linearVelocity = new Vector3(0f, v.y, 0f); Body.angularVelocity = Vector3.zero;
                input = new DriveInput { handbrake = true };
            }
            Sim.PowerScale = Mathf.Lerp(1f, 0.6f, Damage);
            Sim.Step(Time.fixedDeltaTime, this, input);
        }

        private void LateUpdate()
        {
            if (Sim == null) return;
            for (int i = 0; i < 4; i++)
            {
                var w = Sim.Wheels[i];
                Rig.Wheel(i, w.localMount - Vector3.up * (Spec.travel - w.compression), w.steer, w.angle);
            }
            Rig.Tail(Sim.Brake > 0.05f || Input.handbrake);
        }

        // ---- IVehicleBody
        public Vector3 Position => Body.position;
        public Quaternion Rotation => Body.rotation;
        public Vector3 Velocity => Body.linearVelocity;
        public Vector3 AngularVelocity => Body.angularVelocity;
        public void AddForceAt(Vector3 force, Vector3 point) => Body.AddForceAtPosition(force, point);
        public void AddTorque(Vector3 torque) => Body.AddTorque(torque);
        public bool Raycast(Vector3 origin, Vector3 direction, float length, out GroundHit hit)
        {
            if (!Physics.Raycast(origin, direction, out var h, length, Layers.GroundMask, QueryTriggerInteraction.Ignore)) { hit = default; return false; }
            hit = new GroundHit { distance = h.distance, point = h.point, normal = h.normal, grip = Surface.Grip(h.collider) };
            return true;
        }

        private void OnCollisionEnter(Collision c)
        {
            if (Sim == null || c.contactCount == 0) return;
            float dv = c.impulse.magnitude / Body.mass; if (dv < 0.35f) return;
            var p = c.GetContact(0);
            if (IsPlayer) Damage = Mathf.Clamp01(Damage + Mathf.Max(0f, dv - 2.5f) * 0.014f);
            EffectsHub.Sparks(p.point, p.normal, Body.linearVelocity, Mathf.Clamp(Mathf.RoundToInt(dv * 5f), 3, 40));
            Impact?.Invoke(dv, p.point, c.collider);
        }

        private void OnCollisionStay(Collision c)
        {
            if (Sim == null || c.contactCount == 0) return;
            _scrape -= Time.fixedDeltaTime; if (_scrape > 0f || c.relativeVelocity.sqrMagnitude < 36f) return;
            _scrape = 0.03f; var p = c.GetContact(0); EffectsHub.Sparks(p.point, p.normal, Body.linearVelocity, 2); Scraping = Time.time;
        }

        /// <summary>Time of the last scraping contact, for sound.</summary>
        public float Scraping { get; private set; } = -10f;
    }
}
