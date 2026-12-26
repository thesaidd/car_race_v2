using System;
using UnityEngine;

namespace GeceHatti.Core
{
    public struct GroundHit
    {
        public float distance;
        public Vector3 point, normal;
        /// <summary>Grip multiplier of the surface before weather.</summary>
        public float grip;
    }

    /// <summary>What the simulation needs from the physics engine. Unity implements it with Rigidbody and Physics.Raycast.</summary>
    public interface IVehicleBody
    {
        Vector3 Position { get; }
        Quaternion Rotation { get; }
        Vector3 Velocity { get; }
        Vector3 AngularVelocity { get; }
        void AddForceAt(Vector3 force, Vector3 point);
        void AddTorque(Vector3 torque);
        bool Raycast(Vector3 origin, Vector3 direction, float length, out GroundHit hit);
    }

    public struct DriveInput
    {
        public float throttle, brake, steer;
        public bool handbrake, nitro;
        /// <summary>The steer value is a digital key, so smoothing and speed limits are stronger.</summary>
        public bool digitalSteer;
    }

    public sealed class WheelState
    {
        public Vector3 localMount;
        public bool front, left, grounded;
        public float compression, load, spin, angle, steer;
        /// <summary>Combined slip where 1 is the grip peak. Above 1 the tyre slides.</summary>
        public float slip;
        public float slipLong, slipLat;
        public float surfaceGrip = 1f;
        public Vector3 contact, normal = Vector3.up;
        public bool absActive;
        internal float brakeScale = 1f;
    }

    /// <summary>
    /// Raycast-suspension vehicle. Weight transfer, understeer, oversteer and drifting are results of
    /// per-wheel load and a combined slip curve; the assists only shape inputs and add a bounded yaw moment.
    /// Local frame: x right, y up, z forward. Body origin is the centre of mass.
    /// </summary>
    public sealed class VehicleSim
    {
        private const int WheelSubSteps = 4;
        private const float RestCompression = 0.45f;

        public readonly CarSpec Spec;
        public Assists Assists;
        public readonly WheelState[] Wheels = new WheelState[4];
        public bool ManualGearbox;
        /// <summary>Weather grip: 1 dry, about 0.8 in rain.</summary>
        public float WeatherGrip = 1f;
        /// <summary>Engine output multiplier, used for damage and AI pacing.</summary>
        public float PowerScale = 1f;
        public float GripScale = 1f;
        public bool EngineOn = true;

        public float Rpm { get; private set; }
        /// <summary>-1 reverse, 0 neutral while shifting never shown, 1.. forward.</summary>
        public int Gear { get; private set; } = 1;
        public float Nitro { get; private set; } = 1f;
        public bool NitroActive { get; private set; }
        public float Steer { get; private set; }
        public float SteerInput { get; private set; }
        public float ForwardSpeed { get; private set; }
        public float SpeedKmh => Math.Abs(ForwardSpeed) * MX.Kmh;
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool Shifting => _shift > 0f;
        public bool TractionActive { get; private set; }
        public bool AbsActive { get; private set; }
        /// <summary>Angle between heading and travel (rad). Positive when the car slides to its right.</summary>
        public float DriftAngle { get; private set; }
        public int GroundedWheels { get; private set; }
        /// <summary>Limiter bounce or upshift event, consumed by effects for exhaust pops.</summary>
        public int BackfireCount { get; private set; }

        private readonly float _springF, _springR, _dampF, _dampR, _mountY;
        private readonly float[] _spin0 = new float[4];
        private float _shift, _shiftHold, _reverseHold, _tc = 1f;

