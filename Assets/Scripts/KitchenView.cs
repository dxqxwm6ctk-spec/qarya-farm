using UnityEngine;

namespace Qarya
{
    /// <summary>Teta comes to the stove when there is something to cook. The fire burns and the lid dances.</summary>
    public class KitchenView : WorkshopView
    {
        public Transform lid, fire;
        public ParticleSystem steam;
        public Villager cook;

        protected override void Animate(bool working, float progress, float dt)
        {
            cook.called = working;
            fire.gameObject.SetActive(working);
            fire.localScale = new Vector3(1, 0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 7, 0), 1);
            float hop = working ? Mathf.Abs(Mathf.Sin(Time.time * 13)) * Mathf.PerlinNoise(Time.time * 2, 3) : 0;
            lid.localPosition = new Vector3(0, 0.3f + hop * 0.05f, 0);
            lid.localRotation = Quaternion.Euler(hop * 9, 0, hop * 6);
            var emission = steam.emission;
            emission.enabled = working;
        }
    }
}
