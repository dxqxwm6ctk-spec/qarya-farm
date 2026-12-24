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
        [Tooltip("A way from the first stop to a place of work, walked while called.")] public Stop[] errand = { };
        [NonSerialized] public bool called;
        /// <summary>How many stops of the errand to go. All of them unless told otherwise.</summary>
        [NonSerialized] public int reach = int.MaxValue;
        int End => called ? Mathf.Min(reach, errand.Length) : 0;
        int step;
        /// <summary>Standing at the first stop, where the errand begins.</summary>
        bool home = true;
        public bool AtWork => errand.Length > 0 && step == errand.Length;
        int target = 1, direction = 1;
        float wait;

        protected override void Awake()
        {
            base.Awake();
            transform.position = route[0].position;
            current = route[0].act;
            wait = stopSeconds;
        }

        protected override float Facing => step > 0 ? errand[step - 1].facing : route[Mathf.Clamp(target - direction, 0, route.Length - 1)].facing;

        protected override Vector3? Destination(float dt)
        {
            if (step > 0 || called && home)
            {
                if (step == End) return null;
                return step < End ? errand[step].position : step > 1 ? errand[step - 2].position : route[0].position;
            }
            wait -= dt;
            if (called && wait > 0) { wait = 0; if (direction > 0 && target > 0) { target = Mathf.Max(0, target - 2); direction = -1; } }
            return wait <= 0 ? route[target].position : null;
        }

        protected override void Arrived()
        {
            if (step > 0 || called && home)
            {
                step += step < End ? 1 : -1;
                current = step > 0 ? errand[step - 1].act : route[0].act;
                if (step == 0) { target = 1; direction = 1; wait = stopSeconds; }
                return;
            }
            home = target == 0;
            current = route[target].act;
            if (target + direction < 0 || target + direction >= route.Length) direction = -direction;
            target += direction;
            if (current != Act.Pass) wait = stopSeconds;
        }
    }
}
