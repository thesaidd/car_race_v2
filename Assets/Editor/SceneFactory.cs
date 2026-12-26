using System.Collections.Generic;
using GeceHatti.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace GeceHatti.EditorTools
{
    /// <summary>Generates the three scenes from code and data. Hand edits to them are lost on the next build; change the builders instead.</summary>
    internal static class SceneFactory
    {
        private static Transform Child(Transform parent, string name) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        private static Volume Volume(Transform parent, VolumeProfile p) { var v = Child(parent, "Volume").gameObject.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = p; return v; }
        private static void Static(GameObject g, StaticEditorFlags f) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, f); }
        private static Mesh Bake(MeshData d, string name) { var m = new Mesh { name = name }; m.SetVertices(d.v); m.SetNormals(d.n); m.SetUVs(0, d.uv); m.SetTriangles(d.t, 0); m.RecalculateBounds(); m.RecalculateTangents(); m.Optimize(); return m; }

        private static Camera Camera(string name, Color background)
        {
            var g = new GameObject(name) { tag = "MainCamera" }; var c = g.AddComponent<Camera>(); c.nearClipPlane = 0.1f; c.farClipPlane = 200f; g.AddComponent<AudioListener>(); var h = g.AddComponent<HDAdditionalCameraData>(); h.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; h.backgroundColorHDR = background; h.allowDynamicResolution = true; return c;
        }

        private static Light Moon()
        {
            var g = new GameObject("Moon"); g.transform.rotation = Quaternion.Euler(48f, -35f, 0f); var l = g.AddComponent<Light>(); l.type = LightType.Directional; var h = g.AddComponent<HDAdditionalLightData>(); HDAdditionalLightData.InitDefaultHDAdditionalLightData(h); l.type = LightType.Directional; l.lightUnit = LightUnit.Lux; l.intensity = 0.4f; l.color = new Color(0.72f, 0.80f, 1f); l.useColorTemperature = false; l.shadows = LightShadows.Soft; h.angularDiameter = 0.5f; h.interactsWithSky = false; return l;
        }

        // ------------------------------------------------ bootstrap

        public static void Bootstrap(string path)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Boot").AddComponent<BootScene>(); Camera("Camera", new Color(0.004f, 0.005f, 0.009f)); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
        }

        // ------------------------------------------------ city

        public static void City(string path, VolumeProfile profile)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var plan = CityPlan.Shared; var geo = new CityGeometry(plan); var root = new GameObject("Neon Merkez").transform; var city = Child(root, "City"); var props = Child(root, "Props");

            string store = Ed.Generated + "/City/CityMeshes.asset"; Ed.Folder(Ed.Generated + "/City"); AssetDatabase.DeleteAsset(store); Mesh first = null; var chunks = new Dictionary<string, Transform>();
            foreach (var cm in geo.Meshes)
            {
                if (cm.data.t.Count == 0) continue; var mesh = Bake(cm.data, cm.chunk + "_" + cm.material); if (first == null) { first = mesh; AssetDatabase.CreateAsset(mesh, store); } else AssetDatabase.AddObjectToAsset(mesh, first);
                if (!chunks.TryGetValue(cm.chunk, out var parent)) chunks[cm.chunk] = parent = Child(city, cm.chunk); var g = Child(parent, cm.material).gameObject; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = MaterialLibrary.Get(cm.material);
                bool flat = cm.detail || cm.material == "Marking" || cm.material == "Water" || cm.material == "Skyline" || cm.material.StartsWith("Road") || cm.material == "Graffiti"; r.shadowCastingMode = flat ? ShadowCastingMode.Off : ShadowCastingMode.On; bool solid = !flat && (cm.material.StartsWith("Facade") || cm.material == "Roof" || cm.material == "TunnelWall" || cm.material == "Concrete"); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | (solid ? StaticEditorFlags.OccluderStatic : 0));
                if (!cm.collide) continue; var col = g.AddComponent<MeshCollider>(); col.sharedMesh = mesh; if (cm.material == "Road" || cm.material == "RoadWorn" || cm.material == "DeckFloor") g.AddComponent<Surface>().grip = 1f;
            }

            var lamps = new List<LampPool.Lamp>(); var groups = new Dictionary<PropKind, Transform>(); string[] paints = { "PaintBlue", "PaintRed", "PaintGreen", "PaintYellow", "PaintWhite" };
            foreach (var p in plan.Props)
            {
                var prefab = PrefabFactory.Prop(p.kind.ToString()); if (prefab == null) continue; if (!groups.TryGetValue(p.kind, out var parent)) groups[p.kind] = parent = Child(props, p.kind.ToString());
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); var q = Quaternion.Euler(0f, p.yaw, 0f); g.transform.SetPositionAndRotation(p.pos, q); g.transform.localScale = new Vector3(p.kind == PropKind.SignCurve && p.variant == 0 ? -p.scale : p.scale, p.scale, p.scale);
                if (p.kind == PropKind.Container) Swap(g, "PaintBlue", paints[p.variant % paints.Length]); if (p.kind == PropKind.BridgeTower && p.variant == 1) Swap(g, "NeonPink", "NeonCyan");
                if (p.kind == PropKind.TrafficLight) { var head = g.GetComponent<TrafficLightHead>(); head.node = p.node; head.phase = p.phase; PrefabUtility.RecordPrefabInstancePropertyModifications(head); }
                if (p.kind == PropKind.StreetLamp) lamps.Add(new LampPool.Lamp { pos = p.pos + q * new Vector3(0f, 8.12f, 2.05f) * p.scale, dir = (Vector3.down + q * Vector3.forward * 0.12f).normalized, color = p.variant == 1 ? new Color(1f, 0.62f, 0.32f) : new Color(1f, 0.82f, 0.62f), candela = 1650f, angle = 138f, range = 27f });
                if (p.kind == PropKind.TunnelLamp) lamps.Add(new LampPool.Lamp { pos = p.pos + Vector3.down * 0.14f, dir = Vector3.down, color = new Color(1f, 0.88f, 0.70f), candela = 720f, angle = 150f, range = 16f });
                if (g.GetComponent<Rigidbody>() == null) Static(g, StaticEditorFlags.OccludeeStatic);
            }
            // Coloured spill from shop signs onto the wet pavement
            Color[] glow = { new Color(1f, 0.22f, 0.50f), new Color(0.25f, 0.80f, 1f), new Color(1f, 0.62f, 0.25f), new Color(0.45f, 0.40f, 1f) };
            foreach (var b in plan.Buildings) if (b.shop) lamps.Add(new LampPool.Lamp { pos = MX.XZ(b.centre + b.Front * (b.depth * 0.5f + 0.7f), 3.9f), dir = (Vector3.down + MX.XZ(b.Front) * 0.7f).normalized, color = glow[b.seed % 4], candela = 170f, angle = 140f, range = 13f });

            var pool = new GameObject("Lamp pool").AddComponent<LampPool>(); pool.lamps = lamps.ToArray(); var moon = Moon(); var weather = new GameObject("Weather").AddComponent<WeatherController>(); Volume(weather.transform, profile);
            var s = new GameObject("City scene").AddComponent<CityScene>(); s.city = city; s.moon = moon; s.lamps = pool; s.weather = weather; EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
            StaticOcclusionCulling.smallestOccluder = 6f; StaticOcclusionCulling.smallestHole = 0.5f; StaticOcclusionCulling.backfaceThreshold = 100f; if (!StaticOcclusionCulling.Compute()) Debug.LogWarning("Gece Hattı: occlusion culling could not be computed. The city still runs, with more draw calls."); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
            Debug.Log($"Gece Hattı: city built with {geo.Meshes.Count} meshes, {plan.Buildings.Count} buildings, {plan.Props.Count} props and {lamps.Count} lamp positions.");
        }

        private static void Swap(GameObject g, string from, string to)
        {
            var target = MaterialLibrary.Get(to); foreach (var r in g.GetComponentsInChildren<Renderer>()) { var a = r.sharedMaterials; bool hit = false; for (int i = 0; i < a.Length; i++) if (a[i] != null && a[i].name == from) { a[i] = target; hit = true; } if (!hit) continue; r.sharedMaterials = a; PrefabUtility.RecordPrefabInstancePropertyModifications(r); }
        }

        // ------------------------------------------------ garage

        public static void Garage(string path, VolumeProfile profile)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var root = new GameObject("Garage").transform; const float W = 26f, Front = -11f, Back = 6f, H = 4.4f; float depth = Back - Front, mid = (Front + Back) * 0.5f;
            var parts = new Dictionary<string, MeshData>(); MeshData M(string mat) { if (!parts.TryGetValue(mat, out var d)) parts[mat] = d = new MeshData(); return d; }
            M("DeckFloor").Box(new Vector3(0f, -0.2f, mid), Vector2.right, W, 0.2f, depth, 4f); M("Concrete").Box(new Vector3(0f, 0f, Back + 0.1f), Vector2.right, W, H, 0.2f, 4f); M("Concrete").Box(new Vector3(0f, 0f, Front - 0.1f), Vector2.right, W, H, 0.2f, 4f); foreach (float x in new[] { -1f, 1f }) M("Concrete").Box(new Vector3(x * (W * 0.5f + 0.1f), 0f, mid), Vector2.right, 0.2f, H, depth, 4f); M("Roof").Box(new Vector3(0f, H, mid), Vector2.right, W, 0.2f, depth, 4f, true);
            foreach (float x in new[] { -9f, -3f, 3f, 9f }) { M("Concrete").Box(new Vector3(x, 0f, Back - 0.35f), Vector2.right, 0.5f, H, 0.5f, 4f); M("NeonAmber").Box(new Vector3(x, 0.4f, Back - 0.62f), Vector2.right, 0.05f, 3.2f, 0.04f, 1f); M("Marking").Box(new Vector3(x, 0f, 1f), Vector2.right, 0.10f, 0.004f, 6f, 1f); }
            foreach (float z in new[] { -6f, 0f }) M("Metal").Box(new Vector3(0f, H - 0.45f, z), Vector2.right, W, 0.3f, 0.2f, 2f, true);
            foreach (var kv in parts) { string store = $"{Ed.Generated}/Garage/{kv.Key}.asset"; Ed.Folder(Ed.Generated + "/Garage"); AssetDatabase.DeleteAsset(store); var mesh = Bake(kv.Value, "Garage_" + kv.Key); AssetDatabase.CreateAsset(mesh, store); var g = Child(root, kv.Key).gameObject; g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get(kv.Key); g.AddComponent<MeshCollider>().sharedMesh = mesh; }

            // Sign over the middle bay: top quarter of the sign sheet
            var sign = new MeshData(); sign.Quad(new Vector3(2.4f, 3.25f, Back - 0.05f), new Vector3(-2.4f, 3.25f, Back - 0.05f), new Vector3(-2.4f, 3.85f, Back - 0.05f), new Vector3(2.4f, 3.85f, Back - 0.05f), Vector3.back, new Vector2(1f, 0.75f), new Vector2(0f, 0.75f), new Vector2(0f, 1f), new Vector2(1f, 1f)); string sp = Ed.Generated + "/Garage/Sign.asset"; AssetDatabase.DeleteAsset(sp); var sm = Bake(sign, "Garage_Sign"); AssetDatabase.CreateAsset(sm, sp); var sg = Child(root, "Sign").gameObject; sg.AddComponent<MeshFilter>().sharedMesh = sm; sg.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("GarageSigns");

            void Put(string name, Vector3 at, float yaw, string folder = "Garage") { var p = PrefabFactory.Prop(name, folder); if (p == null) return; var g = (GameObject)PrefabUtility.InstantiatePrefab(p, root); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); }
            Put("ToolChest", new Vector3(-3.0f, 0f, 4.9f), 180f); Put("Workbench", new Vector3(-6f, 0f, 5.3f), 180f); Put("Shelf", new Vector3(6f, 0f, 5.5f), 180f); Put("Shelf", new Vector3(0f, 0f, 5.5f), 180f); Put("TyreStack", new Vector3(3.0f, 0f, 4.9f), 0f); Put("TyreStack", new Vector3(3.9f, 0f, 5.1f), 40f); Put("GarageLift", new Vector3(-10.9f, 0f, 1.2f), 180f); Put("Drum", new Vector3(8.6f, 0f, 4.9f), 0f, "Props"); Put("Drum", new Vector3(9.4f, 0f, 5.2f), 30f, "Props");
            for (int i = -1; i <= 1; i++) foreach (float z in new[] { -3.4f, 2.0f }) { var at = new Vector3(i * 6f, H - 0.5f, z); Put("GarageLight", at, 90f); LightKit.Spot(root, "Work light", at + Vector3.down * 0.1f, Quaternion.Euler(90f, 0f, 0f), 140f, 0.4f, 11f, 620f, new Color(1f, 0.93f, 0.84f), z < 0f); }

            var scene = new GameObject("Garage scene").AddComponent<GarageScene>(); for (int i = 0; i < Profile.Slots; i++) { var b = Child(scene.transform, "Bay " + (i + 1)); b.SetPositionAndRotation(new Vector3((i - 1) * 6f, 0f, 1f), Quaternion.Euler(0f, 180f, 0f)); scene.bays[i] = b; }
            Volume(root, profile); scene.view = Camera("Garage camera", Color.black); scene.view.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, -5f), Quaternion.identity); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
        }
    }
}