        public VehicleSim(CarSpec spec, HandlingMode mode)
        {
            Spec = spec;
            Assists = Assists.For(mode);
            float front = spec.wheelbase * (1f - spec.frontWeight), rear = -spec.wheelbase * spec.frontWeight;
            float mf = spec.mass * spec.frontWeight * 0.5f, mr = spec.mass * (1f - spec.frontWeight) * 0.5f;
            _springF = mf * Sq(2f * Mathf.PI * spec.springHzFront);
            _springR = mr * Sq(2f * Mathf.PI * spec.springHzRear);
            _dampF = 2f * spec.dampRatio * (float)Math.Sqrt(_springF * mf);
            _dampR = 2f * spec.dampRatio * (float)Math.Sqrt(_springR * mr);
            // Mount is the top of travel. At rest the static sag puts the CoM at comHeight.
            _mountY = 0f;
            for (int i = 0; i < 4; i++)
            {
                bool f = i < 2, l = (i & 1) == 0;
                float sag = StaticSag(f);
                float y = -spec.comHeight + spec.wheelRadius + (spec.travel - sag);
                Wheels[i] = new WheelState { front = f, left = l, localMount = new Vector3((l ? -0.5f : 0.5f) * spec.track, y + _mountY, f ? front : rear), compression = sag };
            }
            Rpm = spec.idleRpm;
        }

        private static float Sq(float x) => x * x;

        private float StaticSag(bool front)
        {
            float m = Spec.mass * (front ? Spec.frontWeight : 1f - Spec.frontWeight) * 0.5f;
            return m * MX.G / (front ? _springF : _springR);
        }

        public void Reset()
        {
            Gear = 1; Rpm = Spec.idleRpm; Steer = 0f; SteerInput = 0f; _shift = 0f; _tc = 1f; NitroActive = false; _reverseHold = 0f;
            foreach (var w in Wheels) { w.spin = 0f; w.slip = 0f; w.brakeScale = 1f; w.compression = StaticSag(w.front); }
        }

        public void SetSpeed(float forward)
        {
            foreach (var w in Wheels) w.spin = forward / Spec.wheelRadius;
            Gear = 1;
            while (Gear < Spec.gears.Length && RpmAt(forward, Gear) > Spec.redline * 0.8f) Gear++;
        }

        public void AddNitro(float amount) => Nitro = Mathf.Clamp01(Nitro + amount);

        public void ShiftUp() { if (ManualGearbox && _shift <= 0f && Gear < Spec.gears.Length) StartShift(Gear < 0 ? 1 : Gear + 1); }

        public void ShiftDown()
        {
            if (!ManualGearbox || _shift > 0f) return;
            if (Gear > 1 && RpmAt(ForwardSpeed, Gear - 1) < Spec.redline * 1.03f) StartShift(Gear - 1);
            else if (Gear == 1 && ForwardSpeed < 1.5f) StartShift(-1);
        }

        private void StartShift(int gear)
        {
            if (gear > Gear && Gear > 0 && Throttle > 0.7f && Rpm > Spec.redline * 0.8f) BackfireCount++;
            Gear = gear; _shift = Spec.shiftTime; _shiftHold = 0.45f;
        }

        public float Ratio(int gear) => (gear < 0 ? -Spec.reverseGear : Spec.gears[gear - 1]) * Spec.finalDrive;
        private float RpmAt(float speed, int gear) => Math.Abs(speed / Spec.wheelRadius * Ratio(gear)) * 9.5493f;

        /// <summary>Largest useful steering lock at a speed: Ackermann angle for the available grip plus the peak slip angle.</summary>
        public float UsefulLock(float speed)
        {
            float v2 = Math.Max(speed * speed, 1f);
            float lat = Spec.gripFront * Assists.grip * WeatherGrip * MX.G;
            float useful = (float)Math.Atan(Spec.wheelbase * lat / v2) + Spec.peakAngle * 1.05f;
            return Mathf.Lerp(Spec.maxSteer, Math.Min(Spec.maxSteer, useful), Assists.steerLimit);
        }

