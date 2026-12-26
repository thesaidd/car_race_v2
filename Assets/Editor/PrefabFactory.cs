using System.Collections.Generic;
using GeceHatti.Core;
using UnityEditor;
using UnityEngine;

namespace GeceHatti.EditorTools
{
    /// <summary>Turns imported models into prefabs with HDRP materials, LOD groups and simple colliders.</summary>
    internal static class PrefabFactory
    {
        private const string Dir = Ed.Generated + "/Prefabs";
        private static readonly Dictionary<string, GameObject> Props = new Dictionary<string, GameObject>();

        /// <summary>Forgets prefabs from an earlier build in the same editor session, so changed models are picked up.</summary>
        public static void Reset() => Props.Clear();

        private static GameObject Model(string path) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Ed.Art}/Models/{path}.fbx");
        private static GameObject Save(GameObject g, string sub) { Ed.Folder($"{Dir}/{sub}"); var p = PrefabUtility.SaveAsPrefabAsset(g, $"{Dir}/{sub}/{g.name}.prefab"); Object.DestroyImmediate(g); return p; }

        public static GameAssets.CarEntry[] Cars()
        {
            var list = new List<GameAssets.CarEntry>();
            foreach (var spec in new[] { CarCatalog.Poyraz, CarCatalog.Lodos, CarCatalog.Karayel, CarCatalog.Police, CarCatalog.Sedan, CarCatalog.Van })
            {
                bool police = spec.id == "polis"; string file = police ? "poyraz_gt" : spec.id; var model = Model("Cars/" + file); if (model == null) { Debug.LogWarning($"Gece Hattı: {file}.fbx is missing. A placeholder is used for {spec.id}."); continue; }
                var copy = Object.Instantiate(model); foreach (var old in copy.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(old); var rig = CarAssembler.Assemble(copy, spec, police); Object.DestroyImmediate(copy); MaterialLibrary.Assign(rig.gameObject); Check(rig, spec); list.Add(new GameAssets.CarEntry { id = spec.id, prefab = Save(rig.gameObject, "Cars") });
            }
            return list.ToArray();
        }

        /// <summary>Catches a wrong axis or scale from a model re-export before anyone has to drive it.</summary>
        private static void Check(CarRig rig, CarSpec spec)
        {
            var b = new Bounds(rig.transform.position, Vector3.zero); foreach (var r in rig.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); Vector3 want = spec.bodySize, got = b.size;
            // The headlights have to end up at the front: submesh bounds are readable even when the mesh data is not.
            bool forward = true; foreach (var r in rig.GetComponentsInChildren<MeshRenderer>()) { var mesh = r.GetComponent<MeshFilter>().sharedMesh; var mats = r.sharedMaterials; for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++) if (mats[i].name == "Headlight" && r.transform.TransformPoint(mesh.GetSubMesh(i).bounds.center).z < 0f) forward = false; }
            bool ok = forward && Mathf.Abs(got.z - want.z) < 0.5f && Mathf.Abs(got.x - want.x) < 0.5f && got.y < want.y + 0.6f && rig.front > 1f && rig.back < -1f; if (!ok) Debug.LogError($"Gece Hattı: {spec.id} has size {got} instead of about {want}, headlights at the front: {forward}. Re-export it with +Z forward, metres.");
        }

        public static GameObject Cockpit()
        {
            var model = Model("Cars/cockpit"); if (model == null) { Debug.LogWarning("Gece Hattı: cockpit.fbx is missing. The cockpit camera shows gauges only."); return null; }
            var g = Object.Instantiate(model); g.name = "Cockpit"; MaterialLibrary.Assign(g); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; GeceHatti.Layers.Set(g, GeceHatti.Layers.Prop); return Save(g, "Cars");
        }

        public static GameObject Prop(string name, string folder = "Props")
        {
            if (Props.TryGetValue(name, out var done) && done != null) return done; var model = Model($"{folder}/{name}"); if (model == null) { Debug.LogWarning($"Gece Hattı: {name}.fbx is missing and is left out."); return null; }
            var root = new GameObject(name); var copy = Object.Instantiate(model, root.transform, false); copy.name = "Model"; foreach (var old in copy.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(old);
            MaterialLibrary.Assign(root, name.StartsWith("Sign") ? name : null); var all = copy.GetComponentsInChildren<Renderer>(); var lods = new List<Renderer>[2] { new List<Renderer>(), new List<Renderer>() }; foreach (var r in all) lods[r.name.EndsWith("_LOD1") ? 1 : 0].Add(r);
            var group = root.AddComponent<LODGroup>(); float cull = name == "Crane" || name == "BridgeTower" || name == "Antenna" ? 0.003f : 0.009f; group.SetLODs(lods[1].Count > 0 ? new[] { new LOD(0.10f, lods[0].ToArray()), new LOD(cull, lods[1].ToArray()) } : new[] { new LOD(cull, lods[0].ToArray()) }); group.RecalculateBounds();
            Shape(root, name); return Props[name] = Save(root, folder);
        }

        private static void Shape(GameObject g, string name)
        {
            void Box(Vector3 c, Vector3 s) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; } void Pole(float r, float h) { var c = g.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h; c.center = new Vector3(0f, h * 0.5f, 0f); }
            void Loose(float mass) { var b = g.AddComponent<Rigidbody>(); b.mass = mass; b.isKinematic = true; b.interpolation = RigidbodyInterpolation.Interpolate; g.AddComponent<Knockable>(); }
            int layer = GeceHatti.Layers.Prop;
            switch (name)
            {
                case "StreetLamp": Pole(0.15f, 6f); break;
                case "TrafficLight": Pole(0.12f, 3.7f); g.AddComponent<TrafficLightHead>(); break;
                case "Tree": Pole(0.16f, 3f); break;
                case "Barrier": Box(new Vector3(0f, 0.43f, 0f), new Vector3(3f, 0.86f, 0.5f)); break;
                case "Bollard": Pole(0.09f, 0.95f); Loose(14f); break;
                case "SignNoEntry": case "SignCurve": case "SignParking": case "SignTunnel": case "ParkingMarker": Pole(0.12f, 2.6f); Loose(16f); break;
                case "Drum": Pole(0.3f, 0.88f); Loose(35f); break;
                case "Pallet": Box(new Vector3(0f, 0.08f, 0f), new Vector3(1.2f, 0.16f, 1.1f)); Loose(18f); break;
                case "Bench": Box(new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.9f, 0.5f)); Loose(45f); break;
                case "Dumpster": Box(new Vector3(0f, 0.6f, 0f), new Vector3(1.75f, 1.2f, 1.1f)); break;
                case "Container": Box(new Vector3(0f, 1.3f, 0f), new Vector3(6.06f, 2.6f, 2.44f)); layer = 0; break;
                case "Crane": foreach (float x in new[] { -34f, 34f }) foreach (float z in new[] { -9f, 9f }) Box(new Vector3(x, 9f, z), new Vector3(1.6f, 18f, 2.2f)); break;
                case "BridgeTower": foreach (float x in new[] { -10.2f, 10.2f }) Box(new Vector3(x, 5f, 0f), new Vector3(1.6f, 16f, 2.6f)); break;
            }
            GeceHatti.Layers.Set(g, layer);
        }
    }
}
