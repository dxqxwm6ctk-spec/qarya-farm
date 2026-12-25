using UnityEngine;

namespace Qarya
{
    /// <summary>A jointed figure that can walk somewhere, do something and celebrate. Subclasses decide what.</summary>
    public abstract class Person : MonoBehaviour
    {
        public enum Act { Pass, Wave, Work, Look, Dance }

        public Transform body, head, armLeft, armRight, footLeft, footRight;
        [Tooltip("Held up in the rain with the left hand.")] public GameObject umbrella;
        public float speed = 0.75f;
        public AudioClip step;
        [Tooltip("Keeps the right hand on a walking stick.")]
        public bool holdsCane;
        [Tooltip("A realistic person: its bones do all the moving, and the parts above are not used.")] public HumanRig human;

        /// <summary>Something wide that goes through the village. People step aside for it.</summary>
        public static Transform wide;

        /// <summary>Stands still and turns this way, for a talk.</summary>
        [System.NonSerialized] public float? listen;

        public bool Walking { get; private set; }
        public bool Cheering => cheer > 0;

        float stride, cheer, walk, act;
        protected Act current;
        Vector3 bodyRest, headRest, armLeftRest, armRightRest, footLeftRest, footRightRest;

        protected virtual void Awake()
        {
            if (human) return;
            bodyRest = body.localPosition; headRest = head.localPosition;
            armLeftRest = armLeft.localPosition; armRightRest = armRight.localPosition;
            footLeftRest = footLeft.localPosition; footRightRest = footRight.localPosition;
        }

        public void Cheer() => cheer = 1;

        /// <summary>Where to walk now, or null to stand.</summary>
        protected abstract Vector3? Destination(float dt);
        protected abstract void Arrived();
        protected abstract float Facing { get; }

        void Update()
        {
            float dt = Time.deltaTime;
            cheer = Mathf.MoveTowards(cheer, 0, dt * 0.5f);
            // On the donkey it goes where the donkey goes.
            if (human && human.Donkey) { Walking = false; Pose(); return; }
            var to = cheer > 0 || listen != null ? null : Destination(dt);
            Walking = to != null;
            float high = transform.position.y;
            if (to is { } goal) Walk(goal, dt);
            else Turn(listen ?? (cheer > 0 && !human ? 225 : Facing), dt);
            if (wide) StepAside(dt);
            // Up and down the steps of the house.
            if (human && HumanRig.floor?.Invoke(transform.position) is { } ground) transform.position = new Vector3(transform.position.x, Mathf.MoveTowards(high, ground, dt * 0.3f), transform.position.z);

            walk = Mathf.MoveTowards(walk, Walking ? 1 : 0, dt * 4);
            act = Mathf.MoveTowards(act, !Walking && cheer <= 0 ? 1 : 0, dt * 3);
            Pose();
        }

