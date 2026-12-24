using UnityEngine;

namespace Qarya
{
    /// <summary>Somebody in a line of dabke. The party moves the line.</summary>
    public class Dancer : Person
    {
        protected override void Awake() { base.Awake(); current = Act.Dance; }
        protected override Vector3? Destination(float dt) => null;
        protected override void Arrived() { }
        protected override float Facing => transform.eulerAngles.y;
    }
}
