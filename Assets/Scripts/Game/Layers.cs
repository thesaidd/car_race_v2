using UnityEngine;

namespace GeceHatti
{
    /// <summary>Layer numbers. The project builder gives them names in the Tag Manager.</summary>
    public static class Layers
    {
        public const int Vehicle = 8, Prop = 9;
        /// <summary>What wheels can stand on: everything except vehicles, loose props and Ignore Raycast.</summary>
        public const int GroundMask = ~((1 << Vehicle) | (1 << Prop) | (1 << 2));
        /// <summary>Things that block sight: the static world only.</summary>
        public const int SightMask = 1;

        public static void Set(GameObject root, int layer)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
