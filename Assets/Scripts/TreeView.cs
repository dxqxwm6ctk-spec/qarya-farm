using UnityEngine;

namespace Qarya
{
    /// <summary>An olive tree through its year: leaves, blossom, green fruit, then ripe fruit over a harvest net.</summary>
    public class TreeView : MonoBehaviour
    {
        public Spot spot;
        public Swap site;
        public GameObject blossom, green, ripe, net;
        float shake;

        public void Shake() => shake = 1;

        public void Refresh(FarmLogic farm)
        {
            var status = farm.TreeStatus(spot.index);
            bool owned = status is SiteStatus.Busy or SiteStatus.Ready;
            float progress = owned ? farm.TreeProgress(spot.index) : 0;
            site.Show(owned, Time.deltaTime);
            blossom.SetActive(progress is >= 0.2f and < 0.5f);
            green.SetActive(progress is >= 0.5f and < 1);
            ripe.SetActive(status == SiteStatus.Ready);
            net.SetActive(status == SiteStatus.Ready);

            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.6f);
            site.after.transform.localRotation = Quaternion.Euler(Mathf.Sin(shake * 34) * shake * 5, 0, Mathf.Cos(shake * 29) * shake * 5);
        }
    }
}
