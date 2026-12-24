using System.Collections.Generic;
using UnityEngine;

namespace Qarya
{
    /// <summary>The decorations on the ground, and the one in the player's hand while arranging.</summary>
    public class DecorYard : MonoBehaviour
    {
        [Tooltip("In the order of the config.")] public GameObject[] models;
        public GameObject ringOk, ringBad;
        [HideInInspector, Tooltip("1 where the ground may carry decorations.")] public byte[] free;
        public Vector2 corner;
        public int columns;
        public float cell = 0.5f;
        [Tooltip("Fields of grass, flowers and rocks, and how many vertices one of them has.")] public MeshFilter[] cover;
        public int[] coverSize;

        readonly Dictionary<DecorData, GameObject> shown = new Dictionary<DecorData, GameObject>();
        FarmLogic farm;
        GameObject ghost;
        Vector3[][] grown;
        string cleared = "";

        public bool Open { get; private set; }
        /// <summary>What is in the hand, or null.</summary>
        public DecorDef Held { get; private set; }
        /// <summary>The piece it was before it was picked up; null for a new or stored one.</summary>
        public DecorData Moved { get; private set; }
        public Vector3 At { get; private set; }
        public int Turn { get; private set; }
        public bool Fits => Held != null && Free(At.x, At.z, Held.radius) && farm.DecorFits(Held, At.x, At.z, Moved);

        public void Refresh(FarmLogic farm)
        {
            this.farm = farm;
            foreach (var d in farm.State.decor)
            {
                bool show = !d.stored && d != Moved;
                if (!shown.TryGetValue(d, out var go))
                {
                    if (!show) continue;
                    shown[d] = go = Make(d.id);
                    var ball = go.AddComponent<SphereCollider>();
                    ball.radius = Mathf.Max(0.5f, farm.Config.Decor(d.id).radius * 0.8f);
                    ball.center = Vector3.up * 0.5f;
                }
                go.SetActive(show);
                go.GetComponent<Collider>().enabled = Open;
                go.transform.SetPositionAndRotation(new Vector3(d.x, 0, d.z), Quaternion.Euler(0, d.turn * 45, 0));
            }
            ClearGround();
            bool fits = Fits;
            ringOk.SetActive(Held != null && fits);
            ringBad.SetActive(Held != null && !fits);
            if (Held == null) return;
            float lift = Options.Calm ? 0.05f : 0.09f + Mathf.Sin(Time.time * 4) * 0.04f;
            ghost.transform.SetPositionAndRotation(At + Vector3.up * lift, Quaternion.Euler(0, Turn * 45, 0));
            foreach (var ring in new[] { ringOk, ringBad })
            {
                ring.transform.position = At;
                ring.transform.localScale = new Vector3(Held.radius + 0.25f, 1, Held.radius + 0.25f);
            }
        }

        static readonly Vector2 Front = new Vector2(-0.707f, -0.707f);

        /// <summary>Nothing grows through a decoration. The ground heals when the piece is gone.</summary>
        void ClearGround()
        {
            var spots = new List<Vector3>();
            string now = "";
            foreach (var d in farm.State.decor)
                if (!d.stored && d != Moved) { spots.Add(new Vector3(d.x, farm.Config.Decor(d.id).radius, d.z)); now += $"{d.x},{d.z},{d.id};"; }
            if (now == cleared) return;
            cleared = now;
            grown ??= System.Array.ConvertAll(cover, c => c.sharedMesh.vertices);
            for (int f = 0; f < cover.Length; f++)
            {
                var at = (Vector3[])grown[f].Clone();
                for (int first = 0; first < at.Length; first += coverSize[f])
                {
                    var p = at[first];
                    foreach (var s in spots)
                    {
                        // A little more towards the camera, where tall grass would stand in front of a rug.
                        var off = new Vector2(p.x - s.x, p.z - s.z);
                        off += Front * Mathf.Clamp(-Vector2.Dot(off, Front), -0.5f, 0);
                        if (off.sqrMagnitude > (s.y + 0.15f) * (s.y + 0.15f)) continue;
                        for (int v = first; v < first + coverSize[f]; v++) at[v].y -= 60;
                        break;
                    }
                }
                cover[f].mesh.vertices = at;
            }
        }

        GameObject Make(string id) => Instantiate(models[System.Array.FindIndex(farm.Config.decor, d => d.id == id)], transform);

        public void Begin() => Open = true;
        public void End() { Drop(); Open = false; }

        /// <summary>Takes a new or stored piece and holds it over the nearest free ground the player can see.</summary>
        public void Take(DecorDef def, Vector3 near, System.Func<Vector3, bool> seen)
        {
            Drop();
            Hold(def, 4);
            for (float r = 0; r < 14; r += 0.5f)
                for (int i = 0; i < 12; i++)
                {
                    At = Snap(near + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * r);
                    if (Fits && seen(At)) return;
                }
            At = Snap(near);
        }

        public DecorData Under(Collider hit)
        {
            foreach (var (data, go) in shown) if (go == hit.gameObject) return data;
            return null;
        }

        public void PickUp(DecorData piece)
        {
            Drop();
            Moved = piece;
            At = new Vector3(piece.x, 0, piece.z);
            Hold(farm.Config.Decor(piece.id), piece.turn);
        }

        void Hold(DecorDef def, int turn)
        {
            Held = def;
            Turn = turn;
            ghost = Make(def.id);
        }

        /// <summary>Lets go without changing anything.</summary>
        public void Drop()
        {
            if (ghost) Destroy(ghost);
            Held = null;
            Moved = null;
        }

        public void Drag(Vector3 to) => At = Snap(to);
        public void Rotate() => Turn = (Turn + 1) % 8;

        static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x * 4) / 4, 0, Mathf.Round(p.z * 4) / 4);

        bool Free(float x, float z, float radius)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI / 4, r = i == 8 ? 0 : radius * 0.8f;
                int cx = Mathf.FloorToInt((x + Mathf.Cos(a) * r - corner.x) / cell), cz = Mathf.FloorToInt((z + Mathf.Sin(a) * r - corner.y) / cell);
                if (cx < 0 || cz < 0 || cx >= columns || cz * columns + cx >= free.Length || free[cz * columns + cx] == 0) return false;
            }
            return true;
        }
    }
}
