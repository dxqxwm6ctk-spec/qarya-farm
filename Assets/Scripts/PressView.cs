using UnityEngine;

namespace Qarya
{
    /// <summary>The donkey grinds, then the screw comes down and the oil runs. Without work the donkey goes off to graze.</summary>
    public class PressView : WorkshopView
    {
        [Tooltip("Mill stone and beam turn together around the post.")] public Transform wheel;
        [Tooltip("The donkey's place at the beam.")] public Transform harness;
        [Tooltip("The animal that walks, and its body that nods.")] public Transform beast, donkey;
        public Transform plate, oil;
        [Tooltip("Front left, front right, back left, back right.")] public Transform[] legs;
        [Tooltip("What the donkey wears, in the order of the config.")] public GameObject[] dress;
        public GameObject olives, stream;
        public Vector3 pasture;
        public float plateUp = 1.42f, plateDown = 1.07f;

        float speed, stride, plateAt = 1, pool, idle, wait, eat;
        Vector3? wander;
        bool harnessed = true;

        public bool Harnessed => harnessed;

        public override void Refresh(FarmLogic farm)
        {
            base.Refresh(farm);
            for (int i = 0; i < dress.Length; i++) dress[i].SetActive(i < farm.State.donkey);
        }

        protected override void Animate(bool working, float progress, float dt)
        {
            idle = working ? 0 : idle + dt;
            speed = Mathf.MoveTowards(speed, working && harnessed ? 34 : 0, dt * 40);
            wheel.Rotate(0, speed * dt, 0, Space.Self);
            if (harnessed && idle > 6 && speed == 0) { harnessed = false; wander = pasture; }

            float walk = speed / 34;
            stride += speed * dt * 0.17f;
            eat = Mathf.MoveTowards(eat, 0, dt * 2);
            if (harnessed) beast.SetPositionAndRotation(harness.position, harness.rotation);
            else walk = Roam(working, dt);

            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(stride * 1.6f + (i is 0 or 3 ? 0 : Mathf.PI)) * 24 * walk, 0, 0);
            donkey.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(stride * 1.6f)) * 0.025f * walk);
            donkey.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 1.5f + eat * 13, Mathf.Sin(Time.time * 0.6f) * 2, 0);

            olives.SetActive(working && progress < 0.75f);
            float squeeze = Mathf.InverseLerp(0.4f, 0.65f, progress);
            plateAt = Mathf.MoveTowards(plateAt, 1 - squeeze, dt * 0.8f);
            var p = plate.localPosition;
            plate.localPosition = new Vector3(p.x, Mathf.Lerp(plateDown, plateUp, plateAt), p.z);
            plate.localRotation = Quaternion.Euler(0, plateAt * 900, 0);
            stream.SetActive(working && squeeze > 0.6f);
            pool = Mathf.MoveTowards(pool, Mathf.InverseLerp(0.55f, 1, progress), dt * 0.7f);
            oil.gameObject.SetActive(pool > 0.02f);
            oil.localScale = new Vector3(pool, 1, pool);
        }

        /// <summary>Walks to work or around the pasture, never through the mill. Returns how much it walks.</summary>
        float Roam(bool toWork, float dt)
        {
            if (!toWork && wander == null)
            {
                eat = Mathf.MoveTowards(eat, 1, dt * 4);
                if ((wait -= dt) > 0) return 0;
                var r = Random.insideUnitCircle * 0.8f;
                wander = pasture + new Vector3(r.x, 0, r.y);
            }
            var goal = toWork ? harness.position : wander.Value;
            var to = goal - beast.position;
            to.y = 0;
            if (to.magnitude < 0.08f)
            {
                if (toWork) harnessed = Quaternion.Angle(beast.rotation, harness.rotation) < 8;
                else { wander = null; wait = Random.Range(4f, 9f); }
                beast.rotation = Quaternion.RotateTowards(beast.rotation, toWork ? harness.rotation : beast.rotation, 220 * dt);
                return 0.4f;
            }
            const float around = 1.85f;
            var dir = to.normalized;
            var mill = wheel.position - beast.position;
            mill.y = 0;
            float ahead = Vector3.Dot(mill, dir);
            if (ahead > 0 && ahead < to.magnitude && (mill - dir * ahead).magnitude < around && mill.magnitude < around + 0.5f)
            {
                var side = Vector3.Cross(Vector3.up, mill).normalized;
                dir = (side * (Vector3.Dot(side, dir) >= 0 ? 1 : -1) - mill.normalized * Mathf.Clamp(around + 0.1f - mill.magnitude, -1, 1)).normalized;
            }
            float length = Mathf.Min(to.magnitude, (toWork ? 1.9f : 1.0f) * dt);
            beast.position += dir * length;
            beast.rotation = Quaternion.RotateTowards(beast.rotation, Quaternion.LookRotation(dir), 260 * dt);
            stride += length * 3.2f;
            return 1;
        }
    }
}
