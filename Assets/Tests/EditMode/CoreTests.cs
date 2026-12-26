using System.Collections.Generic;
using System.IO;
using GeceHatti.Core;
using NUnit.Framework;
using UnityEngine;

namespace GeceHatti.Tests
{
    /// <summary>Rules and data. The long driving simulations live in Tools/Headless and run without Unity.</summary>
    public sealed class CoreTests
    {
        [Test]
        public void FreshProfileOwnsTheStarterCar()
        {
            var p = Profile.Fresh(); Assert.AreEqual(1, p.cars.Count); Assert.AreEqual("poyraz_gt", p.Active.id); Assert.AreEqual(Profile.StartCash, p.cash);
        }

        [Test]
        public void BuyingNeedsMoneyAndHappensOnce()
        {
            var p = Profile.Fresh(); Assert.IsTrue(p.Buy("lodos_rs")); int left = p.cash; Assert.AreEqual(Profile.StartCash - CarCatalog.Lodos.price, left); Assert.IsFalse(p.Buy("lodos_rs")); Assert.IsFalse(p.Buy("karayel_v12")); Assert.AreEqual(left, p.cash);
        }

        [Test]
        public void ProfileSurvivesSaveAndLoad()
        {
            string dir = Path.Combine(Path.GetTempPath(), "gecehatti-test-" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string file = Path.Combine(dir, "profile.json");
            try
            {
                var p = Profile.Fresh(); p.cash = 200000; Assert.IsTrue(p.Buy("karayel_v12")); p.Select("karayel_v12"); p.Active.color = 5; Assert.IsTrue(p.Upgrade("karayel_v12", 0)); p.MoveTo("karayel_v12", 2); p.settings.quality = 1; int cash = p.cash; Assert.IsTrue(SaveSystem.Save(p, file));
                var q = SaveSystem.Load(file); Assert.AreEqual("karayel_v12", q.selected); Assert.AreEqual(cash, q.cash); Assert.AreEqual(5, q.Active.color); Assert.AreEqual(1, q.Active.engine); Assert.AreEqual(2, q.Active.slot); Assert.AreEqual(1, q.settings.quality);
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test]
        public void BrokenProfileIsRepaired()
        {
            var p = new Profile { cash = -5, selected = "nope", cars = new List<OwnedCar> { null, new OwnedCar { id = "x" }, new OwnedCar { id = "lodos_rs", color = 99, slot = 7, damage = float.NaN } } }; p.Sanitize();
            Assert.GreaterOrEqual(p.cash, 0); Assert.IsNotNull(p.Find(p.selected)); foreach (var c in p.cars) { Assert.That(c.slot, Is.InRange(0, Profile.Slots - 1)); Assert.IsFalse(float.IsNaN(c.damage)); }
        }

        private static ParkState Park(Vector3 offset, float entry)
        {
            var spots = CityPlan.Shared.Parking; var spot = spots[0]; var size = CarCatalog.Karayel.bodySize; var j = new ParkingJudge(); Vector3 at = spot.pos + offset; var state = ParkState.None;
            for (int i = 0; i < 40; i++) state = j.Tick(0.05f, spots, at - MX.XZ(spot.dir) * (2f - i * 0.05f), spot.dir, entry, size); for (int i = 0; i < 60; i++) state = j.Tick(0.05f, spots, at, spot.dir, 0f, size); return state;
        }

        [Test] public void ParkingAcceptsASlowStraightEntry() => Assert.AreEqual(ParkState.Parked, Park(Vector3.zero, 1f));
        [Test] public void ParkingRejectsACarOverTheLine() => Assert.AreNotEqual(ParkState.Parked, Park(MX.XZ(MX.Right(CityPlan.Shared.Parking[0].dir)) * 1.6f, 1f));

        [Test]
        public void CityGeometryIsValid()
        {
            foreach (var m in new CityGeometry(CityPlan.Shared).Meshes)
            {
                Assert.AreEqual(m.data.v.Count, m.data.n.Count, m.chunk); Assert.AreEqual(m.data.v.Count, m.data.uv.Count, m.chunk); Assert.AreEqual(0, m.data.t.Count % 3, m.chunk); foreach (int i in m.data.t) Assert.Less(i, m.data.v.Count, m.chunk); foreach (var v in m.data.v) Assert.IsFalse(float.IsNaN(v.x + v.y + v.z), m.chunk);
            }
        }

        [Test]
        public void CarsHaveTheirIntendedDrivetrains()
        {
            Assert.AreNotEqual(CarCatalog.Poyraz.PeakPowerHp, CarCatalog.Karayel.PeakPowerHp); Assert.Greater(CarCatalog.Karayel.PeakPowerHp, CarCatalog.Lodos.PeakPowerHp); foreach (var c in CarCatalog.Playable) Assert.Greater(c.wheelbase, 2f);
        }
    }
}
