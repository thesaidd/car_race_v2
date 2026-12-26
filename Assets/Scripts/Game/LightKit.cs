using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>Creates HDRP lights with physical units. Intensities are candela.</summary>
    public static class LightKit
    {
        private static readonly int[] Resolution = { 256, 512, 1024, 2048 };

        public static Light Spot(Transform parent, string name, Vector3 local, Quaternion rot, float angle, float inner, float range, float candela, Color color, bool shadows)
        {
            var l = Make(parent, name, local, rot, LightType.Spot, range, candela, color); l.spotAngle = angle; l.innerSpotAngle = angle * inner; Shadows(l, shadows); return l;
        }

        public static Light Point(Transform parent, string name, Vector3 local, float range, float candela, Color color) => Make(parent, name, local, Quaternion.identity, LightType.Point, range, candela, color);

        private static Light Make(Transform parent, string name, Vector3 local, Quaternion rot, LightType type, float range, float candela, Color color)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localRotation = rot;
            var l = g.AddComponent<Light>(); l.type = type; l.shadows = LightShadows.None;
            var h = g.AddComponent<HDAdditionalLightData>(); HDAdditionalLightData.InitDefaultHDAdditionalLightData(h);
            l.type = type; l.lightUnit = LightUnit.Candela; l.enableSpotReflector = false; l.intensity = candela; l.color = color; l.useColorTemperature = false; l.range = range; h.fadeDistance = 220f; h.volumetricDimmer = 0.8f;
            return l;
        }

        public static void Shadows(Light l, bool on)
        {
            l.shadows = on ? LightShadows.Soft : LightShadows.None; if (!on) return;
            var h = l.GetComponent<HDAdditionalLightData>(); h.SetShadowResolutionOverride(true); h.SetShadowResolution(Resolution[Mathf.Clamp(QualityManager.Level, 0, 3)]); h.shadowFadeDistance = 70f;
        }
    }

    /// <summary>Real head and tail lights for the player's car. Other cars rely on emissive lamps, which cost nothing.</summary>
    public sealed class CarLights : MonoBehaviour
    {
        private Light _beam, _brake; private Vehicle _car;

        public void Init(Vehicle car)
        {
            _car = car; float y = -car.Spec.comHeight + 0.66f;
            _beam = LightKit.Spot(transform, "Headlights", new Vector3(0f, y, car.Rig.front + 0.05f), Quaternion.Euler(4.5f, 0f, 0f), 74f, 0.35f, 95f, 5200f, new Color(1f, 0.94f, 0.85f), true);
            _brake = LightKit.Spot(transform, "Brake light", new Vector3(0f, y + 0.1f, car.Rig.back - 0.08f), Quaternion.Euler(14f, 180f, 0f), 130f, 0.2f, 12f, 3f, new Color(1f, 0.08f, 0.05f), false);
        }

        public void Refresh() { if (_beam != null) LightKit.Shadows(_beam, QualityManager.Level > 0); }
        private void LateUpdate() { if (_car != null) _brake.intensity = _car.Sim.Brake > 0.05f ? 30f : 4f; }
    }
}
