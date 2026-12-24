using UnityEngine;

namespace Qarya
{
    /// <summary>A hen that wanders, stops and pecks around its starting point.</summary>
    public class Hen : MonoBehaviour
    {
        public float radius = 1.6f;
        Vector3 home, target;
        float wait;

        void Start() { home = target = transform.position; wait = Random.Range(0f, 3f); }

        void Update()
        {
            var to = target - transform.position;
            to.y = 0;
            float bob = 0, pitch = 0;
            if (to.magnitude > 0.05f)
            {
                // The model faces +Z, so looking along the path points the beak forward.
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360 * Time.deltaTime);
                transform.position += to.normalized * (0.7f * Time.deltaTime);
                bob = Mathf.Abs(Mathf.Sin(Time.time * 14)) * 0.05f;
            }
            else if ((wait -= Time.deltaTime) > 0)
            {
                pitch = Mathf.Max(0, Mathf.Sin(wait * 9)) * 32 * (Mathf.Sin(wait * 1.7f) > 0 ? 1 : 0);
            }
            else
            {
                var p = Random.insideUnitCircle * radius;
                target = home + new Vector3(p.x, 0, p.y);
                wait = Random.Range(1.5f, 5f);
            }
            transform.GetChild(0).localPosition = Vector3.up * bob;
            transform.GetChild(0).localRotation = Quaternion.Euler(pitch, 0, 0);
        }
    }
}
