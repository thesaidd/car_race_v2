using System;
using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Visual model of a car: wheel pivots, paint and lamp slots. Holds no physics, so racers, police and traffic share it.</summary>
    public sealed class CarRig : MonoBehaviour
    {
        private struct Slot { public Renderer renderer; public int index; }
        private enum Lamp { Off, Low, High }

        public string carId = "";
        [Tooltip("Front left, front right, rear left, rear right")] public Transform[] pivots = new Transform[4];
        public Transform[] spinners = new Transform[4];
        public float front = 2.2f, back = -2.2f, wheelRadius = 0.34f, comHeight = 0.46f;

        private readonly Dictionary<string, List<Slot>> _slots = new Dictionary<string, List<Slot>>();
        private static readonly List<Material> Buffer = new List<Material>(16);
        private Lamp _tail = Lamp.Off, _head = Lamp.Off; private int _signal = 2, _siren = -1; private float _roll; private bool _ready;

        private void Awake() => Collect();

        private void Collect()
        {
            if (_ready) return; _ready = true;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!_slots.TryGetValue(mats[i].name, out var list)) _slots[mats[i].name] = list = new List<Slot>();
                    list.Add(new Slot { renderer = r, index = i });
                }
            }
        }

        private void Assign(string slot, Material m)
        {
            Collect();
            if (m == null || !_slots.TryGetValue(slot, out var list)) return;
            foreach (var s in list) { s.renderer.GetSharedMaterials(Buffer); Buffer[s.index] = m; s.renderer.SetSharedMaterials(Buffer); }
        }

        public void Paint(Color c) => Assign("CarPaint", CarMaterials.Paint(c));

        public void Tail(bool braking)
        {
            var want = braking ? Lamp.High : Lamp.Low; if (want == _tail) return; _tail = want;
            Assign("Taillight", CarMaterials.Lamp("Taillight", new Color(1f, 0.03f, 0.02f) * (braking ? 190f : 26f)));
        }

        public void Head(bool high)
        {
            var want = high ? Lamp.High : Lamp.Low; if (want == _head) return; _head = want;
            Assign("Headlight", CarMaterials.Lamp("Headlight", new Color(1f, 0.93f, 0.82f) * (high ? 320f : 120f)));
        }

        /// <summary>Both indicators share one material slot, so any turn blinks the pair: 0 = off, 1 = lit.</summary>
        public void Indicator(bool lit)
        {
            int want = lit ? 1 : 0; if (want == _signal) return; _signal = want;
            Assign("Indicator", CarMaterials.Lamp("Indicator", new Color(1f, 0.42f, 0.02f) * (lit ? 160f : 3f)));
        }

        /// <summary>-1 = off, otherwise which half of the light bar is lit.</summary>
        public void Siren(int phase)
        {
            if (phase == _siren) return; _siren = phase;
            Assign("PoliceRed", CarMaterials.Lamp("PoliceRed", new Color(1f, 0.02f, 0.02f) * (phase == 0 ? 520f : 4f)));
            Assign("PoliceBlue", CarMaterials.Lamp("PoliceBlue", new Color(0.03f, 0.12f, 1f) * (phase == 1 ? 640f : 4f)));
        }

        public void Wheel(int i, Vector3 local, float steer, float angle)
        {
            if (pivots[i] == null) return;
            pivots[i].localPosition = local; pivots[i].localRotation = Quaternion.Euler(0f, steer * Mathf.Rad2Deg, 0f);
            spinners[i].localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0f, 0f);
        }

        /// <summary>Simple rolling for cars without a wheel simulation.</summary>
        public void Roll(float speed, float steer, float dt)
        {
            _roll = Mathf.Repeat(_roll + speed * dt / wheelRadius, Mathf.PI * 2f);
            for (int i = 0; i < 4; i++) if (pivots[i] != null)
                {
                    pivots[i].localRotation = Quaternion.Euler(0f, i < 2 ? steer * Mathf.Rad2Deg : 0f, 0f);
                    spinners[i].localRotation = Quaternion.Euler(_roll * Mathf.Rad2Deg, 0f, 0f);
                }
        }
    }

    /// <summary>Turns an imported car model into a rig. Used by the project builder, and at runtime for the placeholder car when a model is missing.</summary>
    public static class CarAssembler
    {
        /// <summary>The origin of the result is the centre of mass, which is also the origin of <see cref="VehicleSim"/>.</summary>
        public static CarRig Assemble(GameObject model, CarSpec spec, bool police)
        {
            var root = new GameObject(spec.id); var rig = root.AddComponent<CarRig>();
            rig.carId = spec.id; rig.wheelRadius = spec.wheelRadius; rig.comHeight = spec.comHeight;
            var body = Child(root.transform, "Body", new Vector3(0f, -spec.comHeight, 0f));
            var parts = new Dictionary<string, Transform>();
            if (model != null) foreach (var t in model.GetComponentsInChildren<Transform>(true)) parts[t.name] = t;

            var lods = new List<Renderer>[3]; for (int i = 0; i < 3; i++) lods[i] = new List<Renderer>();
            bool any = false;
            for (int i = 0; i < 3; i++) if (parts.TryGetValue("Body_LOD" + i, out var p)) { Move(p, body); lods[i].Add(p.GetComponent<Renderer>()); any = true; }
            if (!any)
            {
                Vector3 s = spec.bodySize; var a = Box(body, new Vector3(0f, s.y * 0.42f, 0f), new Vector3(s.x, s.y * 0.45f, s.z)); var b = Box(body, new Vector3(0f, s.y * 0.8f, -s.z * 0.05f), new Vector3(s.x * 0.8f, s.y * 0.38f, s.z * 0.45f));
                foreach (var l in lods) { l.Add(a); l.Add(b); }
            }
            if (police && parts.TryGetValue("Lightbar", out var bar)) { Move(bar, body); foreach (var l in lods) l.Add(bar.GetComponent<Renderer>()); }

            var mounts = new VehicleSim(spec, HandlingMode.Balanced).Wheels;
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = mounts[i].localMount; at.y = -spec.comHeight + spec.wheelRadius;
                var pivot = Child(root.transform, "Wheel" + i, at); var spin = Child(pivot, "Spin", Vector3.zero); rig.pivots[i] = pivot; rig.spinners[i] = spin;
                var turn = mounts[i].left ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity; var hub = Child(spin, "Hub", Vector3.zero); hub.localRotation = turn;
                if (parts.TryGetValue("Wheel_LOD0", out var w0)) lods[0].Add(Copy(w0, hub)); else { var c = Cylinder(hub, spec.wheelRadius, spec.wheelWidth); foreach (var l in lods) l.Add(c); }
                if (parts.TryGetValue("Wheel_LOD1", out var w1)) { var r = Copy(w1, hub); lods[1].Add(r); lods[2].Add(r); }
                if (parts.TryGetValue("Caliper", out var cal)) { var h = Child(pivot, "Fixed", Vector3.zero); h.localRotation = turn; lods[0].Add(Copy(cal, h)); }
            }

            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.22f, lods[0].ToArray()), new LOD(0.07f, lods[1].ToArray()), new LOD(0.008f, lods[2].ToArray()) });
            group.RecalculateBounds();

            Bounds bounds = lods[0][0].bounds; rig.front = bounds.max.z; rig.back = bounds.min.z;
            Colliders(root, spec, rig);
            Layers.Set(root, Layers.Vehicle);
            return rig;
        }

        private static void Colliders(GameObject root, CarSpec spec, CarRig rig)
        {
            Vector3 s = spec.bodySize; float ground = -spec.comHeight; float z = (rig.front + rig.back) * 0.5f, len = Mathf.Max(3f, rig.front - rig.back);
            var low = root.AddComponent<BoxCollider>(); low.center = new Vector3(0f, ground + 0.22f + s.y * 0.23f, z); low.size = new Vector3(s.x * 0.96f, s.y * 0.46f, len * 0.97f);
            var high = root.AddComponent<BoxCollider>(); high.center = new Vector3(0f, ground + s.y * 0.80f, z - len * 0.04f); high.size = new Vector3(s.x * 0.72f, s.y * 0.38f, len * 0.42f);
        }

        private static Transform Child(Transform parent, string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t; }
        /// <summary>Keeps the rotation and scale the importer gave the node.</summary>
        private static void Move(Transform t, Transform parent) { Vector3 p = t.localPosition, s = t.localScale; var q = t.localRotation; t.SetParent(parent, false); t.localPosition = p; t.localRotation = q; t.localScale = s; }
        private static Renderer Copy(Transform t, Transform parent) { var c = UnityEngine.Object.Instantiate(t.gameObject, parent, false).transform; c.name = t.name; c.localPosition = t.localPosition; c.localRotation = t.localRotation; c.localScale = t.localScale; return c.GetComponent<Renderer>(); }

        private static Renderer Primitive(PrimitiveType type, Transform parent)
        {
            var g = GameObject.CreatePrimitive(type); g.name = "Placeholder"; var col = g.GetComponent<Collider>(); col.enabled = false;
            if (Application.isPlaying) UnityEngine.Object.Destroy(col); else UnityEngine.Object.DestroyImmediate(col);
            g.transform.SetParent(parent, false); return g.GetComponent<Renderer>();
        }
        private static Renderer Box(Transform parent, Vector3 at, Vector3 size) { var r = Primitive(PrimitiveType.Cube, parent); r.transform.localPosition = at; r.transform.localScale = size; Fix(r, "CarPaint"); return r; }
        private static Renderer Cylinder(Transform parent, float radius, float width) { var r = Primitive(PrimitiveType.Cylinder, parent); r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); r.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f); Fix(r, "Rubber"); return r; }
        private static void Fix(Renderer r, string mat) { if (!Application.isPlaying) return; var m = GameAssets.Instance.Mat(mat); if (m != null) r.sharedMaterial = m; }
    }
}
