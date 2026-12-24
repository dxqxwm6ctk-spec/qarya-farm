using UnityEngine;

namespace Qarya
{
    /// <summary>Wild ground that becomes a field.</summary>
    public class LandView : MonoBehaviour
    {
        public Spot spot;
        public Swap site;

        public void Refresh(FarmLogic farm)
        {
            bool owned = farm.Owns(farm.Config.lands[spot.index]);
            site.Show(owned, Time.deltaTime);
            GetComponent<Collider>().enabled = !owned;
        }
    }
}