        public void Step(float dt, IVehicleBody body, DriveInput input)
        {
            Quaternion rot = body.Rotation;
            Vector3 pos = body.Position, vel = body.Velocity, ang = body.AngularVelocity;
            Vector3 up = rot * Vector3.up, fwd = rot * Vector3.forward, right = rot * Vector3.right;
            ForwardSpeed = Vector3.Dot(vel, fwd);
            float side = Vector3.Dot(vel, right);
            float planar = (float)Math.Sqrt(ForwardSpeed * ForwardSpeed + side * side);
            DriftAngle = planar > 3f ? (float)Math.Atan2(side, Math.Abs(ForwardSpeed)) : 0f;

            ResolvePedals(dt, input);
            UpdateSteering(dt, input, planar);
            Suspension(dt, body, pos, rot, up, vel, ang);
            float driveTorque = Powertrain(dt, input);
            TiresAndWheels(dt, body, vel, ang, pos, rot, driveTorque, input);
            Aero(body, vel, fwd, up, planar);
            Stability(dt, body, up, ang, planar);
        }

        private void ResolvePedals(float dt, DriveInput input)
        {
            float t = Mathf.Clamp01(input.throttle), b = Mathf.Clamp01(input.brake);
            if (!EngineOn) { t = 0f; }
            if (ManualGearbox)
            {
                Throttle = t; Brake = b;
                return;
            }
            // Automatic: holding brake at standstill selects reverse, throttle selects forward again.
            if (Gear > 0)
            {
                _reverseHold = b > 0.1f && t < 0.1f && ForwardSpeed < 0.8f ? _reverseHold + dt : 0f;
                if (_reverseHold > 0.18f) { Gear = -1; _shift = Spec.shiftTime; }
            }
            else if (t > 0.1f && ForwardSpeed > -1.2f) { Gear = 1; _shift = Spec.shiftTime * 0.5f; }
            if (Gear > 0) { Throttle = t; Brake = b; }
            else { Throttle = ForwardSpeed > 1.5f ? 0f : b; Brake = Math.Max(t, ForwardSpeed > 1.5f ? b : 0f); }
        }

        private void UpdateSteering(float dt, DriveInput input, float speed)
        {
            float target = Mathf.Clamp(input.steer, -1f, 1f);
            if (input.digitalSteer)
            {
                // Quick to centre, slightly slower to build at speed: precise without feeling delayed.
                bool centring = Math.Abs(target) < 0.01f || Math.Sign(target) != Math.Sign(SteerInput) && Math.Abs(SteerInput) > 0.02f;
                float rate = centring ? 7.5f : Mathf.Lerp(4.6f, 2.9f, MX.Smooth(10f, 55f, speed));
                SteerInput = MX.MoveTo(SteerInput, target, rate * dt);
            }
            else SteerInput = MX.Damp(SteerInput, target, 22f, dt);

            float limit = UsefulLock(speed);
            float wanted = SteerInput * limit;
            // Counter-steer help points the front wheels along the direction of travel during a slide.
            if (Assists.counterSteer > 0f && ForwardSpeed > 6f)
            {
                float slide = Mathf.Clamp(DriftAngle, -Spec.maxSteer, Spec.maxSteer);
                float beyond = Math.Sign(slide) * Math.Max(0f, Math.Abs(slide) - 0.05f);
                wanted += beyond * Assists.counterSteer;
            }
            wanted = Mathf.Clamp(wanted, -Spec.maxSteer, Spec.maxSteer);
            Steer = MX.MoveTo(Steer, wanted, 6.5f * dt);
            // Ackermann geometry
            float tan = (float)Math.Tan(Steer);
            for (int i = 0; i < 2; i++)
            {
                float s = Wheels[i].left ? 1f : -1f;
                Wheels[i].steer = (float)Math.Atan(tan * Spec.wheelbase / (Spec.wheelbase + s * tan * Spec.track * 0.5f));
            }
        }

