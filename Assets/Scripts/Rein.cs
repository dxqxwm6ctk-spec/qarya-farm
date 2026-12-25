using UnityEngine;

namespace Qarya
{
    /// <summary>The rope from the headcollar of the donkey to the left hand of its rider. While nobody holds it, it is tied to the saddle.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer)), DefaultExecutionOrder(20)]   // after the donkey and its rider
    public class Rein : MonoBehaviour
    {
        public DonkeyRide ride;

        const int Points = 20, Loose = 5, Sides = 6;
        const float Length = 0.80f, Thick = 0.0062f, Lay = 0.05f;
        /// <summary>Seen from the bone of the head, and from the ground under the donkey.</summary>
        static readonly Vector3 Ring = new Vector3(-0.068f, -0.183f, 0.141f), Tied = new Vector3(-0.105f, 1.10f, 0.19f);

        readonly Vector3[] way = new Vector3[Points + Loose], places = new Vector3[(Points + Loose) * (Sides + 1)], normals = new Vector3[(Points + Loose) * (Sides + 1)];
        readonly Vector4[] tangents = new Vector4[(Points + Loose) * (Sides + 1)];
        readonly Vector2[] uv = new Vector2[(Points + Loose) * (Sides + 1)];
        Mesh mesh;
        MeshRenderer shown;
        float swing, swingSpeed;
        Vector3 lastHand;

        void Awake()
        {
            shown = GetComponent<MeshRenderer>();
            mesh = new Mesh { name = "Rein" };
            mesh.MarkDynamic();
            mesh.vertices = places;
            var faces = new int[(way.Length - 1) * Sides * 6];
            int n = 0;
            for (int i = 0; i < way.Length - 1; i++)
                for (int k = 0; k < Sides; k++)
                {
                    int a = i * (Sides + 1) + k, b = a + Sides + 1;
                    faces[n++] = a; faces[n++] = a + 1; faces[n++] = b;
                    faces[n++] = a + 1; faces[n++] = b + 1; faces[n++] = b;
                }
            mesh.triangles = faces;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() => Destroy(mesh);

        void LateUpdate()
        {
            shown.enabled = ride.part != DonkeyRide.Part.None;
            if (!shown.enabled) return;
            var rig = ride.press.rig;
            var body = rig.bones[0];
            var man = ride.Man;
            float dt = Time.deltaTime, held = man && man.Donkey ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.60f, 0.72f, man.Riding)) : 0;
            Vector3 a = rig.HeadBone.TransformPoint(Ring), b = body.TransformPoint(Tied - rig.BodyRest);
            if (held > 0) b = Vector3.Lerp(b, man.Fist(0), held);
            // The longer the way, the less it hangs. It lies against the left side of the neck, and swings after every pull.
            float far = Mathf.Max(0.01f, Vector3.Distance(a, b)), hangs = Mathf.Sqrt(3 * far * Mathf.Max(0.004f, Length - far) / 8), pull = dt > 0 ? Mathf.Clamp(Vector3.Dot(b - lastHand, body.forward) / dt, -1.5f, 1.5f) : 0;
            lastHand = b;
            swingSpeed += (-swing * 46 - swingSpeed * 3.2f - pull * 1.1f) * dt;
            swing = Mathf.Clamp(swing + swingSpeed * dt, -0.12f, 0.12f);
            Vector3 left = -body.right, sag = Vector3.down * hangs + left * (0.055f + 0.03f * held) + body.forward * swing;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                way[i] = Vector3.Lerp(a, b, t) + sag * (4 * t * (1 - t));
            }
            var fall = (Vector3.down + left * 0.25f + body.forward * (swing * 3 + 0.15f)).normalized;
            for (int i = 0; i < Loose; i++) way[Points + i] = b + (fall * (i + 1) + body.forward * (0.35f * Mathf.Exp(-i))) * 0.032f;
            Cover(left);
        }

        /// <summary>A skin round the way.</summary>
        void Cover(Vector3 aside)
        {
            float along = 0;
            for (int i = 0; i < way.Length; i++)
            {
                if (i > 0) along += Vector3.Distance(way[i], way[i - 1]);
                Vector3 dir = (way[Mathf.Min(i + 1, way.Length - 1)] - way[Mathf.Max(i - 1, 0)]).normalized, u = Vector3.Cross(dir, Vector3.Cross(aside, dir)).normalized, v = Vector3.Cross(dir, u);
                float r = Thick * (i == way.Length - 1 ? 0.5f : 1);
                for (int k = 0; k <= Sides; k++)
                {
                    float w = k * Mathf.PI * 2 / Sides;
                    var n = u * Mathf.Cos(w) + v * Mathf.Sin(w);
                    int at = i * (Sides + 1) + k;
                    normals[at] = n;
                    places[at] = way[i] + n * r;
                    tangents[at] = v * Mathf.Cos(w) - u * Mathf.Sin(w);
                    tangents[at].w = 1;
                    uv[at] = new Vector2(k / (float)Sides, along / Lay);
                }
            }
            mesh.vertices = places;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uv;
            mesh.RecalculateBounds();
        }
    }
}
