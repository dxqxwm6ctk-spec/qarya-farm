using UnityEngine;

namespace Qarya
{
    /// <summary>Fed sheep eat, then graze. Their wool grows while they work on it and is gone once it is collected.</summary>
    public class SheepView : WorkshopView
    {
        public Animal[] sheep;
        public Transform[] troughs, wool;
        public GameObject feed;
        float coat = 1;
        int bales;

        protected override void Animate(bool working, float progress, float dt)
        {
            bool eating = working && progress < 0.45f;
            feed.SetActive(eating);
            feed.transform.localScale = new Vector3(1, Mathf.Lerp(1, 0.2f, progress / 0.45f), 1);

            int ready = shop.Data.done.FindAll(o => o == "wool").Count;
            if (ready < bales) coat = 0;
            bales = ready;
            float grown = ready > 0 ? 1 : working && shop.Current.output == "wool" ? progress : 1;
            coat = Mathf.MoveTowards(coat, grown, dt * (grown < 1 ? 0.6f : 0.05f));
            for (int i = 0; i < sheep.Length; i++)
            {
                sheep[i].gameObject.SetActive(true);
                sheep[i].Go(eating ? troughs[i] : null, false);
                if (i >= wool.Length) continue; // goats
                wool[i].gameObject.SetActive(coat > 0.05f);
                wool[i].localScale = Vector3.one * Mathf.Lerp(0.72f, 1.06f, coat);
            }
        }
    }
}