        private void Suspension(float dt, IVehicleBody body, Vector3 pos, Quaternion rot, Vector3 up, Vector3 vel, Vector3 ang)
        {
            GroundedWheels = 0;
            float reach = Spec.travel + Spec.wheelRadius;
            for (int i = 0; i < 4; i++)
            {
                var w = Wheels[i];
                Vector3 mount = pos + rot * w.localMount;
                // Start above the mount so a compressed wheel never begins below the road.
                if (body.Raycast(mount + up * 0.25f, -up, reach + 0.25f, out GroundHit hit) && Vector3.Dot(hit.normal, up) > 0.35f)
                {
                    w.grounded = true; GroundedWheels++;
                    w.compression = Mathf.Clamp(reach - (hit.distance - 0.25f), 0f, Spec.travel + 0.08f);
                    w.contact = hit.point; w.normal = hit.normal; w.surfaceGrip = hit.grip;
                }
                else { w.grounded = false; w.compression = MX.MoveTo(w.compression, 0f, dt * 2f); w.load = 0f; }
            }
            for (int i = 0; i < 4; i++)
            {
                var w = Wheels[i];
                if (!w.grounded) continue;
                var other = Wheels[i ^ 1];
                float k = w.front ? _springF : _springR, c = w.front ? _dampF : _dampR;
                Vector3 pv = vel + Vector3.Cross(ang, w.contact - pos);
                // Rate from contact velocity instead of finite differences: no spikes on mesh seams.
                float rate = -Vector3.Dot(pv, w.normal);
                float force = k * w.compression + c * (rate > 0f ? 0.85f : 1.25f) * rate;
                float bump = w.compression - Spec.travel * 0.82f;
                if (bump > 0f) force += k * 6f * bump;
                force += (w.front ? Spec.antiRollFront : Spec.antiRollRear) * (w.compression - (other.grounded ? other.compression : 0f));
                w.load = Mathf.Clamp(force, 0f, Spec.mass * MX.G * 2.2f);
                body.AddForceAt(w.normal * w.load, w.contact);
            }
        }

        private float Powertrain(float dt, DriveInput input)
        {
            float ratio = Ratio(Gear);
            float spin = 0f, n = 0f;
            for (int i = 0; i < 4; i++) if (Driven(i)) { float share = TorqueShare(i); spin += Wheels[i].spin * share; n += share; }
            spin /= n;
            float wheelRpm = spin * ratio * 9.5493f;
            // Clutch slip near standstill lets the engine sit in its torque band while launching.
            float launch = Mathf.Lerp(Spec.idleRpm, Spec.redline * 0.5f, Throttle);
            float coupled = Math.Max(wheelRpm, 0f);
            float target = _shift > 0f ? Rpm : Math.Max(coupled, coupled < launch ? Mathf.Lerp(launch, coupled, MX.Smooth(0f, launch, coupled)) : 0f);
            target = Mathf.Clamp(target, EngineOn ? Spec.idleRpm : 0f, Spec.redline * 1.04f);
            Rpm = MX.Damp(Rpm, target, 28f, dt);

            _shiftHold -= dt;
            float torque = 0f;
            if (_shift > 0f) _shift -= dt;
            else
            {
                bool limiter = coupled > Spec.redline;
                if (Throttle > 0.01f && !limiter) torque = Spec.Torque(Rpm) * Throttle * PowerScale;
                else if (coupled > Spec.idleRpm * 1.2f) torque = -Spec.engineBrake * (0.4f + 0.6f * coupled / Spec.redline);
                if (limiter && Throttle > 0.5f && _shiftHold < 0f) { BackfireCount++; _shiftHold = 0.12f; }
            }

            bool wantNitro = input.nitro && Gear > 0 && Throttle > 0.2f && EngineOn && ForwardSpeed > 4f;
            NitroActive = wantNitro && (NitroActive ? Nitro > 0f : Nitro > 0.06f);
            if (NitroActive)
            {
                Nitro = Math.Max(0f, Nitro - dt / Spec.nitroSeconds);
                if (_shift <= 0f) torque += Spec.nitroForce * Spec.wheelRadius / Math.Abs(ratio);
            }
            else if (ForwardSpeed > 8f)
            {
                float slide = Math.Abs(DriftAngle) > 0.2f && GroundedWheels > 2 ? 0.055f : 0f;
                Nitro = Math.Min(1f, Nitro + dt * (0.012f + slide));
            }

            if (!ManualGearbox && Gear > 0 && _shift <= 0f && _shiftHold < 0f) AutoShift();
            return torque * ratio;
        }

