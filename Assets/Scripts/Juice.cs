using UnityEngine;

namespace Qarya
{
    /// <summary>Sound and particles that answer the player's actions.</summary>
    public class Juice : MonoBehaviour
    {
        public AudioSource effects, music, ambience;
        public AudioClip plant, harvest, coins, deny, levelUp;
        public ParticleSystem dirt, grain, sparkle, olives;
        public Villager[] villagers;
        public float musicVolume = 0.32f, ambienceVolume = 0.35f;

        void Update()
        {
            music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.deltaTime * 0.12f);
            ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceVolume, Time.deltaTime * 0.2f);
        }

        public void Plant(Vector3 at) { Play(plant, 0.8f); Burst(dirt, at, 14); }
        public void Harvest(Vector3 at) { Play(harvest, 0.8f); Burst(grain, at + Vector3.up * 0.6f, 26); }
        public void Olives(Vector3 at) => Burst(olives, at, 34);
        public void Sold(Vector3 at) { Play(coins, 0.7f); Burst(sparkle, at + Vector3.up * 1.6f, 36); foreach (var v in villagers) v.Cheer(); }
        public void LevelUp() { Play(levelUp, 0.8f); foreach (var v in villagers) v.Cheer(); }
        public void Deny() => Play(deny, 0.6f);

        void Play(AudioClip clip, float volume)
        {
            effects.pitch = Random.Range(0.92f, 1.12f);
            effects.PlayOneShot(clip, volume);
        }

        static void Burst(ParticleSystem system, Vector3 at, int count)
        {
            system.transform.position = at;
            system.Emit(count);
        }
    }
}
