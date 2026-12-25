using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>A person on a chair: bends forward, lets itself down behind its feet, and sits with one hand on the knee and one on the stick.</summary>
    public partial class HumanRig
    {
        const float Down = 2.2f, Up = 2.5f;

        /// <summary>How high the ground is at a place, where that is not simply the height of the person: steps and floors.</summary>
        public static Func<Vector3, float?> floor;

        /// <summary>0 on its feet, 1 on the chair.</summary>
        public float Sitting { get; private set; }
        bool seated;
        float seatHigh, seatBack;

        /// <summary>Sits down on something behind it. high: hips above the floor, back: hips behind the place where it stands.</summary>
        public void SitDown(float high, float back) { seatHigh = high; seatBack = back; seated = true; }
        public void StandUp() => seated = false;

        /// <summary>On an animal or a chair, where the robe lies over the legs.</summary>
        bool Lies => Donkey || Sitting > 0.12f;

        void OnChair(Vector3 here, Quaternion turn, float dt, ref Vector3 at, ref Quaternion tilt)
        {
            Sitting = Mathf.MoveTowards(Sitting, seated ? 1 : 0, dt / (seated ? Down : Up));
            if (Sitting <= 0) return;
            float s = Sitting, breath = Mathf.Sin(Time.time * 1.5f) * 0.004f;
            ground = turn;
            // The weight stays over the feet as long as they carry it.
            var place = here + turn * new Vector3(0, Mathf.Lerp(hipsRest.y, seatHigh, Smooth(0.06f, 0.95f, s)) + breath, -seatBack * Smooth(0.02f, 0.85f, s));
            float w = Smooth(0, 0.2f, s);
            at = Vector3.Lerp(at, place, w);
            tilt = Quaternion.Slerp(tilt, turn * Quaternion.Euler(Leaning * 0.55f - 7 * Smooth(0.7f, 1, s), 0, 0), w);
        }

        /// <summary>How far it bends forward on its way down or up.</summary>
        float Leaning => 40 * Mathf.Sin(Mathf.PI * Smooth(0, 1, Sitting));
        /// <summary>Not quite straight on the chair.</summary>
        float Slump => Sitting > 0 ? Leaning * 0.6f + 9 * Smooth(0.6f, 1, Sitting) : 0;
    }
}
