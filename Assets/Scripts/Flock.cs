using UnityEngine;

namespace Qarya
{
    /// <summary>Birds circling the village in a loose V. Children are birds, each with two wings.</summary>
    public class Flock : MonoBehaviour
    {
        public float radius = 17, height = 9, speed = 0.16f;

        void Update()
        {
            float a = Time.time * speed;
            transform.position = new Vector3(Mathf.Cos(a) * radius + 5, height + Mathf.Sin(a * 2.3f), Mathf.Sin(a) * radius + 7);
            transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            for (int i = 0; i < transform.childCount; i++)
            {
                float flap = Mathf.Sin(Time.time * 9 + i * 1.3f) * 38 * Mathf.Clamp01(0.4f + Mathf.Sin(Time.time * 0.8f + i));
                transform.GetChild(i).GetChild(1).localRotation = Quaternion.Euler(0, 0, flap);
                transform.GetChild(i).GetChild(2).localRotation = Quaternion.Euler(0, 180, flap);
            }
        }
    }
}
