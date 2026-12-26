using System.Collections.Generic;
using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>One signal head. Its state comes from <see cref="Signals"/>, the same function traffic and police use.</summary>
    public sealed class TrafficLightHead : MonoBehaviour
    {
        public int node, phase;
        private static readonly string[] Lens = { "SignalRed", "SignalAmber", "SignalGreen" };
        private static readonly Color[] Colors = { new Color(1f, 0.03f, 0.02f), new Color(1f, 0.45f, 0.02f), new Color(0.05f, 1f, 0.35f) };
        private static readonly List<Material> Buffer = new List<Material>(8);
        private readonly List<(Renderer r, int slot, int lens)> _slots = new List<(Renderer, int, int)>(); private int _state = -1; private float _timer;

        private void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) for (int k = 0; k < 3; k++) if (m[i] != null && m[i].name == Lens[k]) _slots.Add((r, i, k)); }
            _timer = Random.value * 0.2f;
        }

        private void Update()
        {
            _timer -= Time.deltaTime; if (_timer > 0f) return; _timer = 0.2f; int s = (int)Signals.State(node, phase, TrafficManager.Clock); if (s == _state) return; _state = s;
            foreach (var (r, slot, lens) in _slots) { var m = CarMaterials.Lamp(Lens[lens], Colors[lens] * (lens == s ? 130f : 0.6f)); if (m == null) continue; r.GetSharedMaterials(Buffer); Buffer[slot] = m; r.SetSharedMaterials(Buffer); }
        }
    }
}
