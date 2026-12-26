using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Qarya
{
    /// <summary>Lines that somebody really speaks. Made by Art/voices; everything else is said in syllables.</summary>
    [Serializable]
    public class Spoken
    {
        public string who, text;
        public AudioClip clip;

        [NonSerialized] float[] loud;
        const float Step = 0.02f;

        /// <summary>How loud the voice is t seconds after the beginning, 0 to 1.</summary>
        public float Loud(float t)
        {
            if (loud == null) Measure();
            float i = t / Step;
            int a = Mathf.FloorToInt(i);
            return a < 0 || a + 1 >= loud.Length ? 0 : Mathf.Lerp(loud[a], loud[a + 1], i - a);
        }

        void Measure()
        {
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            int n = Mathf.Max(1, (int)(clip.frequency * Step) * clip.channels);
            loud = new float[data.Length / n + 1];
            float most = 1e-4f;
            for (int k = 0; k < loud.Length; k++)
            {
                float sum = 0;
                int end = Mathf.Min(data.Length, (k + 1) * n);
                for (int j = k * n; j < end; j++) sum += data[j] * data[j];
                loud[k] = Mathf.Sqrt(sum / n);
                most = Mathf.Max(most, loud[k]);
            }
            for (int k = 0; k < loud.Length; k++) loud[k] = Mathf.Clamp01(loud[k] / most * 1.7f);
        }

        /// <summary>Only the letters count, not marks, stops or the ways to write an alef.</summary>
        public static string Letters(string text)
        {
            var b = new StringBuilder();
            foreach (char c in text)
                if (c is 'أ' or 'إ' or 'آ') b.Append('ا');
                else if (c >= '\u0621' && c <= '\u064A' && c != '\u0640') b.Append(c);
            return b.ToString();
        }

        public static Spoken Find(IEnumerable<Spoken> all, string who, string text)
        {
            string letters = Letters(text);
            foreach (var s in all) if (s.who == who && s.clip && Letters(s.text) == letters) return s;
            return null;
        }
    }
}
