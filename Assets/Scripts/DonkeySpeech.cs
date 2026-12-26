using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Qarya
{
    /// <summary>The face of the donkey: it turns to the player and speaks with jaw, lips, corners of the mouth and tongue, and it blinks.</summary>
    public partial class DonkeyRig
    {
        const int LipUp = 26, LipLow = 27, Corner = 28, Tongue = 30, Lid = 32;
        /// <summary>Down along the face, out of the forehead, and the line through both corners of an eye, seen from the head.</summary>
        static readonly Vector3 Along = new Vector3(0, -0.8387f, 0.5446f), Forth = new Vector3(0, 0.5446f, 0.8387f), Slit = Along * 0.8f + Forth * 0.6f;
        /// <summary>Degrees for body, neck and head while it looks at somebody.</summary>
        static readonly float[] Upright = { 0, -3, -3, -3, -4, -15 };
        /// <summary>The jaw at a clear "a", and how far a lid turns to shut the eye.</summary>
        const float Jaws = 6.5f, Shuts = 65;

        /// <summary>The eye of the player. The donkey looks there while it is attentive or speaks.</summary>
        [NonSerialized] public Transform viewer;
        [NonSerialized] public bool attentive;
        public readonly Talker talker = new Talker();

        readonly Vector3[] faceRest = new Vector3[8];
        Vector3 jawRest;
        float attend;

        public bool Speaking => talker.Speaking;
        /// <summary>How far the jaw is open, in degrees.</summary>
        public float Gape { get; private set; }

        /// <summary>Speaks a line and returns how many seconds it takes. Both ears turn to the listener first.</summary>
        public float Say(string text, Spoken voice = null)
        {
            for (int i = 0; i < 2; i++) { earTo[i] = Random.Range(-6f, 12f); earBackTo[i] = 9; earIn[i] = Random.Range(0.7f, 1.4f); }
            return talker.Say(text, 1.12f, voice);
        }

        public void Hush() => talker.Hush();

        void AwakeFace()
        {
            jawRest = bones[Jaw].localPosition;
            for (int i = 0; i < faceRest.Length; i++) faceRest[i] = bones[LipUp + i].localPosition;
        }

        /// <summary>Where the viewer is, in degrees to the right of where the body looks.</summary>
        float Aside(float otherwise)
        {
            if (!viewer) return otherwise;
            var to = viewer.position - transform.position;
            return Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -78, 78);
        }

        /// <summary>Sets the bones of the face. chewing turns the jaw besides.</summary>
        void Speak(Vector2 chewing)
        {
            var m = talker.Mouth;
            float jaw = Gape = Mathf.Max(0, m.open) * Jaws + chewing.x, pout = Mathf.Max(0, -m.wide), back = Mathf.Max(0, m.wide);
            bones[Jaw].localRotation = Quaternion.Euler(jaw, chewing.y, 0);
            void Set(int bone, float turn, Vector3 by) { bones[bone].localPosition = faceRest[bone - LipUp] + by; bones[bone].localRotation = Quaternion.Euler(turn, 0, 0); }
            Set(LipUp, -22 * m.lift, Forth * (0.013f * m.lift) + Along * (0.020f * pout - 0.004f * m.lift));
            Set(LipLow, 7 * m.drop, Forth * (-0.007f * m.drop) + Along * (0.020f * pout));
            // The corners go half way with the jaw, so the cheek stretches evenly.
            var half = Quaternion.Euler(jaw * 0.5f, chewing.y * 0.5f, 0);
            for (int i = 0; i < 2; i++)
            {
                var outward = Vector3.right * (i == 0 ? -1 : 1);
                bones[Corner + i].localPosition = jawRest + half * (faceRest[2 + i] - jawRest) + (Along * -0.014f + Forth * 0.004f + outward * 0.003f) * back + (Along * 0.017f - outward * 0.004f) * pout;
                bones[Corner + i].localRotation = half;
            }
            bones[Tongue].localRotation = Quaternion.Euler(-10 * m.tip, 0, 0);
            bones[Tongue + 1].localRotation = Quaternion.Euler(-24 * m.tip, 0, 0);
            // Down at the grass the lids hang a little; a wide open mouth narrows the eyes.
            float shut = Mathf.Max(talker.Blink, Mathf.Lerp(0.06f, 0.3f, eaten) + 0.10f * Mathf.Clamp01(m.open - 0.7f));
            for (int i = 0; i < 2; i++) bones[Lid + i].localRotation = Quaternion.AngleAxis(Shuts * shut * (i == 0 ? 1 : -1), Slit);
        }
    }
}
