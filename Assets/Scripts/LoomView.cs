using UnityEngine;

namespace Qarya
{
    /// <summary>The cloth grows while the shuttle flies.</summary>
    public class LoomView : WorkshopView
    {
        public Transform cloth, shuttle;
        [Tooltip("How far the shuttle goes to each side.")] public float reach = 0.75f;

        protected override void Animate(bool working, float progress, float dt)
        {
            cloth.gameObject.SetActive(working);
            cloth.localScale = new Vector3(1, 1, Mathf.Lerp(0.12f, 1, progress));
            var at = shuttle.localPosition;
            shuttle.localPosition = new Vector3(working ? Mathf.Sin(Time.time * 3.2f) * reach : reach, at.y, at.z);
        }
    }
}
