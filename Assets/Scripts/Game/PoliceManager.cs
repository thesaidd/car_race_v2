using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>A police car: vehicle, sound and road pilot.</summary>
    public sealed class PoliceUnit
    {
        public readonly Vehicle Car; public readonly CarAudio Audio; public readonly RoadPilot Pilot; public bool Sees;
        public PoliceUnit(Vehicle car, CarAudio audio, RoadNetwork net, int seat) { Car = car; Audio = audio; Pilot = new RoadPilot(net, seat); }
        public void Forget() => Pilot.Forget();
        public void Direct(float dt, Vehicle suspect, float pace) => Car.Input = Pilot.Pursue(dt, Car.Sim, Car.Pose, suspect.Pose, pace);
        public void Goto(float dt, Vector3 goal, float cruise, float pace, float every) => Car.Input = Pilot.Goto(dt, Car.Sim, Car.Pose, goal, cruise, pace, CityScene.Grip, every);
    }

    /// <summary>Spawns units, feeds the rules in <see cref="PoliceBrain"/>, and assigns pursuit, search, patrol and roadblock work.</summary>
    public sealed class PoliceManager : MonoBehaviour
    {
        public readonly PoliceBrain Brain = new PoliceBrain(); public readonly List<PoliceUnit> Units = new List<PoliceUnit>(); private readonly List<PoliceUnit> _block = new List<PoliceUnit>(); private readonly List<GameObject> _blockProps = new List<GameObject>();
        private Vehicle _player; private CityPlan _plan; private Rng _rng = new Rng(77); private PoliceSense _sense; private float _senseTimer, _spawnTimer, _blockTimer, _blockAge; private bool _collided, _hitPolice, _ranRed, _enabled = true; private int _seat; private HalfEdge _lastEdge; private bool _inNode; private float _limit = 14f; private readonly Vector3[] _search = new Vector3[8];
        public bool HasRoadblock => _block.Count > 0;
        public Vector3 RoadblockPos { get; private set; }

        public void Init(Vehicle player, TrafficManager traffic) { _plan = CityPlan.Shared; SetPlayer(player); traffic.PlayerHit += () => _collided = true; }
        public void SetPlayer(Vehicle v) { if (_player != null) _player.Impact -= OnImpact; _player = v; _player.Impact += OnImpact; }
        private void OnDestroy() { if (_player != null) _player.Impact -= OnImpact; }
        private void OnImpact(float dv, Vector3 at, Collider c) { var v = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Vehicle>() : null; if (v != null && v.Spec.id == "polis" && dv > 1.2f) _hitPolice = true; }

        /// <summary>Races run without police.</summary>
        public void SetActive(bool on) { _enabled = on; if (on) return; Clear(); Brain.Reset(); }

        public void Clear() { foreach (var u in Units) Destroy(u.Car.gameObject); Units.Clear(); ClearBlock(); }
        private void ClearBlock() { foreach (var u in _block) Destroy(u.Car.gameObject); _block.Clear(); foreach (var g in _blockProps) Destroy(g); _blockProps.Clear(); }

        public void StartChase(float heat) { Brain.ForceChase(_player.Body.position, heat); _spawnTimer = 0f; for (int i = 0; i < 2 && Units.Count < 2; i++) SpawnUnit(70f, 150f, false); foreach (var u in Units) u.Forget(); _blockTimer = 14f; }

        private bool SpawnUnit(float min, float max, bool hidden)
        {
            Vector3 p = _player.Body.position; for (int t = 0; t < 40; t++)
            {
                var e = _plan.Roads.edges[_rng.Int(_plan.Roads.edges.Count)]; if (e.LanesPerSide == 0) continue; var h = new HalfEdge(e, _rng.Chance(0.5f)); float s = _rng.Range(h.Start + 4f, h.End - 6f); Vector3 at = TrafficSim.LanePoint(h, 0, s); float d = (at - p).magnitude;
                if (d < min || d > max || hidden && Visible(at) || Physics.CheckSphere(at + Vector3.up, 2.6f, 1 << Layers.Vehicle)) continue;
                Vector2 dir = h.At(s).dir; if (Vector2.Dot(MX.XZ(p - at), dir) < 0f) { h = h.Twin; s = e.length - s; at = TrafficSim.LanePoint(h, 0, s); dir = h.At(s).dir; } Units.Add(Make(at, dir)); return true;
            }
            return false;
        }

        private bool Visible(Vector3 at) { var cam = Camera.main; if (cam == null) return false; Vector3 v = cam.WorldToViewportPoint(at + Vector3.up); if (v.z < 0f || v.x < -0.05f || v.x > 1.05f) return false; return !Physics.Linecast(cam.transform.position, at + Vector3.up * 1.2f, Layers.SightMask, QueryTriggerInteraction.Ignore); }

        private PoliceUnit Make(Vector3 at, Vector2 dir)
        {
            var car = Vehicle.Create("polis", CarCatalog.Police, HandlingMode.Balanced, new Color(0.55f, 0.57f, 0.60f), at, dir, "Police " + _seat); car.Sim.WeatherGrip = CityScene.Grip; car.gameObject.AddComponent<CarEffects>().Init(car); var a = car.gameObject.AddComponent<CarAudio>(); a.Init(car, false); return new PoliceUnit(car, a, _plan.Roads, _seat++);
        }

        private void Update()
        {
            if (!_enabled || _player == null || Time.deltaTime <= 0f) return; float dt = Time.deltaTime; Sense(dt); Brain.Tick(dt, _sense); _sense.collided = _sense.hitPolice = _sense.ranRedLight = false;
            Population(dt); bool active = Brain.Active; int phase = Mathf.Repeat(Time.time, 0.5f) < 0.25f ? 0 : 1;
            foreach (var u in Units) { u.Car.Rig.Siren(active ? phase : -1); u.Audio.Siren(Brain.State == PoliceState.Chase); u.Car.Sim.WeatherGrip = CityScene.Grip; }
            foreach (var u in _block) u.Car.Rig.Siren(phase); Roadblock(dt);
        }

        private void FixedUpdate()
        {
            if (!_enabled || _player == null) return; float dt = Time.fixedDeltaTime;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i]; Vector3 me = u.Car.Body.position;
                switch (Brain.State)
                {
                    case PoliceState.Chase:
                        float d = (_player.Body.position - me).magnitude; if (u.Sees && d < 65f) u.Direct(dt, _player, Brain.Pace); else u.Goto(dt, u.Sees ? _player.Body.position : Brain.LastSeen, 52f, Brain.Pace, 0.8f); break;
                    case PoliceState.Search:
                        int k = i % _search.Length; if (_search[k] == Vector3.zero || (_search[k] - me).sqrMagnitude < 400f) { _search[k] = SearchPoint(); u.Forget(); } u.Goto(dt, _search[k], 22f, 0.85f, 3f); break;
                    case PoliceState.Busted: u.Car.Input = new DriveInput { brake = u.Car.Sim.ForwardSpeed > 0.5f ? 1f : 0f, handbrake = true }; break;
                    default: int p = i % _search.Length; if (_search[p] == Vector3.zero || (_search[p] - me).sqrMagnitude < 500f) { _search[p] = Node(); u.Forget(); } u.Goto(dt, _search[p], 11f, 0.7f, 5f); break;
                }
            }
        }

        private Vector3 Node() => MX.XZ(_plan.Roads.nodes[_rng.Int(_plan.Roads.nodes.Count)].pos);
        private Vector3 SearchPoint() { for (int i = 0; i < 20; i++) { Vector3 n = Node(); if ((n - Brain.LastSeen).magnitude < Brain.SearchRadius + 30f) return n; } return Brain.LastSeen; }

        private void Sense(float dt)
        {
            _sense.playerPos = _player.Body.position; _sense.playerSpeed = _player.Body.linearVelocity.magnitude; _sense.collided |= _collided; _sense.hitPolice |= _hitPolice; _collided = _hitPolice = false; RedLight(); _sense.ranRedLight |= _ranRed; _ranRed = false; _sense.speedLimit = _limit;
            _senseTimer -= dt; if (_senseTimer > 0f) return; _senseTimer = 0.12f; bool seen = false; float near = 999f; Vector3 eye = _player.Body.position + Vector3.up * 0.4f;
            foreach (var u in Units) { Look(u, eye, ref seen, ref near); } foreach (var u in _block) Look(u, eye, ref seen, ref near);
            Vector2 q = MX.XZ(_player.Body.position) - CityPlan.DeckCentre; bool deck = Mathf.Abs(q.x) < CityPlan.DeckW * 0.5f && Mathf.Abs(q.y) < CityPlan.DeckD * 0.5f && _player.Body.position.y < CityPlan.DeckH; _sense.hidden = deck && _sense.playerSpeed < 1f; _sense.seen = seen && !_sense.hidden; _sense.nearest = near;
        }

        private static void Look(PoliceUnit u, Vector3 eye, ref bool seen, ref float near)
        {
            Vector3 from = u.Car.Body.position + Vector3.up * 0.9f, d = eye - from; float len = d.magnitude; near = Mathf.Min(near, len);
            // Ahead they see far, to the sides and back only close by.
            float range = Vector3.Dot(u.Car.transform.forward, d / Mathf.Max(0.1f, len)) > 0.2f ? 150f : 45f; u.Sees = len < range && !Physics.Raycast(from, d / Mathf.Max(0.1f, len), len, Layers.SightMask, QueryTriggerInteraction.Ignore); seen |= u.Sees;
        }

        private void RedLight()
        {
            Vector2 p = MX.XZ(_player.Body.position); var h = _plan.Roads.Nearest(p, MX.XZ(_player.transform.forward), out float s, out float lat); _limit = h.edge.SpeedLimit; bool inside = s > h.End && Mathf.Abs(lat) < h.edge.half + 2f;
            if (inside && !_inNode && _lastEdge.edge != null && _lastEdge.Same(h) && h.To.signal && _player.Sim.ForwardSpeed > 5f && Signals.State(h.To.id, Signals.PhaseOf(h.To, h.Twin), TrafficManager.Clock) == LightColor.Red) _ranRed = true;
            _inNode = inside; _lastEdge = h;
        }

        private void Population(float dt)
        {
            _spawnTimer -= dt; if (_spawnTimer > 0f) return; _spawnTimer = Brain.Active ? 2.5f : 4f; Vector3 p = _player.Body.position;
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                var u = Units[i]; float d = (u.Car.Body.position - p).magnitude; bool down = u.Car.transform.up.y < 0.4f || u.Car.Body.position.y < -9f;
                if (d > 420f || down && !Visible(u.Car.Body.position) || Units.Count > Brain.WantedUnits && d > 90f && !Visible(u.Car.Body.position)) { Destroy(u.Car.gameObject); Units.RemoveAt(i); }
            }
            if (Units.Count < Brain.WantedUnits) SpawnUnit(Brain.Active ? 110f : 120f, Brain.Active ? 260f : 320f, true);
        }

        private void Roadblock(float dt)
        {
            if (_block.Count > 0) { _blockAge += dt; Vector3 to = RoadblockPos - _player.Body.position; bool passed = to.magnitude > 90f && Vector3.Dot(to, _player.Body.linearVelocity) < 0f; if (_blockAge > 45f || passed || !Brain.Active) ClearBlock(); return; }
            _blockTimer -= dt; if (!Brain.Roadblocks || _blockTimer > 0f || _player.Sim.ForwardSpeed < 12f) return; _blockTimer = 6f;
            // Two junctions ahead of the suspect, out of view when it is set up, always with a gap to drive through.
            var h = _plan.Roads.Nearest(MX.XZ(_player.Body.position), MX.XZ(_player.Body.linearVelocity), out _, out _); HalfEdge best = default; float score = -2f;
            foreach (var a in h.To.arms) { if (a.edge == h.edge || a.edge.LanesPerSide == 0) continue; float k = Vector2.Dot(a.At(a.Start).dir, h.At(h.End).dir); if (k > score) { score = k; best = a; } }
            if (best.edge == null || best.edge.kind == RoadKind.Tunnel) return; var r = best.At(Mathf.Lerp(best.Start, best.End, 0.72f)); Vector3 at = MX.XZ(r.pos, r.y); float d = (at - _player.Body.position).magnitude; if (d < 90f || Visible(at)) return;
            Vector2 right = MX.Right(r.dir); float half = best.edge.half, gap = 5f, side = _rng.Chance(0.5f) ? 1f : -1f; RoadblockPos = at; _blockAge = 0f; _blockTimer = 38f; int n = half > 6f ? 2 : 1;
            for (int i = 0; i < n; i++) { Vector2 q = r.pos + right * (side * (half - gap - 2.4f - i * 5.2f)); if (Mathf.Abs(Vector2.Dot(q - r.pos, right)) > half - 1.5f) continue; var u = Make(MX.XZ(q, r.y), (right * side + r.dir * 0.25f).normalized); u.Car.Hold = true; _block.Add(u); }
            var prefab = GameAssets.Instance.barrier; if (prefab != null) { var b = Instantiate(prefab, MX.XZ(r.pos - right * (side * (half - 1.6f)) - r.dir * 3f, r.y), MX.Yaw(MX.XZ(r.dir)), transform); _blockProps.Add(b); }
        }
    }
}
