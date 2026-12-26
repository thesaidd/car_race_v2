using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using GeceHatti.Core;
public static partial class Program
{
    static void Race()
    {
        // Every playable car, driven by the AI, completes laps on the real collision geometry, dry and wet.
        foreach (var spec in CarCatalog.Playable) foreach (float wet in new[] { 1f, 0.82f })
            {
                var c = new Car(spec, HandlingMode.Balanced, World); c.Sim.WeatherGrip = wet; var race = new RaceSession(Plan.Track, 2); var e = race.Add(spec.displayName, true); race.GridSlot(0, out var gp, out var gd); c.Place(gp, gd);
                var ai = new AiDriver(Plan.Track, spec, c.Sim.Assists.grip * wet, 0.95f); var none = new List<CarPose>(); int off = 0, resets = 0, air = 0; float top = 0, minUp = 1; float lap1 = 0; race.OnLap += (x, t) => { if (lap1 == 0) lap1 = t; };
                for (float t = 0; t < 320 && !e.finished; t += Car.Dt)
                {
                    race.Tick(Car.Dt); var i = race.Phase == RacePhase.Countdown ? new DriveInput { handbrake = true } : ai.Update(Car.Dt, c.Sim, new CarPose(c.B.P, c.B.V, c.B.Q), none); c.Step(i); race.Report(e, c.B.P, c.B.V, Car.Dt);
                    if (Math.Abs(e.lateral) > Plan.Track.HalfAt(e.s) + 0.5f) off++; if (ai.WantsReset) { resets++; c.Place(Plan.Track.At(e.s, 0), Plan.Track.DirAt(e.s)); ai.Restart(); } top = Math.Max(top, c.Sim.SpeedKmh); minUp = Math.Min(minUp, (c.B.Q * Vector3.up).y); if (c.Sim.GroundedWheels == 0) air++;
                }
                Console.WriteLine($"{spec.displayName,-12} grip {wet:0.00} laps {e.lap} best {e.bestLap:0.0}s top {top:0} km/h off-course {off * Car.Dt:0.0}s resets {resets} air {air * Car.Dt:0.0}s");
                Check(e.finished && resets == 0 && off * Car.Dt < 1.5f && minUp > 0.8f, $"{spec.displayName} AI finishes two laps cleanly");
            }
        // Six car race
        {
            var rnd = new Rng(5); var race = new RaceSession(Plan.Track, 1); var cars = new List<(Car c, AiDriver a, RaceEntry e)>(); for (int i = 0; i < 6; i++) { var s = CarCatalog.Playable[i % 3]; var c = new Car(s, HandlingMode.Balanced, World); race.GridSlot(i, out var p, out var d); c.Place(p, d); cars.Add((c, new AiDriver(Plan.Track, s, c.Sim.Assists.grip, 0.84f + 0.02f * i), race.Add("ai" + i, false))); }
            int overlap = 0; for (float t = 0; t < 160 && cars.Any(x => !x.e.finished); t += Car.Dt)
            {
                race.Tick(Car.Dt); var poses = cars.Select(x => new CarPose(x.c.B.P, x.c.B.V, x.c.B.Q)).ToList();
                for (int i = 0; i < 6; i++) { var o = poses.Where((_, k) => k != i).ToList(); cars[i].c.Step(race.Phase == RacePhase.Countdown ? default : cars[i].a.Update(Car.Dt, cars[i].c.Sim, poses[i], o)); race.Report(cars[i].e, cars[i].c.B.P, cars[i].c.B.V, Car.Dt); foreach (var q in o) if ((q.pos - poses[i].pos).sqrMagnitude < 1.7f * 1.7f) overlap++; }
                race.Rank();
            }
            Console.WriteLine("race: " + string.Join(", ", race.Order.Select(x => $"{x.position}.{x.name} {x.finishTime:0.0}s")) + $"; contact time {overlap / 2 * Car.Dt:0.0}s"); Check(cars.All(x => x.e.finished), "six AI cars finish a race"); Check(race.Order.Select(x => x.position).SequenceEqual(Enumerable.Range(1, 6)) && race.Order.Zip(race.Order.Skip(1), (a, b) => a.finishTime <= b.finishTime).All(x => x), "positions are consistent"); Check(overlap / 2 * Car.Dt < 6f, "racers avoid each other");
        }
        // Session rules: cutting a checkpoint must not count a lap
        { var race = new RaceSession(Plan.Track, 1); var e = race.Add("x", true); while (race.Phase == RacePhase.Countdown) race.Tick(0.1f); var t = Plan.Track; race.Report(e, t.At(-10, 0), default, .1f); race.Report(e, t.At(2, 0), default, .1f); Check(e.lap == 1, "crossing the line starts lap one"); race.Report(e, t.At(-10, 0), default, .1f); race.Report(e, t.At(2, 0), default, .1f); Check(e.lap == 1 && !e.finished, "driving back over the line does not count"); }
    }
    static void Traffic()
    {
        var sim = new TrafficSim(Plan.Roads, 11); for (int i = 0; i < 30; i++) sim.Spawn(_ => true); var none = new List<Vector3>(); float dist = 0; int hits = 0, red = 0; var visited = new HashSet<int>(); float longest = 0;
        for (float t = 0; t < 400; t += 0.02f)
        {
            var before = sim.Cars.Select(c => (c.turning, c.road)).ToArray(); sim.Tick(0.02f, t, none);
            for (int i = 0; i < sim.Cars.Count; i++) { var c = sim.Cars[i]; dist += c.speed * 0.02f; visited.Add(c.road.edge.id); longest = Math.Max(longest, c.waited); if (!before[i].turning && c.turning && before[i].road.To.signal && Signals.State(before[i].road.To.id, Signals.PhaseOf(before[i].road.To, before[i].road.Twin), t) == LightColor.Red) red++; for (int k = 0; k < i; k++) if ((sim.Cars[k].pos - c.pos).sqrMagnitude < 1.7f * 1.7f) hits++; }
        }
        Console.WriteLine($"traffic: {sim.Cars.Count} cars, mean speed {dist / 400 / sim.Cars.Count * 3.6f:0} km/h, roads used {visited.Count}, overlap {hits * 0.02f:0.0}s, red entries {red}, longest wait {longest:0}s"); Check(sim.Cars.Count == 30 && dist / 400 / 30 > 3.5f, "traffic flows without gridlock"); Check(red <= 3, "traffic obeys red lights"); Check(hits * 0.02f < 8f, "traffic keeps distance");
        var tc = sim.Cars[0]; var block = new List<Vector3> { TrafficSim.LanePoint(tc.road, tc.lane, tc.s) + MX.XZ(tc.dir) * 22f }; if (!tc.turning && tc.road.End - tc.s > 30) { for (int i = 0; i < 400; i++) sim.Tick(0.02f, i * .02f, block); Check((tc.pos - block[0]).magnitude > 2.4f, "traffic stops behind an obstacle"); }
    }
    static void Rules()
    {
        // Police
        var b = new PoliceBrain(); var see = new PoliceSense { seen = true, nearest = 30, playerSpeed = 40, speedLimit = 15 }; for (int i = 0; i < 600 && !b.Active; i++) b.Tick(0.1f, see); Check(b.State == PoliceState.Chase && b.Level == 1, "speeding in view starts a level 1 chase");
        var bl = new PoliceBrain(); for (int i = 0; i < 600; i++) bl.Tick(0.1f, new PoliceSense { seen = false, playerSpeed = 60, speedLimit = 15 }); Check(bl.State == PoliceState.Calm, "speeding out of view is ignored");
        for (int i = 0; i < 800; i++) b.Tick(0.1f, see); Check(b.Level >= 3 && b.Roadblocks && b.WantedUnits >= 3, "long chase escalates to roadblocks"); var gone = see; gone.seen = false; gone.playerPos = new Vector3(400, 0, 0); for (int i = 0; i < 40; i++) b.Tick(0.1f, gone); Check(b.State == PoliceState.Search, "losing sight starts a search"); b.Tick(0.1f, see); Check(b.State == PoliceState.Chase, "being seen again resumes the chase"); float el = 0; while (b.State != PoliceState.Escaped && el < 60) { b.Tick(0.1f, gone); el += 0.1f; } Check(b.State == PoliceState.Escaped && el > 8 && el < 40, $"staying hidden escapes ({el:0}s)");
        b.Reset(); b.ForceChase(default, 1); for (int i = 0; i < 20; i++) b.Tick(0.1f, new PoliceSense { seen = true, nearest = 4, playerSpeed = 0 }); Check(b.State == PoliceState.Chase && b.Bust > 0.5f, "arrest is not instant"); for (int i = 0; i < 15; i++) b.Tick(0.1f, new PoliceSense { seen = true, nearest = 4, playerSpeed = 0 }); Check(b.State == PoliceState.Busted, "standing next to police is an arrest");
        // Parking
        var spot = Plan.Parking[0]; var size = CarCatalog.Karayel.bodySize; ParkState Run(Vector3 off, float deg, float speed, float entry) { var j = new ParkingJudge(); var a = deg / 57.29578f; var d = spot.dir * (float)Math.Cos(a) + MX.Right(spot.dir) * (float)Math.Sin(a); var p = spot.pos + MX.XZ(spot.dir) * off.z + MX.XZ(MX.Right(spot.dir)) * off.x; j.Tick(0.1f, Plan.Parking, p, d, entry, size); ParkState s = 0; for (int i = 0; i < 20; i++) s = j.Tick(0.1f, Plan.Parking, p, d, speed, size); return s; }
        Check(Run(default, 2, 0, 1) == ParkState.Parked, "straight, slow and inside parks"); Check(Run(default, 182, 0, 1) == ParkState.Parked, "reversed into the bay parks"); Check(Run(default, 0, 0, 9) == ParkState.TooFast, "fast entry fails"); Check(Run(default, 25, 0, 1) == ParkState.Crooked, "crooked fails"); Check(Run(new Vector3(0.9f, 0, 0), 0, 0, 1) == ParkState.Outside, "outside the lines fails");
        // Profile
        var pr = Profile.Fresh(); Check(pr.cars.Count == 1 && pr.Active.id == "poyraz_gt", "fresh profile owns the starter"); Check(pr.Buy("lodos_rs") && pr.cash == 15000 && !pr.Buy("karayel_v12") && !pr.Buy("lodos_rs"), "buying checks money and ownership"); Check(pr.Select("lodos_rs") && !pr.Select("karayel_v12"), "only owned cars can be selected"); Check(pr.cars[0].slot != pr.cars[1].slot, "cars stand in separate bays"); pr.MoveTo("lodos_rs", pr.Find("poyraz_gt").slot); Check(pr.cars[0].slot != pr.cars[1].slot, "bay swap keeps bays unique"); Check(pr.Upgrade("lodos_rs", 0) && pr.Active.engine == 1 && pr.cash == 11000, "upgrade charges money"); pr.Active.damage = 0.5f; Check(pr.Repair("lodos_rs") && pr.Active.damage == 0 && pr.cash == 9500, "repair charges money");
        var bad = new Profile { cash = -5, selected = "nope", cars = new List<OwnedCar> { null, new OwnedCar { id = "x" }, new OwnedCar { id = "lodos_rs", color = 99, slot = 7, damage = float.NaN }, new OwnedCar { id = "lodos_rs" } }, results = null, settings = null }; bad.Sanitize(); Check(bad.cash == 0 && bad.cars.Count == 2 && bad.selected == "lodos_rs" && bad.Active.slot is >= 0 and < 3 && bad.settings != null, "damaged save data is repaired");
        var up = CarCatalog.WithUpgrades(CarCatalog.Poyraz, 3, 3, 3, 3); Check(up.PeakPowerHp > CarCatalog.Poyraz.PeakPowerHp * 1.1f && CarCatalog.Poyraz.PeakPowerHp < 460, "upgrades do not modify the catalogue");
        int g = 0; var n = Plan.Roads["B1"]; for (float t = 0; t < 60; t += 0.1f) if (Signals.State(n.id, 0, t) != LightColor.Red && Signals.State(n.id, 1, t) != LightColor.Red) g++; Check(g == 0, "crossing directions never have green together");
    }
}
