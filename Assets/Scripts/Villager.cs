using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>Strolls back and forth along a route and does something at each stop.</summary>
    public class Villager : Person
    {
        [Serializable] public struct Stop { public Vector3 position; public Act act; public float facing; }

        public Stop[] route;
        public float stopSeconds = 5;
        int target = 1, direction = 1;
        float wait;

        protected override void Awake()
        {
            base.Awake();
            transform.position = route[0].position;
            current = route[0].act;
            wait = stopSeconds;
        }

        protected override float Facing => route[Mathf.Clamp(target - direction, 0, route.Length - 1)].facing;
        protected override Vector3? Destination(float dt) => (wait -= dt) <= 0 ? route[target].position : null;

        protected override void Arrived()
        {
            current = route[target].act;
            if (target + direction < 0 || target + direction >= route.Length) direction = -direction;
            target += direction;
            if (current != Act.Pass) wait = stopSeconds;
        }
    }
}
