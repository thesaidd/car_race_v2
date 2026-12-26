using System.Collections.Generic;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Grip of a static collider. Registered in a dictionary so wheels can look it up without GetComponent.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Surface : MonoBehaviour
    {
        public float grip = 1f;
        private static readonly Dictionary<Collider, float> Map = new Dictionary<Collider, float>();
        private Collider _collider;

        private void OnEnable() { _collider = GetComponent<Collider>(); Map[_collider] = grip; }
        private void OnDisable() { if (_collider != null) Map.Remove(_collider); }
        public static float Grip(Collider c) => Map.TryGetValue(c, out float g) ? g : 0.94f;
    }
}
