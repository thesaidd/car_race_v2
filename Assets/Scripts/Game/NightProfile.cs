using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti
{
    /// <summary>
    /// The look of the night as volume overrides. Scene luminance is a few nits (street lamps give about 25 lux), so automatic exposure is
    /// limited to a narrow night range: neon stays coloured, blacks stay readable, bloom stays subtle.
    /// </summary>
    public static class NightProfile
    {
        private static T Get<T>(VolumeProfile p) where T : VolumeComponent => p.TryGet(out T c) ? c : p.Add<T>(true);

        public static void Fill(VolumeProfile p, bool indoor)
        {
            var env = Get<VisualEnvironment>(p); env.skyType.Override((int)SkyType.Gradient); env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            var sky = Get<GradientSky>(p); sky.top.Override(new Color(0.030f, 0.036f, 0.060f)); sky.middle.Override(new Color(0.22f, 0.17f, 0.18f)); sky.bottom.Override(new Color(0.07f, 0.065f, 0.07f)); sky.gradientDiffusion.Override(2.2f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Exposure); sky.exposure.Override(0f); sky.multiplier.Override(1f);

            var exp = Get<Exposure>(p); exp.mode.Override(ExposureMode.AutomaticHistogram); exp.meteringMode.Override(MeteringMode.CenterWeighted);
            exp.limitMin.Override(indoor ? 4f : 2.4f); exp.limitMax.Override(indoor ? 7f : 5.4f); exp.compensation.Override(indoor ? 0f : -0.35f); exp.histogramPercentages.Override(new Vector2(45f, 92f)); exp.adaptationSpeedDarkToLight.Override(2.2f); exp.adaptationSpeedLightToDark.Override(1.4f);

            var fog = Get<Fog>(p); fog.enabled.Override(true); fog.colorMode.Override(FogColorMode.SkyColor); fog.tint.Override(Color.white); fog.meanFreePath.Override(indoor ? 400f : 220f); fog.baseHeight.Override(0f); fog.maximumHeight.Override(60f); fog.maxFogDistance.Override(2500f);
            fog.enableVolumetricFog.Override(true); fog.albedo.Override(new Color(0.86f, 0.9f, 1f)); fog.depthExtent.Override(90f); fog.anisotropy.Override(0.45f); fog.globalLightProbeDimmer.Override(0.7f);

            // Stands in for bounced light from lit streets, which has no baked source here.
            var ind = Get<IndirectLightingController>(p); ind.indirectDiffuseLightingMultiplier.Override(indoor ? 1.5f : 3f);
            var ssr = Get<ScreenSpaceReflection>(p); ssr.enabled.Override(true); ssr.enabledTransparent.Override(false); ssr.quality.Override((int)ScalableSettingLevelParameter.Level.Medium); ssr.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation);
            var ao = Get<ScreenSpaceAmbientOcclusion>(p); ao.intensity.Override(0.9f); ao.radius.Override(1.4f); ao.directLightingStrength.Override(0.15f);
            var contact = Get<ContactShadows>(p); contact.enable.Override(true); contact.length.Override(0.12f); contact.maxDistance.Override(40f);
            var shadow = Get<HDShadowSettings>(p); shadow.maxShadowDistance.Override(140f); shadow.cascadeShadowSplitCount.Override(3);

            var tone = Get<Tonemapping>(p); tone.mode.Override(TonemappingMode.ACES);
            var bloom = Get<Bloom>(p); bloom.threshold.Override(0f); bloom.intensity.Override(0.11f); bloom.scatter.Override(0.62f);
            var white = Get<WhiteBalance>(p); white.temperature.Override(4f); white.tint.Override(0f);
            // Lift the toe a little: ACES alone crushes unlit facades.
            var lift = Get<LiftGammaGain>(p); lift.lift.Override(new Vector4(1f, 1f, 1.03f, 0.015f)); lift.gamma.Override(new Vector4(1f, 1f, 1f, 0.06f));
            var col = Get<ColorAdjustments>(p); col.contrast.Override(4f); col.saturation.Override(4f);
            var vig = Get<Vignette>(p); vig.intensity.Override(0.18f); vig.smoothness.Override(0.5f);
            var grain = Get<FilmGrain>(p); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.12f);
            var blur = Get<MotionBlur>(p); blur.intensity.Override(0.35f); blur.maximumVelocity.Override(140f); blur.cameraMotionBlur.Override(true);
            var dof = Get<DepthOfField>(p); dof.focusMode.Override(DepthOfFieldMode.Off);
        }
    }
}
