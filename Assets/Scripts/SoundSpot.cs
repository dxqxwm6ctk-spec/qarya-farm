using UnityEngine;

namespace Qarya
{
    /// <summary>A looping sound that belongs to a place and fades in while it is switched on.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class SoundSpot : MonoBehaviour
    {
        public bool on;
        [Range(0, 1)] public float volume = 0.5f;
        AudioSource source;

        void Awake() { source = GetComponent<AudioSource>(); source.volume = 0; }

        void Update()
        {
            source.volume = Mathf.MoveTowards(source.volume, on ? volume * Options.Sound : 0, Time.deltaTime);
            if (source.volume > 0 != source.isPlaying) { if (source.isPlaying) source.Stop(); else source.Play(); }
        }

        /// <summary>One short sound at a place in the world.</summary>
        public static void Once(AudioClip clip, Vector3 at, float volume)
        {
            if (clip && Options.Sound > 0) AudioSource.PlayClipAtPoint(clip, at, volume * Options.Sound);
        }
    }
}
