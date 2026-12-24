using UnityEngine;

namespace Qarya
{
    /// <summary>The goat skin hangs still and swings while there is milk to churn.</summary>
    public class DairyView : WorkshopView
    {
        public Transform skin;
        float swing;

        protected override void Animate(bool working, float progress, float dt)
        {
            swing = Mathf.MoveTowards(swing, working ? 1 : 0, dt * 0.8f);
            skin.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 4.2f) * 24 * swing);
        }
    }
}
