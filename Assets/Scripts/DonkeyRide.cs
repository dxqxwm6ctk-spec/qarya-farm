using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// Grandpa takes the donkey for a ride. They meet on its grass, he gets on, they go round by the square and home to the house,
    /// he gets off and the donkey walks back to its grass alone.
    /// </summary>
    public class DonkeyRide : MonoBehaviour
    {
        public enum Part { None, Meet, Up, Ride, Down, Home }

        public PressView press;
        public Villager rider;
        [Tooltip("From the grass, where he gets on, round by the square to the house, where he gets off.")] public Vector3[] way = { };
        [Tooltip("From the house to the grass. The donkey goes back that way.")] public Vector3[] home = { };
        [Tooltip("From the house to the grass, for somebody on foot.")] public Vector3[] walk = { };
        public float pace = 1.15f;

        public Part part { get; private set; }
        /// <summary>They stay where they are until this is false again.</summary>
        [NonSerialized] public bool wait;
        /// <summary>From the moment they set out to meet until he stands on the ground again.</summary>
        public bool Together => part is Part.Meet or Part.Up or Part.Ride or Part.Down;
        public bool Possible => part == Part.None && Man && !rider.called && !rider.Asked && !rider.Cheering && !press.Busy && !press.hold && press.beast.gameObject.activeInHierarchy;
        /// <summary>How much of the round is done, 0 to 1.</summary>
        public float Done => part == Part.Ride ? Mathf.Clamp01(at / length) : part > Part.Ride ? 1 : 0;
        public HumanRig Man => rider.human;
        DonkeyRig Beast => press.rig;

        Vector3[] track = { };
        float at, length, speed, calm;
        Vector3 boxAt;

        static Quaternion Along(Vector3[] p) => Quaternion.LookRotation(p[1] - p[0]);

        /// <summary>Sets out. near: the donkey is there already and he has only a few steps to go, for when the picture was just covered.</summary>
        public void Begin(bool near)
        {
            press.Lend();
            Person.wide = press.beast;
            var stand = Along(way);
            if (near) press.beast.SetPositionAndRotation(way[0], stand);
            Follow(new[] { press.beast.position + (press.beast.position == way[0] ? stand * Vector3.back * 0.1f : Vector3.zero), way[0] });
            rider.Meet(walk, stand.eulerAngles.y + 90, near ? 1.9f : -1);
            boxAt = rider.GetComponent<BoxCollider>().center;
            part = Part.Meet;
            speed = calm = 0;
        }

        void CallOff()
        {
            rider.Part();
            End();
        }

        void End()
        {
            press.TakeBack();
            Person.wide = null;
            part = Part.None;
        }

        // ---------- the way, with its corners made round ----------

        void Follow(Vector3[] corners)
        {
            const int Fine = 10;
            int n = corners.Length;
            track = new Vector3[(n - 1) * Fine + 1];
            Vector3 P(int i) => corners[Mathf.Clamp(i, 0, n - 1)];
            for (int i = 0; i < track.Length; i++)
            {
                int k = Mathf.Min(i / Fine, n - 2);
                float t = (i - k * Fine) / (float)Fine;
                Vector3 b = P(k), c = P(k + 1), m0 = Bend(P(k - 1), b, c), m1 = Bend(b, c, P(k + 2));
                track[i] = (2 * t * t * t - 3 * t * t + 1) * b + (t * t * t - 2 * t * t + t) * m0 + (3 * t * t - 2 * t * t * t) * c + (t * t * t - t * t) * m1;
            }
            length = 0;
            for (int i = 1; i < track.Length; i++) length += (track[i] - track[i - 1]).magnitude;
            at = 0;
        }

        static Vector3 Bend(Vector3 a, Vector3 b, Vector3 c) => Vector3.Dot(b - a, c - b) <= 0 ? Vector3.zero : (c - a).normalized * Mathf.Min((b - a).magnitude, (c - b).magnitude);

        /// <summary>The place so many metres along the way.</summary>
        Vector3 On(float metres)
        {
            for (int i = 1; i < track.Length; i++)
            {
                float l = (track[i] - track[i - 1]).magnitude;
                if (metres <= l) return Vector3.Lerp(track[i - 1], track[i], l > 0 ? Mathf.Max(metres, 0) / l : 0);
                metres -= l;
            }
            return track[^1];
        }

        /// <summary>Leads the donkey along, as if it followed a carrot. True once it stands at the end, turned to last.</summary>
        bool Lead(Quaternion? last, float dt)
        {
            const float Carrot = 0.75f;
            var beast = press.beast;
            var ahead = On(at + Carrot) - beast.position;
            ahead.y = 0;
            float far = ahead.magnitude;
            bool ends = at + Carrot >= length;
            if (ends && (far < 0.05f || far < 0.3f && Vector3.Dot(ahead, track[^1] - track[^2]) < 0)) at = length + Carrot;
            if (at > length)
            {
                speed = Mathf.MoveTowards(speed, 0, dt * 1.5f);
                if (last is not { } q) return speed == 0;
                float to = Quaternion.Angle(beast.rotation, q);
                beast.rotation = Quaternion.RotateTowards(beast.rotation, q, Mathf.Min(70, to * 2.5f + 8) * dt);
                return speed == 0 && to < 1;
            }
            var dir = ahead / far;
            float off = Vector3.Angle(beast.forward, dir), facing = Mathf.Clamp01(Vector3.Dot(beast.forward, dir) * 1.7f - 0.4f);
            bool stop = wait || press.hold;
            speed = Mathf.MoveTowards(speed, stop ? 0 : Mathf.Min(pace, (ends ? far : length - at) * 1.5f + 0.15f) * Mathf.Max(facing, 0.05f), dt * (stop ? 2 : 1.1f));
            if (stop && speed == 0) return false;
            beast.rotation = Quaternion.RotateTowards(beast.rotation, Quaternion.LookRotation(dir), Mathf.Min(off * 3.2f + 6, 95) * dt * (stop ? speed / pace : 1));
            var step = Vector3.Slerp(beast.forward, dir, 0.4f) * Mathf.Min(speed * dt, far);
            var next = beast.position + new Vector3(step.x, 0, step.z);
            next.y = Mathf.MoveTowards(beast.position.y, Beast.Floor(next), dt * 0.25f);
            beast.position = next;
            at = Mathf.Min(length, at + speed * dt * Mathf.Clamp01(Vector3.Dot(step.normalized, dir)));
            return false;
        }

        void Update()
        {
            if (part == Part.None) return;
            float dt = Time.deltaTime;
            Beast.eat = 0;
            // A tap finds him up there as well.
            rider.GetComponent<BoxCollider>().center = boxAt + Vector3.up * (0.95f * Man.Riding);
            switch (part)
            {
                case Part.Meet:
                    // The mill needs its donkey.
                    if (press.Busy) { CallOff(); break; }
                    if (!Lead(Along(way), dt) || !rider.Met || (calm += dt) < 0.35f) break;
                    Man.GetOn(Beast);
                    part = Part.Up;
                    break;
                case Part.Up:
                    if (!Man.Seated) break;
                    Follow(way);
                    speed = calm = 0;
                    part = Part.Ride;
                    break;
                case Part.Ride:
                    if (wait || (calm += dt) < 0.5f || !Lead(Along(home), dt)) break;
                    Man.GetOff();
                    part = Part.Down;
                    break;
                case Part.Down:
                    if (Man.Donkey) break;
                    rider.GetComponent<BoxCollider>().center = boxAt;
                    rider.Part();
                    Follow(home);
                    speed = calm = 0;
                    part = Part.Home;
                    break;
                case Part.Home:
                    if ((calm += dt) > 1.2f && Lead(null, dt)) End();
                    break;
            }
        }
    }
}
