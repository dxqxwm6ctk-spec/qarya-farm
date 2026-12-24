using UnityEngine;

namespace Qarya
{
    /// <summary>Shows a workshop. What moves or lies around follows the real state of its batches.</summary>
    public class WorkshopView : MonoBehaviour
    {
        public Spot spot;
        public Swap site;
        [Tooltip("One per batch waiting for its turn.")] public GameObject[] waiting;
        [Tooltip("One per finished batch, each with one child per recipe.")] public GameObject[] finished;
        [Tooltip("What each upgrade adds to the place.")] public GameObject[] tiers;
        [Tooltip("Heard while it works.")] public SoundSpot sound;

        protected Workshop shop;

        public virtual void Refresh(FarmLogic farm)
        {
            var shop = farm.Workshops[spot.index];
            bool working = shop.Working;
            if (sound) sound.on = working;
            site.Show(shop.Data.owned, Time.deltaTime);
            if (!shop.Data.owned) return;
            for (int i = 0; i < waiting.Length; i++) waiting[i].SetActive(i < shop.Data.queue.Count - 1);
            for (int i = 0; i < finished.Length; i++)
            {
                bool there = i < shop.Data.done.Count;
                finished[i].SetActive(there);
                for (int r = 0; there && r < shop.Def.recipes.Length; r++)
                    finished[i].transform.GetChild(r).gameObject.SetActive(shop.Def.recipes[r].output == shop.Data.done[i]);
            }
            for (int i = 0; i < tiers.Length; i++) tiers[i].SetActive(i < shop.Data.tier);
            this.shop = shop;
            Animate(working, working ? shop.Progress : 0, Time.deltaTime);
        }

        protected virtual void Animate(bool working, float progress, float dt) { }
    }
}
