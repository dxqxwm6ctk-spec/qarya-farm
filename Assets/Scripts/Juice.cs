using UnityEngine;

namespace Qarya
{
    /// <summary>Sound and particles that answer the player's actions.</summary>
    public class Juice : MonoBehaviour
    {
        public AudioSource effects, music, nightMusic, ambience, voice;
        public AudioClip plant, harvest, coins, deny, levelUp, goal, click, splash, talk, build, photo, moment, love, bray, meow, feast, stamp;
        [Tooltip("Their a, o and i.")] public AudioClip[] donkey, jiddo, teta;
        [Tooltip("Lines with a real voice.")] public Spoken[] spoken = { };
        public AudioSource speaker;
        public ParticleSystem dirt, grain, sparkle, olives, drops;
        public Person[] villagers;
        public DayCycle day;
        public float musicVolume = 0.32f, ambienceVolume = 0.35f;

        /// <summary>Set while other music plays.</summary>
        [System.NonSerialized] public bool quiet;

        void Update()
        {
            float loud = quiet ? 0 : musicVolume * Options.Music * (speaker.isPlaying ? 0.4f : 1);
            bool dark = day.NightAmount > 0.6f;
            music.volume = Mathf.MoveTowards(music.volume, dark ? 0 : loud, Time.deltaTime * (quiet || speaker.isPlaying ? 0.5f : 0.12f));
            nightMusic.volume = Mathf.MoveTowards(nightMusic.volume, dark ? loud : 0, Time.deltaTime * (quiet ? 0.5f : 0.12f));
            ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceVolume * Options.Sound, Time.deltaTime * 0.2f);
        }

        public void Plant(Vector3 at) { Play(plant, 0.8f); Burst(dirt, at, 14); }
        public void Water(Vector3 at) { Play(splash, 0.7f); Burst(drops, at + Vector3.up * 0.8f, 30); }
        public void Harvest(Vector3 at) { Play(harvest, 0.8f); Burst(grain, at + Vector3.up * 0.6f, 26); }
        public void Olives(Vector3 at) => Burst(olives, at, 34);
        public void Sold(Vector3 at) { Play(coins, 0.7f); Burst(sparkle, at + Vector3.up * 1.6f, 36); foreach (var v in villagers) v.Cheer(); }
        public void Golden(Vector3 at) { Play(goal, 0.7f); Burst(sparkle, at + Vector3.up * 0.5f, 50); }
        public void LevelUp() { Play(levelUp, 0.8f); foreach (var v in villagers) v.Cheer(); }
        public void Goal() => Play(goal, 0.7f);
        public void Click() => Play(click, 0.5f);
        public void Stamp() => Play(stamp, 0.8f);
        public void Talk() => Play(talk, 0.5f);
        public void Build(Vector3 at) { Play(build, 0.9f); Burst(dirt, at + Vector3.up * 0.4f, 40); }
        public void Photo() => Play(photo, 0.8f);
        public void Moment() => Play(moment, 0.8f);
        public void Love() => Play(love, 0.6f);
        public void Bray() => Play(bray, 0.4f);
        /// <summary>The voice for a line, already sounding, or null if nobody recorded it.</summary>
        public Spoken Speak(string who, string text)
        {
            speaker.Stop();
            var line = Spoken.Find(spoken, who, text);
            if (line == null) return null;
            speaker.clip = line.clip;
            speaker.volume = Options.Sound;
            speaker.Play();
            return line;
        }
        public void Hush() => speaker.Stop();
        /// <summary>One syllable of somebody who speaks, as high as the sentence goes.</summary>
        public void Syllable(AudioClip[] who, Speech.Sound s)
        {
            voice.pitch = s.pitch * Random.Range(0.97f, 1.03f);
            voice.PlayOneShot(who["aoi".IndexOf(s.voice)], 0.55f * Options.Sound);
        }
        public void Meow() => Play(meow, 0.5f);
        public void Feast() => Play(feast, 0.7f);
        public void Deny() => Play(deny, 0.6f);

        void Play(AudioClip clip, float volume)
        {
            effects.pitch = Random.Range(0.92f, 1.12f);
            effects.PlayOneShot(clip, volume * Options.Sound);
        }

        static void Burst(ParticleSystem system, Vector3 at, int count)
        {
            system.transform.position = at;
            system.Emit(count);
        }
    }
}
