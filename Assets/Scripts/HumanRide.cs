using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// A person on the donkey: both hands on its back, a push, the right leg over the croup, and then it sits astride and sways along.
    /// Everything is measured from the donkey: x to its right, y up, z towards its head.
    /// </summary>
    public partial class HumanRig
    {
        /// <summary>Where it stands before it gets on, looking at the flank of the donkey.</summary>
        public static readonly Vector3 Beside = new Vector3(-0.52f, 0, -0.03f);
        const float On = 3.3f, Off = 3.0f;

        /// <summary>The donkey under it, from the moment it takes hold until it stands on the ground again.</summary>
        public DonkeyRig Donkey { get; private set; }
        /// <summary>0 on the ground, 1 in the saddle.</summary>
        public float Riding { get; private set; }
        public bool Seated => Riding >= 1;

        bool leaving;
        Vector3 seatIn;      // the seat, seen from the body of the donkey
        Quaternion ground;   // the donkey without its swaying
        Vector3 origin;
        float jolt, joltSpeed;

        // ---------- the way up, from 0 to 1 ----------
        static readonly Track Hips = new Track((0, -0.52f, 0.93f, -0.03f), (0.14f, -0.46f, 0.88f, -0.03f), (0.27f, -0.40f, 0.97f, -0.03f), (0.40f, -0.29f, 1.14f, -0.04f), (0.56f, -0.13f, 1.25f, -0.06f), (0.72f, -0.02f, 1.235f, -0.06f), (0.86f, 0, 1.145f, -0.05f), (1, 0, 1.128f, -0.05f));
        /// <summary>Pitch and yaw of the hips, and how far the back bows besides.</summary>
        static readonly Track Turn = new Track((0, 0, 90, 0), (0.14f, 16, 90, 14), (0.27f, 34, 90, 22), (0.40f, 46, 82, 26), (0.56f, 40, 44, 24), (0.72f, 22, 10, 18), (0.86f, 2, 0, 12), (1, -9, 0, 15));
        static readonly Track LeftFoot = new Track((0, 0, 0, 0), (0.34f, 0, 0, 0), (0.46f, 0.03f, 0.20f, -0.02f), (0.62f, 0.08f, 0.37f, 0.02f), (0.82f, 0, 0.02f, 0.02f), (1, 0, 0, 0));
        static readonly Track RightFoot = new Track((0.20f, -0.52f, 0.08f, -0.13f), (0.31f, -0.58f, 0.34f, -0.48f), (0.42f, -0.40f, 0.92f, -0.74f), (0.52f, -0.08f, 1.17f, -0.72f), (0.62f, 0.24f, 1.10f, -0.52f), (0.74f, 0.37f, 0.80f, -0.14f), (0.87f, 0.31f, 0.50f, 0.14f), (1, 0.285f, 0.47f, 0.19f));
        static readonly Vector3 LeftRides = new Vector3(-0.285f, 0.47f, 0.19f);

        /// <summary>A smooth way through some points, each reached at its time.</summary>
        class Track
        {
            readonly float[] at;
            readonly Vector3[] p, v;

            public Track(params (float at, float x, float y, float z)[] keys)
            {
                int n = keys.Length;
                at = new float[n]; p = new Vector3[n]; v = new Vector3[n];
                for (int i = 0; i < n; i++) { at[i] = keys[i].at; p[i] = new Vector3(keys[i].x, keys[i].y, keys[i].z); }
                for (int i = 1; i < n - 1; i++)
                {
                    Vector3 a = (p[i] - p[i - 1]) * (1 / (at[i] - at[i - 1])), b = (p[i + 1] - p[i]) * (1 / (at[i + 1] - at[i]));
                    // Where it turns back it stops for a moment, so it never swings beyond a key.
                    v[i] = new Vector3(Calm(a.x, b.x), Calm(a.y, b.y), Calm(a.z, b.z));
                }
            }

            static float Calm(float a, float b) => a * b <= 0 ? 0 : 2 * a * b / (a + b);

            public Vector3 At(float t)
            {
                int i = 0;
                while (i < at.Length - 2 && t > at[i + 1]) i++;
                float d = at[i + 1] - at[i], s = Mathf.Clamp01((t - at[i]) / d), s2 = s * s, s3 = s2 * s;
                return p[i] * (2 * s3 - 3 * s2 + 1) + v[i] * ((s3 - 2 * s2 + s) * d) + p[i + 1] * (3 * s2 - 2 * s3) + v[i + 1] * ((s3 - s2) * d);
            }
        }

        /// <summary>Begins to get on. The donkey should stand still, and the person at Beside.</summary>
        public void GetOn(DonkeyRig donkey)
        {
            Donkey = donkey;
            leaving = false;
            Riding = Mathf.Max(Riding, 0.0001f);
        }

        public void GetOff() => leaving = true;

        float Heading => Donkey ? ground.eulerAngles.y + (Riding < 1 ? Turn.At(Riding).y : 0) : transform.eulerAngles.y;
        float Bow => Donkey ? Turn.At(Riding).z : 0;
        /// <summary>The shoulders turn a little to where it looks.</summary>
        float Twist => Seated ? Mathf.Clamp(gaze * 0.3f, -16, 16) : 0;
        /// <summary>How far the head follows a back that is bent forward.</summary>
        float Bent => Donkey ? Mathf.Lerp(0.25f, 0.8f, Smooth(0.05f, 0.3f, Riding) * (1 - Smooth(0.6f, 0.9f, Riding))) : 0.25f;

        /// <summary>Goes on with getting on or off, and keeps this transform with the donkey.</summary>
        void Mount(float dt)
        {
            if (!Donkey) return;
            Riding = leaving ? Riding - dt / Off : Mathf.Min(1, Riding + dt / On);
            var beast = Donkey.transform;
            ground = Quaternion.Euler(0, beast.eulerAngles.y, 0);
            origin = beast.position;
            if (Riding <= 0)
            {
                Riding = 0;
                Donkey = null;
                transform.SetPositionAndRotation(origin + ground * Beside, ground * Quaternion.Euler(0, 90, 0));
                Plant(transform.position, transform.eulerAngles.y);
                return;
            }
            float on = Smooth(0.3f, 0.8f, Riding);
            transform.SetPositionAndRotation(origin + ground * Vector3.Lerp(Beside, Vector3.zero, on), ground * Quaternion.Euler(0, 90 * (1 - on), 0));
            was = transform.position;
            wasYaw = transform.eulerAngles.y;
        }

        /// <summary>Hips in the saddle, moved by the back of the donkey.</summary>
        void Sit(ref Vector3 at, ref Quaternion tilt)
        {
            if (!Donkey) return;
            var body = Donkey.bones[0];
            Vector3 t = Turn.At(Riding), way = Hips.At(Riding), rest = Hips.At(1);
            // The person of the rig may be taller or smaller than the one of the keys.
            way.y += (hipsRest.y - 0.93f) * (1 - Smooth(0, 0.4f, Riding));
            float with = Smooth(0.35f, 0.85f, Riding);
            var sway = body.TransformPoint(rest - Donkey.BodyRest) - (origin + ground * rest);
            at = origin + ground * way + sway * with;
            // It gives way to the swaying, so the head stays quiet.
            var give = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(ground) * body.rotation, 0.55f * with);
            tilt = ground * give * Quaternion.Euler(0, t.y, 0) * Quaternion.Euler(t.x, 0, 0);
        }

        /// <summary>Where a foot is while getting on, and beside the belly of the donkey. Returns how loosely it hangs.</summary>
        float Astride(Foot foot, ref Vector3 ankle, ref Vector3 pole)
        {
            if (!Donkey) return 0;
            float u = Riding, swing = Mathf.Sin(Donkey.Beat + (foot.side < 0 ? 0 : Mathf.PI)) * Donkey.Walk;
            Vector3 p;
            float loose;
            if (foot.side < 0)
            {
                // It pushes off from the ground, then hangs, then finds its place.
                float w = Smooth(0.40f, 0.86f, u);
                var from = Quaternion.Inverse(ground) * (ankle - origin);
                p = Vector3.Lerp(from, LeftRides, w) + LeftFoot.At(u);
                loose = Smooth(0.33f, 0.45f, u);
            }
            else
            {
                p = u < 0.20f ? Quaternion.Inverse(ground) * (ankle - origin) : RightFoot.At(u);
                if (u < 0.31f && u >= 0.20f) p = Vector3.Lerp(Quaternion.Inverse(ground) * (ankle - origin), p, Smooth(0.20f, 0.27f, u));
                loose = Smooth(0.20f, 0.28f, u);
            }
            float rides = Smooth(0.7f, 1, u);
            p += new Vector3(0, 0.006f * Mathf.Abs(swing), 0.022f * swing + 0.006f * Mathf.Sin(Time.time * 1.3f + foot.side)) * rides;
            ankle = origin + ground * p;
            // Knees point where it looks, and outward round the belly.
            var ahead = Quaternion.Euler(0, Turn.At(u).y, 0) * new Vector3(foot.side * Mathf.Lerp(0.15f, 0.35f, rides), Mathf.Lerp(0, 0.3f, rides), 1);
            if (foot.side > 0) ahead += new Vector3(0, 0.9f, -0.2f) * (Smooth(0.25f, 0.42f, u) * (1 - Smooth(0.6f, 0.8f, u)));
            pole = ground * ahead;
            return loose;
        }

        /// <summary>Where the hands are while getting on, then the rope in the left one and the stick in the right one.</summary>
        void Ridden(Hold what, Arm arm, out Vector3 wrist, out Vector3 pole, out Vector3 fingers, out Vector3 palm, out float grip)
        {
            float u = Riding, sits = Donkey ? Smooth(0.66f, 0.95f, u) : 1, t = Time.time, side = arm.side;
            var body = Donkey ? Donkey.bones[0] : transform;
            var rest = Donkey ? Donkey.BodyRest : Vector3.zero;
            Vector3 On(float x, float y, float z) => body.TransformPoint(new Vector3(x, y, z) - rest);
            var turn = Quaternion.Euler(0, Heading, 0);
            float tug = Mathf.Sin(t * 1.1f) * 0.012f;
            if (what == Hold.Rein)
            {
                // First on the withers, then before the belt with the rope.
                wrist = Vector3.Lerp(On(-0.10f, 1.13f, 0.20f), hips.position + turn * new Vector3(-0.06f, 0.20f + tug, 0.30f), sits);
                fingers = Vector3.Slerp(ground * new Vector3(1, -0.25f, 0.25f), turn * new Vector3(0.55f, -0.1f, 0.8f), sits);
                palm = Vector3.Slerp(ground * new Vector3(0, -1, 0), turn * new Vector3(0.65f, -0.35f, -0.35f), sits);
                pole = Vector3.Slerp(turn * new Vector3(-0.7f, 0.1f, -0.7f), turn * new Vector3(-0.75f, -0.8f, -0.35f), sits);
                grip = Mathf.Lerp(0.18f, 0.92f, sits);
                return;
            }
            // On the back behind the seat, then upon the thigh.
            var knee = arm.side < 0 ? feet[0].leg.mid.position : feet[1].leg.mid.position;
            var lap = Vector3.Lerp(arm.side < 0 ? feet[0].leg.root.position : feet[1].leg.root.position, knee, 0.62f) + ground * new Vector3(side * 0.015f, 0.135f, -0.03f);
            wrist = Vector3.Lerp(On(-0.12f, 1.12f, -0.27f), lap, sits);
            fingers = Vector3.Slerp(ground * new Vector3(1, -0.2f, 0.1f), turn * new Vector3(side * -0.15f, -0.35f, 1), sits);
            palm = Vector3.Slerp(ground * new Vector3(0, -1, 0), turn * new Vector3(side * -0.2f, -1, -0.2f), sits);
            pole = Vector3.Slerp(turn * new Vector3(0.7f, 0.3f, -0.7f), turn * new Vector3(side * 0.9f, -0.35f, -0.6f), sits);
            grip = Donkey ? 0.72f : 0.22f;
        }

        /// <summary>Inside the fist: 0 the left one, 1 the right one.</summary>
        public Vector3 Fist(int side) => arms[side].hand.position + arms[side].hand.rotation * Quaternion.Inverse(arms[side].frame) * new Vector3(0, 0.035f, 0.07f);

        /// <summary>The stick lies across the back while getting on, and then beside the neck of the donkey.</summary>
        void CarryStick(ref Vector3 knob, ref Vector3 reach, float w)
        {
            if (!Donkey) return;
            float sits = Smooth(0.6f, 0.95f, Riding);
            var hand = Fist(1);
            var way = Vector3.Slerp(ground * new Vector3(0.85f, 0.22f, -0.45f), ground * new Vector3(0.22f, -0.42f + 0.03f * Mathf.Sin(Time.time * 1.7f), 0.88f), sits).normalized;
            // Held up when it greets somebody.
            float up = Mathf.SmoothStep(0, 1, arms[1].weight[(int)Hold.Wave]);
            way = Vector3.Slerp(way, spine[2].rotation * new Vector3(0.30f + 0.16f * Mathf.Sin(Time.time * 7.5f), 1, -0.12f).normalized, up);
            knob = Vector3.Lerp(knob, hand - way * Mathf.Lerp(0.05f, 0.16f, up), w);
            reach = Vector3.Slerp(reach, way, w).normalized;
        }
    }
}
