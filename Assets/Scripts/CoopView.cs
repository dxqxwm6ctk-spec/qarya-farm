using UnityEngine;

namespace Qarya
{
    /// <summary>Fed hens run to the trough, eat, then sit on their nests until the eggs are there.</summary>
    public class CoopView : WorkshopView
    {
        public Animal[] hens;
        [Tooltip("One place at the trough and one nest per hen.")] public Transform[] troughs, nests;
        public GameObject feed;

        protected override void Animate(bool working, float progress, float dt)
        {
            bool eating = working && progress < 0.45f;
            feed.SetActive(eating);
            feed.transform.localScale = new Vector3(1, Mathf.Lerp(1, 0.2f, progress / 0.45f), 1);
            for (int i = 0; i < hens.Length; i++)
            {
                hens[i].gameObject.SetActive(true);
                hens[i].Go(eating ? troughs[i] : working || SkyView.Raining ? nests[i] : null, sit: !eating);
            }
        }
    }
}
