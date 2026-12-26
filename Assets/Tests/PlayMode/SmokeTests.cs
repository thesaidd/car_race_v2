using System;
using System.Collections;
using System.IO;
using GeceHatti.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GeceHatti.Tests
{
    /// <summary>
    /// Plays the real scenes: boot, garage, every car, every camera and every activity, with a virtual keyboard.
    /// Any error or exception in the log fails a test by itself. The player's save file is not touched.
    /// </summary>
    public sealed class SmokeTests
    {
        private string _dir; private Keyboard _keys;

        [SetUp]
        public void Before()
        {
            _dir = Path.Combine(Path.GetTempPath(), "gecehatti-play-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_dir); SaveSystem.Folder = _dir; _keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        }

        [TearDown]
        public void After()
        {
            if (_keys != null) InputSystem.RemoveDevice(_keys); if (GameRoot.Instance != null) UnityEngine.Object.Destroy(GameRoot.Instance.gameObject); SaveSystem.Folder = null; if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static IEnumerator Until(Func<bool> done, float limit, string what) { float t = 0f; while (!done()) { t += Time.unscaledDeltaTime; Assert.Less(t, limit, "timed out waiting for " + what); yield return null; } }
        private void Press(params Key[] keys) => InputSystem.QueueStateEvent(_keys, new KeyboardState(keys));

        private IEnumerator City(StartWith what, string car = "poyraz_gt")
        {
            SceneManager.LoadScene(GameRoot.Garage); yield return Until(() => GarageScene.Current != null && GameRoot.Instance != null, 60f, "the garage"); yield return null; yield return null;
            var root = GameRoot.Instance; root.Profile.cash = 1000000; root.Profile.Buy(car); root.Profile.Select(car); for (int i = 0; i < CarCatalog.Playable.Length && GarageScene.Current.Spec.id != car; i++) GarageScene.Current.Next(1);
            GarageScene.Current.Drive(what); yield return Until(() => CityScene.Current != null && CityScene.Current.Player != null, 120f, "the city"); yield return new WaitForSeconds(1f);
        }

        [UnityTest]
        public IEnumerator BootstrapOpensTheGarage()
        {
            SceneManager.LoadScene(GameRoot.Boot); yield return Until(() => GarageScene.Current != null, 60f, "the garage"); yield return new WaitForSeconds(1f); Assert.AreEqual(Profile.Slots, GarageScene.Current.bays.Length); Assert.IsNotNull(GarageScene.Current.Owned);
        }

        [UnityTest]
        public IEnumerator CarDrivesAndEveryCameraWorks([Values("poyraz_gt", "lodos_rs", "karayel_v12")] string car)
        {
            yield return City(StartWith.FreeRoam, car); var c = CityScene.Current; Assert.AreEqual(car, c.Player.Spec.id); Vector3 start = c.Player.Position; Assert.Less(Vector3.Angle(c.Player.transform.up, Vector3.up), 6f, "the car does not stand level");
            Press(Key.W); float top = 0f; for (float t = 0f; t < 2.5f; t += Time.deltaTime) { top = Mathf.Max(top, c.Player.Sim.SpeedKmh); yield return null; } Assert.Greater(top, 25f, "the car does not accelerate"); Assert.Greater((c.Player.Position - start).magnitude, 5f);
            Press(Key.S); yield return new WaitForSeconds(1.5f); Press(); foreach (CameraMode m in Enum.GetValues(typeof(CameraMode))) { c.Rig.SetMode(m); yield return new WaitForSeconds(0.4f); Assert.AreEqual(m, c.Rig.Mode); Assert.Less((c.Rig.Cam.transform.position - c.Player.Position).magnitude, 15f); }
        }

        [UnityTest]
        public IEnumerator ActivityStarts([Values(StartWith.Race, StartWith.TimeTrial, StartWith.Police)] StartWith what)
        {
            yield return City(what); var a = CityScene.Current.Activities; Assert.AreNotEqual(Activity.None, a.Current); yield return new WaitForSeconds(6f); if (what != StartWith.Police) Assert.AreEqual(RacePhase.Running, a.Session.Phase); a.Restart(); yield return new WaitForSeconds(1f); a.Stop(true); yield return new WaitForSeconds(0.5f); Assert.AreEqual(Activity.None, a.Current);
        }
    }
}
