using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>A line of dabke in the square, with its music, for as long as the party lasts.</summary>
    public class WeddingParty : MonoBehaviour
    {
        public Dancer[] dancers;
        public SoundSpot music;
        public ParticleSystem sparks;
        [Tooltip("Way of the line around the tree, in degrees from the front, and its radius.")] public float spread = 104, radius = 2.35f;
        float left, burst;

        public bool On => left > 0;
        public void Begin(float seconds) { left = seconds; burst = 0; }

        void Update()
        {
            left -= Time.deltaTime;
            music.on = On;
            for (int i = 0; i < dancers.Length; i++)
            {
                dancers[i].gameObject.SetActive(On);
                if (!On) continue;
                float shift = Options.Calm ? 0 : Mathf.Sin(Time.time * 0.35f) * 12;
                float a = (i / (dancers.Length - 1f) - 0.5f) * spread + shift;
                var way = transform.rotation * Quaternion.Euler(0, a, 0);
                dancers[i].transform.SetPositionAndRotation(transform.position + way * Vector3.forward * radius, way);
            }
            if (!On || (burst -= Time.deltaTime) > 0) return;
            burst = 0.9f;
            sparks.transform.position = transform.position + transform.rotation * new Vector3(Random.Range(-3f, 3f), Random.Range(3f, 4.5f), Random.Range(-1f, 1f));
            sparks.Emit(Options.Calm ? 12 : 46);
        }
    }
}
