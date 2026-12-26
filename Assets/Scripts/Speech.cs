using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Qarya
{
    /// <summary>
    /// How a mouth stands. open is the jaw, 1 for a clear "a"; lift and drop part the lips from the teeth;
    /// wide draws the corners back, below 0 it rounds the lips; tip puts the tongue up. All 0 is a shut mouth.
    /// </summary>
    public struct Mouth
    {
        public float open, lift, drop, wide, tip;

        public Mouth(float open, float lift, float drop, float wide = 0, float tip = 0) { this.open = open; this.lift = lift; this.drop = drop; this.wide = wide; this.tip = tip; }

        public static Mouth Lerp(Mouth a, Mouth b, float k) => new Mouth(Mathf.Lerp(a.open, b.open, k), Mathf.Lerp(a.lift, b.lift, k), Mathf.Lerp(a.drop, b.drop, k), Mathf.Lerp(a.wide, b.wide, k), Mathf.Lerp(a.tip, b.tip, k));

        public static Mouth operator *(Mouth m, float k) => new Mouth(m.open * k, m.lift * k, m.drop * k, m.wide * k, m.tip * k);
    }

    /// <summary>Reads Arabic text letter by letter so that a mouth can speak it: which shape at what time, where the voice sounds and how high.</summary>
    public class Speech
    {
        public struct Sound
        {
            public float at, length;
            public Mouth mouth;
            /// <summary>a, o or i where the voice sounds, else 0.</summary>
            public char voice;
            public float pitch;
        }

        static readonly Mouth Shut = default, Ah = new Mouth(1, 0.7f, 0.8f, 0.1f), Oh = new Mouth(0.55f, 0.15f, 0.25f, -1), Ee = new Mouth(0.32f, 0.85f, 0.7f, 1, 0.4f), Short = new Mouth(0.6f, 0.5f, 0.6f),
            Throat = new Mouth(0.55f, 0.35f, 0.5f), Teeth = new Mouth(0.16f, 0.75f, 0.65f, 0.55f), Tongue = new Mouth(0.42f, 0.5f, 0.5f, 0.1f, 1), Lip = new Mouth(0.14f, 0.55f, -0.8f), Rest = new Mouth(0.1f, 0.05f, 0.1f);

        readonly List<Sound> sounds = new List<Sound>();
        readonly float slow;
        int next, phrase;
        float clock;
        bool open = true;

        public float Length => clock;

        /// <param name="slow">Above 1 speaks more slowly.</param>
        public Speech(string text, float slow = 1)
        {
            this.slow = slow;
            char before = ' ';
            foreach (char c in text)
            {
                switch (c)
                {
                    case 'ا': case 'أ': case 'إ': case 'آ': case 'ى': Vowel(Ah, 0.13f, 'a'); break;
                    case 'ة': Vowel(Short, 0.10f, 'a'); break;
                    case 'و': case 'ؤ': Vowel(Oh, open ? 0.08f : 0.14f, 'o'); break;
                    case 'ي': case 'ئ': Vowel(Ee, open ? 0.08f : 0.14f, 'i'); break;
                    case 'َ': Vowel(Short, 0.07f, 'a'); break;
                    case 'ُ': Vowel(Oh, 0.07f, 'o'); break;
                    case 'ِ': Vowel(Ee, 0.07f, 'i'); break;
                    case 'ب': case 'م': Consonant(Shut, 0.075f, before); break;
                    case 'ف': Consonant(Lip, 0.075f, before); break;
                    case 'س': case 'ص': case 'ز': case 'ش': case 'ج': case 'ث': case 'ذ': case 'ظ': Consonant(Teeth, 0.08f, before); break;
                    case 'ل': case 'ن': case 'ت': case 'د': case 'ط': case 'ض': case 'ر': Consonant(Tongue, 0.06f, before); break;
                    case 'ق': case 'ك': case 'غ': case 'خ': case 'ح': case 'ع': case 'ه': case 'ء': Consonant(Throat, 0.06f, before); break;
                    case ' ': Add(sounds.Count > 0 ? sounds[sounds.Count - 1].mouth * 0.55f : Rest, 0.045f); open = true; break;
                    case '،': case ',': case ':': case '؛': case '-': Pause(0.24f, false); break;
                    case '.': case '…': case '!': case '\n': Pause(0.32f, false); break;
                    case '؟': case '?': Pause(0.34f, true); break;
                }
                before = c;
            }
            if (!open) Vowel(Short, 0.05f, 'a');
            Pause(0.12f, false);
        }

        void Add(Mouth mouth, float length, char voice = '\0')
        {
            sounds.Add(new Sound { at = clock, length = length * slow, mouth = mouth, voice = voice, pitch = 1 });
            clock += length * slow;
        }

        void Vowel(Mouth mouth, float length, char voice)
        {
            // A drawn out vowel is one long one.
            int last = sounds.Count - 1;
            if (last >= 0 && sounds[last].voice == voice && open)
            {
                var s = sounds[last];
                s.length += length * 0.6f * slow;
                sounds[last] = s;
                clock += length * 0.6f * slow;
                return;
            }
            Add(mouth, length, voice);
            open = true;
        }

        void Consonant(Mouth mouth, float length, char before)
        {
            // Between two consonants lies a short vowel that nobody writes.
            if (!open) Add(before == 'ه' ? Ah : Short, 0.065f, 'a');
            Add(mouth, length);
            open = false;
        }

        /// <summary>Closes the mouth and gives what was said its melody.</summary>
        void Pause(float length, bool asks)
        {
            int n = 0, i = 0;
            for (int k = phrase; k < sounds.Count; k++) if (sounds[k].voice != 0) n++;
            for (int k = phrase; k < sounds.Count; k++)
            {
                var s = sounds[k];
                if (s.voice == 0) continue;
                float f = n < 2 ? 1 : i / (n - 1f);
                s.pitch = asks ? 1.02f + Mathf.Max(0, f - 0.6f) * 0.8f : 1.1f - 0.2f * f + (i % 3 == 1 ? 0.05f : 0);
                sounds[k] = s;
                i++;
            }
            Add(Shut, length);
            phrase = sounds.Count;
            open = true;
        }

        /// <summary>Makes the line last so many seconds, to go along with a voice.</summary>
        public void Fit(float seconds)
        {
            float k = seconds / clock;
            for (int i = 0; i < sounds.Count; i++) { var s = sounds[i]; s.at *= k; s.length *= k; sounds[i] = s; }
            clock *= k;
        }

        /// <summary>The mouth t seconds after the first letter. It is always on the way to the next shape.</summary>
        public Mouth At(float t)
        {
            if (t >= clock || sounds.Count == 0) return Shut;
            int i = sounds.Count - 1;
            while (i > 0 && sounds[i].at > t) i--;
            var s = sounds[i];
            return Mouth.Lerp(i > 0 ? sounds[i - 1].mouth : Shut, s.mouth, Mathf.SmoothStep(0, 1, (t - s.at) / Mathf.Min(0.075f, s.length)));
        }

        /// <summary>The next voiced sound that begins before t, each of them once.</summary>
        public bool Voiced(float t, out Sound sound)
        {
            for (sound = default; next < sounds.Count && sounds[next].at <= t; next++)
                if (sounds[next].voice != 0) { sound = sounds[next++]; return true; }
            return false;
        }
    }

    /// <summary>Somebody who speaks: the mouth follows the line, the voice sounds, the head nods on the stress and tilts, and the eyes blink.</summary>
    public class Talker
    {
        /// <summary>A syllable begins to sound.</summary>
        public event Action<Speech.Sound> Voiced;

        Speech speech;
        Spoken spoken;
        float said, attendSpeed, stressTo, tiltTo, blinkIn = 2, blink;

        public bool Speaking => speech != null;
        public Mouth Mouth { get; private set; }
        /// <summary>0 to 1: looks at whoever it speaks to.</summary>
        public float Attention { get; private set; }
        /// <summary>0 to 1 with every strong syllable.</summary>
        public float Stress { get; private set; }
        /// <summary>Head to one side, in degrees.</summary>
        public float Tilt { get; private set; }
        /// <summary>1 while the eyes are shut for a moment.</summary>
        public float Blink => Mathf.Sin(blink * Mathf.PI);

        /// <summary>Speaks a line and returns how many seconds it takes.</summary>
        public float Say(string text, float slow, Spoken voice = null)
        {
            speech = new Speech(text, slow);
            spoken = voice;
            if (voice != null) speech.Fit(voice.clip.length);
            said = 0;
            tiltTo = Random.Range(3f, 7f) * (Random.value < 0.5f ? -1 : 1);
            return speech.Length;
        }

        public void Hush() => speech = null;

        public void Tick(float dt, bool attentive)
        {
            Attention = Mathf.SmoothDamp(Attention, attentive || Speaking ? 1 : 0, ref attendSpeed, 0.28f, 10, dt);
            var goal = default(Mouth);
            stressTo = Mathf.MoveTowards(stressTo, 0, dt * 6);
            if (speech != null)
            {
                said += dt;
                goal = speech.At(said);
                if (spoken != null)
                {
                    // The letters give the shape, the voice says when and how far.
                    float loud = spoken.Loud(said + 0.04f);
                    goal *= 0.25f + 0.85f * loud;
                    goal.open = Mathf.Max(goal.open, 0.5f * loud);
                }
                while (speech.Voiced(said, out var s))
                {
                    stressTo = s.mouth.open;
                    if (Random.value < 0.12f) tiltTo = Random.Range(-7f, 7f);
                    if (spoken == null) Voiced?.Invoke(s);
                }
                if (said > speech.Length) speech = null;
            }
            else tiltTo = 0;
            Mouth = Mouth.Lerp(Mouth, goal, 1 - Mathf.Exp(-34 * dt));
            Stress = Mathf.Lerp(Stress, stressTo, 1 - Mathf.Exp(-14 * dt));
            Tilt = Mathf.Lerp(Tilt, tiltTo * Attention, 1 - Mathf.Exp(-3.5f * dt));
            if ((blinkIn -= dt) < 0) { blink = 1; blinkIn = Random.value < 0.2f ? 0.28f : Random.Range(1.8f, 5.5f); }
            blink = Mathf.MoveTowards(blink, 0, dt / 0.2f);
        }
    }
}