        private void AutoShift()
        {
            float road = RpmAt(ForwardSpeed, Gear);
            float upAt = Mathf.Lerp(Spec.redline * 0.55f, Spec.redline * 0.965f, Throttle);
            // Uses road speed, so wheelspin does not cause a hunting gearbox.
            if (Gear < Spec.gears.Length && road > upAt) { StartShift(Gear + 1); return; }
            if (Gear > 1)
            {
                float below = RpmAt(ForwardSpeed, Gear - 1);
                float downAt = Mathf.Lerp(Spec.redline * 0.42f, Spec.redline * 0.82f, Throttle);
                if (below < downAt) StartShift(Gear - 1);
            }
        }

        private bool Driven(int i) => Spec.drivetrain == Drivetrain.Awd || (Spec.drivetrain == Drivetrain.Fwd) == (i < 2);
        private float TorqueShare(int i) => Spec.drivetrain != Drivetrain.Awd ? 0.5f : 0.5f * (i < 2 ? Spec.frontTorque : 1f - Spec.frontTorque);

        /// <summary>Normalised grip over combined slip: linear rise, rounded peak at 1, gentle fall to slideGrip.</summary>
        public static float SlipCurve(float s, float slide)
        {
            if (s < 1f) return s * (1.5f - 0.5f * s * s);
            float t = MX.Smooth(1f, 5f, s);
            return Mathf.Lerp(1f, slide, t);
        }