        void Walk(Vector3 goal, float dt)
        {
            var to = goal - transform.position;
            to.y = 0;
            float length = speed * dt;
            if (to.magnitude <= length)
            {
                transform.position = goal;
                Arrived();
                return;
            }
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            Turn(yaw, dt);
            // Turn first, then set off, so nobody slides sideways.
            float aligned = Mathf.InverseLerp(70, 15, Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, yaw)));
            transform.position += to.normalized * (length * aligned);
            float before = stride;
            stride += length * aligned * 8.5f;
            if ((int)(before / Mathf.PI) != (int)(stride / Mathf.PI)) SoundSpot.Once(step, transform.position, 0.16f);
        }

        void Turn(float yaw, float dt) =>
            transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(transform.eulerAngles.y, yaw, (human ? 150 : 300) * dt), 0);

        /// <summary>Keeps a little distance from the donkey when it comes along.</summary>
        void StepAside(float dt)
        {
            const float Room = 0.66f;
            var p = Quaternion.Inverse(wide.rotation) * (transform.position - wide.position);
            var off = new Vector3(p.x, 0, p.z - Mathf.Clamp(p.z, -0.6f, 0.95f));
            float far = off.magnitude;
            if (far >= Room || Meeting) return;
            var way = Mathf.Abs(off.x) < 0.05f ? Vector3.right : new Vector3(Mathf.Sign(off.x), 0, 0) + off.normalized;
            transform.position += wide.rotation * way.normalized * Mathf.Min(Room - far, dt * 1.6f);
        }

        /// <summary>It wants to be close to the donkey.</summary>
        protected virtual bool Meeting => false;

        void Pose()
        {
            if (human)
            {
                human.act = Walking || cheer > 0 ? Act.Pass : current;
                human.joy = cheer;
                human.wet = SkyView.Raining && !human.Donkey;
                return;
            }
            float t = Time.time, swing = Mathf.Sin(stride) * walk, breath = Mathf.Sin(t * 2) * 0.012f;
            float joy = Mathf.Clamp01(cheer * 3), hop = Mathf.Abs(Mathf.Sin(cheer * Mathf.PI * 4)) * 0.26f * joy;
            float bob = Mathf.Abs(Mathf.Cos(stride)) * 0.035f * walk + hop;
            float wave = current == Act.Wave ? act : 0, work = current == Act.Work ? act : 0, look = current == Act.Look ? act : 0;
            float knead = Mathf.Sin(t * 5);
            // Dabke: three small steps and a stamp, the whole line together.
            float dance = current == Act.Dance ? act : 0, beat = t / 0.46f, stamp = Mathf.Abs(Mathf.Sin(beat * Mathf.PI * 0.5f));
            if (dance > 0) { bob += stamp * 0.09f * dance; swing = Mathf.Sin(beat * Mathf.PI * 0.5f) * 0.6f * dance; }
            bool wet = SkyView.Raining && joy <= 0 && dance <= 0;
            if (umbrella && umbrella.activeSelf != wet) umbrella.SetActive(wet);

            body.localPosition = bodyRest + Vector3.up * bob;
            body.localRotation = Quaternion.Euler(3 * walk + work * (13 + knead * 4), swing * 5, swing * 3.5f);
            body.localScale = new Vector3(1 - breath, 1 + breath, 1 - breath);

            var lean = body.localRotation;
            head.localPosition = body.localPosition + lean * (headRest - bodyRest);
            head.localRotation = lean * Quaternion.Euler(work * 10 - joy * 12, look * Mathf.Sin(t * 0.9f) * 38 + (1 - walk) * Mathf.Sin(t * 0.5f) * 8, wave * 7);
            armLeft.localPosition = body.localPosition + lean * (armLeftRest - bodyRest);
            armRight.localPosition = body.localPosition + lean * (armRightRest - bodyRest);

            // Negative X swings a hanging arm forward; roll lifts it outward.
            var left = Quaternion.Euler(-swing * 32, 0, -14);
            left = Quaternion.Slerp(left, Quaternion.Euler(0, 0, -148 + Mathf.Sin(t * 9) * 16), wave);
            left = Quaternion.Slerp(left, Quaternion.Euler(-62 + knead * 14, 0, 6), work);
            left = Quaternion.Slerp(left, Quaternion.Euler(0, 0, -155 + Mathf.Sin(t * 16) * 14), joy);
            var right = holdsCane ? Quaternion.Euler(-16 + swing * 14, 0, 12) : Quaternion.Euler(swing * 32, 0, 14);
            right = Quaternion.Slerp(right, Quaternion.Euler(-62 - knead * 14, 0, -6), work);
            if (!holdsCane) right = Quaternion.Slerp(right, Quaternion.Euler(0, 0, 155 - Mathf.Sin(t * 16) * 14), joy);
            left = Quaternion.Slerp(left, Quaternion.Euler(0, 0, -78 + stamp * 10), dance);
            right = Quaternion.Slerp(right, Quaternion.Euler(0, 0, 78 - stamp * 10), dance);
            if (umbrella && wet) left = Quaternion.Euler(-158, 0, 0);
            armLeft.localRotation = lean * left;
            armRight.localRotation = lean * right;

            PoseFoot(footLeft, footLeftRest, stride, hop);
            PoseFoot(footRight, footRightRest, stride + Mathf.PI, hop);
            if (dance <= 0) return;
            float kick = Mathf.Max(0, Mathf.Sin(beat * Mathf.PI * 0.5f)) * dance;
            footRight.localPosition += new Vector3(0, kick * 0.2f, kick * 0.22f);
            footRight.localRotation = Quaternion.Euler(-kick * 40, 0, 0);
        }

        void PoseFoot(Transform foot, Vector3 rest, float phase, float hop)
        {
            foot.localPosition = rest + new Vector3(0, Mathf.Max(0, Mathf.Cos(phase)) * 0.07f * walk + hop, Mathf.Sin(phase) * 0.15f * walk);
            foot.localRotation = Quaternion.Euler(-Mathf.Sin(phase) * 16 * walk, 0, 0);
        }
    }
}
