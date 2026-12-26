using System;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum Drivetrain { Awd, Rwd, Fwd }
    public enum HandlingMode { Arcade, Balanced, Simulation }

    /// <summary>All physical parameters of a car. SI units; torque in Nm at the crank.</summary>
    [Serializable]
    public sealed class CarSpec
    {
        public string id = "";
        public string displayName = "";
        public string tagline = "";
        public Drivetrain drivetrain;
        public float mass = 1450f;
        /// <summary>Centre of mass height above the road at rest.</summary>
        public float comHeight = 0.46f;
        /// <summary>Share of static weight on the front axle.</summary>
        public float frontWeight = 0.52f;
        public float wheelbase = 2.62f;
        public float track = 1.62f;
        public float wheelRadius = 0.34f;
        public float wheelWidth = 0.25f;
        public Vector3 bodySize = new Vector3(1.88f, 1.28f, 4.5f);

        public float[] torqueRpm = Array.Empty<float>();
        public float[] torqueNm = Array.Empty<float>();
        public float idleRpm = 900f, redline = 7400f;
        public float engineInertia = 0.18f;
        public float engineBrake = 70f;
        public float[] gears = Array.Empty<float>();
        public float reverseGear = 3.2f;
        public float finalDrive = 3.6f;
        public float shiftTime = 0.16f;
        /// <summary>AWD only: share of drive torque sent to the front.</summary>
        public float frontTorque = 0.4f;
        /// <summary>0 = open differential, 1 = nearly locked.</summary>
        public float diffLock = 0.35f;

        public float gripFront = 1.18f, gripRear = 1.18f;
        /// <summary>Slip angle (rad) and slip ratio where grip peaks.</summary>
        public float peakAngle = 0.14f, peakSlip = 0.11f;
        /// <summary>Grip left when fully sliding, relative to peak. Higher = easier to drift.</summary>
        public float slideGrip = 0.8f;

        public float brakeTorque = 5200f;
        public float brakeBias = 0.6f;
        public float handbrakeTorque = 3800f;
        public float maxSteer = 0.6f;

        public float springHzFront = 2.0f, springHzRear = 2.1f;
        public float dampRatio = 0.55f;
        public float antiRollFront = 16000f, antiRollRear = 13000f;
        public float travel = 0.2f;

        public float dragArea = 0.62f;
        public float downforceFront = 0.35f, downforceRear = 0.5f;

        public float nitroForce = 4200f;
        public float nitroSeconds = 4.5f;

        public int cylinders = 6;
        public float soundPitch = 1f, soundGrowl = 0.5f;
        public int price;

        public CarSpec Clone()
        {
            var c = (CarSpec)MemberwiseClone();
            c.torqueRpm = (float[])torqueRpm.Clone();
            c.torqueNm = (float[])torqueNm.Clone();
            c.gears = (float[])gears.Clone();
            return c;
        }

        public float Torque(float rpm)
        {
            int n = torqueRpm.Length;
            if (rpm <= torqueRpm[0]) return torqueNm[0];
            for (int i = 1; i < n; i++)
                if (rpm <= torqueRpm[i])
                    return Mathf.Lerp(torqueNm[i - 1], torqueNm[i], (rpm - torqueRpm[i - 1]) / (torqueRpm[i] - torqueRpm[i - 1]));
            return torqueNm[n - 1];
        }

        public float PeakPowerHp
        {
            get
            {
                float best = 0f;
                for (float r = idleRpm; r <= redline; r += 50f) best = Mathf.Max(best, Torque(r) * r * 0.10472f / 745.7f);
                return best;
            }
        }
    }

    /// <summary>Original fictional cars. Parameters are what separates their personalities.</summary>
    public static class CarCatalog
    {
        public static readonly CarSpec Poyraz = new CarSpec
        {
            id = "poyraz_gt", displayName = "Poyraz GT", tagline = "Dengeli · Dört çeker",
            drivetrain = Drivetrain.Awd, mass = 1520f, comHeight = 0.45f, frontWeight = 0.54f, wheelbase = 2.64f, track = 1.62f,
            wheelRadius = 0.34f, wheelWidth = 0.255f, bodySize = new Vector3(1.9f, 1.3f, 4.52f),
            torqueRpm = new[] { 900f, 2000f, 3200f, 5200f, 6600f, 7400f }, torqueNm = new[] { 260f, 430f, 540f, 545f, 485f, 400f },
            idleRpm = 900f, redline = 7300f, gears = new[] { 3.36f, 2.18f, 1.58f, 1.22f, 0.98f, 0.8f }, finalDrive = 3.7f, shiftTime = 0.14f,
            frontTorque = 0.42f, diffLock = 0.45f, gripFront = 1.2f, gripRear = 1.24f, slideGrip = 0.8f,
            brakeTorque = 5600f, brakeBias = 0.62f, maxSteer = 0.6f, dragArea = 0.62f, downforceFront = 0.4f, downforceRear = 0.62f,
            nitroForce = 4300f, nitroSeconds = 4.5f, cylinders = 6, soundPitch = 1f, soundGrowl = 0.45f, price = 0,
        };

        public static readonly CarSpec Lodos = new CarSpec
        {
            id = "lodos_rs", displayName = "Lodos RS", tagline = "Drift · Arkadan itiş",
            drivetrain = Drivetrain.Rwd, mass = 1360f, comHeight = 0.46f, frontWeight = 0.53f, wheelbase = 2.56f, track = 1.58f,
            wheelRadius = 0.33f, wheelWidth = 0.245f, bodySize = new Vector3(1.82f, 1.3f, 4.36f),
            torqueRpm = new[] { 950f, 2200f, 3400f, 5400f, 7000f, 7900f }, torqueNm = new[] { 210f, 350f, 460f, 480f, 420f, 335f },
            idleRpm = 950f, redline = 7800f, gears = new[] { 3.62f, 2.32f, 1.66f, 1.27f, 1.02f, 0.84f }, finalDrive = 3.9f, shiftTime = 0.17f,
            diffLock = 0.85f, gripFront = 1.16f, gripRear = 1.23f, peakAngle = 0.155f, slideGrip = 0.88f,
            brakeTorque = 4900f, brakeBias = 0.58f, handbrakeTorque = 4600f, maxSteer = 0.78f, antiRollFront = 17000f, antiRollRear = 10000f,
            dragArea = 0.64f, downforceFront = 0.34f, downforceRear = 0.36f,
            nitroForce = 3900f, nitroSeconds = 4f, cylinders = 4, soundPitch = 1.12f, soundGrowl = 0.7f, price = 45000,
        };

        public static readonly CarSpec Karayel = new CarSpec
        {
            id = "karayel_v12", displayName = "Karayel V12", tagline = "Yüksek hız · Arkadan itiş",
            drivetrain = Drivetrain.Rwd, mass = 1590f, comHeight = 0.41f, frontWeight = 0.44f, wheelbase = 2.72f, track = 1.7f,
            wheelRadius = 0.355f, wheelWidth = 0.31f, bodySize = new Vector3(2.02f, 1.16f, 4.72f),
            torqueRpm = new[] { 1000f, 2500f, 4200f, 6500f, 8000f, 8800f }, torqueNm = new[] { 390f, 520f, 630f, 680f, 635f, 535f },
            idleRpm = 1000f, redline = 8700f, gears = new[] { 3.05f, 2.12f, 1.6f, 1.27f, 1.04f, 0.86f, 0.72f }, finalDrive = 3.55f, shiftTime = 0.09f,
            diffLock = 0.5f, gripFront = 1.24f, gripRear = 1.36f, peakAngle = 0.125f, peakSlip = 0.1f, slideGrip = 0.72f,
            brakeTorque = 6900f, brakeBias = 0.58f, maxSteer = 0.54f, springHzFront = 2.4f, springHzRear = 2.4f, antiRollFront = 22000f, antiRollRear = 20000f,
            dragArea = 0.7f, downforceFront = 0.75f, downforceRear = 1.05f,
            nitroForce = 5000f, nitroSeconds = 5f, cylinders = 12, soundPitch = 1.28f, soundGrowl = 0.3f, price = 180000,
        };

        /// <summary>Police interceptor. Quick, but slower than a well driven player car.</summary>
        public static readonly CarSpec Police = MakePolice();

        /// <summary>Civilian cars. They follow the traffic simulation, so only their dimensions matter.</summary>
        public static readonly CarSpec Sedan = Civil("sehir_sedan", 1350f, 2.62f, 1.54f, 0.315f, 0.205f, 0.56f, new Vector3(1.78f, 1.46f, 4.45f), 0.52f);
        public static readonly CarSpec Van = Civil("kargo_van", 1900f, 2.95f, 1.62f, 0.335f, 0.215f, 0.52f, new Vector3(1.92f, 1.92f, 4.90f), 0.66f);

        private static CarSpec Civil(string id, float mass, float wheelbase, float track, float radius, float width, float front, Vector3 body, float com)
        {
            var s = Poyraz.Clone(); s.id = id; s.displayName = id; s.mass = mass; s.wheelbase = wheelbase; s.track = track; s.wheelRadius = radius; s.wheelWidth = width; s.frontWeight = front; s.bodySize = body; s.comHeight = com; return s;
        }

        public static readonly CarSpec[] Playable = { Poyraz, Lodos, Karayel };

        public static CarSpec Get(string id)
        {
            foreach (var c in Playable) if (c.id == id) return c;
            return Poyraz;
        }

        private static CarSpec MakePolice()
        {
            var p = Poyraz.Clone();
            p.id = "polis"; p.displayName = "Polis"; p.tagline = "Takip ekibi";
            p.mass = 1720f; p.comHeight = 0.48f;
            p.gripFront = 1.18f; p.gripRear = 1.2f; p.cylinders = 8; p.soundPitch = 0.92f;
            return p;
        }

        /// <summary>Upgrade levels 0..3. Each level is a small multiplier so cars keep their character.</summary>
        public static CarSpec WithUpgrades(CarSpec source, int engine, int tires, int brakes, int nitro)
        {
            var s = source.Clone();
            float power = 1f + 0.05f * Mathf.Clamp(engine, 0, 3);
            for (int i = 0; i < s.torqueNm.Length; i++) s.torqueNm[i] *= power;
            float grip = 1f + 0.025f * Mathf.Clamp(tires, 0, 3);
            s.gripFront *= grip; s.gripRear *= grip;
            s.brakeTorque *= 1f + 0.06f * Mathf.Clamp(brakes, 0, 3);
            s.nitroSeconds += 0.6f * Mathf.Clamp(nitro, 0, 3);
            return s;
        }
    }

    /// <summary>Driver aids. 0 = off, 1 = full.</summary>
    [Serializable]
    public struct Assists
    {
        public float grip;
        public float traction;
        public float abs;
        public float stability;
        public float counterSteer;
        /// <summary>Limits steering lock to what the front tyres can use at the current speed.</summary>
        public float steerLimit;

        public static Assists For(HandlingMode mode)
        {
            switch (mode)
            {
                case HandlingMode.Arcade: return new Assists { grip = 1.12f, traction = 0.9f, abs = 1f, stability = 0.75f, counterSteer = 0.8f, steerLimit = 1f };
                case HandlingMode.Simulation: return new Assists { grip = 1f, traction = 0.25f, abs = 0.35f, stability = 0.1f, counterSteer = 0.15f, steerLimit = 0.5f };
                default: return new Assists { grip = 1.04f, traction = 0.6f, abs = 0.9f, stability = 0.35f, counterSteer = 0.45f, steerLimit = 0.9f };
            }
        }
    }
}
