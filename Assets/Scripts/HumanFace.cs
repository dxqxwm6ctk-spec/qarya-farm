using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Qarya
{
    /// <summary>The face of a person: it speaks, blinks, smiles and lifts its brows, with the shapes that Art/human_form.py gave to skin, beard and brows.</summary>
    public partial class HumanRig
    {
        static readonly string[] ShapeNames = { "jaw", "lift", "drop", "wide", "pout", "tongue", "blink", "smile", "brows", "squint" };
        const int Jaw = 0, Lift = 1, Drop = 2, Wide = 3, Pout = 4, TongueUp = 5, Lids = 6, Smile = 7, Brows = 8, Squint = 9;

        int[][] shapes = { };
        readonly float[] value = new float[10];
        float smile = 0.2f, smileTo = 0.2f, brows, browsTo, moodFor;

        /// <summary>How far the mouth is open, 0 to 1.</summary>
        public float Gape => value[Jaw];

        void AwakeFace()
        {
            shapes = new int[faces.Length][];
            for (int f = 0; f < faces.Length; f++)
            {
                var mesh = faces[f].sharedMesh;
                shapes[f] = new int[ShapeNames.Length];
                for (int s = 0; s < ShapeNames.Length; s++)
                {
                    shapes[f][s] = -1;
                    for (int i = 0; i < mesh.blendShapeCount; i++) if (mesh.GetBlendShapeName(i).EndsWith(ShapeNames[s])) shapes[f][s] = i;
                }
            }
        }

        void Face(float dt)
        {
            var m = talker.Mouth;
            if ((moodFor -= dt) < 0)
            {
                // A friendly old face at rest; while speaking the brows go along.
                moodFor = talker.Speaking ? Random.Range(0.5f, 1.4f) : Random.Range(2.5f, 6f);
                smileTo = talker.Speaking ? Random.Range(0.2f, 0.6f) : Random.Range(0.25f, 0.55f);
                browsTo = Random.value < (talker.Speaking ? 0.6f : 0.2f) ? Random.Range(0.3f, 0.9f) : 0;
            }
            float glad = Mathf.Clamp01(joy * 3), watch = arms[0].weight[(int)Hold.Shade];
            smile = Mathf.Lerp(smile, Mathf.Max(smileTo, glad), Follow(5, dt));
            brows = Mathf.Lerp(brows, Mathf.Max(browsTo, glad * 0.6f) * (1 - watch), Follow(7, dt));
            value[Jaw] = Mathf.Max(0, m.open) + 0.25f * glad;
            value[Lift] = m.lift;
            value[Drop] = m.drop;
            value[Wide] = Mathf.Max(0, m.wide);
            value[Pout] = Mathf.Max(0, -m.wide);
            value[TongueUp] = m.tip;
            value[Smile] = smile * (1 - 0.5f * value[Pout]);
            value[Brows] = brows + 0.35f * talker.Stress;
            value[Squint] = Mathf.Clamp01(0.55f * smile * smile + 0.8f * watch + 0.5f * glad);
            value[Lids] = Mathf.Max(talker.Blink, 0.12f + 0.10f * value[Squint]);
            for (int f = 0; f < faces.Length; f++)
                for (int s = 0; s < value.Length; s++)
                    if (shapes[f][s] >= 0) faces[f].SetBlendShapeWeight(shapes[f][s], Mathf.Clamp01(value[s]) * 100);
        }
    }
}
