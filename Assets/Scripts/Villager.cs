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

        Vector3[] meet;
        int meetAt;
        float meetFacing;
        /// <summary>Stands at the place where it was asked to come, and has turned round.</summary>
        public bool Met => meet != null && meetAt == meet.Length && Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, meetFacing)) < 2;
        protected override bool Meeting => meet != null;
        /// <summary>Somebody asked it to come and has not let it go yet.</summary>
        public bool Asked => meet != null;

        /// <summary>Asks it to come along a way to its end and to look that way. before: it starts only so many metres before the end, for when nobody can see it.</summary>
        public void Meet(Vector3[] way, float facing, float before = -1)
        {
            meet = way;
            meetFacing = facing;
            meetAt = 0;
            for (int i = 1; i < way.Length; i++) if ((way[i] - transform.position).sqrMagnitude < (way[meetAt] - transform.position).sqrMagnitude) meetAt = i;
            for (int i = way.Length - 1; before >= 0 && i > 0; i--)
            {
                float l = (way[i] - way[i - 1]).magnitude;
                if (before <= l || i == 1)
                {
                    meetAt = i;
                    transform.SetPositionAndRotation(Vector3.Lerp(way[i], way[i - 1], before / l), Quaternion.LookRotation(way[i] - way[i - 1]));
                    break;
                }
                before -= l;
            }
        }

        /// <summary>Goes back to its own day after a moment.</summary>
        public void Part()
        {
            meet = null;
            step = 0;
            home = false;
            wait = 2.5f;
            current = Act.Pass;
        }

        protected override void Awake()
        {
            base.Awake();
            transform.position = route[0].position;
            current = route[0].act;
            wait = stopSeconds;
        }

        protected override float Facing => meet != null ? meetFacing : step > 0 ? errand[step - 1].facing : route[Mathf.Clamp(target - direction, 0, route.Length - 1)].facing;

        protected override Vector3? Destination(float dt)
        {
            if (meet != null) return meetAt < meet.Length ? meet[meetAt] : null;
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
            if (meet != null) { meetAt++; current = Act.Pass; return; }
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
