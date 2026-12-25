using UnityEngine;

namespace Qarya
{
    /// <summary>The donkey grinds, then the screw comes down and the oil runs. Without work the donkey goes off to graze.</summary>
    public class PressView : WorkshopView
    {
        [Tooltip("Mill stone and beam turn together around the post.")] public Transform wheel;
        [Tooltip("The donkey's place at the beam.")] public Transform harness;
        [Tooltip("The animal that walks, and what is seen of it.")] public Transform beast, donkey;
        public DonkeyRig rig;
        public Transform plate, oil;
        [Tooltip("What the donkey wears, in the order of the config.")] public GameObject[] dress;
        public GameObject olives, stream;
        public Vector3 pasture;
        public float plateUp = 1.42f, plateDown = 1.07f;

        float speed, plateAt = 1, pool, idle, wait, pace;
        Vector3? wander;
        bool harnessed = true;

        public bool Harnessed => harnessed;
        /// <summary>Keeps donkey and stone where they are, so that somebody can talk to it.</summary>
        [System.NonSerialized] public bool hold;
        /// <summary>The mill has something to grind.</summary>
        public bool Busy { get; private set; }
        /// <summary>Somebody else leads the donkey at the moment.</summary>
        public bool Lent { get; private set; }

        public void Lend() { Lent = true; harnessed = false; pace = 0; }
        public void TakeBack() { Lent = false; wander = pasture; wait = 0; }

        public override void Refresh(FarmLogic farm)
        {
            base.Refresh(farm);
            for (int i = 0; i < dress.Length; i++) dress[i].SetActive(i < farm.State.donkey);
        }

        protected override void Animate(bool working, float progress, float dt)
        {
            idle = working ? 0 : idle + dt;
            Busy = working;
            speed = Mathf.MoveTowards(speed, working && harnessed && !hold ? 34 : 0, dt * (hold ? 70 : 40));
            wheel.Rotate(0, speed * dt, 0, Space.Self);
            if (harnessed && idle > 6 && speed == 0) { harnessed = false; wander = pasture; }

            if (!Lent) rig.eat = 0;
            if (Lent) pace = 0;
            else if (harnessed) beast.SetPositionAndRotation(harness.position, harness.rotation);
            else if (hold) pace = 0;
            else Roam(working, dt);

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

        /// <summary>Walks to work or around the pasture, never through the mill.</summary>
        void Roam(bool toWork, float dt)
        {
            if (!toWork && wander == null)
            {
                rig.eat = 1;
                pace = 0;
                if ((wait -= dt) > 0) return;
                var r = Random.insideUnitCircle * 0.8f;
                wander = pasture + new Vector3(r.x, 0, r.y);
            }
            var to = (toWork ? harness.position : wander.Value) - beast.position;
            to.y = 0;
            float far = to.magnitude;
            if (far < (toWork ? 0.01f : 0.08f))
            {
                pace = 0;
                if (!toWork) { wander = null; wait = Random.Range(6f, 14f); return; }
                beast.rotation = Quaternion.RotateTowards(beast.rotation, harness.rotation, 120 * dt);
                harnessed = Quaternion.Angle(beast.rotation, harness.rotation) < 0.5f;
                return;
            }
            // From one tuft to the next it hardly lifts its head.
            bool stroll = !toWork && Vector3.Distance(beast.position, pasture) < 1.3f;
            if (stroll) rig.eat = 0.75f;

            const float around = 1.85f;
            var dir = to / far;
            var mill = wheel.position - beast.position;
            mill.y = 0;
            float ahead = Vector3.Dot(mill, dir);
            if (ahead > 0 && ahead < far && (mill - dir * ahead).magnitude < around && mill.magnitude < around + 0.5f)
            {
                var side = Vector3.Cross(Vector3.up, mill).normalized;
                dir = (side * (Vector3.Dot(side, dir) >= 0 ? 1 : -1) - mill.normalized * Mathf.Clamp(around + 0.1f - mill.magnitude, -1, 1)).normalized;
            }
            // It turns first and then goes, like something with four legs. The last bit to the beam it shuffles.
            bool shuffle = far < (toWork ? 0.4f : 0.2f);
            beast.rotation = Quaternion.RotateTowards(beast.rotation, !shuffle ? Quaternion.LookRotation(dir) : toWork ? harness.rotation : beast.rotation, 130 * dt);
            float facing = shuffle ? 1 : Mathf.Clamp01(Vector3.Dot(beast.forward, dir) * 1.6f - 0.2f);
            pace = Mathf.MoveTowards(pace, Mathf.Min(stroll ? 0.4f : toWork ? 1.5f : 1.1f, far * 2 + 0.12f) * facing, dt * 1.8f);
            var step = Vector3.Slerp(beast.forward, dir, shuffle ? 1 : 0.35f) * Mathf.Min(far, pace * dt);
            var at = beast.position + new Vector3(step.x, 0, step.z);
            float floor = (rig.Floor(at + beast.forward * 0.36f) + rig.Floor(at - beast.forward * 0.36f)) * 0.5f;
            at.y = Mathf.MoveTowards(beast.position.y, floor, dt * 0.25f);
            beast.position = at;
        }
    }
}
