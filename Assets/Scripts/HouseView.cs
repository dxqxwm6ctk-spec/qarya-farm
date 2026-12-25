using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>
    /// The family house: grows in steps, wears the chosen door colour, has a door that opens for grandpa, and lets the eye in:
    /// roof and front sink away and the room is there.
    /// </summary>
    public class HouseView : MonoBehaviour
    {
        [Tooltip("Its hinge is its origin.")] public Transform leaf;
        public GameObject worn;
        public GameObject[] parts;
        [Tooltip("Everything that goes away when the eye wants to see the room.")] public Renderer[] hides;
        [Tooltip("Wood in the colour of the door.")] public Renderer[] painted;
        public Color[] colours;
        [Tooltip("Whoever comes near finds the door open.")] public Transform guest;
        [Tooltip("In front of the steps, over them, round the table and before the chair.")] public Vector3[] way;
        public float seatFacing = 220, seatHigh = 0.575f, seatBack = 0.40f;

        /// <summary>The eye should see the room.</summary>
        [NonSerialized] public bool inside;
        public int Door { get; private set; } = -1;
        /// <summary>0 closed, 1 wide open.</summary>
        public float Open { get; private set; }
        /// <summary>1 when the front has gone.</summary>
        public float Bare { get; private set; }

        const float Top = 5.4f, Cut = 0.62f;
        static readonly int Tint = Shader.PropertyToID("_Tint"), Slice = Shader.PropertyToID("_Slice");
        readonly Dictionary<Material, Material> own = new Dictionary<Material, Material>();
        Quaternion closed;

        void Awake()
        {
            // Its own copies, as their numbers change while the game runs.
            foreach (var r in hides.Concat(painted).Distinct())
            {
                if (!own.TryGetValue(r.sharedMaterial, out var mat)) own[r.sharedMaterial] = mat = new Material(r.sharedMaterial);
                r.sharedMaterial = mat;
            }
            closed = leaf.localRotation;
            HumanRig.floor = Floor;
            Show();
        }

        void OnDestroy()
        {
            HumanRig.floor = null;
            foreach (var m in own.Values) Destroy(m);
        }

        /// <summary>Height of steps and floor, or null away from the house.</summary>
        float? Floor(Vector3 p)
        {
            p -= transform.position;
            float x = Mathf.Abs(p.x);
            if (x > 1.9f || p.z < -2.7f || p.z > 1.7f) return null;
            if (p.z > -1.5f) return 0.16f;
            return p.z > -1.89f && x < 0.8f ? 0.13f : p.z > -2.25f && x < 1.05f ? 0.065f : 0;
        }

        public void Refresh(FarmLogic farm)
        {
            if (Door != farm.State.doors)
            {
                Door = farm.State.doors;
                foreach (var m in painted.Select(r => r.sharedMaterial).Distinct()) m.SetColor(Tint, colours[Mathf.Clamp(Door, 0, colours.Length - 1)]);
            }
            worn.SetActive(farm.State.house == 0);
            for (int i = 0; i < parts.Length; i++) parts[i].SetActive(farm.State.house > i);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var p = guest ? guest.position - transform.position : Vector3.one * 9;
            // The way in lies in the middle; whoever just goes past the house does not count.
            bool near = Mathf.Abs(p.x) < 1.1f && p.z > -2.75f && p.z < 0.05f;
            Open = Mathf.MoveTowards(Open, near ? 1 : 0, dt / 0.9f);
            leaf.localRotation = closed * Quaternion.Euler(0, -97 * Mathf.SmoothStep(0, 1, Open), 0);
            float bare = Mathf.MoveTowards(Bare, inside ? 1 : 0, dt / 1.3f);
            if (bare == Bare) return;
            Bare = bare;
            Show();
        }

        /// <summary>At once, for when nobody can see it.</summary>
        public void Jump() { Bare = inside ? 1 : 0; Show(); }

        void Show()
        {
            float high = transform.position.y + Mathf.Lerp(Top, Cut, Mathf.SmoothStep(0, 1, Bare));
            foreach (var m in own.Values) m.SetFloat(Slice, Bare > 0 ? high : 1000);
            foreach (var r in hides) r.enabled = Bare < 1;
        }
    }
}
