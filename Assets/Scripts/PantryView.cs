using UnityEngine;

namespace Qarya
{
    /// <summary>The jar at work stands on the bench and fills up.</summary>
    public class PantryView : WorkshopView
    {
        [Tooltip("One per recipe.")] public Transform[] jars;

        protected override void Animate(bool working, float progress, float dt)
        {
            for (int i = 0; i < jars.Length; i++)
            {
                bool on = working && shop.Current.output == shop.Def.recipes[i].output;
                jars[i].gameObject.SetActive(on);
                if (on) jars[i].localScale = new Vector3(1.5f, 1.5f * Mathf.Lerp(0.25f, 1, progress), 1.5f);
            }
        }
    }
}
