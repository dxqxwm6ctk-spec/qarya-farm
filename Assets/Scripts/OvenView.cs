using UnityEngine;

namespace Qarya
{
    /// <summary>Fire and smoke exist only while something bakes.</summary>
    public class OvenView : WorkshopView
    {
        public Transform fire;
        public ParticleSystem smoke;
        public DayCycle day;
        [Tooltip("The lamp of the fire in the day cycle.")] public int lamp;
        [Tooltip("Asleep on the warm roof, or waiting for it to get warm.")] public GameObject catAsleep, catAwake;
        float heat, warm;

        protected override void Animate(bool working, float progress, float dt)
        {
            heat = Mathf.MoveTowards(heat, working ? 1 : 0, dt * 1.5f);
            fire.gameObject.SetActive(heat > 0.01f);
            fire.localScale = new Vector3(1, heat * (0.85f + 0.25f * Mathf.PerlinNoise(Time.time * 6, 0)), 1);
            day.lamps[lamp].w = heat * 2.8f;
            // The stones stay warm for a while after baking.
            warm = working ? 40 : warm - dt;
            catAsleep.SetActive(warm > 0);
            catAwake.SetActive(warm <= 0);
            if (warm > 0) catAsleep.transform.localScale = new Vector3(1, 1 + Mathf.Sin(Time.time * 1.6f) * 0.03f, 1);
            var emission = smoke.emission;
            emission.enabled = working;
        }
    }
}
