using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>The stand of the Friday market.</summary>
    [System.Serializable]
    public class MarketView
    {
        public Spot spot;
        public GameObject open, closed;
        public void Refresh(FarmLogic farm)
        {
            open.SetActive(farm.MarketOpen);
            closed.SetActive(!farm.MarketOpen);
        }
    }

    /// <summary>What Ramadan and Eid bring to the farm and the village.</summary>
    [System.Serializable]
    public class FeastView
    {
        public GameObject[] ramadan, eid;
        public Spot cannon;
        public ParticleSystem smoke;
        public AudioClip shot;
        bool dark = true;

        /// <summary>True at the moment the cannon fires for iftar.</summary>
        public bool Refresh(FarmLogic farm, DayCycle day)
        {
            var feast = farm.Feast;
            foreach (var g in ramadan) g.SetActive(feast == Feast.Ramadan);
            foreach (var g in eid) g.SetActive(feast == Feast.Eid);
            cannon.gameObject.SetActive(feast == Feast.Ramadan);
            bool night = day.NightAmount > 0.6f, sunset = night && !dark;
            dark = night;
            return sunset && feast == Feast.Ramadan;
        }

        public void Fire()
        {
            SoundSpot.Once(shot, cannon.transform.position, 0.9f);
            smoke.Emit(40);
        }
    }
}
