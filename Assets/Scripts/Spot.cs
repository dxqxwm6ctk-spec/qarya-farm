using UnityEngine;

namespace Qarya
{
    /// <summary>Something in the world that answers a tap, other than the wheat plots.</summary>
    public class Spot : MonoBehaviour
    {
        public enum Kind { Stall, OrderBoard, Tree, Press }
        public Kind kind;
        public int index;
        [Tooltip("Height of the bubble above it.")] public float badgeHeight = 2.5f;
    }
}
