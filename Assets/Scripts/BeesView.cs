using UnityEngine;

namespace Qarya
{
    /// <summary>Bees circle the hives: a few always, a cloud while they make honey, none at night.</summary>
    public class BeesView : WorkshopView
    {
        public Transform[] bees;
        public DayCycle day;
        float busy;

        protected override void Animate(bool working, float progress, float dt)
        {
            busy = Mathf.MoveTowards(busy, working ? 1 : 0.3f, dt * 0.5f);
            float awake = day.NightAmount > 0.7f && !working ? 0 : busy;
            for (int i = 0; i < bees.Length; i++)
            {
                bool on = i < Mathf.CeilToInt(bees.Length * awake);
                bees[i].gameObject.SetActive(on);
                if (!on) continue;
                float t = Time.time * (0.8f + i % 5 * 0.13f) + i * 2.4f, wide = 0.7f + i % 4 * 0.35f;
                var at = new Vector3(Mathf.Sin(t) * wide * 1.4f, 1.0f + Mathf.Sin(t * 2.3f) * 0.35f + i % 3 * 0.15f, Mathf.Sin(t * 1.7f + 1) * wide * 0.8f - 0.2f);
                var to = at - bees[i].localPosition;
                if (to.sqrMagnitude > 1e-6f) bees[i].localRotation = Quaternion.Slerp(bees[i].localRotation, Quaternion.LookRotation(to), dt * 8);
                bees[i].localPosition = at;
            }
        }
    }
}
