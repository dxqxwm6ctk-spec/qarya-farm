using UnityEngine;

namespace Qarya
{
    /// <summary>Something in the world that answers a tap, other than the plots.</summary>
    public class Spot : MonoBehaviour
    {
        public enum Kind { Stall, OrderBoard, Tree, Workshop, Customer, Well, Land, Place, Home, House, Person, Animal, Donkey, Bus, Market, Cannon, Pet }
        public Kind kind;
        [Tooltip("Place in the config list of its kind, or the order slot of a customer.")] public int index;
        [Tooltip("Who it is, for people, or which one of the animals.")] public string who;
        [Tooltip("Height of the bubble above it.")] public float badgeHeight = 2.5f;
    }
}
