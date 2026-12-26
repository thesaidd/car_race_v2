using UnityEngine;

namespace GeceHatti
{
    /// <summary>Low / Medium / High / Ultra. The HDRP asset of each level is set in Project Settings; this class adds the runtime budgets.</summary>
    public static class QualityManager
    {
        public static readonly string[] Names = { "Düşük", "Orta", "Yüksek", "Ultra" };
        public static int Level { get; private set; } = 2;

        public static int Lamps => new[] { 16, 36, 64, 96 }[Level];
        public static int ShadowLamps => new[] { 0, 2, 4, 7 }[Level];
        public static int TrafficCars => new[] { 12, 18, 24, 30 }[Level];
        public static float Particles => new[] { 0.35f, 0.65f, 1f, 1.4f }[Level];
        public static bool Mirror => Level >= 2;
        public static bool Volumetrics => Level >= 1;
        public static bool Reflections => Level >= 1;
        public static bool MoonShadows => Level >= 1;

        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Changed = null;

        public static void Apply(int level, bool vsync)
        {
            Level = Mathf.Clamp(level, 0, 3);
            int unity = Mathf.Min(Level, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != unity) QualitySettings.SetQualityLevel(unity, true);
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            EffectsHub.Budget(Particles);
            Changed?.Invoke();
        }
    }
}
