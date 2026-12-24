using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>The bus drives in from the main road, waits for its crates and leaves for Amman.</summary>
    public class BusView : MonoBehaviour
    {
        public Spot spot;
        public Transform bus;
        [Tooltip("From the stop to out of sight.")] public Vector3[] road;
        [Tooltip("On the roof, one per crate.")] public GameObject[] crates;
        public SoundSpot engine;
        public AudioClip horn;
        public float speed = 6;
        float along = -1, yaw;

        public bool Parked => along == 0;
        float Length => road.Length - 1;

        public void Refresh(FarmLogic farm)
        {
            bool here = farm.State.level >= farm.Config.bus.level && farm.Bus.phase is BusPhase.Loading or BusPhase.Back && farm.State.level >= farm.Config.bus.level;
            float goal = here ? 0 : Length;
            if (along < 0) { along = goal; yaw = Heading(-1); }
            float before = along;
            // The road has one point for every metre. The bus slows down near the stop.
            along = Mathf.MoveTowards(along, goal, Time.deltaTime * speed * Mathf.Clamp(along * 0.35f + 0.12f, 0.12f, 1));
            bool moving = along != before;
            engine.on = moving;
            if (moving && (before == 0 || along == 0)) SoundSpot.Once(horn, road[0], 0.5f);
            bus.gameObject.SetActive(along < Length);
            if (moving) yaw = Mathf.MoveTowardsAngle(yaw, Heading(goal == 0 ? -1 : 1), Time.deltaTime * 110);
            int i = Mathf.Min((int)along, road.Length - 2);
            float shake = moving ? Mathf.Sin(Time.time * 26) * 0.012f : 0;
            bus.SetPositionAndRotation(Vector3.Lerp(road[i], road[i + 1], along - i) + Vector3.up * shake, Quaternion.Euler(0, yaw, shake * 40));
            for (int c = 0; c < crates.Length; c++) crates[c].SetActive(farm.Bus.phase == BusPhase.Selling || c < farm.Bus.crates.Count(k => k.full));
        }

        float Heading(int way)
        {
            int i = Mathf.Clamp((int)along, 0, road.Length - 2);
            var d = (road[i + 1] - road[i]) * way;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
    }
}
