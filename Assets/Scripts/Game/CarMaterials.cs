using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Shared variants of car materials: paints and lamp brightness levels. Variants are cached so cars keep batching.</summary>
    public static class CarMaterials
    {
        private static readonly Dictionary<(string, int), Material> Cache = new Dictionary<(string, int), Material>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emissive = Shader.PropertyToID("_EmissiveColor");

        /// <summary>Statics survive when domain reload is disabled, but the materials do not.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Cache.Clear();

        public static Material Paint(Color c)
        {
            Color32 k = c; int key = k.r << 16 | k.g << 8 | k.b;
            return Get("CarPaint", key, m => m.SetColor(BaseColor, c));
        }

        /// <summary>Lamp colour in nits.</summary>
        public static Material Lamp(string name, Color nits)
        {
            int key = Mathf.RoundToInt(nits.r) * 73856093 ^ Mathf.RoundToInt(nits.g) * 19349663 ^ Mathf.RoundToInt(nits.b) * 83492791;
            return Get(name, key, m => m.SetColor(Emissive, nits));
        }

        private static Material Get(string name, int key, System.Action<Material> setup)
        {
            if (Cache.TryGetValue((name, key), out var m) && m != null) return m;
            var source = GameAssets.Instance.Mat(name); if (source == null) return null;
            m = new Material(source) { name = name, hideFlags = HideFlags.DontSave }; setup(m); Cache[(name, key)] = m;
            return m;
        }
    }
}
