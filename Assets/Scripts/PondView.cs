using UnityEngine;

namespace Qarya
{
    /// <summary>Fish jump now and then; the rod is out while there is bait in the water.</summary>
    public class PondView : WorkshopView
    {
        public Transform fish, rod, bobber;
        public ParticleSystem drops;
        public AudioClip splash;
        float next = 2, jump = 1, angle;
        float level;
        Vector3 from, way;

        void Awake() => level = bobber.position.y;

        protected override void Animate(bool working, float progress, float dt)
        {
            rod.gameObject.SetActive(working);
            bobber.gameObject.SetActive(working);
            bobber.position = new Vector3(bobber.position.x, level + Mathf.Sin(Time.time * 2.4f) * 0.02f - (progress > 0.9f ? Mathf.Abs(Mathf.Sin(Time.time * 9)) * 0.07f : 0), bobber.position.z);
            fish.gameObject.SetActive(jump < 1);
            if (jump < 1)
            {
                jump = Mathf.Min(1, jump + dt / 0.9f);
                fish.position = from + way * (jump * 1.1f) + Vector3.up * (Mathf.Sin(jump * Mathf.PI) * 0.75f - 0.1f);
                fish.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(Mathf.Lerp(-55, 55, jump), 0, 0) * Quaternion.Euler(0, 90, 0);
                if (jump >= 1) Splash(from + way * 1.1f);
                return;
            }
            if ((next -= dt) > 0) return;
            next = Random.Range(3f, 8f);
            jump = 0;
            angle = Random.Range(0f, 360f);
            way = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            from = transform.position + new Vector3(0, 0.05f, 0) - way * 0.55f + Quaternion.Euler(0, angle * 3, 0) * Vector3.forward * 0.6f;
            Splash(from);
        }

        void Splash(Vector3 at)
        {
            drops.transform.position = at;
            drops.Emit(9);
            SoundSpot.Once(splash, at, 0.2f);
        }
    }
}
