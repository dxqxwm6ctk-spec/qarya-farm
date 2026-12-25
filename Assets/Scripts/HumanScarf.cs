using System.Collections.Generic;
using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// The ends of the scarf hang from the shoulders: they swing with every step, fall away from the chest when the person bends down,
    /// and lie on it otherwise. The shoulders of the jacket turn with the arm but do not twist with it.
    /// </summary>
    public partial class HumanRig
    {
        class End
        {
            public Transform at;
            /// <summary>From where it is held to its tip, and the way it looks away from the body, both seen from the chest.</summary>
            public Vector3 rest, away;
            public Vector3 tip, tipWas, fromWas;
            public float beat;
        }

        End[] ends = { };
        readonly Transform[] caps = new Transform[2];
        readonly Vector3[] capRest = new Vector3[2];
        bool hung;

        void AwakeScarf()
        {
            var list = new List<End>();
            foreach (var (name, rest, away) in new[] { ("tailL", new Vector3(-0.035f, -0.32f, 0.03f), new Vector3(-0.25f, 0, 1)), ("tailR", new Vector3(0.035f, -0.32f, 0.03f), new Vector3(0.25f, 0, 1)), ("tailB", new Vector3(0, -0.30f, -0.01f), Vector3.back) })
                if (bone.TryGetValue(name, out var at)) list.Add(new End { at = at, rest = rest, away = away.normalized, beat = list.Count * 1.9f });
            ends = list.ToArray();
            for (int i = 0; i < 2; i++)
            {
                if (!bone.TryGetValue(i == 0 ? "capL" : "capR", out caps[i])) continue;
                capRest[i] = arms[i].limb.mid.position - arms[i].limb.root.position;
            }
        }

        /// <summary>After the back has its place.</summary>
        void Scarf(float dt)
        {
            var chest = spine[2].rotation;
            float h = Mathf.Min(dt, 0.04f), air = Mathf.Exp(-3.6f * h), t = Time.time;
            foreach (var e in ends)
            {
                Vector3 from = e.at.position, rest = chest * e.rest, away = chest * e.away;
                float far = e.rest.magnitude;
                if (!hung) { e.tip = e.tipWas = from + rest; e.fromWas = from; }
                // Air slows it down, but most of the air between body and cloth walks along.
                Vector3 along = (from - e.fromWas) * 0.8f, v = along + (e.tip - e.tipWas - along) * air;
                e.tipWas = e.tip;
                e.fromWas = from;
                // Its weight, a breath of wind, and the rest of the cloth, which draws it back to where it lies.
                float wind = 0.5f * Mathf.Sin(t * 1.3f + e.beat) + 0.35f * Mathf.Sin(t * 2.9f + e.beat * 2.3f);
                e.tip += v + (Vector3.down * 9.8f + away * wind) * (h * h);
                var side = Vector3.Cross(away, rest).normalized;
                e.tip -= side * (Vector3.Dot(e.tip - from - rest, side) * (1 - Mathf.Exp(-7 * h)));
                // The body is in the way.
                float into = Vector3.Dot(e.tip - from - rest, away);
                if (into < 0) { e.tip -= away * into; e.tipWas += Vector3.ClampMagnitude(e.tip - e.tipWas, 0.05f) * 0.5f; }
                e.tip = from + (e.tip - from).normalized * far;
                e.at.rotation = Quaternion.FromToRotation(rest, e.tip - from) * chest;
            }
            hung = true;
        }

        /// <summary>After an arm has reached its goal.</summary>
        void Cap(int i)
        {
            if (!caps[i]) return;
            var chest = spine[2].rotation;
            caps[i].rotation = Quaternion.FromToRotation(chest * capRest[i], arms[i].limb.mid.position - arms[i].limb.root.position) * chest;
        }
    }
}
