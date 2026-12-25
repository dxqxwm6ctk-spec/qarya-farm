using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Qarya
{
    /// <summary>
    /// The bones of a person (Art/human_form.py). A foot stays where it was put down until its turn comes, and the legs reach for the feet;
    /// the hands reach for what they hold. Whoever moves this transform makes it walk. It can also sit on the donkey (HumanRide.cs).
    /// </summary>
    [DefaultExecutionOrder(10)]   // after the donkey, which may carry it
    public partial class HumanRig : MonoBehaviour
    {
        [Tooltip("In the order of the rig file.")] public Transform[] bones;
        [Tooltip("Walking stick: its knob at the origin, the tip below.")] public Transform stick;
        public float stickLength = 0.92f;
        [Tooltip("The hand is at its origin, the roof above.")] public Transform umbrella;
        [Tooltip("Skin, beard and brows: they have the shapes of the face.")] public SkinnedMeshRenderer[] faces = { };

        // ---------- what it should do ----------
        [NonSerialized] public Person.Act act;
        /// <summary>1 when something good happens, then falling to 0.</summary>
        [NonSerialized] public float joy;
        [NonSerialized] public bool wet, attentive;
        [NonSerialized] public Transform viewer;
        public readonly Talker talker = new Talker();

        /// <summary>The part of a stride in which a foot stands.</summary>
        const float Stands = 0.62f;

        /// <summary>Two bones with a hinge between them.</summary>
        class Limb
        {
            public readonly Transform root, mid, end;
            readonly float upper, lower;
            readonly Quaternion upperRest, lowerRest;
            public float Longest => (upper + lower) * 0.998f;

            /// <param name="hinge">Axis of the knee or elbow at rest: the cross product of the upper and the lower bone when bent.</param>
            public Limb(Transform root, Transform mid, Transform end, Vector3 hinge)
            {
                this.root = root; this.mid = mid; this.end = end;
                Vector3 a = mid.position - root.position, b = end.position - mid.position;
                upper = a.magnitude; lower = b.magnitude;
                upperRest = Quaternion.Inverse(Quaternion.LookRotation(a, hinge));
                lowerRest = Quaternion.Inverse(Quaternion.LookRotation(b, hinge));
            }

            /// <summary>Brings the end to goal; knee or elbow point towards pole.</summary>
            public void Reach(Vector3 goal, Vector3 pole)
            {
                var from = root.position;
                var to = goal - from;
                float far = Mathf.Clamp(to.magnitude, Mathf.Abs(upper - lower) + 0.02f, Longest);
                var dir = to.normalized;
                var side = Vector3.ProjectOnPlane(pole, dir).normalized;
                float along = (upper * upper + far * far - lower * lower) / (2 * far), off = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                Vector3 a = dir * along + side * off, b = dir * far - a, hinge = Vector3.Cross(side, dir);
                root.rotation = Quaternion.LookRotation(a, hinge) * upperRest;
                mid.rotation = Quaternion.LookRotation(b, hinge) * lowerRest;
            }
        }

        class Foot
        {
            public Limb leg;
            public Transform toes;
            public float side, beat;
            /// <summary>On the ground under the ankle; heel, ball and ankle seen from there.</summary>
            public Vector3 stand, heel, ball, ankle;
            // where the foot is now
            public Vector3 at, from;
            public float yaw, fromYaw, pitch, fromPitch, high, s;
            public bool up, timed;
            public int step;
        }

        /// <summary>What a hand is busy with.</summary>
        enum Hold { Hang, Stick, Wave, Shade, Heart, Beard, Back, Umbrella, Tell, Rein, Lap, Raise, Knead, Fold, Clap }

        class Arm
        {
            public Limb limb;
            public Transform hand;
            public Transform[] fingers, thumb;
            public float side;
            /// <summary>From the shoulder to the wrist, and the way fingers and palm look, at rest.</summary>
            public Vector3 rest;
            public Quaternion frame;
            public Vector3 curlAxis, thumbAxis;
            public readonly float[] weight = new float[Enum.GetValues(typeof(Hold)).Length];
            public float grip;
        }

        readonly Dictionary<string, Transform> bone = new Dictionary<string, Transform>();
        readonly Foot[] feet = new Foot[2];
        readonly Arm[] arms = new Arm[2];
        Transform hips, neck, head;
        Transform[] spine;
        Vector3 hipsRest, was;
        float wasYaw, speed, spin, walk, phase, hold, shift, shiftTo, shiftFor, gaze, gazeTo, gazePitch, gazePitchTo, gazeFor, eyeYaw, eyePitch, darting, dartYaw, dartPitch, idleFor = 3, actFor, down;
        Hold idle = Hold.Hang;
        Person.Act was_;
        bool planted;
        // the stick
        Vector3 tip, tipFrom;
        float tipHigh;
        bool stickUp;
        /// <summary>Walks without a stick: both hands are free.</summary>
        bool Free => !stick;

        public float Speed => speed;
        public Vector3 HeadPosition => head.position;

        void Awake()
        {
            QualitySettings.skinWeights = SkinWeights.FourBones;
            foreach (var b in bones) bone[b.name] = b;
            hips = bone["hips"]; neck = bone["neck"]; head = bone["head"];
            spine = new[] { bone["belly"], bone["ribs"], bone["chest"] };
            hipsRest = transform.InverseTransformPoint(hips.position);
            var back = transform.rotation;
            transform.rotation = Quaternion.identity;
            Vector3 At(string b) => bone[b].position - transform.position;
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "L" : "R";
                float side = i == 0 ? -1 : 1;
                Vector3 ankle = At("foot" + s), ball = At("toe" + s);
                var stand = new Vector3(ankle.x, 0, ankle.z);
                feet[i] = new Foot
                {
                    leg = new Limb(bone["thigh" + s], bone["shin" + s], bone["foot" + s], Vector3.right), toes = bone["toe" + s], side = side, beat = i * 0.5f,
                    stand = stand, ankle = ankle - stand, ball = new Vector3(ball.x, 0, ball.z) - stand, heel = new Vector3(0, 0, -0.055f)
                };
                Vector3 wrist = At("hand" + s), knuckle = At("middle" + s + "1"), index = At("index" + s + "1"), along = knuckle - wrist;
                // The palm looks away from the back of the hand: across the row of knuckles and along the fingers.
                var palm = Vector3.Cross(along, index - knuckle) * side;
                arms[i] = new Arm
                {
                    limb = new Limb(bone["arm" + s], bone["fore" + s], bone["hand" + s], Vector3.left), hand = bone["hand" + s], side = side, rest = wrist - At("arm" + s),
                    fingers = new[] { bone["index" + s + "1"], bone["index" + s + "2"], bone["middle" + s + "1"], bone["middle" + s + "2"] }, thumb = new[] { bone["thumb" + s + "1"], bone["thumb" + s + "2"] },
                    frame = Quaternion.Inverse(Quaternion.LookRotation(along, palm)), curlAxis = Vector3.Cross(along, palm).normalized, thumbAxis = Vector3.Cross(At("thumb" + s + "2") - At("thumb" + s + "1"), palm).normalized
                };
                arms[i].weight[0] = 1;
            }
            AwakeFace();
            AwakeRobe();
            AwakeScarf();
            transform.rotation = back;
        }

        void OnEnable() => planted = false;

        static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
        static float Follow(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            talker.Tick(dt, attentive);
            var here = transform.position;
            float yaw = transform.eulerAngles.y;
            if (!planted || (here - was).sqrMagnitude > 1) Plant(here, yaw);
            float moved = Mathf.Max(0, Vector3.Dot(here - was, transform.forward)), soft = Follow(9, dt);
            if (Riding > 0) moved = 0;
            speed = Mathf.Lerp(speed, moved / dt, soft);
            spin = Mathf.Lerp(spin, Mathf.DeltaAngle(wasYaw, yaw) / dt, soft);
            was = here;
            wasYaw = yaw;

            bool walking = speed > 0.08f;
            walk = Mathf.MoveTowards(walk, walking ? Mathf.Clamp01(speed / 0.5f) : 0, dt * 3.5f);
            // An old man takes short steps; when he hurries they get longer.
            float stride = Mathf.Lerp(0.5f, 0.92f, speed / 0.8f) + Mathf.Max(0, speed - 0.8f) * 0.6f;
            phase += moved / stride;
            Live(dt);
            Mount(dt);
            foreach (var foot in feet) if (Riding <= 0) Step(foot, here, yaw, stride, walking, dt);
            Carry(here, yaw, dt);
            foreach (var foot in feet) Stand(foot);
            Robe(dt);
            Lean(here, yaw, dt);
            Look(dt);
            for (int i = 0; i < 2; i++) { Handle(arms[i], here, yaw, dt); Cap(i); }
            Scarf(dt);
            Face(dt);
        }

        void Plant(Vector3 here, float yaw)
        {
            planted = true;
            was = here;
            wasYaw = yaw;
            speed = spin = walk = 0;
            draped = hung = false;
            foreach (var foot in feet)
            {
                foot.at = here + Quaternion.Euler(0, yaw, 0) * foot.stand;
                foot.yaw = yaw;
                foot.up = false;
                foot.pitch = foot.high = 0;
                foot.step = int.MinValue;
            }
            tip = here + Quaternion.Euler(0, yaw, 0) * TipPlace;
            stickUp = false;
            tipHigh = 0;
        }

        static readonly Vector3 TipPlace = new Vector3(0.27f, 0, 0.24f);

        // ---------- what goes on in its mind ----------

        /// <summary>Chooses what the hands do and where it looks.</summary>
        void Live(float dt)
        {
            down = Mathf.MoveTowards(down, act == Person.Act.Work && walk < 0.2f ? 1 : 0, dt * 1.6f);
            if (act != was_) { was_ = act; actFor = 0; }
            actFor += dt;
            if ((idleFor -= dt) < 0)
            {
                idle = idle != Hold.Hang ? Hold.Hang : Free ? Hold.Fold : Random.value < 0.3f ? Hold.Beard : Random.value < 0.55f ? Hold.Stick : Hold.Back;
                idleFor = idle == Hold.Beard ? Random.Range(2.4f, 4f) : Random.Range(4f, 9f);
            }
            if ((shiftFor -= dt) < 0) { shiftFor = Random.Range(4f, 9f); shiftTo = Random.Range(-1f, 1f); }
            shift = Mathf.Lerp(shift, shiftTo * (1 - walk), Follow(1.4f, dt));

            bool standing = walk < 0.3f && Riding <= 0 && !seated && Sitting < 0.3f;
            var left = Riding > 0 ? Hold.Rein : wet ? Hold.Umbrella : joy > 0 ? Hold.Heart : talker.Speaking ? Hold.Tell : Sitting > 0.4f ? Hold.Lap : !standing ? Hold.Hang
                : act == Person.Act.Wave && actFor % 7 < 3.4f ? Hold.Wave : act == Person.Act.Look && actFor % 8 < 4 ? Hold.Shade : act == Person.Act.Work ? Hold.Stick : act == Person.Act.Dance ? Hold.Back : attentive ? Hold.Hang : idle;
            var right = Riding > 0 ? Hold.Lap : act == Person.Act.Dance && standing ? Hold.Raise : Hold.Stick;
            if (Riding > 0 && act == Person.Act.Wave) right = Hold.Wave;
            if (Free && Riding <= 0)
            {
                bool work = standing && act == Person.Act.Work, dance = standing && act == Person.Act.Dance;
                if (joy <= 0 && !wet && !talker.Speaking && standing) left = work ? Hold.Knead : dance ? Hold.Clap : attentive ? Hold.Fold : left;
                right = !standing ? Hold.Hang : work && !talker.Speaking ? Hold.Knead : joy > 0 || dance ? wet ? Hold.Hang : joy > 0 ? Hold.Heart : Hold.Clap : left == Hold.Fold ? Hold.Fold : Hold.Hang;
            }
            for (int i = 0; i < 2; i++)
            {
                var wanted = i == 0 ? left : right;
                for (int k = 0; k < arms[i].weight.Length; k++) arms[i].weight[k] = Mathf.MoveTowards(arms[i].weight[k], k == (int)wanted ? 1 : 0, dt * (wanted == Hold.Tell ? 2.2f : 1.7f));
            }

            // Looks where it is going, and around when it stands.
            if ((gazeFor -= dt) < 0) { gazeFor = Random.Range(1.6f, 5f); gazeTo = Random.value < 0.4f ? 0 : Random.Range(-38f, 38f); gazePitchTo = Random.Range(-5f, 9f); }
            if ((darting -= dt) < 0) { darting = Random.Range(0.5f, 2.2f); dartYaw = Random.Range(-9f, 9f); dartPitch = Random.Range(-4f, 4f); }
        }

        // ---------- feet ----------

        void Step(Foot foot, Vector3 here, float yaw, float stride, bool walking, float dt)
        {
            float beat = phase - foot.beat, f = beat - Mathf.Floor(beat);
            int n = Mathf.FloorToInt(beat);
            if (!foot.up)
            {
                var off = Quaternion.Euler(0, -yaw, 0) * (foot.at - here) - foot.stand;
                off.y = 0;
                bool turn = walking && f >= Stands && foot.step != n;
                if (turn || off.magnitude > (walking ? 0.5f : 0.3f) || !walking && !feet[0].up && !feet[1].up && (off.magnitude > 0.04f || Mathf.Abs(Mathf.DeltaAngle(foot.yaw, yaw)) > 22))
                {
                    foot.up = true;
                    foot.timed = !turn || f > Stands + 0.05f;   // too late to share the beat
                    foot.from = foot.at;
                    foot.fromYaw = foot.yaw;
                    foot.fromPitch = foot.pitch;
                    foot.step = n;
                    foot.s = 0;
                    if (foot.side < 0) { stickUp = true; tipFrom = tip; }   // the stick goes with the other leg
                }
                // Heel first, then flat, then over the ball of the foot.
                else foot.pitch = !walking ? Mathf.MoveTowards(foot.pitch, 0, 110 * dt) : f < 0.09f ? Mathf.MoveTowards(foot.pitch, 0, 200 * dt) : Mathf.Max(foot.pitch, 34 * Smooth(0.36f, 0.64f, f) * walk);
            }
            if (!foot.up) return;

            if (foot.timed || !walking) foot.s += dt / 0.42f;
            else foot.s = Mathf.Max(foot.s, foot.step == n ? (f - Stands) / (1 - Stands) : 1);
            foot.s = Mathf.Min(foot.s, 1);
            // It lands so that the body passes over it in the middle of its stand; before a halt the steps get shorter.
            float go = Smooth(0.05f, 0.4f, speed), ahead = ((1 - foot.s) * (1 - Stands) + Stands * 0.5f) * stride * go;
            float turned = Mathf.Clamp(spin * ahead / Mathf.Max(speed, 0.3f), -45, 45);
            var goal = here + Quaternion.Euler(0, yaw + turned * 0.5f, 0) * Vector3.forward * ahead + Quaternion.Euler(0, yaw + turned, 0) * foot.stand;
            goal.y = floor?.Invoke(goal) ?? goal.y;
            float e = Mathf.SmoothStep(0, 1, foot.s), size = foot.timed ? 0.5f : Mathf.Lerp(0.5f, 1, walk);
            foot.at = Vector3.Lerp(foot.from, goal, e);
            foot.yaw = Mathf.LerpAngle(foot.fromYaw, yaw + turned, e);
            foot.high = 0.042f * size * Mathf.Sin(Mathf.PI * Mathf.Pow(foot.s, 0.75f));
            foot.pitch = Mathf.Lerp(foot.fromPitch, 0, Smooth(0.05f, 0.5f, foot.s)) + 16 * size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(foot.s / 0.4f)) - (foot.timed ? 0 : 15 * walk * go * Smooth(0.45f, 1, foot.s));
            if (foot.side < 0) MoveStick(here, yaw, ahead, foot.s, size);
            if (foot.s < 1) return;
            foot.up = false;
            foot.at = goal;
            foot.high = 0;
        }

        /// <summary>Sets one leg so that its foot stands where it should.</summary>
        void Stand(Foot foot)
        {
            var turn = Quaternion.Euler(0, foot.yaw, 0);
            var pivot = foot.pitch > 0 ? foot.ball : foot.heel;
            Vector3 ankle = foot.at + Vector3.up * foot.high + turn * (pivot + Quaternion.Euler(foot.pitch, 0, 0) * (foot.ankle - pivot)), pole = turn * new Vector3(foot.side * 0.12f, 0, 1);
            var sole = turn * Quaternion.Euler(foot.pitch, 0, 0);
            float toes = -Mathf.Max(0, foot.pitch) * (foot.up ? 1 - foot.s : 1);
            float loose = Astride(foot, ref ankle, ref pole);
            foot.leg.Reach(ankle, pole);
            // In the air a foot hangs from its shin with the toes down.
            foot.leg.end.rotation = loose > 0 ? Quaternion.Slerp(sole, foot.leg.mid.rotation * Quaternion.Euler(24, foot.side * 8, 0), loose) : sole;
            foot.toes.localRotation = Quaternion.Euler(toes * (1 - loose), 0, 0);
        }

        // ---------- the body ----------

        /// <summary>Hips and back.</summary>
        void Carry(Vector3 here, float yaw, float dt)
        {
            float t = Time.time, beat = phase * Mathf.PI * 2, over = Mathf.Cos(beat - 1.95f) * walk, step = Mathf.Cos(beat) * walk, breath = Mathf.Sin(t * 1.5f);
            float dance = act == Person.Act.Dance ? Mathf.Abs(Mathf.Sin(t / 0.46f * Mathf.PI * 0.5f)) * (1 - walk) : 0;
            var turn = Quaternion.Euler(0, yaw, 0);
            // Over the left foot at one moment, over the right one half a stride later.
            var at = here + turn * (hipsRest + new Vector3(-0.022f * over + shift * 0.028f, -0.026f * walk - 0.008f + 0.010f * Mathf.Cos(beat * 2 - 3.9f) * walk - 0.05f * down - 0.03f * dance, -0.03f * down));
            var tilt = turn * Quaternion.Euler(1.5f * walk + 9 * down, 5 * step, -2.4f * over + shift * 1.6f);
            Sit(ref at, ref tilt);
            OnChair(here, turn, dt, ref at, ref tilt);
            hips.SetPositionAndRotation(at, tilt);
            // No leg is longer than it is.
            float low = 0;
            if (Riding <= 0)
                foreach (var foot in feet)
                {
                    var pivot = foot.pitch > 0 ? foot.ball : foot.heel;
                    var ankle = foot.at + Vector3.up * foot.high + Quaternion.Euler(0, foot.yaw, 0) * (pivot + Quaternion.Euler(foot.pitch, 0, 0) * (foot.ankle - pivot));
                    low = Mathf.Max(low, (ankle - foot.leg.root.position).magnitude - foot.leg.Longest);
                }
            if (low > 0) hips.position -= Vector3.up * (low * 1.15f);

            float pitch = 3 * walk + 16 * down + breath * 0.5f + Bow + Slump, side = 2.6f * over - shift * 2.2f;
            for (int i = 0; i < 3; i++) spine[i].localRotation = Quaternion.Euler(pitch / 3, (-8.5f * step + Twist) / 3, side / 3);
            for (int i = 0; i < 2; i++) bone[i == 0 ? "clavL" : "clavR"].localRotation = Quaternion.Euler(0, 0, (breath * 0.6f + 5 * arms[i].weight[(int)Hold.Wave]) * (i == 0 ? -1 : 1));
        }

        /// <summary>Turns head and eyes. The head stays level while the body sways under it.</summary>
        void Look(float dt)
        {
            float t = Time.time, near = talker.Attention, watch = arms[0].weight[(int)Hold.Shade];
            float aside = Mathf.Lerp(gazeTo, Mathf.Clamp(spin * 0.35f, -30, 30), walk) + (Mathf.Sin(t * 0.8f) * 34 - gazeTo) * watch, rise = Mathf.Lerp(gazePitchTo, 3, walk) * (1 - watch) + 14 * down;
            if (viewer && near > 0)
            {
                var to = Quaternion.Euler(0, -Heading, 0) * (viewer.position - head.position);
                aside = Mathf.Lerp(aside, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -72, 72), near);
                rise = Mathf.Lerp(rise, Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -25, 20) * 0.75f, near);
            }
            gaze = Mathf.Lerp(gaze, aside, Follow(Mathf.Lerp(3, 6, near), dt));
            gazePitch = Mathf.Lerp(gazePitch, rise, Follow(4, dt));
            float nod = -talker.Stress * 3 + 5 * Mathf.Sin(Mathf.Clamp01(joy) * Mathf.PI * 3) * Mathf.Clamp01(joy * 3);
            var straight = Quaternion.Euler(0, Heading, 0);
            var level = Quaternion.Slerp(straight, spine[2].rotation, Bent) * Quaternion.Euler(gazePitch + nod, gaze, talker.Tilt + arms[0].weight[(int)Hold.Wave] * 5);
            neck.rotation = Quaternion.Slerp(spine[2].rotation, level, 0.45f);
            head.rotation = level;
            // The eyes are there first.
            float quick = Follow(26, dt);
            eyeYaw = Mathf.Lerp(eyeYaw, Mathf.Clamp(aside - gaze + dartYaw * (1 - near * 0.8f), -26, 26), quick);
            eyePitch = Mathf.Lerp(eyePitch, Mathf.Clamp(rise - gazePitch + dartPitch * (1 - near * 0.8f), -14, 14), quick);
            var eyes = Quaternion.Euler(eyePitch, eyeYaw, 0);
            bone["eyeL"].localRotation = bone["eyeR"].localRotation = eyes;
        }

        // ---------- hands ----------

        /// <summary>The stick swings forward with the left leg.</summary>
        void MoveStick(Vector3 here, float yaw, float ahead, float s, float size)
        {
            if (!stickUp) return;
            var goal = here + Quaternion.Euler(0, yaw, 0) * (TipPlace + Vector3.forward * (ahead * 0.9f));
            goal.y = floor?.Invoke(goal) ?? here.y;
            tip = Vector3.Lerp(tipFrom, goal, Mathf.SmoothStep(0, 1, s));
            tipHigh = 0.07f * size * Mathf.Sin(Mathf.PI * s);
            if (s >= 1) { stickUp = false; tipHigh = 0; }
        }

        Vector3 knob, reach;

        /// <summary>Puts the stick between its tip on the ground and the place where the hand is comfortable.</summary>
        void Lean(Vector3 here, float yaw, float dt)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            var easy = here + turn * new Vector3(0.265f - 0.06f * down, stickLength * 0.985f - 0.05f * down, 0.17f + 0.08f * down);
            if (Sitting > 0) easy = Vector3.Lerp(easy, here + turn * new Vector3(0.27f, stickLength * 0.92f, -0.03f), Mathf.SmoothStep(0, 1, Sitting));
            var foot = tip + Vector3.up * tipHigh;
            var ground = foot + (easy - foot).normalized * stickLength;
            // Raised in a dance, or carried along on the donkey.
            float raise = arms[1].weight[(int)Hold.Raise], ride = Mathf.Max(arms[1].weight[(int)Hold.Lap], Riding > 0 ? arms[1].weight[(int)Hold.Wave] : 0);
            var chest = spine[2];
            var high = chest.TransformPoint(0.34f, 0.42f, 0.18f);
            knob = Vector3.Lerp(ground, high, Mathf.SmoothStep(0, 1, raise));
            reach = (foot - ground).normalized;
            if (raise > 0) reach = Vector3.Slerp(reach, chest.rotation * new Vector3(-0.75f, 0.55f + 0.2f * Mathf.Sin(Time.time * 6.8f), 0.1f).normalized, Mathf.SmoothStep(0, 1, raise));
            if (ride > 0) CarryStick(ref knob, ref reach, Mathf.SmoothStep(0, 1, ride));
            if (!stick) return;
            stick.SetPositionAndRotation(knob, Quaternion.LookRotation(Vector3.Cross(turn * Vector3.right, -reach), -reach));
        }

        /// <summary>Where a hand should be for what it holds: wrist, elbow, the way of the fingers and of the palm, and how tightly they close.</summary>
        void Goal(Hold what, Arm arm, Vector3 here, Quaternion turn, out Vector3 wrist, out Vector3 pole, out Vector3 fingers, out Vector3 palm, out float grip)
        {
            float t = Time.time, side = arm.side;
            var chest = spine[2];
            var c = chest.rotation;
            pole = turn * new Vector3(side * 0.45f, -0.2f, -1);
            fingers = palm = Vector3.zero;   // follows the forearm
            grip = 0.18f;
            switch (what)
            {
                case Hold.Stick:
                    bool second = side < 0;
                    wrist = knob + Vector3.up * (second ? 0.075f : 0.05f) + turn * new Vector3(second ? -0.03f : 0.012f, 0, -0.065f);
                    fingers = turn * new Vector3(second ? 0.5f : -0.12f, -0.5f, 0.85f); palm = turn * new Vector3(0, -1, -0.45f);
                    grip = second ? 0.45f : 0.75f;
                    pole = turn * new Vector3(side * 0.8f, -0.35f, -0.7f);
                    break;
                case Hold.Wave:
                    float w = Mathf.Sin(t * 7.5f);
                    wrist = chest.position + c * new Vector3(side * (0.36f + 0.05f * w), 0.36f, 0.20f);
                    fingers = c * new Vector3(side * (0.10f + 0.32f * w), 1, 0.08f); palm = c * new Vector3(-side * 0.1f, 0, 1);
                    pole = c * new Vector3(side * 0.9f, -1, 0.1f);
                    grip = 0.05f;
                    if (Free)
                    {
                        // The cloth lies on her shoulders: the elbow stays low.
                        wrist = chest.position + c * new Vector3(side * (0.27f + 0.04f * w), 0.17f, 0.25f);
                        pole = c * new Vector3(side * 0.45f, -1, -0.15f);
                    }
                    if (!Donkey || side < 0) break;
                    wrist = chest.position + c * new Vector3(0.33f + 0.03f * w, 0.24f + 0.03f * Mathf.Abs(w), 0.24f);
                    fingers = c * new Vector3(-0.75f, 0.45f, 0.6f); palm = c * new Vector3(-0.6f, -0.25f, -0.75f);
                    grip = 0.9f;
                    break;
                case Hold.Shade:
                    wrist = head.position + head.rotation * new Vector3(side * 0.135f, 0.115f, 0.115f);
                    fingers = head.rotation * new Vector3(-side, 0.12f, 0.22f); palm = head.rotation * new Vector3(0, -1, 0.12f);
                    pole = c * new Vector3(side, -0.45f, 0.35f);
                    grip = 0.05f;
                    break;
                case Hold.Heart:
                    wrist = chest.position + c * new Vector3(side * 0.045f, 0.015f, 0.215f);
                    fingers = c * new Vector3(-side, 0.35f, 0.1f); palm = c * new Vector3(0, 0.05f, -1);
                    pole = c * new Vector3(side, -0.7f, -0.1f);
                    grip = 0.12f;
                    break;
                case Hold.Beard:
                    float stroke = Mathf.Repeat(t * 0.75f, 1), run = Mathf.SmoothStep(0, 1, stroke / 0.75f) * (stroke < 0.75f ? 1 : 1 - Smooth(0.75f, 1, stroke));
                    wrist = head.position + head.rotation * new Vector3(side * 0.045f, -0.105f - 0.075f * run, 0.175f + 0.02f * run);
                    fingers = head.rotation * new Vector3(-side * 0.55f, 0.75f, -0.35f); palm = head.rotation * new Vector3(-side * 0.25f, 0.1f, -1);
                    pole = c * new Vector3(side * 0.6f, -1, 0.15f);
                    grip = 0.42f;
                    break;
                case Hold.Back:
                    wrist = hips.position + hips.rotation * new Vector3(side * 0.045f, 0.10f, -0.20f);
                    fingers = hips.rotation * new Vector3(-side, -0.1f, -0.05f); palm = hips.rotation * new Vector3(0, 0.1f, -1);
                    pole = c * new Vector3(side, -0.1f, -0.55f);
                    grip = 0.3f;
                    break;
                case Hold.Umbrella:
                    wrist = chest.position + c * new Vector3(side * 0.20f, -0.06f, 0.27f);
                    fingers = c * new Vector3(-side * 0.75f, 0.15f, 0.65f); palm = c * new Vector3(-side * 0.7f, 0, -0.7f);
                    pole = c * new Vector3(side * 0.7f, -1, -0.2f);
                    grip = 0.95f;
                    break;
                case Hold.Tell:
                    float s = talker.Stress;
                    wrist = chest.position + c * new Vector3(side * (0.25f + 0.03f * Mathf.Sin(t * 1.7f)), -0.13f + 0.07f * s + 0.03f * Mathf.Sin(t * 2.3f), 0.27f + 0.03f * s);
                    fingers = c * new Vector3(-side * 0.15f, 0.25f + 0.2f * s, 1); palm = c * new Vector3(-side * 0.55f, 0.85f, 0.1f);
                    pole = c * new Vector3(side * 0.7f, -1, -0.5f);
                    grip = 0.14f + 0.1f * Mathf.Sin(t * 2.9f);
                    break;
                case Hold.Raise:
                    wrist = knob + c * new Vector3(0.02f, -0.02f, -0.04f);
                    fingers = c * new Vector3(-0.5f, 0.6f, 0.6f); palm = c * new Vector3(-0.8f, -0.2f, 0.2f);
                    pole = c * new Vector3(side, -0.6f, -0.1f);
                    grip = 0.85f;
                    break;
                case Hold.Knead:
                    // One hand goes round while the other holds against it.
                    float round = t * 3.1f + (side > 0 ? 0 : 2.2f), wide = side > 0 ? 0.055f : 0.022f;
                    wrist = chest.position + c * new Vector3(side * 0.12f + wide * Mathf.Cos(round), -0.27f + 0.012f * Mathf.Sin(round * 2), 0.30f + wide * Mathf.Sin(round));
                    fingers = turn * new Vector3(-side * 0.35f, -0.45f, 1); palm = turn * new Vector3(-side * 0.35f, -1, -0.3f);
                    pole = c * new Vector3(side * 0.9f, -0.7f, -0.6f);
                    grip = 0.42f + 0.16f * Mathf.Sin(round);
                    break;
                case Hold.Fold:
                    // The hands lie on each other before the belt.
                    wrist = hips.position + hips.rotation * new Vector3(side * 0.075f, 0.125f + (side > 0 ? 0.012f : 0), side > 0 ? 0.235f : 0.205f);
                    fingers = hips.rotation * new Vector3(-side, -0.22f, side > 0 ? -0.02f : 0.08f); palm = hips.rotation * new Vector3(0, 0.1f, -1);
                    pole = c * new Vector3(side, -0.55f, -0.45f);
                    grip = 0.22f;
                    break;
                case Hold.Clap:
                    float apart = Mathf.Abs(Mathf.Sin(t / 0.46f * Mathf.PI * 0.5f));
                    wrist = chest.position + c * new Vector3(side * (0.035f + 0.10f * apart), -0.02f, 0.27f);
                    fingers = c * new Vector3(-side * 0.12f, 0.75f, 0.65f); palm = c * new Vector3(-side, 0, 0.1f);
                    pole = c * new Vector3(side, -0.8f, -0.2f);
                    grip = 0.06f;
                    break;
                case Hold.Rein: case Hold.Lap: Ridden(what, arm, out wrist, out pole, out fingers, out palm, out grip); break;
                default:
                    // Hanging: at the side, swinging against the leg of its side.
                    float swing = -Mathf.Cos(phase * Mathf.PI * 2) * side * 15 * walk;
                    wrist = arm.limb.root.position + Quaternion.Slerp(turn, c, 0.6f) * (Quaternion.Euler(-swing - 5, 0, -side * (Free ? 11 : 14)) * arm.rest * 0.985f);
                    break;
            }
        }

        /// <summary>Brings one arm to the mixture of all it is busy with.</summary>
        void Handle(Arm arm, Vector3 here, float yaw, float dt)
        {
            var turn = Quaternion.Euler(0, Heading, 0);
            Vector3 wrist = Vector3.zero, pole = Vector3.zero;
            float sum = 0, grip = 0, turned = 0, bulge = 0;
            var rotation = Quaternion.identity;
            for (int k = 0; k < arm.weight.Length; k++)
            {
                float w = Mathf.SmoothStep(0, 1, arm.weight[k]);
                if (w <= 0) continue;
                Goal((Hold)k, arm, here, turn, out var a, out var p, out var f, out var q, out var g);
                sum += w;
                wrist += a * w; pole += p.normalized * w; grip += g * w;
                bulge += w * (1 - w);
                if (f == Vector3.zero) continue;
                turned += w;
                rotation = turned == w ? Quaternion.LookRotation(f, q) : Quaternion.Slerp(rotation, Quaternion.LookRotation(f, q), w / turned);
            }
            wrist = wrist / sum + turn * new Vector3(arm.side * 0.04f, 0, 0.10f) * Mathf.Min(1, bulge * 2);   // round the belly, not through it
            arm.limb.Reach(wrist, pole);
            arm.hand.rotation = Quaternion.Slerp(arm.limb.mid.rotation, rotation * arm.frame, turned / sum);
            arm.grip = Mathf.Lerp(arm.grip, grip / sum, Follow(12, dt));
            for (int i = 0; i < 4; i++) arm.fingers[i].localRotation = Quaternion.AngleAxis((i % 2 == 0 ? 72 : 88) * arm.grip * (i < 2 ? 0.85f : 1), arm.curlAxis);
            for (int i = 0; i < 2; i++) arm.thumb[i].localRotation = Quaternion.AngleAxis(34 * arm.grip, arm.thumbAxis);
            if (arm.side > 0 || !umbrella) return;
            bool shown = arm.weight[(int)Hold.Umbrella] > 0.4f;
            if (umbrella.gameObject.activeSelf != shown) umbrella.gameObject.SetActive(shown);
            if (shown) umbrella.SetPositionAndRotation(arm.hand.position + arm.hand.rotation * Quaternion.Inverse(arm.frame) * new Vector3(0, 0.03f, 0.075f), turn * Quaternion.Euler(-6, 0, 5));
        }
    }
}