        private void TiresAndWheels(float dt, IVehicleBody body, Vector3 vel, Vector3 ang, Vector3 pos, Quaternion rot, float driveTorque, DriveInput input)
        {
            float refLoad = Spec.mass * MX.G * 0.25f;
            float r = Spec.wheelRadius, sub = dt / WheelSubSteps;
            float ratio = Math.Abs(Ratio(Gear));
            AbsActive = false; TractionActive = false;

            // Traction control works on the worst driven wheel, slower than a real unit so that some slip stays visible.
            float worst = 0f;
            for (int i = 0; i < 4; i++) if (Driven(i) && Wheels[i].grounded) worst = Math.Max(worst, Wheels[i].slipLong * Math.Sign(Gear));
            float allowed = Spec.peakSlip * Mathf.Lerp(3.2f, 1.15f, Assists.traction);
            if (Assists.traction > 0f && Throttle > 0.05f && worst > allowed && !input.handbrake)
            {
                TractionActive = true;
                _tc = Math.Max(1f - 0.85f * Assists.traction, _tc - dt * 9f * Math.Min(1f, (worst - allowed) / Spec.peakSlip));
            }
            else _tc = Math.Min(1f, _tc + dt * 3.5f);
            if (driveTorque * Gear > 0f) driveTorque *= _tc;

            for (int i = 0; i < 4; i++) _spin0[i] = Wheels[i].spin;
            for (int i = 0; i < 4; i++)
            {
                var w = Wheels[i];
                bool driven = Driven(i);
                float inertia = 0.5f * 22f * r * r;
                float torque = 0f;
                if (driven)
                {
                    float share = TorqueShare(i);
                    torque = driveTorque * share;
                    if (_shift <= 0f) inertia += Spec.engineInertia * ratio * ratio * share * 0.5f;
                    // Limited slip differential across the axle.
                    // Spins are read from the start of the step: updating wheel by wheel would pull the car to one side.
                    float diff = _spin0[i ^ 1] - _spin0[i];
                    torque += Mathf.Clamp(diff * 260f * Spec.diffLock, -900f * Spec.diffLock, 900f * Spec.diffLock);
                }

                float brake = Brake * Spec.brakeTorque * (w.front ? Spec.brakeBias : 1f - Spec.brakeBias) * 0.5f;
                w.absActive = false;
                if (Assists.abs > 0f && Brake > 0.05f && w.grounded && Math.Abs(ForwardSpeed) > 3f)
                {
                    float lockSlip = -w.slipLong * Math.Sign(ForwardSpeed);
                    float limit = Spec.peakSlip * Mathf.Lerp(3f, 1.1f, Assists.abs);
                    if (lockSlip > limit) { w.brakeScale = Math.Max(0.12f, w.brakeScale - dt * 14f); w.absActive = true; AbsActive = true; }
                    else w.brakeScale = Math.Min(1f, w.brakeScale + dt * 7f);
                    brake *= Mathf.Lerp(1f, w.brakeScale, Assists.abs);
                }
                else w.brakeScale = 1f;
                if (input.handbrake && !w.front) brake += Spec.handbrakeTorque * 0.5f;
                brake += 6f + (w.grounded ? 0.012f * w.load * r : 0f); // rolling resistance

                if (!w.grounded)
                {
                    w.spin += torque / inertia * dt;
                    w.spin = MX.MoveTo(w.spin, 0f, brake / inertia * dt);
                    w.slip = w.slipLat = w.slipLong = 0f;
                    w.angle += w.spin * dt;
                    continue;
                }

                Quaternion wr = w.front ? rot * MX.AxisAngle(Vector3.up, w.steer) : rot;
                Vector3 f = wr * Vector3.forward;
                f = (f - w.normal * Vector3.Dot(f, w.normal)).normalized;
                Vector3 side = Vector3.Cross(w.normal, f);
                Vector3 pv = vel + Vector3.Cross(ang, w.contact - pos);
                float vx = Vector3.Dot(pv, f), vy = Vector3.Dot(pv, side);

                // Load sensitivity: doubling the load gives less than double the grip, so weight transfer costs grip.
                float loadLoss = Mathf.Clamp(1f - 0.09f * (w.load / refLoad - 1f), 0.72f, 1.12f);
                float mu = (w.front ? Spec.gripFront : Spec.gripRear) * Assists.grip * GripScale * WeatherGrip * w.surfaceGrip * loadLoss;
                float cap = mu * w.load;
                float lat = (float)Math.Atan2(vy, Math.Max(Math.Abs(vx), 3f)) / Spec.peakAngle;

                float fxSum = 0f, fySum = 0f, k = 0f, sx = 0f;
                for (int s = 0; s < WheelSubSteps; s++)
                {
                    float surf = w.spin * r;
                    float den = Math.Max(Math.Max(Math.Abs(vx), Math.Abs(surf) * 0.5f), 3f);
                    sx = (surf - vx) / den;
                    float nx = sx / Spec.peakSlip;
                    k = (float)Math.Sqrt(nx * nx + lat * lat);
                    float g = k > 1e-4f ? SlipCurve(k, Spec.slideGrip) / k : 1.5f;
                    float fx = cap * g * nx, fy = -cap * g * lat;
                    // Semi-implicit spin update; the tyre is far too stiff for an explicit one.
                    float stiff = cap * g / (Spec.peakSlip * den) * r * r;
                    float old = w.spin;
                    w.spin += sub * (torque - fx * r) / (inertia + sub * stiff);
                    float stop = brake * sub / (inertia + sub * stiff);
                    w.spin = MX.MoveTo(w.spin, 0f, stop);
                    // Force consistent with the averaged spin over the sub step
                    fxSum += fx + cap * g / Spec.peakSlip / den * r * (w.spin - old) * 0.5f;
                    fySum += fy;
                }
                float fxT = Mathf.Clamp(fxSum / WheelSubSteps, -cap, cap), fyT = fySum / WheelSubSteps;
                w.slip = k; w.slipLong = sx; w.slipLat = lat * Spec.peakAngle;
                w.angle += w.spin * dt;

                // Lateral force acts slightly above the contact patch: keeps roll believable without tipping over on kerbs.
                body.AddForceAt(f * fxT + side * fyT, w.contact + w.normal * (Spec.comHeight * 0.18f));
            }
        }

