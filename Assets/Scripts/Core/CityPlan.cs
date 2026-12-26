using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    public enum PropKind { StreetLamp, TrafficLight, Barrier, Bollard, SignNoEntry, SignCurve, SignParking, SignTunnel, Container, Pallet, Drum, TunnelLamp, BridgeTower, ParkingMarker, Bench, Tree, Dumpster, Crane, AcUnit, WaterTank, Antenna }

    public struct PropSpot
    {
        public PropKind kind; public Vector3 pos; public float yaw; public float scale; public int variant;
        /// <summary>Junction and signal phase for traffic lights.</summary>
        public int node, phase;
    }

    public sealed class Building
    {
        public Vector2 centre, axis; // axis = facade direction (along the street)
        public float width, depth, height; public int style; public bool shop, landmark; public uint seed;
        public Vector2 Front => -MX.Right(axis);
    }

    public sealed class ParkingSpot { public int id; public string area = ""; public Vector3 pos; public Vector2 dir; public float length = 6.6f, width = 2.7f; }

    public enum MarkerKind { Race, TimeTrial, Police, Garage }
    public sealed class ActivityMarker { public MarkerKind kind; public Vector3 pos; public Vector2 dir; public string title = ""; }

    /// <summary>
    /// The Neon Merkez district: roads, blocks, buildings, props and activity points.
    /// Everything is derived from this one description, so the scene, traffic, AI, minimap and tests always agree.
    /// </summary>
    public sealed class CityPlan
    {
        public const float KerbHeight = 0.14f, WaterY = -4.2f, StreetWall = 4.2f;

        public readonly RoadNetwork Roads = new RoadNetwork();
        public readonly List<RoadFace> Blocks = new List<RoadFace>();
        public RoadFace Canal, Outside;
        public readonly List<Building> Buildings = new List<Building>();
        public readonly List<PropSpot> Props = new List<PropSpot>();
        public readonly List<ParkingSpot> Parking = new List<ParkingSpot>();
        public readonly List<ActivityMarker> Markers = new List<ActivityMarker>();
        public readonly Course Track;
        public readonly string[] TrackLoop = { "B1", "V", "B2", "B3", "C3", "D3", "E3", "F3", "F2", "F1", "E1", "D1", "Y", "D0", "B0", "A0", "A1" };

        /// <summary>Open parking garage with a roof deck, in the west block of the centre.</summary>
        public static readonly Vector2 DeckCentre = new Vector2(-203f, 88f);
        public const float DeckW = 44f, DeckD = 36f, DeckH = 3.9f, RampW = 7f;
        public static readonly Vector2 WorkshopCentre = new Vector2(-95f, -247f);
        public static readonly Vector2 ContainerYard = new Vector2(168f, -300f);

        private static CityPlan _shared;
        /// <summary>Cached instance: the plan is immutable and deterministic.</summary>
        public static CityPlan Shared => _shared ?? (_shared = new CityPlan());

        public CityPlan()
        {
            DefineRoads();
            foreach (var f in Roads.Faces())
            {
                if (f.outer) Outside = f;
                else if (f.Contains(new Vector2(60f, -158f))) Canal = f;
                else Blocks.Add(f);
            }
            Track = new Course(Roads, TrackLoop, 34f, 9);
            PlaceBuildings();
            PlaceProps();
            PlaceParking();
            PlaceMarkers();
        }

        private void DefineRoads()
        {
            var r = Roads; const float big = 13f;
            r.Node("A0", -335, 330, 20); r.Node("A1", -150, 355, big); r.Node("A2", 60, 355); r.Node("A3", 260, 330, 12);
            r.Node("B0", -360, 190, big); r.Node("X", -255, 188); r.Node("B1", -150, 190, big, true); r.Node("V", -45, 190, 3); r.Node("B2", 60, 190, 8, true); r.Node("B3", 290, 172, 17);
            r.Node("W", -255, 40); r.Node("C1", -150, 40, 7, true); r.Node("P", -45, 40, 3); r.Node("C2", 60, 40, 7, true); r.Node("C3", 305, 20, 9, true);
            r.Node("D0", -355, -108, 18); r.Node("Y", -255, -105); r.Node("D1", -150, -100, 12, true); r.Node("Q", -45, -100, 3); r.Node("D2", 60, -100, 7, true); r.Node("D3", 290, -118, 10);
            r.Node("E1", -150, -218, 9); r.Node("E2", 60, -218, 7); r.Node("E3", 275, -226, 10);
            r.Node("F1", -150, -380, 18); r.Node("F2", 60, -392, 9); r.Node("F3", 268, -385, 18);

            r.Edge("B0", "X", RoadKind.Boulevard, "Merkez Bulvarı"); r.Edge("X", "B1", RoadKind.Boulevard, "Merkez Bulvarı");
            r.Edge("B1", "V", RoadKind.Boulevard, "Merkez Bulvarı"); r.Edge("V", "B2", RoadKind.Boulevard, "Merkez Bulvarı");
            r.Edge("B2", "B3", RoadKind.Boulevard, "Kristal Bulvarı", -11f);
            r.Edge("B3", "C3", RoadKind.Boulevard, "Doğu Yolu", -5f); r.Edge("C3", "D3", RoadKind.Boulevard, "Doğu Yolu", -4f);
            r.Edge("D3", "E3", RoadKind.Bridge, "Neon Köprü"); r.Edge("D1", "E1", RoadKind.Bridge, "Batı Köprüsü");
            r.Edge("E3", "F3", RoadKind.Industrial, "Liman Yolu", -6f); r.Edge("F3", "F2", RoadKind.Industrial, "Rıhtım Caddesi", -7f);
            r.Edge("F2", "F1", RoadKind.Industrial, "Rıhtım Caddesi", -5f); r.Edge("F1", "E1", RoadKind.Industrial, "Atölye Yolu", -5f);
            r.Edge("D1", "Y", RoadKind.Boulevard, "Kanal Bulvarı"); r.Edge("Y", "D0", RoadKind.Boulevard, "Kanal Bulvarı");
            r.Edge("D0", "B0", RoadKind.Tunnel, "Batı Tüneli", -6f);
            r.Edge("B0", "A0", RoadKind.Boulevard, "Tepe Yolu", -4f); r.Edge("A0", "A1", RoadKind.Boulevard, "Tepe Yolu", -8f);
            r.Edge("A1", "B1", RoadKind.Boulevard, "Meydan Yolu");
            r.Edge("A1", "A2", RoadKind.Street, "Kuzey Sokağı"); r.Edge("A2", "A3", RoadKind.Street, "Kuzey Sokağı"); r.Edge("A3", "B3", RoadKind.Street, "Kristal Sokağı");
            r.Edge("A2", "B2", RoadKind.Street, "Plak Sokağı"); r.Edge("B1", "C1", RoadKind.Street, "Meydan Sokağı"); r.Edge("B2", "C2", RoadKind.Street, "Saat Sokağı");
            r.Edge("X", "W", RoadKind.Street, "Otopark Sokağı"); r.Edge("W", "Y", RoadKind.Street, "Otopark Sokağı"); r.Edge("W", "C1", RoadKind.Street, "Çarşı Caddesi");
            r.Edge("C1", "P", RoadKind.Street, "Çarşı Caddesi"); r.Edge("P", "C2", RoadKind.Street, "Çarşı Caddesi"); r.Edge("C2", "C3", RoadKind.Street, "Çarşı Caddesi", 6f);
            r.Edge("C1", "D1", RoadKind.Street, "Kanal Sokağı"); r.Edge("C2", "D2", RoadKind.Street, "Saat Sokağı");
            r.Edge("D1", "Q", RoadKind.Street, "Kanal Boyu"); r.Edge("Q", "D2", RoadKind.Street, "Kanal Boyu"); r.Edge("D2", "D3", RoadKind.Street, "Kanal Boyu");
            r.Edge("E1", "E2", RoadKind.Street, "Sanayi Caddesi"); r.Edge("E2", "E3", RoadKind.Street, "Sanayi Caddesi"); r.Edge("E2", "F2", RoadKind.Street, "Konteyner Yolu");
            r.Edge("V", "P", RoadKind.Alley, "Neon Pasajı"); r.Edge("P", "Q", RoadKind.Alley, "Kanal Geçidi");
            r.Build();
        }

        public bool Industrial(Vector2 p) => p.y < -200f;

        // ---------------------------------------------------------------- buildings

        private readonly List<(Vector2 c, Vector2 ax, float hw, float hd)> _reserved = new List<(Vector2, Vector2, float, float)>();

        private static bool Overlap(Vector2 c1, Vector2 a1, float w1, float d1, Vector2 c2, Vector2 a2, float w2, float d2)
        {
            Vector2 b1 = MX.Right(a1), b2 = MX.Right(a2), t = c2 - c1;
            foreach (var ax in new[] { a1, b1, a2, b2 })
            {
                float r1 = w1 * Math.Abs(Vector2.Dot(a1, ax)) + d1 * Math.Abs(Vector2.Dot(b1, ax));
                float r2 = w2 * Math.Abs(Vector2.Dot(a2, ax)) + d2 * Math.Abs(Vector2.Dot(b2, ax));
                if (Math.Abs(Vector2.Dot(t, ax)) > r1 + r2) return false;
            }
            return true;
        }

        private bool Free(Vector2 c, Vector2 ax, float hw, float hd)
        {
            foreach (var r in _reserved) if (Overlap(c, ax, hw, hd, r.c, r.ax, r.hw, r.hd)) return false;
            return true;
        }

        private void PlaceBuildings()
        {
            _reserved.Add((DeckCentre + new Vector2(RampW * 0.5f, 0f), Vector2.right, DeckW / 2 + RampW / 2 + 2f, DeckD / 2 + 3f));
            _reserved.Add((new Vector2(DeckCentre.x, 58f), Vector2.right, DeckW / 2 + RampW + 2f, 14f)); // forecourt to the street
            _reserved.Add((WorkshopCentre, Vector2.right, 13f, 11f));
            _reserved.Add((WorkshopCentre + new Vector2(0f, 14f), Vector2.right, 13f, 10f));
            _reserved.Add((ContainerYard, Vector2.right, 40f, 34f));
            // Three landmark towers make the skyline readable from everywhere.
            Landmark(new Vector2(172f, 112f), 34f, 30f, 118f); Landmark(new Vector2(-52f + 60f, 262f), 30f, 30f, 96f); Landmark(new Vector2(170f, -46f), 30f, 28f, 84f);

            uint seed = 77;
            foreach (var f in Blocks) Lots(f, StreetWall, ref seed, f.boundary);
            // Outside: only the north side has building plots, the rest faces the water.
            var north = new List<BoundaryPoint>();
            foreach (var b in Outside.boundary) north.Add(b);
            Lots(Outside, StreetWall, ref seed, north);
        }

        private void Landmark(Vector2 c, float w, float d, float h)
        {
            Buildings.Add(new Building { centre = c, axis = Vector2.right, width = w, depth = d, height = h, style = 3, landmark = true, seed = (uint)(h * 7) });
            _reserved.Add((c, Vector2.right, w / 2 + 1.5f, d / 2 + 1.5f));
        }

        private void Lots(RoadFace f, float setback, ref uint seed, List<BoundaryPoint> line)
        {
            for (int i = 0; i < line.Count; i++)
            {
                // Collect a run of one edge
                var e = line[i].edge; if (e == null) continue;
                int j = i; while (j + 1 < line.Count && line[j + 1].edge == e) j++;
                if (e.kind == RoadKind.Bridge || f.outer && !(line[i].p.y > 300f && line[j].p.y > 300f)) { i = j; continue; }
                float run = 0f; for (int k = i; k < j; k++) run += (line[k + 1].p - line[k].p).magnitude;
                float s = 1f;
                while (s < run - 9f)
                {
                    var rng = new Rng(seed++ * 2654435761u);
                    float room = run - s;
                    float w = Math.Min(rng.Range(15f, 27f), room);
                    Vector2 a = PointAt(line, i, j, s), b = PointAt(line, i, j, s + w), ax = (b - a).normalized;
                    Vector2 inward = f.outer ? MX.Right(ax) * -1f : -MX.Right(ax);
                    bool ind = Industrial(a);
                    float d = ind ? rng.Range(16f, 24f) : rng.Range(14f, 19f);
                    float back = e.kind == RoadKind.Alley ? 1.4f : setback;
                    for (int attempt = 0; attempt < 3; attempt++, d *= 0.78f, w *= 0.86f)
                    {
                        Vector2 c = a + ax * (w / 2) + inward * (back + d / 2);
                        if (!Free(c, ax, w / 2 - 0.05f, d / 2) || !InBlock(f, c, ax, w, d)) continue;
                        float h = ind ? rng.Range(7f, 12f) : Height(c, e.kind, rng);
                        // axis chosen so that Front points at the road
                        Buildings.Add(new Building { centre = c, axis = -MX.Right(inward) , width = w, depth = d, height = h, style = ind ? 2 : rng.Int(3) == 0 ? 3 : rng.Int(2), shop = !ind && e.kind != RoadKind.Tunnel, seed = seed });
                        _reserved.Add((c, ax, w / 2 - 0.05f, d / 2));
                        break;
                    }
                    s += w + (rng.Chance(0.12f) ? 4f : 0.15f);
                }
                i = j;
            }
        }

        private static float Height(Vector2 c, RoadKind k, Rng rng)
        {
            float centre = 1f - Mathf.Clamp01((c - new Vector2(60f, 90f)).magnitude / 420f);
            float h = 14f + centre * 34f * rng.Range(0.6f, 1.25f) + rng.Range(0f, 9f);
            if (k == RoadKind.Alley) h = Math.Min(h, 24f);
            return (float)Math.Round(h / 3.2f) * 3.2f + 4.4f;
        }

        private static Vector2 PointAt(List<BoundaryPoint> l, int i, int j, float s)
        {
            for (int k = i; k < j; k++)
            {
                float d = (l[k + 1].p - l[k].p).magnitude;
                if (s <= d) return l[k].p + (l[k + 1].p - l[k].p) * (s / d);
                s -= d;
            }
            return l[j].p;
        }

        private static bool InBlock(RoadFace f, Vector2 c, Vector2 ax, float w, float d)
        {
            Vector2 z = MX.Right(ax);
            for (int i = 0; i < 9; i++)
            {
                Vector2 p = c + ax * (w * 0.5f * (i % 3 - 1)) + z * (d * 0.5f * (i / 3 - 1));
                if (f.outer ? f.Contains(p) : !f.Contains(p)) return false;
            }
            // Keep a walkway on every side of the block, also along crooked kerbs.
            foreach (var b in f.boundary)
            {
                Vector2 r = b.p - c;
                if (Math.Abs(Vector2.Dot(r, ax)) < w / 2 + 1.1f && Math.Abs(Vector2.Dot(r, z)) < d / 2 + 1.1f) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- props

        private void Prop(PropKind k, Vector3 p, Vector2 facing, float scale = 1f, int variant = 0)
            => Props.Add(new PropSpot { kind = k, pos = p, yaw = (float)Math.Atan2(facing.x, facing.y) * 57.29578f, scale = scale, variant = variant, node = -1 });

        private void PlaceProps()
        {
            var rng = new Rng(4242);
            foreach (var e in Roads.edges)
            {
                float s0 = e.trimA, s1 = e.length - e.trimB, len = s1 - s0;
                if (e.kind == RoadKind.Tunnel)
                {
                    for (float s = s0 + 14f; s < s1 - 8f; s += 13f)
                    {
                        if (e.Height(s) > -3.6f) continue;
                        var p = e.Sample(s);
                        foreach (int side in new[] { -1, 1 }) Prop(PropKind.TunnelLamp, new Vector3(p.pos.x, TunnelCeiling - 0.12f, p.pos.y) + MX.XZ(MX.Right(p.dir)) * (side * 4.4f), p.dir);
                    }
                    continue;
                }
                if (e.kind == RoadKind.Alley) continue;
                float gap = e.kind == RoadKind.Boulevard ? 27f : e.kind == RoadKind.Bridge ? 22f : 30f;
                int n = Math.Max(1, (int)(len / gap));
                for (int i = 0; i < n; i++)
                {
                    float s = s0 + (i + 0.5f) * len / n; var p = e.Sample(s); Vector2 right = MX.Right(p.dir);
                    bool both = e.kind == RoadKind.Boulevard || e.kind == RoadKind.Bridge;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (!both && (i & 1) == (side > 0 ? 1 : 0)) continue;
                        Vector2 q = p.pos + right * (side * (e.half + (e.kind == RoadKind.Bridge ? 0.25f : 0.7f)));
                        Prop(PropKind.StreetLamp, MX.XZ(q, p.y + KerbHeight), -right * side, 1f, e.kind == RoadKind.Industrial ? 1 : 0);
                    }
                }
                if (e.kind == RoadKind.Boulevard || e.kind == RoadKind.Street && !Industrial(e.a.pos))
                    for (float s = s0 + 8f; s < s1 - 6f; s += 21f)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var p = e.Sample(s); float back = e.kind == RoadKind.Boulevard ? 1.6f : 1.3f; Vector2 q = p.pos + MX.Right(p.dir) * (side * (e.half + back));
                            if (rng.Chance(0.55f)) continue;
                            Prop(rng.Chance(0.6f) ? PropKind.Tree : rng.Chance(0.5f) ? PropKind.Bench : PropKind.Dumpster, MX.XZ(q, KerbHeight), -MX.Right(p.dir) * side, rng.Range(0.9f, 1.15f));
                        }
            }
            foreach (var n in Roads.nodes)
            {
                if (!n.signal) continue;
                foreach (var arm in n.arms)
                {
                    if (arm.edge.kind == RoadKind.Alley) continue;
                    // Drivers approaching along this arm keep right, so the pole stands on the far-left seen from the node.
                    Vector2 m = RoadNetwork.Mouth(arm, -1); var s = arm.At(arm.Start);
                    Vector2 q = m - MX.Right(s.dir) * 0.9f;
                    Prop(PropKind.TrafficLight, MX.XZ(q, KerbHeight), s.dir);
                    var last = Props[Props.Count - 1]; last.node = n.id; last.phase = Signals.PhaseOf(n, arm); Props[Props.Count - 1] = last;
                }
            }
            // Curve signs on the outside of tight track corners
            for (int i = 0; i < Track.Count; i++)
            {
                float k = Track.Curvature[i];
                if (Math.Abs(k) < 0.02f || i % 5 != 0) continue;
                Vector2 q = MX.XZ(Track.Centre[i]) - MX.Right(Track.Dir[i]) * (Math.Sign(k) * (Track.Half[i] + 1.1f));
                if (OnRoad(q, 0.4f)) continue;
                Prop(PropKind.SignCurve, MX.XZ(q, KerbHeight), -Track.Dir[i], 1f, k > 0f ? 1 : 0);
            }
            var tunnel = Roads.Find("D0", "B0");
            foreach (bool fwd in new[] { true, false })
            {
                var h = new HalfEdge(tunnel, fwd); var s = h.At(h.Start + 5f);
                Prop(PropKind.SignTunnel, MX.XZ(s.pos + MX.Right(s.dir) * (tunnel.half + 0.8f), KerbHeight), -s.dir);
            }
            Containers(rng);
            foreach (var pair in new[] { ("D3", "E3"), ("D1", "E1") })
            {
                var e = Roads.Find(pair.Item1, pair.Item2);
                foreach (float t in new[] { 0.24f, 0.76f }) { var s = e.Sample(e.length * t); Prop(PropKind.BridgeTower, MX.XZ(s.pos, s.y), s.dir, 1f, pair.Item1 == "D3" ? 1 : 0); }
            }
            foreach (var b in Buildings)
            {
                var r = new Rng(b.seed * 31 + 5); if (b.height > 80f) { Prop(PropKind.Antenna, MX.XZ(b.centre, b.height), b.axis, 1.6f); continue; }
                int n = 1 + r.Int(3);
                for (int i = 0; i < n; i++)
                {
                    Vector2 q = b.centre + b.axis * (r.Range(-0.32f, 0.32f) * b.width) + b.Front * (r.Range(-0.3f, 0.3f) * b.depth);
                    Prop(r.Chance(0.6f) ? PropKind.AcUnit : r.Chance(0.6f) ? PropKind.WaterTank : PropKind.Antenna, MX.XZ(q, b.height), b.axis, r.Range(0.9f, 1.3f));
                }
            }
        }

        private void Containers(Rng rng)
        {
            for (int row = 0; row < 5; row++)
                for (int col = 0; col < 5; col++)
                {
                    if (row == 2) continue; // drivable lane through the yard
                    Vector2 p = ContainerYard + new Vector2(-31f + col * 14f, -26f + row * 13f);
                    int high = 1 + rng.Int(3);
                    for (int h = 0; h < high; h++) Prop(PropKind.Container, MX.XZ(p + new Vector2(rng.Range(-0.3f, 0.3f), 0f), KerbHeight + h * 2.6f), Vector2.right, 1f, rng.Int(4));
                }
            Prop(PropKind.Crane, MX.XZ(ContainerYard + new Vector2(0f, 0f), KerbHeight), Vector2.right);
            for (int i = 0; i < 10; i++) Prop(rng.Chance(0.5f) ? PropKind.Pallet : PropKind.Drum, MX.XZ(WorkshopCentre + new Vector2(rng.Range(15f, 22f), rng.Range(-8f, 8f)), KerbHeight), Vector2.up, 1f, rng.Int(3));
        }

        public const float TunnelCeiling = 0.55f, TunnelRoof = 1.35f;
        public static bool TunnelCovered(float roadY) => roadY < -4.05f;

        public bool OnRoad(Vector2 p, float margin = 0f)
        {
            foreach (var f in Blocks) if (f.Contains(p)) return false;
            if (Canal.Contains(p)) return false;
            return Outside.Contains(p);
        }

        // ---------------------------------------------------------------- parking and activities

        private void Spot(string a, string b, float t, string area)
        {
            var e = Roads.Find(a, b); var h = new HalfEdge(e, e.a.name == a); var s = h.At(Mathf.Lerp(h.Start, h.End, t));
            Vector2 p = s.pos + MX.Right(s.dir) * (e.half - 1.5f);
            Parking.Add(new ParkingSpot { id = Parking.Count, area = area, pos = MX.XZ(p, s.y), dir = s.dir });
        }

        private void PlaceParking()
        {
            Spot("C1", "P", 0.3f, "Çarşı"); Spot("C1", "P", 0.45f, "Çarşı"); Spot("P", "C2", 0.6f, "Çarşı"); Spot("C2", "P", 0.4f, "Çarşı");
            Spot("A1", "A2", 0.3f, "Kuzey"); Spot("A1", "A2", 0.36f, "Kuzey"); Spot("A2", "A3", 0.5f, "Kuzey");
            Spot("D1", "Q", 0.4f, "Kanal Boyu"); Spot("D1", "Q", 0.52f, "Kanal Boyu"); Spot("D2", "D3", 0.45f, "Kanal Boyu");
            Spot("E1", "E2", 0.62f, "Sanayi"); Spot("E1", "E2", 0.7f, "Sanayi"); Spot("B2", "C2", 0.5f, "Saat Sokağı");
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = DeckCentre + new Vector2(-DeckW / 2 + 6f + i * 5.6f, DeckD / 2 - 5f);
                Parking.Add(new ParkingSpot { id = Parking.Count, area = "Katlı Otopark", pos = MX.XZ(p, KerbHeight + 0.02f), dir = Vector2.up, length = 6.4f, width = 3.1f });
            }
        }

        private void Marker(MarkerKind k, string a, string b, float t, string title)
        {
            var e = Roads.Find(a, b); var h = new HalfEdge(e, e.a.name == a); var s = h.At(Mathf.Lerp(h.Start, h.End, t));
            Markers.Add(new ActivityMarker { kind = k, title = title, dir = s.dir, pos = MX.XZ(s.pos + MX.Right(s.dir) * (e.half - 3f), s.y) });
        }

        private void PlaceMarkers()
        {
            Marker(MarkerKind.Race, "B1", "V", 0.35f, "Neon Merkez Yarışı");
            Marker(MarkerKind.TimeTrial, "A1", "B1", 0.45f, "Zamana Karşı");
            Marker(MarkerKind.Police, "C2", "C3", 0.3f, "Polis Kaçışı");
            Markers.Add(new ActivityMarker { kind = MarkerKind.Garage, title = "Atölye", dir = Vector2.down, pos = MX.XZ(WorkshopCentre + new Vector2(0f, 14f), KerbHeight) });
        }

        /// <summary>Free roam start: right lane of the boulevard, facing the centre.</summary>
        public void SpawnPoint(out Vector3 pos, out Vector2 dir)
        {
            var e = Roads.Find("X", "B1"); var s = e.Sample(e.length * 0.45f);
            dir = s.dir; pos = MX.XZ(s.pos + MX.Right(s.dir) * e.LaneOffset(0), s.y);
        }

        /// <summary>Rows of barriers that close the course while an event runs. Each entry is a barrier centre and its long axis.</summary>
        public List<(Vector3 pos, Vector2 axis)> CourseBarriers()
        {
            var list = new List<(Vector3, Vector2)>(); int n = TrackLoop.Length;
            for (int i = 0; i < n; i++)
            {
                RoadNode prev = Roads[TrackLoop[(i + n - 1) % n]], node = Roads[TrackLoop[i]], next = Roads[TrackLoop[(i + 1) % n]];
                foreach (var arm in node.arms)
                {
                    if (arm.To == prev || arm.To == next) continue;
                    var s = arm.At(arm.Start + 1.5f); Vector2 r = MX.Right(s.dir);
                    int count = (int)Math.Ceiling(arm.edge.half * 2f / 3.1f);
                    for (int k = 0; k < count; k++) list.Add((MX.XZ(s.pos + r * ((k - (count - 1) * 0.5f) * 3.1f), s.y), r));
                }
            }
            return list;
        }
    }
}
