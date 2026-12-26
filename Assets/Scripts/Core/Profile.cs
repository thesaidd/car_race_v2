using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti.Core
{
    [Serializable]
    public sealed class OwnedCar { public string id = ""; public int color; public int engine, tires, brakes, nitro; public float damage; public int slot; public int Level(int part) => part == 0 ? engine : part == 1 ? tires : part == 2 ? brakes : nitro; }

    [Serializable]
    public sealed class RaceResult { public string mode = ""; public string car = ""; public int position; public float time, bestLap; public int reward; public string date = ""; }

    [Serializable]
    public sealed class GameSettings
    {
        public int quality = 2, handling = 0, camera = 0; public bool manual, vsync = true, motionBlur = true, invertRearLook;
        public float master = 0.9f, engine = 0.8f, effects = 0.9f, ambience = 0.7f, shake = 0.6f, cockpitFov = 64f, chaseFov = 62f, steering = 1f; public bool mph;
        public int weather = 1, time = 0;
    }

    /// <summary>Everything that persists. Plain serialisable data plus rules that keep it valid.</summary>
    [Serializable]
    public sealed class Profile
    {
        public const int Version = 1, Slots = 3, MaxLevel = 3, StartCash = 60000, MaxResults = 30;
        public int version = Version; public int cash = StartCash; public string selected = "poyraz_gt"; public List<OwnedCar> cars = new List<OwnedCar>(); public List<RaceResult> results = new List<RaceResult>();
        public float bestLap, bestRace; public int escapes; public int lastParking = -1; public GameSettings settings = new GameSettings();

        public static Profile Fresh() { var p = new Profile(); p.Sanitize(); return p; }

        /// <summary>Repairs hand-edited or older files instead of failing on them.</summary>
        public void Sanitize()
        {
            version = Version; cash = Mathf.Clamp(cash, 0, 99999999); if (cars == null) cars = new List<OwnedCar>(); if (results == null) results = new List<RaceResult>(); if (settings == null) settings = new GameSettings();
            for (int i = cars.Count - 1; i >= 0; i--) { bool known = false; if (cars[i] != null) { foreach (var c in CarCatalog.Playable) known |= c.id == cars[i].id; for (int k = 0; k < i; k++) if (cars[k] != null && cars[k].id == cars[i].id) known = false; } if (!known) cars.RemoveAt(i); }
            if (Find("poyraz_gt") == null) cars.Add(new OwnedCar { id = "poyraz_gt", slot = FreeSlot() });
            var taken = new bool[Slots];
            foreach (var c in cars)
            {
                c.engine = Mathf.Clamp(c.engine, 0, MaxLevel); c.tires = Mathf.Clamp(c.tires, 0, MaxLevel); c.brakes = Mathf.Clamp(c.brakes, 0, MaxLevel); c.nitro = Mathf.Clamp(c.nitro, 0, MaxLevel); c.color = Mathf.Clamp(c.color, 0, Paints.Length - 1);
                c.damage = float.IsNaN(c.damage) ? 0f : Mathf.Clamp01(c.damage); if (c.slot < 0 || c.slot >= Slots || taken[c.slot]) for (int s = 0; s < Slots; s++) if (!taken[s]) { c.slot = s; break; }
                taken[c.slot] = true;
            }
            if (Find(selected) == null) selected = cars[0].id;
            while (results.Count > MaxResults) results.RemoveAt(0);
            var g = settings; g.quality = Mathf.Clamp(g.quality, 0, 3); g.handling = Mathf.Clamp(g.handling, 0, 2); g.camera = Mathf.Clamp(g.camera, 0, 3); g.weather = Mathf.Clamp(g.weather, 0, 3); g.time = Mathf.Clamp(g.time, 0, 3);
            g.cockpitFov = Range(g.cockpitFov, 50f, 82f, 64f); g.chaseFov = Range(g.chaseFov, 50f, 80f, 62f); g.shake = Range(g.shake, 0f, 1f, 0.6f); g.steering = Range(g.steering, 0.5f, 1.5f, 1f); g.master = Range(g.master, 0f, 1f, 0.9f); g.engine = Range(g.engine, 0f, 1f, 0.8f); g.effects = Range(g.effects, 0f, 1f, 0.9f); g.ambience = Range(g.ambience, 0f, 1f, 0.7f);
        }

        private static float Range(float v, float a, float b, float d) => float.IsNaN(v) ? d : Mathf.Clamp(v, a, b);
        public OwnedCar Find(string id) { foreach (var c in cars) if (c != null && c.id == id) return c; return null; }
        public OwnedCar Active => Find(selected) ?? cars[0];
        private int FreeSlot() { for (int s = 0; s < Slots; s++) { bool used = false; foreach (var c in cars) used |= c.slot == s; if (!used) return s; } return 0; }

        public bool Buy(string id) { var spec = CarCatalog.Get(id); if (spec.id != id || Find(id) != null || cash < spec.price) return false; cash -= spec.price; cars.Add(new OwnedCar { id = id, slot = FreeSlot() }); return true; }
        public bool Select(string id) { if (Find(id) == null) return false; selected = id; return true; }
        public static int UpgradeCost(int level) => 4000 * (level + 1) * (level + 1);
        public bool Upgrade(string id, int part)
        {
            var c = Find(id); if (c == null) return false; int lv = c.Level(part); int cost = UpgradeCost(lv); if (lv >= MaxLevel || cash < cost) return false;
            cash -= cost; if (part == 0) c.engine++; else if (part == 1) c.tires++; else if (part == 2) c.brakes++; else c.nitro++; return true;
        }
        public static int RepairCost(OwnedCar c) => (int)Math.Ceiling(c.damage * 60f) * 50;
        public bool Repair(string id) { var c = Find(id); if (c == null || c.damage <= 0f) return false; int cost = RepairCost(c); if (cash < cost) return false; cash -= cost; c.damage = 0f; return true; }
        /// <summary>Swaps with the car already standing in the target bay.</summary>
        public void MoveTo(string id, int slot) { var c = Find(id); if (c == null || slot < 0 || slot >= Slots) return; foreach (var o in cars) if (o != c && o.slot == slot) o.slot = c.slot; c.slot = slot; }
        public void AddResult(RaceResult r) { results.Add(r); cash += Math.Max(0, r.reward); while (results.Count > MaxResults) results.RemoveAt(0); if (r.bestLap > 0f && (bestLap <= 0f || r.bestLap < bestLap)) bestLap = r.bestLap; }
        public static int RaceReward(int position, int laps) => laps * (position == 1 ? 4500 : position == 2 ? 2800 : position == 3 ? 1800 : 700);

        public static readonly Color[] Paints = { new Color(0.03f, 0.10f, 0.42f), new Color(0.55f, 0.02f, 0.03f), new Color(0.86f, 0.30f, 0.01f), new Color(0.02f, 0.02f, 0.025f), new Color(0.62f, 0.64f, 0.67f), new Color(0.05f, 0.30f, 0.16f), new Color(0.22f, 0.04f, 0.42f), new Color(0.80f, 0.60f, 0.03f) };
        public static readonly string[] PaintNames = { "Gece Mavisi", "Nar Kırmızısı", "Turuncu", "Siyah", "Gümüş", "Çam Yeşili", "Mor", "Sarı" };
    }
}
