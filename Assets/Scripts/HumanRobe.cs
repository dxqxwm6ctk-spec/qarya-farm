using System.Collections.Generic;
using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// The long robe below the belt: a ring of hanging strips, each with a joint at the knee. They swing, never get longer,
    /// hold on to their neighbours, and stay outside of the legs, so the cloth follows a step and falls back after it.
    /// </summary>
    public partial class HumanRig
    {
        [Tooltip("Height of the hem when it stands.")] public float hem = 0.13f;

        class Strip
        {
            public Transform top, low;
            /// <summary>Joint at the hip, at the knee, and the hem, seen from the hips at rest.</summary>
            public Vector3 a, b, c, outward;
            public float upper, lower, wideB, wideC;
            public Vector3 knee, kneeWas, end, endWas, hangB, hangC;
        }

        struct Capsule { public Vector3 a, b; public float r; }

        Strip[] strips = { };
        readonly List<Capsule> solid = new List<Capsule>();
        bool draped;

        void AwakeRobe()
        {
            var list = new List<Strip>();
            for (int k = 0; bone.TryGetValue($"hem{k}a", out var top); k++)
            {
                var low = bone[$"hem{k}b"];
                Vector3 a = top.position - hips.position, b = low.position - hips.position, c = b + (b - a) * ((low.position.y - transform.position.y - hem) / (a.y - b.y));
                list.Add(new Strip { top = top, low = low, a = a, b = b, c = c, outward = new Vector3(b.x, 0, b.z).normalized, upper = (b - a).magnitude, lower = (c - b).magnitude });
            }
            strips = list.ToArray();
            for (int i = 0; i < strips.Length; i++)
            {
                var next = strips[(i + 1) % strips.Length];
                strips[i].wideB = (next.b - strips[i].b).magnitude * 1.06f;
                strips[i].wideC = (next.c - strips[i].c).magnitude * 1.06f;
            }
        }

        /// <summary>Lets the robe hang. After legs and hips have their places.</summary>
        void Robe(float dt)
        {
            if (strips.Length == 0) return;
            var at = hips.position;
            var rot = hips.rotation;
            // The cloth hangs from the belt; it does not lean as far as the hips do.
            var level = Quaternion.Slerp(rot, Quaternion.Euler(0, Heading, 0), 0.6f);
            if (!draped)
            {
                draped = true;
                foreach (var s in strips) { s.knee = s.kneeWas = at + level * s.b; s.end = s.endWas = at + level * s.c; }
            }
            solid.Clear();
            for (int i = 0; i < 2; i++)
            {
                var leg = feet[i].leg;
                solid.Add(new Capsule { a = leg.root.position, b = leg.mid.position, r = 0.098f });
                solid.Add(new Capsule { a = leg.mid.position, b = leg.end.position, r = 0.080f });
            }
            if (Donkey) solid.Add(new Capsule { a = Donkey.transform.TransformPoint(0, 0.80f, -0.42f), b = Donkey.transform.TransformPoint(0, 0.79f, 0.30f), r = 0.245f });

            // Getting on, it lies over both legs like a tent: each strip goes with the leg of its side, and those in the middle with both.
            float over = Donkey ? Smooth(0.04f, 0.2f, Riding) : Smooth(0.10f, 0.45f, Sitting);
            foreach (var s in strips)
            {
                s.hangB = level * s.b; s.hangC = level * s.c;
                if (over <= 0) continue;
                float w = Smooth(-0.75f, 0.75f, s.outward.x), back = Smooth(0.2f, 1, -s.outward.z) * Smooth(0.6f, 0.95f, Riding);
                Limb l = feet[0].leg, r = feet[1].leg;
                Vector3 thigh = Vector3.Lerp(l.mid.position - l.root.position, r.mid.position - r.root.position, w).normalized, shin = Vector3.Lerp(l.end.position - l.mid.position, r.end.position - r.mid.position, w).normalized;
                // Behind it lies on the back of the donkey, and what is left of it hangs down at the sides.
                thigh = Vector3.Slerp(thigh, ground * new Vector3(s.outward.x * 1.3f, -0.45f, -0.8f).normalized, back);
                shin = Vector3.Slerp(shin, ground * new Vector3(s.outward.x * 0.8f, -1, -0.25f).normalized, back);
                var e = level * s.outward;
                Vector3 b = rot * s.a + (thigh * s.upper + e * 0.10f).normalized * s.upper, c = b + (shin * s.lower + e * 0.05f).normalized * s.lower;
                s.hangB = Vector3.Lerp(s.hangB, b, over); s.hangC = Vector3.Lerp(s.hangC, c, over);
            }

            int n = Mathf.Clamp(Mathf.CeilToInt(dt * 110), 1, 4);
            float h = Mathf.Min(dt, 0.05f) / n, air = Mathf.Exp(-3.2f * h), shape = 1 - Mathf.Exp(-Mathf.Lerp(9, 60, over) * h);
            var fall = Vector3.up * (-9.8f * h * h * (1 - over));
            for (int q = 0; q < n; q++)
            {
                foreach (var s in strips)
                {
                    Vector3 v = (s.knee - s.kneeWas) * air, w = (s.end - s.endWas) * air;
                    s.kneeWas = s.knee; s.endWas = s.end;
                    s.knee = Vector3.Lerp(s.knee + v + fall, at + s.hangB, shape);
                    s.end = Vector3.Lerp(s.end + w + fall, at + s.hangC, shape);
                }
                for (int turn = 0; turn < 3; turn++)
                {
                    for (int i = 0; i < strips.Length; i++)
                    {
                        Strip s = strips[i], next = strips[(i + 1) % strips.Length];
                        Near(ref s.knee, ref next.knee, s.wideB);
                        Near(ref s.end, ref next.end, s.wideC);
                    }
                    foreach (var s in strips)
                    {
                        var e = level * s.outward;
                        s.knee = Out(s.knee, e);
                        s.end = Out(s.end, e);
                        if (s.end.y < transform.position.y + 0.03f) s.end.y = transform.position.y + 0.03f;
                        // The cloth is as long as it is.
                        var top = at + rot * s.a;
                        s.knee = top + (s.knee - top).normalized * s.upper;
                        s.end = s.knee + (s.end - s.knee).normalized * s.lower;
                    }
                }
            }
            foreach (var s in strips)
            {
                var top = at + rot * s.a;
                var upper = Quaternion.FromToRotation(rot * (s.b - s.a), s.knee - top) * rot;
                s.top.SetPositionAndRotation(top, upper);
                s.low.rotation = Quaternion.FromToRotation(upper * (s.c - s.b), s.end - s.knee) * upper;
            }
        }

        /// <summary>Two neighbours never come further apart than the cloth between them is wide.</summary>
        static void Near(ref Vector3 p, ref Vector3 q, float wide)
        {
            var d = q - p;
            float far = d.magnitude;
            if (far <= wide) return;
            d *= 0.5f * (far - wide) / far;
            p += d;
            q -= d;
        }

        /// <summary>Moves a point of the cloth out of legs and donkey. On the ground it stays outside of both legs together, as a robe spans them.</summary>
        Vector3 Out(Vector3 p, Vector3 e)
        {
            if (!Lies)
            {
                float need = float.NegativeInfinity;
                for (int i = 0; i < 4; i++)
                {
                    var s = solid[i];
                    float t = Mathf.InverseLerp(s.a.y, s.b.y, p.y);
                    if (t <= 0 && i % 2 == 1 || t >= 1 && i % 2 == 0) continue;   // the other half of the leg is at this height
                    need = Mathf.Max(need, Vector3.Dot(Vector3.Lerp(s.a, s.b, t), e) + s.r);
                }
                float have = Vector3.Dot(p, e);
                return have < need ? p + e * (need - have) : p;
            }
            foreach (var s in solid)
            {
                var d = s.b - s.a;
                var off = p - (s.a + d * Mathf.Clamp01(Vector3.Dot(p - s.a, d) / d.sqrMagnitude));
                float far = off.magnitude;
                if (far < s.r) p += (off + e * 0.02f).normalized * (s.r - far);
            }
            return p;
        }
    }
}
