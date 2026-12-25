using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// The bones of the donkey (Art/donkey_form.py). A hoof stays where it was put down until its turn comes, and the legs reach for the hooves.
    /// The neck goes down to the grass; ears, tail and jaw are never quite still. Whoever moves this transform makes it walk.
    /// </summary>
    public partial class DonkeyRig : MonoBehaviour
    {
        [Tooltip("In the order of donkey_rig.txt.")] public Transform[] bones;
        [Tooltip("The raised round floor of the mill: x, z, radius, height.")] public Vector4 floor;
        [Range(0, 1), Tooltip("Head down to the grass.")] public float eat;

        const int Neck = 1, Head = 5, Jaw = 6, Ear = 7, Tail = 9;
        /// <summary>The part of a stride in which a hoof stands.</summary>
        const float Stands = 0.64f;
        /// <summary>Degrees for body, four pieces of neck, and head.</summary>
        static readonly float[] Grazing = { 6, 50, 52, 6, -33, -48 }, Pulling = { 0, 6, 4, 0, -3, -5 };
        /// <summary>Tip of the upper lip, seen from the head.</summary>
        static readonly Vector3 Lip = new Vector3(0, -0.357f, 0.252f);

        class Leg
        {
            public int first;
            public bool hind;
            public float beat, splay, side, upper, lower, fold;
            public Vector3 joint, toe, ankle, bodyAnkle;
            public Vector2 a, b;
            // where the hoof is now
            public Vector3 at, from;
            public float yaw, fromYaw, tip, fromTip, high, s;
            public bool up, timed;
            public int step;
        }

        readonly Leg[] legs = new Leg[4];
        Vector3 was, bodyRest;
        float wasYaw, speed, spin, walk, phase, eaten, eatSpeed, graze = 10, gaze, gazeTo, gazeFor, swish, swishIn = 4;
        readonly float[] earYaw = new float[2], earTo = new float[2], earBack = new float[2], earBackTo = new float[2], earIn = new float[2];
        bool planted;

        /// <summary>How fast it walks, in metres a second.</summary>
        public float Speed => speed;
        /// <summary>The time of its steps, one round for a stride, and how much of a walk it is. For whoever sits on it.</summary>
        public float Beat => phase * Mathf.PI * 2;
        public float Walk => walk;
        /// <summary>The bone of the body at rest, seen from this transform.</summary>
        public Vector3 BodyRest => bodyRest;
        public Transform HeadBone => bones[Head];

        void Awake()
        {
            QualitySettings.skinWeights = SkinWeights.FourBones;
            bodyRest = bones[0].localPosition;
            AwakeFace();
            var firsts = new[] { 18, 12, 22, 15 };   // left hind, left fore, right hind, right fore: the order of a walk
            for (int i = 0; i < 4; i++)
            {
                bool hind = i % 2 == 0;
                Vector3 At(int k) => transform.InverseTransformPoint(bones[firsts[i] + k].position);
                Vector3 joint = At(0), ankle = At(hind ? 3 : 2);
                var toe = new Vector3(ankle.x, 0, ankle.z + (hind ? 0.089f : 0.081f));
                // Knee and hock of a hind leg bend together, so its thigh and its cannon stay side by side and count as one.
                var a = hind ? At(1) - joint + At(3) - At(2) : At(1) - joint;
                var b = hind ? At(2) - At(1) : At(2) - At(1);
                var leg = new Leg
                {
                    first = firsts[i], hind = hind, beat = i * 0.25f, joint = bones[firsts[i]].localPosition, toe = toe, ankle = ankle - toe, bodyAnkle = ankle - At(0) + bones[firsts[i]].localPosition,
                    side = ankle.x - joint.x, a = new Vector2(a.y, a.z), b = new Vector2(b.y, b.z), splay = hind ? 0 : i == 1 ? 0.09f : -0.07f
                };
                leg.upper = leg.a.magnitude;
                leg.lower = leg.b.magnitude;
                leg.fold = Mathf.DeltaAngle(Angle(leg.a), Angle(leg.b));
                legs[i] = leg;
            }
        }

        void OnEnable() => planted = false;

        /// <summary>Height of what it stands on.</summary>
        public float Floor(Vector3 p) => new Vector2(p.x - floor.x, p.z - floor.y).sqrMagnitude < floor.z * floor.z ? floor.w : 0;

        static float Angle(Vector2 p) => Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var here = transform.position;
            float yaw = transform.eulerAngles.y;
            if (!planted || (here - was).sqrMagnitude > 1) Plant(here, yaw);
            float moved = Mathf.Max(0, Vector3.Dot(here - was, transform.forward)), soft = 1 - Mathf.Exp(-9 * dt);
            speed = Mathf.Lerp(speed, moved / dt, soft);
            spin = Mathf.Lerp(spin, Mathf.DeltaAngle(wasYaw, yaw) / dt, soft);
            was = here;
            wasYaw = yaw;

            bool walking = speed > 0.1f;
            walk = Mathf.MoveTowards(walk, walking ? Mathf.Clamp01(speed / 0.7f) : 0, dt * 3);
            float stride = Mathf.Lerp(0.55f, 0.96f, speed / 1.1f) + Mathf.Max(0, speed - 1.1f) * 0.3f;
            phase += moved / stride;
            talker.Tick(dt, attentive);
            attend = talker.Attention;
            Grazes(dt);
            foreach (var leg in legs) Step(leg, here, yaw, stride, walking, dt);
            Carry(dt);
            foreach (var leg in legs) Reach(leg);
        }

        void Plant(Vector3 here, float yaw)
        {
            planted = true;
            was = here;
            wasYaw = yaw;
            speed = spin = walk = 0;
            foreach (var leg in legs)
            {
                leg.at = here + Quaternion.Euler(0, yaw, 0) * leg.toe;
                leg.at.y = Floor(leg.at);
                leg.yaw = yaw;
                leg.up = false;
                leg.tip = leg.high = 0;
                leg.step = int.MinValue;
            }
        }

        /// <summary>Now and then the head comes up from the grass to look around, still chewing.</summary>
        void Grazes(float dt)
        {
            graze -= dt;
            if (graze < -3) graze = Random.Range(9f, 15f);
            eaten = Mathf.SmoothDamp(eaten, eat * (eat > 0.9f && graze < 0 ? 0.1f : 1) * (1 - attend), ref eatSpeed, 0.45f, 10, dt);
        }

        // ---------- hooves ----------

        void Step(Leg leg, Vector3 here, float yaw, float stride, bool walking, float dt)
        {
            float beat = phase - leg.beat, f = beat - Mathf.Floor(beat);
            int n = Mathf.FloorToInt(beat);
            var stand = leg.toe + Vector3.forward * (leg.splay * eaten);
            if (!leg.up)
            {
                var off = Quaternion.Euler(0, -yaw, 0) * (leg.at - here) - stand;
                off.y = 0;
                bool turn = walking && f >= Stands && leg.step != n;
                if (turn || off.magnitude > (walking ? 0.5f : 0.36f) || !walking && off.magnitude > 0.05f && !Airborne)
                {
                    leg.up = true;
                    leg.timed = !turn || f > Stands + 0.04f;   // too late to share the beat
                    leg.from = leg.at;
                    leg.fromYaw = leg.yaw;
                    leg.fromTip = leg.tip;
                    leg.step = n;
                    leg.s = 0;
                }
                else leg.tip = walking ? 36 * Smooth(0.17f, 0.36f, -off.z) * walk : Mathf.MoveTowards(leg.tip, 0, 90 * dt);
            }
            if (!leg.up) return;

            if (leg.timed || !walking) leg.s += dt / 0.34f;
            else leg.s = Mathf.Max(leg.s, leg.step == n ? (f - Stands) / (1 - Stands) : 1);
            leg.s = Mathf.Min(leg.s, 1);
            // It lands so that the body passes over it in the middle of its stand; before a halt the steps get shorter.
            float go = Smooth(0.05f, 0.5f, speed), ahead = ((1 - leg.s) * (1 - Stands) + Stands * 0.5f) * stride * go;
            float turned = Mathf.Clamp(spin * ahead / Mathf.Max(speed, 0.3f), -50, 50);
            var goal = here + Quaternion.Euler(0, yaw + turned * 0.5f, 0) * Vector3.forward * ahead + Quaternion.Euler(0, yaw + turned, 0) * (leg.hind ? stand : stand - Vector3.forward * (0.045f * go));
            goal.y = Floor(goal);
            float e = Mathf.SmoothStep(0, 1, leg.s);
            leg.at = Vector3.Lerp(leg.from, goal, e);
            leg.at.y = Mathf.Lerp(leg.from.y, goal.y, Mathf.Clamp01(leg.s * 3 - (goal.y > leg.from.y ? 0 : 2)));
            leg.yaw = Mathf.LerpAngle(leg.fromYaw, yaw + turned, e);
            float size = leg.timed ? 0.6f : Mathf.Lerp(0.6f, 1, walk);
            leg.high = (leg.hind ? 0.045f : 0.055f) * size * Mathf.Sin(Mathf.PI * Mathf.Pow(leg.s, 0.8f));
            leg.tip = Mathf.Lerp(leg.fromTip, 0, Smooth(0.1f, 0.85f, leg.s)) + (leg.hind ? 30 : 44) * size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(leg.s / 0.9f)) * (1 - leg.s * 0.4f);
            if (leg.s < 1) return;
            leg.up = false;
            leg.at = goal;
            leg.tip = leg.high = 0;
        }

        bool Airborne { get { foreach (var leg in legs) if (leg.up) return true; return false; } }

        /// <summary>Bends one leg so that its fetlock comes to stand over its hoof.</summary>
        void Reach(Leg leg)
        {
            var hoof = Quaternion.Euler(leg.tip, leg.yaw, 0);
            var goal = bones[0].InverseTransformPoint(leg.at + Vector3.up * leg.high + hoof * leg.ankle);
            // The shoulder blade glides along the ribs, much more than the hip can move, and carries the chest when the head is down.
            float slide = Mathf.Clamp((goal.z - leg.bodyAnkle.z) * (leg.hind ? 0.1f : 0.34f), -0.11f, 0.11f);
            var joint = leg.joint + new Vector3(0, (leg.hind ? 0 : 0.055f * eaten) - slide * slide * 1.6f, slide);
            var to = goal - joint;
            float longest = (leg.upper + leg.lower) * 0.9985f, far = to.magnitude;
            if (far > longest) { joint += to * (1 - longest / far); to = goal - joint; far = longest; }
            float roll = Mathf.Atan2(to.x - leg.side, -to.y) * Mathf.Rad2Deg;
            var flat = new Vector2(-new Vector2(to.x - leg.side, to.y).magnitude, to.z);
            far = Mathf.Min(flat.magnitude, longest);
            float bend = Mathf.Acos(Mathf.Clamp((far * far - leg.upper * leg.upper - leg.lower * leg.lower) / (2 * leg.upper * leg.lower), -1, 1)) * Mathf.Rad2Deg - leg.fold;
            float c = Mathf.Cos(bend * Mathf.Deg2Rad), s = Mathf.Sin(bend * Mathf.Deg2Rad);
            var chain = leg.a + new Vector2(leg.b.x * c - leg.b.y * s, leg.b.x * s + leg.b.y * c);
            var top = bones[leg.first];
            top.localPosition = joint;
            top.localRotation = Quaternion.Euler(0, 0, roll) * Quaternion.Euler(Mathf.DeltaAngle(Angle(chain), Angle(flat)), 0, 0);
            bones[leg.first + 1].localRotation = Quaternion.Euler(bend, 0, 0);
            if (leg.hind) bones[leg.first + 2].localRotation = Quaternion.Euler(-bend, 0, 0);
            bones[leg.first + (leg.hind ? 3 : 2)].rotation = hoof;
        }

        // ---------- body, neck, ears and tail ----------

        void Carry(float dt)
        {
            float t = Time.time, beat = phase * Mathf.PI * 2, down = Mathf.Clamp01(eaten), load = walk * (1 - down) * (1 - attend);
            float nod = Mathf.Sin(beat * 2 + 0.6f) * walk, breath = Mathf.Sin(t * 1.9f);
            float front = Floor(transform.TransformPoint(0, 0, 0.36f)), back = Floor(transform.TransformPoint(0, 0, -0.36f));
            var body = bones[0];
            body.localPosition = bodyRest + new Vector3(Mathf.Sin(beat + 0.4f) * 0.010f * walk, (front + back) * 0.5f - transform.position.y - 0.012f * walk - 0.03f * down + Mathf.Cos(beat * 2) * 0.006f * walk + breath * 0.0015f, 0);
            body.localRotation = Quaternion.Euler(Grazing[0] * down + Mathf.Sin(beat * 2) * 0.5f * walk - Mathf.Atan2(front - back, 0.72f) * Mathf.Rad2Deg, 0, Mathf.Sin(beat + 1.2f) * 1.1f * walk);

            // Looks where it is going, and around when it stands.
            if ((gazeFor -= dt) < 0) { gazeFor = Random.Range(2.5f, 7f); gazeTo = Random.value < 0.45f ? 0 : Random.Range(-26f, 26f); }
            float look = Mathf.Lerp(Mathf.Lerp(gazeTo, Mathf.Sin(t * 0.37f) * 9, down), Mathf.Clamp(spin * 0.4f, -28, 28), walk);
            gaze = Mathf.Lerp(gaze, Mathf.Lerp(look, Aside(look), attend), 1 - Mathf.Exp(-Mathf.Lerp(2.2f, 7, attend) * dt));
            for (int i = Neck; i <= Head; i++)
            {
                float idle = i == Neck ? breath * 0.5f + nod * 2.2f : i == Head ? Mathf.Sin(t * 0.8f) * 1.2f - nod * 1.6f : 0;
                bones[i].localRotation = Quaternion.Euler(Grazing[i] * down + Pulling[i] * load + Upright[i] * attend + idle * (1 - down * 0.7f) - (i == Head ? talker.Stress * 3.2f : 0), gaze * (i == Head ? 0.28f : 0.18f), i == Head ? talker.Tilt : 0);
            }
            // The lips just reach the ground, whatever it stands on.
            var lip = bones[Head].TransformPoint(Lip);
            float above = lip.y - Floor(lip) - 0.035f, arm = Mathf.Max(0.25f, Vector3.ProjectOnPlane(lip - bones[Neck].position, Vector3.up).magnitude);
            if (down > 0.5f || above < 0) bones[Neck].localRotation *= Quaternion.Euler(Mathf.Clamp(Mathf.Atan2(above, arm) * Mathf.Rad2Deg, -20, 14) * (above < 0 ? 1 : Smooth(0.5f, 1, down)), 0, 0);
            float chew = (eat > 0.5f ? 1 : 0) * (1 - attend);
            Speak(new Vector2((1.1f + 1.1f * Mathf.Sin(t * 9.5f)) * chew, Mathf.Sin(t * 4.75f) * 1.6f * chew));

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                if ((earIn[i] -= dt) < 0) { earIn[i] = Random.Range(0.8f, 4.5f); earTo[i] = Random.Range(-14f, 46f); earBackTo[i] = Random.Range(-12f, 7f); }
                float quick = 1 - Mathf.Exp(-11 * dt);
                earYaw[i] = Mathf.Lerp(earYaw[i], earTo[i] + 14 * down, quick);
                earBack[i] = Mathf.Lerp(earBack[i], earBackTo[i] - 8 * walk - 8 * down, quick);
                bones[Ear + i].localRotation = Quaternion.Euler(earBack[i] - nod * 2.5f, earYaw[i] * side, 0);
            }

            if ((swishIn -= dt) < 0) { swishIn = Random.Range(3f, 9f); swish = 1; }
            swish = Mathf.MoveTowards(swish, 0, dt / 1.5f);
            for (int i = 0; i < 3; i++)
            {
                float late = i * 0.75f, wave = Mathf.Sin(beat - late) * 3.5f * walk + Mathf.Sin(t * 0.9f - late) * 1.6f + Mathf.Sin((1 - swish) * 14 - late) * 20 * Mathf.Sin(swish * Mathf.PI);
                bones[Tail + i].localRotation = Quaternion.Euler((i == 0 ? 2 : 1) * walk * 1.5f + Mathf.Abs(wave) * 0.12f, 0, wave);
            }
        }
    }
}
