using UnityEngine;

namespace Qarya
{
    /// <summary>Shows one model at a time and pops it in when it changes.</summary>
    [System.Serializable]
    public class Swap
    {
        public GameObject before, after;
        float pop = 1;
        bool? shown;

        public void Show(bool owned, float dt)
        {
            if (shown != owned)
            {
                // No animation for the state the game starts in.
                pop = shown == null ? 1 : 0;
                shown = owned;
                before.SetActive(!owned);
                after.SetActive(owned);
            }
            if (pop >= 1) return;
            pop = Mathf.Min(1, pop + dt / 0.55f);
            after.transform.localScale = Vector3.one * Mathf.Max(0.01f, pop + Mathf.Sin(pop * Mathf.PI) * 0.22f);
        }
    }
}
