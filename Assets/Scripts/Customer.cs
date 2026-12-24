using UnityEngine;

namespace Qarya
{
    /// <summary>Comes along the road, waits for the order, and carries it home.</summary>
    public class Customer : Person
    {
        public GameObject parcel;
        /// <summary>The road from far away to the farm.</summary>
        [HideInInspector] public Vector3[] road;
        Vector3 place;
        int at;
        bool leaving;

        public bool Here => gameObject.activeSelf && !leaving && at > road.Length;
        public bool Gone => !gameObject.activeSelf;

        /// <summary>Walks in, or stands there at once when the game has just been opened.</summary>
        public void Come(Vector3 to, bool atOnce)
        {
            place = to;
            parcel.SetActive(false);
            current = Act.Look;
            if (Gone) { transform.position = road[0]; at = 0; }
            else if (leaving) at = Mathf.Clamp(at + 1, 0, road.Length);
            leaving = false;
            gameObject.SetActive(true);
            if (!atOnce) return;
            transform.position = place;
            transform.rotation = Quaternion.Euler(0, Facing, 0);
            at = road.Length + 1;
        }

        public void Leave(bool served)
        {
            if (Gone || leaving) return;
            leaving = true;
            at = Mathf.Min(at, road.Length) - 1;
            parcel.SetActive(served);
            if (served) Cheer();
        }

        protected override float Facing => 225;
        protected override Vector3? Destination(float dt) =>
            leaving ? road[Mathf.Max(at, 0)] : at < road.Length ? road[at] : at == road.Length ? place : null;

        protected override void Arrived()
        {
            if (!leaving) { at++; return; }
            if (--at < 0) gameObject.SetActive(false);
        }
    }
}
