using UnityEngine;

namespace Qarya
{
    /// <summary>The donkey grinds, then the screw comes down and the oil runs.</summary>
    public class PressView : WorkshopView
    {
        [Tooltip("Mill stone, beam and donkey turn together around the post.")] public Transform wheel;
        public Transform donkey, plate, oil;
        [Tooltip("Front left, front right, back left, back right.")] public Transform[] legs;
        public GameObject olives, stream;
        public float plateUp = 1.42f, plateDown = 1.07f;

        float speed, stride, plateAt = 1, pool;

        protected override void Animate(bool working, float progress, float dt)
        {
            speed = Mathf.MoveTowards(speed, working ? 34 : 0, dt * 40);
            wheel.Rotate(0, speed * dt, 0, Space.Self);

            stride += speed * dt * 0.17f;
            float walk = speed / 34;
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(stride * 1.6f + (i is 0 or 3 ? 0 : Mathf.PI)) * 24 * walk, 0, 0);
            donkey.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(stride * 1.6f)) * 0.025f * walk);
            donkey.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 1.5f, Mathf.Sin(Time.time * 0.6f) * 2, 0);

            olives.SetActive(working && progress < 0.75f);
            float squeeze = Mathf.InverseLerp(0.4f, 0.65f, progress);
            plateAt = Mathf.MoveTowards(plateAt, 1 - squeeze, dt * 0.8f);
            var p = plate.localPosition;
            plate.localPosition = new Vector3(p.x, Mathf.Lerp(plateDown, plateUp, plateAt), p.z);
            plate.localRotation = Quaternion.Euler(0, plateAt * 900, 0);
            stream.SetActive(working && squeeze > 0.6f);
            pool = Mathf.MoveTowards(pool, Mathf.InverseLerp(0.55f, 1, progress), dt * 0.7f);
            oil.gameObject.SetActive(pool > 0.02f);
            oil.localScale = new Vector3(pool, 1, pool);
        }
    }
}
