using UnityEngine;

namespace Qarya
{
    public class PlotView : MonoBehaviour
    {
        public int index;
        [Tooltip("Dark soil over the dry rows.")] public GameObject wet;
        [Tooltip("Lumps of manure between the rows.")] public GameObject rich;
        [Tooltip("Sparkles over a golden crop.")] public ParticleSystem shine;
        CropDef shownCrop;
        int shownStage = -1;
        GameObject visual;
        float popTime;

        public void Refresh(FarmLogic farm)
        {
            bool open = farm.PlotOpen(index);
            if (gameObject.activeSelf != open) gameObject.SetActive(open);
            if (!open) return;
            var crop = farm.CropAt(index);
            wet.SetActive(crop != null && farm.State.plots[index].watered);
            rich.SetActive(crop != null && farm.State.plots[index].rich);
            var emission = shine.emission;
            emission.enabled = farm.State.plots[index].gold && farm.Status(index) == PlotStatus.Ripe;
            float progress = farm.Progress(index);
            int stage = crop == null ? -1
                : progress >= 1f ? crop.stages.Length - 1
                : Mathf.Min((int)(progress * (crop.stages.Length - 1)), crop.stages.Length - 2);

            if (crop != shownCrop || stage != shownStage)
            {
                if (visual) Destroy(visual);
                visual = stage < 0 ? null : Instantiate(crop.stages[stage], transform);
                shownCrop = crop;
                shownStage = stage;
                popTime = 0f;
            }
            if (!visual) return;

            popTime += Time.deltaTime;
            float t = Mathf.Clamp01(popTime / 0.3f);
            float pop = t + Mathf.Sin(t * Mathf.PI) * 0.25f;
            float sway = progress >= 1f ? Mathf.Sin(Time.time * 3f + index) * 0.05f : 0f;
            visual.transform.localScale = new Vector3(1f, 1f + sway * 0.6f, 1f) * (emission.enabled ? 1.18f : 1) * Mathf.Max(pop, 0.01f);
        }
    }
}
