using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti.EditorTools
{
    /// <summary>All HDRP materials, made in code and stored under Assets/Generated/Materials. Models and city meshes find them by name.</summary>
    internal static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();
        private const string Dir = Ed.Generated + "/Materials";

        public static Material Get(string name)
        {
            if (Made.TryGetValue(name, out var m) && m != null) return m; m = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/{name}.mat");
            if (m == null) { Debug.LogWarning($"Gece Hattı: no material recipe for '{name}', using a neutral one."); m = Lit(name, new Color(0.3f, 0.3f, 0.3f), 0f, 0.4f); }
            return Made[name] = m;
        }

        public static Material[] All() { var a = new Material[Made.Count]; Made.Values.CopyTo(a, 0); return a; }

        private static Material Raw(string name)
        {
            Ed.Folder(Dir); string path = $"{Dir}/{name}.mat"; var shader = Shader.Find("HDRP/Lit"); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); } else m.shader = shader; m.enableInstancing = true; return Made[name] = m;
        }

        private static void Done(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }

        private static Material Lit(string name, Color color, float metallic, float smoothness, float coat = 0f)
        {
            var m = Raw(name); m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness); m.SetFloat("_SmoothnessRemapMin", smoothness); m.SetFloat("_SmoothnessRemapMax", smoothness); m.SetFloat("_CoatMask", coat); Done(m); return m;
        }

        private static Material Glow(string name, Color color, float nits, string map = null, float smoothness = 0.5f)
        {
            var m = Raw(name); m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f)); m.SetFloat("_Smoothness", smoothness); m.SetFloat("_UseEmissiveIntensity", 0f); m.SetColor("_EmissiveColor", color * nits); if (map != null) m.SetTexture("_EmissiveColorMap", Ed.Tex(map)); Done(m); return m;
        }

        private static Material Surface(string name, string set, float tiling, Color tint, float lo, float hi, float normal = 1f, float flat = 0.4f)
        {
            var m = Raw(name); var mask = Ed.Tex(set + "_Mask"); var nrm = Ed.Tex(set + "_Normal"); m.SetColor("_BaseColor", tint); m.SetTexture("_BaseColorMap", Ed.Tex(set + "_Albedo")); m.SetTexture("_NormalMap", nrm); m.SetFloat("_NormalScale", normal); m.SetTexture("_MaskMap", mask); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", flat); m.SetFloat("_SmoothnessRemapMin", lo); m.SetFloat("_SmoothnessRemapMax", hi); m.SetTextureScale("_BaseColorMap", new Vector2(tiling, tiling)); Done(m); return m;
        }

        public static void Build()
        {
            Made.Clear(); if (Shader.Find("HDRP/Lit") == null) throw new System.InvalidOperationException("HDRP/Lit was not found. Check that the High Definition RP package is installed.");
            // Ground and structures
            Surface("Road", "Surfaces/Road", 0.5f, Color.white, 0f, 0.78f); Surface("RoadWorn", "Surfaces/Road", 0.5f, new Color(0.88f, 0.84f, 0.78f), 0f, 0.62f, 1.3f); Surface("Sidewalk", "Surfaces/Sidewalk", 1f, Color.white, 0.05f, 0.72f); Surface("Yard", "Surfaces/Concrete", 1f, new Color(0.72f, 0.72f, 0.70f), 0.05f, 0.7f); Surface("Concrete", "Surfaces/Concrete", 1f, new Color(0.85f, 0.85f, 0.85f), 0.05f, 0.7f); Surface("DeckFloor", "Surfaces/Concrete", 1f, new Color(0.62f, 0.63f, 0.66f), 0.3f, 0.95f, 0.6f); Surface("QuayWall", "Surfaces/Quay", 1f, Color.white, 0f, 1f); Surface("TunnelWall", "Surfaces/TunnelTile", 1f, Color.white, 0.1f, 0.9f);
            Lit("Kerb", new Color(0.24f, 0.24f, 0.24f), 0f, 0.4f); Lit("Marking", new Color(0.62f, 0.62f, 0.60f), 0f, 0.42f); Lit("Roof", new Color(0.05f, 0.05f, 0.055f), 0f, 0.25f); Lit("Portal", new Color(0.30f, 0.30f, 0.30f), 0f, 0.35f); Lit("ShopSide", new Color(0.12f, 0.11f, 0.10f), 0f, 0.35f);
            var water = Lit("Water", new Color(0.004f, 0.008f, 0.014f), 0f, 0.94f); water.SetTexture("_NormalMap", Ed.Tex("Surfaces/Water_Normal")); water.SetFloat("_NormalScale", 0.55f); Done(water);
            // Facades: lit windows are part of the emissive maps
            for (int i = 0; i < 4; i++) Facade("Facade" + i, "Facades/Facade" + i, 9f); Facade("Shopfront", "Facades/Shopfront", 16f); Glow("Skyline", Color.white, 3f, "Facades/Skyline_Emissive", 0.1f);
            // Signs and light
            Glow("NeonAtlas", Color.white, 34f, "Signs/NeonAtlas_Emissive"); Glow("Billboard", Color.white, 14f, "Signs/BillboardAtlas"); Glow("GarageSigns", Color.white, 26f, "Signs/GarageSigns"); Glow("NeonPink", new Color(1f, 0.08f, 0.42f), 60f); Glow("NeonCyan", new Color(0.08f, 0.70f, 1f), 55f); Glow("NeonAmber", new Color(1f, 0.50f, 0.08f), 55f); Glow("TunnelStrip", new Color(1f, 0.86f, 0.66f), 160f); Glow("LampGlow", new Color(1f, 0.76f, 0.48f), 420f);
            Glow("SignalRed", new Color(1f, 0.03f, 0.02f), 1f); Glow("SignalAmber", new Color(1f, 0.45f, 0.02f), 1f); Glow("SignalGreen", new Color(0.05f, 1f, 0.35f), 1f);
            var graffiti = Raw("Graffiti"); graffiti.SetTexture("_BaseColorMap", Ed.Tex("Signs/GraffitiAtlas")); graffiti.SetFloat("_Smoothness", 0.35f); graffiti.SetFloat("_AlphaCutoffEnable", 1f); graffiti.SetFloat("_AlphaCutoff", 0.5f); Done(graffiti);
            foreach (var n in new[] { "SignNoEntry", "SignCurve", "SignParking", "SignTunnel" }) { var s = Lit(n, Color.white, 0f, 0.55f); s.SetTexture("_BaseColorMap", Ed.Tex("Signs/" + n)); s.SetTexture("_EmissiveColorMap", Ed.Tex("Signs/" + n)); s.SetColor("_EmissiveColor", Color.white * 1.6f); Done(s); }
            // Vehicles
            Lit("CarPaint", new Color(0.03f, 0.10f, 0.42f), 0.35f, 0.72f, 1f); Lit("Glass", new Color(0.008f, 0.010f, 0.012f), 0f, 0.96f, 1f); Lit("Trim", new Color(0.018f, 0.018f, 0.02f), 0f, 0.45f); Lit("Rubber", new Color(0.016f, 0.016f, 0.016f), 0f, 0.2f); Lit("Rim", new Color(0.36f, 0.37f, 0.39f), 1f, 0.72f); Lit("BrakeDisc", new Color(0.35f, 0.35f, 0.35f), 1f, 0.6f); Lit("Caliper", new Color(0.55f, 0.03f, 0.02f), 0f, 0.65f); Lit("Chrome", new Color(0.78f, 0.78f, 0.80f), 1f, 0.9f); Lit("Carbon", new Color(0.022f, 0.022f, 0.025f), 0.1f, 0.7f, 1f); Lit("Mirror", new Color(0.7f, 0.7f, 0.72f), 1f, 0.95f);
            Glow("Headlight", new Color(1f, 0.93f, 0.82f), 120f, null, 0.9f); Glow("Taillight", new Color(1f, 0.03f, 0.02f), 26f, null, 0.85f); Glow("Indicator", new Color(1f, 0.42f, 0.02f), 3f, null, 0.85f); Glow("PoliceRed", new Color(1f, 0.02f, 0.02f), 4f, null, 0.85f); Glow("PoliceBlue", new Color(0.03f, 0.12f, 1f), 4f, null, 0.85f);
            var plate = Lit("Plate", Color.white, 0f, 0.5f); plate.SetTexture("_BaseColorMap", Ed.Tex("Vehicles/Plate")); Done(plate);
            // Cabin
            Lit("Dash", new Color(0.030f, 0.030f, 0.033f), 0f, 0.3f); Lit("Leather", new Color(0.060f, 0.030f, 0.022f), 0f, 0.42f); Lit("Alcantara", new Color(0.035f, 0.035f, 0.040f), 0f, 0.1f); Glow("GaugeSpeed", Color.white, 7f, "Dashboard/GaugeSpeed", 0.7f); Glow("GaugeRpm", Color.white, 7f, "Dashboard/GaugeRpm", 0.7f); Glow("Screen", Color.white, 5f, "Dashboard/CenterScreen", 0.8f); Glow("Needle", new Color(1f, 0.16f, 0.04f), 22f);
            // Props
            Lit("Metal", new Color(0.24f, 0.25f, 0.27f), 0.8f, 0.45f); Lit("Wood", new Color(0.26f, 0.16f, 0.08f), 0f, 0.25f); Lit("Bark", new Color(0.09f, 0.06f, 0.04f), 0f, 0.1f); Lit("Leaves", new Color(0.035f, 0.10f, 0.035f), 0f, 0.2f); Lit("PaintYellow", new Color(0.75f, 0.48f, 0.03f), 0f, 0.45f); Lit("PaintRed", new Color(0.52f, 0.035f, 0.025f), 0f, 0.45f); Lit("PaintBlue", new Color(0.025f, 0.12f, 0.38f), 0f, 0.45f); Lit("PaintGreen", new Color(0.03f, 0.26f, 0.12f), 0f, 0.45f); Lit("PaintWhite", new Color(0.72f, 0.72f, 0.70f), 0f, 0.45f);
            AssetDatabase.SaveAssets();
        }

        private static void Facade(string name, string set, float nits)
        {
            var m = Surface(name, set, 1f, Color.white, 0f, 1f); m.SetTexture("_EmissiveColorMap", Ed.Tex(set + "_Emissive")); m.SetFloat("_UseEmissiveIntensity", 0f); m.SetColor("_EmissiveColor", Color.white * nits); m.SetFloat("_Metallic", 1f); Done(m);
        }

        /// <summary>Replaces imported slots by library materials of the same name.</summary>
        public static void Assign(GameObject root, string signFace = null)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var a = r.sharedMaterials; for (int i = 0; i < a.Length; i++) { string n = a[i] != null ? a[i].name.Split('.')[0].Replace(" (Instance)", "") : "Metal"; a[i] = Get(n == "SignFace" ? signFace ?? "SignParking" : n); } r.sharedMaterials = a;
            }
        }
    }
}
