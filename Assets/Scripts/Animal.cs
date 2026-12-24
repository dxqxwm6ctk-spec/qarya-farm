using UnityEngine;

namespace Qarya
{
    /// <summary>A hen or sheep that wanders and feeds around its home, or goes where it is sent. The first child is its body.</summary>
    public class Animal : MonoBehaviour
    {
        public float radius = 1.6f;
        public AudioClip voice;
        [Range(0, 1)] public float voiceVolume = 0.35f;
        [Tooltip("Lowered to eat. Without a head the whole body tips.")] public Transform head;
        public Transform[] legs = { };
        public float speed = 0.7f, fastSpeed = 1.6f;
        Vector3 home, target;
        Transform sent;
        bool sitting;
        float wait, height, nod;

        void Start() { home = target = transform.position; height = home.y; wait = Random.Range(0f, 3f); }

        /// <summary>Sends the hen to a place, facing the way the place faces. Null lets it wander again.</summary>
        public void Go(Transform place, bool sit)
        {
            sitting = sit;
            if (sent == place) return;
            sent = place;
            target = place ? place.position : home;
            wait = 1;
        }

        float hop;
        /// <summary>A little jump for joy.</summary>
        public void Hop() => hop = 1;

        void Update()
        {
            float dt = Time.deltaTime, bob = 0, pitch = 0, walk = 0;
            var to = target - transform.position;
            to.y = 0;
            if (to.magnitude > 0.05f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 400 * dt);
                transform.position += to.normalized * Mathf.Min(to.magnitude, (sent ? fastSpeed : speed) * dt);
                bob = Mathf.Abs(Mathf.Sin(Time.time * 14)) * (head ? 0.02f : 0.05f);
                walk = 1;
            }
            else if (sent)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, sent.rotation, 300 * dt);
                pitch = sitting ? 0 : Mathf.Max(0, Mathf.Sin(Time.time * 9 + home.x * 5)) * 34;
                if (sitting) bob = -0.07f + Mathf.Sin(Time.time * 2 + home.x) * 0.008f;
            }
            else if ((wait -= dt) > 0) pitch = Mathf.Max(0, Mathf.Sin(wait * 9)) * 32 * (Mathf.Sin(wait * 1.7f) > 0 ? 1 : 0);
            else
            {
                var p = Random.insideUnitCircle * radius;
                target = home + new Vector3(p.x, 0, p.y);
                wait = Random.Range(1.5f, 5f);
            }
            if (Random.value < dt * 0.05f) SoundSpot.Once(voice, transform.position, voiceVolume);
            // Nests are raised: hop up over the last stretch.
            float goal = sent ? Mathf.Lerp(home.y, sent.position.y, Mathf.Clamp01(1.4f - to.magnitude * 1.6f)) : home.y;
            height = Mathf.MoveTowards(height, goal, dt * 2.2f);
            transform.position = new Vector3(transform.position.x, height, transform.position.z);
            var body = transform.GetChild(0);
            hop = Mathf.MoveTowards(hop, 0, dt * 1.6f);
            body.localPosition = Vector3.up * (bob + Mathf.Abs(Mathf.Sin(hop * Mathf.PI * 2)) * 0.16f);
            if (!head) { body.localRotation = Quaternion.Euler(pitch, 0, 0); return; }
            nod = Mathf.MoveTowards(nod, pitch > 0 ? 1 : 0, dt * 2.5f);
            head.localRotation = Quaternion.Euler(nod * 48 + pitch * 0.25f, Mathf.Sin(Time.time * 0.7f + home.x) * 14 * (1 - nod), 0);
            for (int i = 0; i < legs.Length; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 9 + (i is 0 or 3 ? 0 : Mathf.PI)) * 26 * walk, 0, 0);
        }
    }
}
