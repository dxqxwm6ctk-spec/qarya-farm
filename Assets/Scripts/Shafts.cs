using UnityEngine;

namespace Qarya
{
    /// <summary>Beams of sun between the trees. They follow the sun, turn to the camera, and are strongest when it is low.</summary>
    public class Shafts : MonoBehaviour
    {
        public DayCycle day;
        public Transform cam;
        [Tooltip("Quads, one metre in size, standing on the ground.")] public Transform[] beams;
        [Range(0, 1)] public float strength = 0.3f;
        static readonly int Colour = Shader.PropertyToID("_QaryaShaft");

        void LateUpdate()
        {
            var sun = day.sun.transform.forward;
            float low = Mathf.InverseLerp(55, 18, day.sun.transform.eulerAngles.x);
            float now = strength * Mathf.Lerp(0.35f, 1, low) * (1 - Mathf.Clamp01(day.NightAmount * 1.6f)) * (1 - Mathf.Clamp01(day.gloom * 1.8f));
            Shader.SetGlobalColor(Colour, day.sun.color * now);
            bool on = now > 0.005f;
            foreach (var b in beams)
            {
                if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on);
                if (!on) continue;
                var side = Vector3.Cross(sun, cam.position - b.position).normalized;
                b.rotation = Quaternion.LookRotation(Vector3.Cross(side, -sun), -sun);
            }
        }
    }
}