        private void Aero(IVehicleBody body, Vector3 vel, Vector3 fwd, Vector3 up, float planar)
        {
            float speed = vel.magnitude;
            Vector3 pos = body.Position;
            body.AddForceAt(vel * (-0.6125f * Spec.dragArea * speed), pos);
            if (GroundedWheels == 0) return;
            float q = 0.6125f * planar * planar;
            body.AddForceAt(up * (-q * Spec.downforceFront), pos + fwd * (Spec.wheelbase * (1f - Spec.frontWeight)));
            body.AddForceAt(up * (-q * Spec.downforceRear), pos - fwd * (Spec.wheelbase * Spec.frontWeight));
        }

        private void Stability(float dt, IVehicleBody body, Vector3 up, Vector3 ang, float speed)
        {
            float yaw = Vector3.Dot(ang, up);
            float inertia = Spec.mass * Spec.wheelbase * Spec.wheelbase * 0.25f;
            if (GroundedWheels >= 3 && Assists.stability > 0f && speed > 5f && ForwardSpeed > 0f)
            {
                // Compare with the yaw rate a neutral car would have; correct only beyond a margin so slides stay possible.
                float wanted = speed * (float)Math.Tan(Mathf.Clamp(SteerInput * UsefulLock(speed), -0.5f, 0.5f)) / Spec.wheelbase;
                float max = Spec.gripRear * Assists.grip * WeatherGrip * MX.G / speed;
                wanted = Mathf.Clamp(wanted, -max, max);
                float error = wanted - yaw;
                float margin = Mathf.Lerp(0.9f, 0.25f, Assists.stability);
                float excess = Math.Sign(error) * Math.Max(0f, Math.Abs(error) - margin);
                float slide = MX.Smooth(0.25f, 0.9f, Math.Abs(DriftAngle));
                body.AddTorque(up * (Mathf.Clamp(excess, -1.5f, 1.5f) * inertia * Assists.stability * (3f + 4f * slide)));
            }
            if (GroundedWheels >= 2 && Assists.stability > 0f && speed > 4f)
            {
                // Drift cap: holds a slide near a controllable angle instead of letting it become a spin.
                float over = Math.Abs(DriftAngle) - Mathf.Lerp(1.05f, 0.6f, Assists.stability);
                if (over > 0f && ForwardSpeed > 0f)
                {
                    float dir = Math.Sign(DriftAngle);
                    float growing = Math.Max(0f, -yaw * dir);
                    float gain = Mathf.Clamp01(Assists.stability * 1.6f) * MX.Smooth(4f, 10f, speed);
                    body.AddTorque(up * (dir * inertia * gain * (over * 26f + growing * 5f * Mathf.Clamp01(over * 6f))));
                }
            }
            if (GroundedWheels == 0)
            {
                // Mild self-righting in the air: jumps land on the wheels.
                Vector3 tilt = Vector3.Cross(up, Vector3.up);
                body.AddTorque(tilt * (inertia * 2.2f) - ang * (inertia * 0.6f));
            }
        }

        /// <summary>Principal inertia of the body used by both Unity and the headless tests.</summary>
        public Vector3 InertiaTensor()
        {
            Vector3 s = Spec.bodySize; float m = Spec.mass / 12f;
            return new Vector3(m * (s.y * s.y + s.z * s.z) * 0.95f, m * (s.x * s.x + s.z * s.z) * 0.95f, m * (s.x * s.x + s.y * s.y) * 1.2f);
        }
    }
}
