using UnityEngine;

namespace Qarya
{
    /// <summary>A ruin of the village on its way back to life.</summary>
    public class PlaceView : MonoBehaviour
    {
        public Spot spot;
        public Swap site;
        [Tooltip("Appear one after the other while the repair goes on.")] public GameObject[] works;
        [Tooltip("People who come back when it is done.")] public GameObject[] life;
        public DayCycle day;
        [Tooltip("Its light at night, or -1.")] public int lamp = -1;
        public float reach = 4;
        /// <summary>Its people are elsewhere for a while.</summary>
        [System.NonSerialized] public bool busy;

        public void Refresh(FarmLogic farm)
        {
            var place = farm.Config.places[spot.index];
            int step = farm.PlaceStep(place);
            bool done = step >= place.steps.Length;
            site.Show(done, Time.deltaTime);
            for (int i = 0; i < works.Length; i++) works[i].SetActive(!done && step > i);
            foreach (var p in life) if (p.activeSelf != (done && !busy)) p.SetActive(done && !busy);
            if (lamp >= 0) day.lamps[lamp].w = Mathf.MoveTowards(day.lamps[lamp].w, done ? reach : 0, Time.deltaTime * 3);
        }
    }
}
