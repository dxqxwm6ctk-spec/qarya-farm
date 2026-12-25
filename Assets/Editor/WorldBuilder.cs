using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Qarya.EditorTools
{
    /// <summary>Terraced hills, paths, groves and village around the farm. The play area stays flat at height 0.</summary>
    static class WorldBuilder
    {
        static readonly Vector2 Centre = new Vector2(1.2f, 1.6f);
        const float Step = 1.15f;
        /// <summary>The flat ground is these circles together: xy centre, z radius.</summary>
        static readonly Vector3[] Flat = { new Vector3(1.2f, 1.6f, 12.5f), new Vector3(-10.5f, 1.5f, 9.5f), new Vector3(14, -3, 8.5f), new Vector3(13.2f, 13.4f, 7.7f), new Vector3(14.3f, 6.9f, 4), new Vector3(19.5f, -8.6f, 4.9f), new Vector3(-10.4f, -7, 6), new Vector3(-15, -2, 6), new Vector3(1.5f, -8, 6.2f), new Vector3(-6.5f, 9, 4.8f), new Vector3(13, -9, 6.5f) };
        /// <summary>The hill and the valley: xy centre, z radius, w height. They are flat inside.</summary>
        static readonly Vector4[] Raised = { new Vector4(-19.5f, 13.5f, 5.2f, 2.3f), new Vector4(29.5f, -8.6f, 5.5f, -1.3f) };
        /// <summary>No trees here, so nothing hides behind them.</summary>
        static readonly Vector3[] Clear = { new Vector3(-19.5f, 13.5f, 6.5f), new Vector3(-22.5f, 10, 5), new Vector3(29.5f, -8.6f, 7.5f), new Vector3(25.5f, -12.5f, 5), new Vector3(21, -12, 4), new Vector3(16, 5, 4) };
        /// <summary>Metres beyond the flat ground.</summary>
        static float Outside(float x, float z) => Flat.Min(f => Vector2.Distance(V(x, z), V(f.x, f.y)) - f.z);

        static readonly Vector2[][] Paths =
        {
            new[] { V(0.5f, 3.0f), V(0.7f, 2.0f), V(3.6f, 1.7f), V(4.3f, 0.6f), V(4.4f, -2.6f), V(6.6f, -3.6f), V(9f, -7.5f), V(16, -12), V(34, -18), V(62, -27) },
            new[] { V(24.5f, -14.8f), V(26.2f, -12.6f), V(27.8f, -11.4f) },
            new[] { V(-18.6f, 5.6f), V(-18.2f, 8.4f), V(-18.9f, 11.4f) },
            new[] { V(10, 8), V(12.6f, 7.2f), V(13.4f, 6.2f) },
            new[] { V(6.6f, -3.6f), V(8.2f, -3.4f) },
            new[] { V(3.6f, 1.7f), V(3.7f, 3.0f), V(3.6f, 3.6f) },
            new[] { V(3.6f, 1.7f), V(7.2f, 3.2f), V(10, 8), V(12.4f, 12.4f), V(14, 17), V(14.6f, 21), V(15.2f, 24), V(16, 36) },
            new[] { V(12.4f, 12.4f), V(15.6f, 13.4f), V(19.5f, 14.8f), V(24, 15.6f), V(36, 20) },
            new[] { V(10, 8), V(9.6f, 12.2f) },
            new[] { V(12.4f, 12.4f), V(8.2f, 18.6f), V(8.4f, 22) },
            new[] { V(0.7f, 2.0f), V(-3.6f, 2.0f), V(-5.2f, 1.2f), V(-10, 2.6f), V(-20, 6), V(-34, 9) },
            new[] { V(-5.6f, 1.3f), V(-5.9f, -0.4f) },
            new[] { V(-7.9f, 2.0f), V(-7.7f, 3.8f) },
            new[] { V(-13.8f, 3.9f), V(-13.6f, 4.9f) },
            new[] { V(7.2f, 3.2f), V(8.6f, 2.6f), V(9.8f, 2.2f) },
        };

        static Vector2 V(float x, float z) => new Vector2(x, z);

        /// <summary>The donkey's round with grandpa: from its grass by the square to the house. Then its own way home, and his way to it.</summary>
        public static readonly Vector2[] Ride = { V(12.95f, -3.3f), V(13.65f, -3.28f), V(14.1f, -2.85f), V(14.2f, -2f), V(13.95f, -0.8f), V(13.2f, 0.55f), V(11.6f, 1.65f), V(10f, 2.1f), V(9f, 2.4f), V(8.1f, 3.1f), V(7.2f, 4.1f), V(6.95f, 5.3f), V(7.05f, 6.3f), V(7.45f, 6.95f), V(8.1f, 7.4f), V(9.1f, 7.8f), V(10.2f, 8.05f), V(10.65f, 8.8f), V(10.1f, 9.5f), V(9.2f, 9.35f), V(8.68f, 8.45f), V(8.1f, 7.48f), V(7.4f, 6.9f), V(7f, 6.2f), V(6.95f, 5.3f), V(6.95f, 4.2f), V(6.8f, 3.2f), V(6.2f, 2.35f), V(5.2f, 2.15f), V(3.8f, 2.2f), V(2.4f, 2.35f) };
        public static readonly Vector2[] RideHome = { V(2.4f, 2.35f), V(3.8f, 2.2f), V(5.5f, 2.1f), V(7.2f, 1.85f), V(8.7f, 1.95f), V(10f, 2.1f), V(11.5f, 1.7f), V(13.1f, 0.6f), V(13.95f, -0.9f), V(13.9f, -2.1f), V(13f, -2.95f) };
        public static readonly Vector2[] RideWalk = { V(3.3f, 1.85f), V(5.5f, 2.1f), V(7.2f, 1.85f), V(8.7f, 1.95f), V(10f, 2.1f), V(11.5f, 1.7f), V(13.1f, 0.6f), V(13.95f, -0.9f), V(13.65f, -2.05f), V(12.95f, -2.78f) };

        /// <summary>Nothing hard may lie there.</summary>
        static bool OnRide(float x, float z, float room) => new[] { Ride, RideHome, RideWalk }.Any(way => Enumerable.Range(1, way.Length - 1).Any(i =>
        {
            Vector2 a = way[i - 1], b = way[i], p = V(x, z);
            return Vector2.Distance(p, a + (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude)) < room;
        }));

        public static readonly Vector2 Kitchen = V(5.2f, 8.5f), Pantry = V(16.4f, -4.4f);
        public static readonly Vector3 Vine = new Vector3(-5.2f, 0, 6.8f);
        /// <summary>Along the main path, from the stop to out of sight.</summary>
        public static readonly Vector2[] BusRoad = { V(11.7f, -9.2f), V(16, -12), V(34, -18), V(62, -27) };
        public static readonly Vector2 Loom = V(16.4f, 1.0f), Market = V(14.3f, 6.9f), Cannon = V(6.9f, 11.4f), Pond = V(29.5f, -8.6f), Goats = V(-20.6f, 14.8f), Dog = V(-6.75f, -2.5f);
        /// <summary>Bushes of wild thyme on the hill.</summary>
        public static readonly Vector2[] Thyme = { V(-16.9f, 12.4f), V(-19.4f, 10.9f) };

        /// <summary>From the camera into the picture.</summary>
        static readonly Vector2 Away = new Vector2(0.707f, 0.707f);
        /// <summary>Rise of one terrace on the side of the valley.</summary>
        const float Rise = 1.2f;

        public static float Height(float x, float z)
        {
            float h = Natural(x, z);
            foreach (var r in Raised)
            {
                var way = V(x - r.x, z - r.y);
                float d = way.magnitude - r.z;
                if (d <= 0) return r.w;
                if (d > 11) continue;
                float climb = Climb(r, way.normalized), path = PathAmount(x, z), wide = Mathf.Lerp(climb, Mathf.Max(climb, 4.5f), path);
                if (d >= wide) continue;
                float t = d / wide, slope = Mathf.Lerp(r.w, h, Mathf.SmoothStep(0, 1, t));
                if (r.w > 0) h = slope;
                else h = Mathf.Lerp(Mathf.Lerp(r.w + Steps(Climbed(x, z, r, t)) * Rise, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.85f, 1, t))), slope, path);
            }
            return h;
        }

        /// <summary>How far the ground climbs out of the valley: short towards the farm, long and in terraces behind it. The hill drops at once.</summary>
        static float Climb(Vector4 r, Vector2 way) => r.w > 0 ? 1 : Mathf.Lerp(1, 11, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.1f, 0.8f, Vector2.Dot(way, Away))));

        /// <summary>How many terraces above the bottom of the valley an even climb would be here.</summary>
        static float Climbed(float x, float z, Vector4 r, float t) => Mathf.Max(0, (Raw(x, z) - r.w) * t / Rise);

        /// <summary>Nearly flat ground, then a wall.</summary>
        static float Steps(float climbed)
        {
            float whole = Mathf.Floor(climbed), part = climbed - whole;
            return whole + Mathf.Lerp(0.12f * Mathf.InverseLerp(0, 0.8f, part), 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1, part)));
        }

        /// <summary>The hills before anybody cut terraces into them.</summary>
        static float Raw(float x, float z)
        {
            float away = Mathf.InverseLerp(0, 49.5f, Outside(x, z));
            float back = Mathf.Clamp01((x + z) / 50f + 0.32f);
            return away <= 0 ? 0 : away * (5f + 17f * back) * (0.55f + 0.75f * Mathf.PerlinNoise(x * 0.028f + 40, z * 0.028f + 17));
        }

        static float Natural(float x, float z)
        {
            float d = Vector2.Distance(V(x, z), Centre), raw = Raw(x, z);
            if (raw <= 0) return 0;
            float level = raw / Step, whole = Mathf.Floor(level), part = level - whole;
            // Upright walls where the camera comes close, soft banks in the distance.
            float wall = Mathf.Lerp(Mathf.Clamp(0.4f * Downhill(x, z).magnitude / Step, 0.02f, 0.2f), 0.2f, Mathf.InverseLerp(0, 6, Beyond(x, z)));
            float terraced = (whole + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - wall, 1f, part))) * Step;
            return Mathf.Lerp(terraced, raw, Mathf.Clamp01(PathAmount(x, z) + Mathf.InverseLerp(46, 60, d)));
        }

        /// <summary>How far this is outside the ground with real stone walls. The valley lies at the edge, so it reaches further there.</summary>
        static float Beyond(float x, float z) => Mathf.Min(Vector2.Distance(V(x, z), Centre) - 36, Vector2.Distance(V(x, z), V(Raised[1].x, Raised[1].y)) - 18);

        /// <summary>The way water would run, as long as the hill is steep.</summary>
        static Vector2 Downhill(float x, float z) => V(Raw(x - 0.25f, z) - Raw(x + 0.25f, z), Raw(x, z - 0.25f) - Raw(x, z + 0.25f)) * 2;

        static float PathAmount(float x, float z)
        {
            float best = 99;
            foreach (var path in Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    Vector2 a = path[i], ab = path[i + 1] - a, p = V(x, z);
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)));
                }
            best += (Mathf.PerlinNoise(x * 1.7f, z * 1.7f) - 0.5f) * 0.45f;
            return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.42f, 0.72f, best));
        }

        static bool InFarm(float x, float z, float pad) => x > -3.6f - pad && x < 3.6f + pad && z > -3.3f - pad && z < 1.6f + pad;

        public static readonly Vector2 PressYard = new Vector2(9.0f, -3.45f);
        public static readonly Vector2 CoopYard = new Vector2(-8.1f, 5.5f);
        public static readonly Vector2 Pen = new Vector2(-14.2f, 6.9f), Dairy = new Vector2(10.7f, 3.7f);
        public static readonly Vector2[] Lands = { new Vector2(-9.9f, -2.7f), new Vector2(-15.3f, -2.7f), new Vector2(-9.9f, -8.1f), new Vector2(19.3f, -8.7f) };
        /// <summary>Spring, shop, school, madafa and the square, in the order of the config.</summary>
        public static readonly Vector2[] Village = { new Vector2(8.3f, 14.6f), new Vector2(17.4f, 10.6f), new Vector2(16.6f, 16.4f), new Vector2(11.3f, 17.9f), new Vector2(12.45f, 12.45f), new Vector2(12.45f, 12.45f) };
        /// <summary>Homes of the customers: x, z and the way they face.</summary>
        public static readonly Vector3[] HomeSpots = { new Vector3(15.9f, 26, 200), new Vector3(22, 21.6f, 225), new Vector3(26, 15.8f, 240), new Vector3(23.4f, 8.6f, 245), new Vector3(8.4f, 24.2f, 185), new Vector3(3.9f, 18.6f, 195) };

        public static Vector3 HomePlace(int i)
        {
            var h = HomeSpots[i];
            return new Vector3(h.x, new[] { (-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0) }.Average(c => Height(h.x + c.Item1 * 1.5f, h.y + c.Item2 * 1.5f)), h.y);
        }

        /// <summary>Flat ground where nothing stands and nobody walks.</summary>
        public static bool OpenGround(float x, float z)
        {
            (Vector2 at, float r)[] more = { (V(-6.75f, 0), 1.1f), (V(-7.7f, 0.75f), 1.1f), (V(-8.6f, 1.5f), 1.1f), (V(-1.75f, 3.3f), 0.5f), (V(-3.9f, 1.75f), 0.5f), (V(4, -3.3f), 0.5f), (V(7.6f, 2.6f), 0.5f), (V(-2.9f, 5.3f), 1.2f), (V(0.6f, 2), 1.2f), (V(12.7f, -2.6f), 1.2f) };
            return Outside(x, z) < -0.4f && !Blocked(x, z, 0) && more.All(m => Vector2.Distance(m.at, V(x, z)) > m.r) && !(x > -4.4f && x < 4.4f && z > -4.1f && z < 1.7f);
        }

        static bool InLand(float x, float z) => Lands.Any(l => Mathf.Abs(x - l.x) < 2.55f && Mathf.Abs(z - l.y) < 2.55f);
        static bool InGrove(float x, float z) => x > -2.9f && x < 6.4f && z > -12f && z < -4.6f;

        static bool Blocked(float x, float z, float pad)
        {
            if (InFarm(x, z, 0) || InGrove(x, z) || InLand(x, z) || PathAmount(x, z) > 0.1f) return true;
            if (Stream.Any(s => Vector2.Distance(s, V(x, z)) < 0.42f)) return true;
            (Vector2 at, float r)[] solid = { (V(0.5f, 5.2f), 2.7f), (V(4.0f, 4.7f), 1.7f), (V(5.6f, -0.2f), 1.7f), (V(-4.6f, 3.6f), 1.2f), (PressYard, 2.9f), (PressYard + V(1.9f, 2.7f), 2.35f), (Dairy, 2.4f), (Pen, 2.7f), (V(7.9f, 0.2f), 1.6f), (V(-5.6f, -1.2f), 0.9f), (CoopYard, 2.3f), (Kitchen, 2.4f), (Pantry, 2.5f), (V(-7.4f, 9.6f), 2.3f), (V(Vine.x, Vine.z), 1.6f), (BusRoad[0], 2.4f), (V(9.5f, -10.9f), 1.3f), (Loom, 2.6f), (Market, 2.5f), (Cannon, 1.1f), (Pond, 2.9f), (Goats, 2.7f), (Thyme[0], 0.9f), (Thyme[1], 0.9f), (Dog, 0.9f) };
            if (Village.Any(v => Vector2.Distance(v, V(x, z)) < 2.5f + pad) || HomeSpots.Any(h => Vector2.Distance(V(h.x, h.y), V(x, z)) < 2.4f + pad)) return true;
            return solid.Any(s => Vector2.Distance(s.at, V(x, z)) < s.r + pad);
        }

        public static void Build(Material world)
        {
            var root = new GameObject("World").transform;
            Terrain(root, SceneBuilder.GroundMat());
            Terraces(root, world);
            var random = new System.Random(12);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

            // Hand-placed framing around the farm
            foreach (var (name, x, z, s) in new[]
            {
                ("olive_tree", -11.2f, 10.6f, 1.15f), ("olive_tree_b", -20.4f, 1.6f, 1.0f), ("olive_tree", -20.4f, -5.4f, 1.05f), ("olive_tree_b", 8.9f, 5.7f, 1.0f),
                ("olive_tree", 2.0f, 13.4f, 1.2f), ("olive_tree_b", 17.2f, 3.9f, 1.0f), ("olive_tree", -0.6f, 11.2f, 1.1f), ("cypress", -2.3f, 7.4f, 1.0f),
                ("cypress", 1.9f, 8.1f, 1.15f), ("cypress", -3.4f, 8.6f, 1.2f), ("olive_tree_b", -5.4f, -10.4f, 0.95f), ("olive_tree", -15.6f, -8.8f, 0.95f)
            }) SceneBuilder.Place(name, new Vector3(x, Height(x, z), z), R(0, 360), s, root);

            // Groves on the terraces
            var taken = new List<Vector2>();
            for (int tries = 0; tries < 3000 && taken.Count < 105; tries++)
            {
                float x = R(-34, 52), z = R(-34, 52);
                var p = V(x, z);
                float d = Vector2.Distance(p, Centre);
                if (Outside(x, z) < 0.5f || d > 54 || Clear.Any(c => Vector2.Distance(p, V(c.x, c.y)) < c.z) || Blocked(x, z, 1) || x + z < -16 || Slope(x, z) > 0.35f) continue;
                if (taken.Any(t => Vector2.Distance(t, p) < 3.1f)) continue;
                taken.Add(p);
                double kind = random.NextDouble();
                SceneBuilder.Place(kind < 0.84 ? (d < 19 ? "olive_tree" : "olive_far") : d < 19 ? "cypress" : "cypress_far", new Vector3(x, Height(x, z) - 0.05f, z), R(0, 360), R(0.85f, 1.3f), root);
            }

            // The village on the hill
            foreach (var (x, z, yaw) in new[] { (28.5f, 23f, 215f), (21f, 30f, 205f), (2f, 26.5f, 175f), (10.5f, 32f, 185f), (-5f, 21f, 150f) })
            {
                foreach (var t in root.Cast<Transform>().Where(t => t.name != "Terrain" && Vector2.Distance(V(t.position.x, t.position.z), V(x, z)) < 3.6f).ToArray())
                    Object.DestroyImmediate(t.gameObject);
                float low = new[] { (-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0) }.Average(c => Height(x + c.Item1 * 1.5f, z + c.Item2 * 1.5f));
                SceneBuilder.Place(x > 20 ? "house" : "house_b", new Vector3(x, low, z), yaw, 1.05f, root);
            }

            Scatter("tuft", 15000, 30, root, world, random, 0.55f, 1.25f, 0.02f);
            Scatter("poppy", 95, 24, root, world, random, 0.8f, 1.25f, 0.3f);
            Scatter("daisy", 80, 24, root, world, random, 0.8f, 1.25f, 0.3f);
            foreach (var (place, at) in new[] { ("hill", V(-19.5f, 13.5f)), ("valley", V(29.5f, -9.5f)) })
            {
                Scatter("tuft", 2600, 9, root, world, random, 0.55f, 1.25f, 0.02f, place, at);
                Scatter("poppy", 16, 8, root, world, random, 0.8f, 1.25f, 0.3f, place, at);
                Scatter("daisy", 16, 8, root, world, random, 0.8f, 1.25f, 0.3f, place, at);
            }
            Scatter("rock", 110, 34, root, world, random, 0.5f, 1.5f, 0.4f);
        }

        static float Slope(float x, float z) =>
            Mathf.Max(Mathf.Abs(Height(x + 0.4f, z) - Height(x - 0.4f, z)), Mathf.Abs(Height(x, z + 0.4f) - Height(x, z - 0.4f)));

        static void Scatter(string model, int count, float radius, Transform root, Material world, System.Random random, float min, float max, float pad, string place = "", Vector2? around = null)
        {
            var source = SceneBuilder.Model(model).GetComponentInChildren<MeshFilter>();
            var parts = new List<CombineInstance>();
            bool grass = model == "tuft";
            if (grass) world = SceneBuilder.GrassMat();
            for (int tries = 0; parts.Count < count && tries < count * 8; tries++)
            {
                double a = random.NextDouble() * Mathf.PI * 2, r = System.Math.Pow(random.NextDouble(), 0.75) * radius;
                var mid = around ?? Centre;
                float x = mid.x + (float)(System.Math.Cos(a) * r), z = mid.y + (float)(System.Math.Sin(a) * r);
                // Clumps look natural, even spacing does not.
                if (Blocked(x, z, pad) || Mathf.PerlinNoise(x * 0.35f + 9, z * 0.35f) < (grass ? 0.2f : 0.36f) || Slope(x, z) > 0.6f) continue;
                float s = Mathf.Lerp(min, max, (float)random.NextDouble()), turn = (float)random.NextDouble() * 360;
                if (model == "rock" && OnRide(x, z, 0.75f)) continue;
                parts.Add(new CombineInstance
                {
                    mesh = source.sharedMesh,
                    transform = Matrix4x4.TRS(new Vector3(x, Height(x, z) - 0.02f, z), Quaternion.Euler(0, turn, 0), Vector3.one * s) * source.transform.localToWorldMatrix
                });
            }
            var mesh = new Mesh { name = model + place, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray());
            if (grass) BlendWithGround(mesh, parts);
            var renderer = MeshObject($"{model} field{place}", mesh, root, world);
            if (model == "tuft") renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Grass takes the ground colour at its root and the ground normal, so it reads as one lush surface.</summary>
        static void BlendWithGround(Mesh mesh, List<CombineInstance> parts)
        {
            int per = parts[0].mesh.vertexCount;
            var uv = mesh.uv; // place in the picture; its height is also how far the wind moves it
            var colors = new Color[mesh.vertexCount];
            var normals = new Vector3[mesh.vertexCount];
            for (int p = 0; p < parts.Count; p++)
            {
                Vector3 at = parts[p].transform.GetColumn(3);
                var ground = GroundColor(at.x, at.z);
                var tip = Color.Lerp(ground * 1.16f, new Color(0.78f, 0.86f, 0.40f), 0.22f);
                for (int v = p * per; v < (p + 1) * per; v++)
                {
                    var c = Color.Lerp(ground * 0.90f, tip, uv[v].y);
                    c.a = 1;
                    colors[v] = c;
                    normals[v] = Vector3.up;
                }
            }
            mesh.colors = colors;
            mesh.normals = normals;
            mesh.uv2 = uv;
            mesh.uv = uv.Select(p => new Vector2(p.y * p.y * 0.8f, 0)).ToArray();
        }

        static MeshRenderer MeshObject(string name, Mesh mesh, Transform root, Material world)
        {
            Directory.CreateDirectory("Assets/Generated");
            var path = $"Assets/Generated/{mesh.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(root);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = world;
            return renderer;
        }

        static void Terrain(Transform root, Material world)
        {
            float[] xs = Lines(-27, 41), zs = Lines(-17, 25);
            var vertices = new Vector3[xs.Length * zs.Length];
            var colors = new Color[vertices.Length];
            var soil = new Vector2[vertices.Length];
            for (int j = 0, k = 0; j < zs.Length; j++)
                for (int i = 0; i < xs.Length; i++, k++)
                {
                    vertices[k] = new Vector3(xs[i], Height(xs[i], zs[j]), zs[j]);
                    colors[k] = GroundColor(xs[i], zs[j], out soil[k].x);
                }
            var triangles = new int[(xs.Length - 1) * (zs.Length - 1) * 6];
            for (int j = 0, t = 0; j < zs.Length - 1; j++)
                for (int i = 0; i < xs.Length - 1; i++)
                {
                    int a = j * xs.Length + i, b = a + 1, c = a + xs.Length, d = c + 1;
                    foreach (int v in new[] { a, c, b, b, c, d }) triangles[t++] = v;
                }
            var mesh = new Mesh { name = "Terrain", indexFormat = IndexFormat.UInt32, vertices = vertices, colors = colors, uv = new Vector2[vertices.Length], uv2 = soil, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshObject("Terrain", mesh, root, world);
        }

        /// <summary>Grid lines of the ground: close together where the player looks, wider with the distance.</summary>
        static float[] Lines(float from, float to)
        {
            const float gap = 0.32f, far = 100;
            var list = new List<float>();
            for (float v = from; v > -far; v -= gap + (from - v) * 0.036f) list.Add(v);
            list.Reverse();
            for (float v = from + gap; v < to; v += gap) list.Add(v);
            for (float v = to; v < far; v += gap + (v - to) * 0.036f) list.Add(v);
            return list.ToArray();
        }

        /// <summary>Where a wall stands on the side of the hill or the valley, in this direction. Null where there is none.</summary>
        static Vector2? WallAt(Vector4 r, int row, float angle)
        {
            var way = V(Mathf.Cos(angle), Mathf.Sin(angle));
            float climb = Climb(r, way);
            for (float d = 0.05f; d < climb * 0.88f; d += 0.04f)
            {
                var p = V(r.x, r.y) + way * (r.z + d);
                if (r.w > 0 ? Height(p.x, p.y) < r.w * (row + 0.5f) / 2 : Climbed(p.x, p.y, r, d / climb) > row + 0.9f)
                    return PathAmount(p.x, p.y) > 0.1f ? null : p;
            }
            return null;
        }

        /// <summary>Foot of a wall between two of its points, and the way its stones face.</summary>
        static (Vector3 at, Vector3 face) Foot(Vector4 r, int row, Vector2 a, Vector2 b)
        {
            var along = (b - a).normalized;
            var face = V(along.y, -along.x);
            if (Vector2.Dot(face, (a - V(r.x, r.y)) * r.w) < 0) face = -face;
            var at = (a + b) / 2 + face * 0.06f;
            return (new Vector3(at.x, r.w > 0 ? r.w * row / 2 : r.w + (row + 0.1f) * Rise, at.y), new Vector3(face.x, 0, face.y));
        }

        /// <summary>Dry-stone walls round the hill and along the terraces of the valley, wherever the camera sees their faces.</summary>
        static void Terraces(Transform root, Material world)
        {
            var random = new System.Random(5);
            var stones = new[] { "terrace_a", "terrace_b", "terrace_a", "terrace_c" }.Select(n => SceneBuilder.Model(n).GetComponentInChildren<MeshFilter>()).ToArray();
            var parts = new List<CombineInstance>();
            foreach (var r in Raised)
                for (int row = 0; row < (r.w > 0 ? 2 : 7); row++)
                {
                    Vector2? last = null;
                    for (float a = 0; a < Mathf.PI * 2; a += 0.005f)
                    {
                        bool seen = Vector2.Dot(V(Mathf.Cos(a), Mathf.Sin(a)), Away) * -r.w > -0.2f * Mathf.Abs(r.w);
                        if ((seen ? WallAt(r, row, a) : null) is not { } p) { last = null; continue; }
                        if (last is not { } from) { last = p; continue; }
                        float length = Vector2.Distance(from, p);
                        if (length < 0.94f) continue;
                        last = p;
                        if (length > 1.5f) continue;
                        var (at, face) = Foot(r, row, from, p);
                        var stone = stones[random.Next(stones.Length)];
                        parts.Add(new CombineInstance
                        {
                            mesh = stone.sharedMesh,
                            transform = Matrix4x4.TRS(at, Quaternion.LookRotation(face), new Vector3(length * 1.03f, r.w > 0 ? r.w / 2 : 0.9f * Rise, 1)) * stone.transform.localToWorldMatrix
                        });
                    }
                }
            int close = parts.Count;
            Hills(parts, random);
            Debug.Log($"QARYA walls: {close} close, {parts.Count - close} on the hills");
            var mesh = new Mesh { name = "Terraces", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray());
            MeshObject("Terraces", mesh, root, world);
        }

        /// <summary>The same walls along the terraces of all the hills around, simpler ones where nobody comes close.</summary>
        static void Hills(List<CombineInstance> parts, System.Random random)
        {
            MeshFilter Find(string n) => SceneBuilder.Model(n).GetComponentInChildren<MeshFilter>();
            var close = new[] { "terrace_a", "terrace_b", "terrace_a", "terrace_c" }.Select(Find).ToArray();
            var far = new[] { "terrace_far0", "terrace_far1", "terrace_far2" }.Select(Find).ToArray();
            var places = new[] { V(13, 14), V(1.2f, 1.6f), V(24, -8.8f), V(-18.5f, 12.5f) };
            for (int k = 0; k < 14; k++)
                foreach (var line in Contours((k + 1) * Step))
                {
                    var from = line[0];
                    foreach (var p in line)
                    {
                        float length = Vector2.Distance(from, p);
                        if (length < 0.94f) continue;
                        var mid = (from + p) / 2; var along = (p - from) / length;
                        from = p;
                        var face = V(along.y, -along.x);
                        if (Vector2.Dot(face, Downhill(mid.x, mid.y)) < 0) face = -face;
                        if (length > 1.6f || Vector2.Dot(face, Away) > 0.2f || Beyond(mid.x, mid.y) > 0 || PathAmount(mid.x, mid.y) > 0.1f || Blocked(mid.x, mid.y, 0.4f) || Shaped(mid.x, mid.y)) continue;
                        var set = places.Any(c => Vector2.Distance(c, mid) < 15) ? close : far;
                        var stone = set[random.Next(set.Length)];
                        parts.Add(new CombineInstance
                        {
                            mesh = stone.sharedMesh,
                            transform = Matrix4x4.TRS(new Vector3(mid.x + face.x * 0.24f, k * Step, mid.y + face.y * 0.24f), Quaternion.LookRotation(new Vector3(face.x, 0, face.y)), new Vector3(length * 1.03f, Step, 1)) * stone.transform.localToWorldMatrix
                        });
                    }
                }
        }

        /// <summary>Lines at which the hills reach this height, as chains of points less than a metre apart (marching squares).</summary>
        static List<List<Vector2>> Contours(float height)
        {
            const float cell = 0.5f, x0 = -36, z0 = -36;
            const int n = 172;
            var h = new float[n + 1, n + 1];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) h[i, j] = Raw(x0 + i * cell, z0 + j * cell) - height;
            var at = new Dictionary<int, Vector2>();
            var next = new Dictionary<int, List<int>>();
            // Sides of the grid: two per point, one along x and one along z.
            int Side(int i, int j, bool up)
            {
                int id = (j * (n + 1) + i) * 2 + (up ? 1 : 0);
                float a = h[i, j], b = up ? h[i, j + 1] : h[i + 1, j];
                if (a > 0 == b > 0) return -1;
                float t = a / (a - b);
                at[id] = V(x0 + (i + (up ? 0 : t)) * cell, z0 + (j + (up ? t : 0)) * cell);
                return id;
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    var cut = new[] { Side(i, j, false), Side(i + 1, j, true), Side(i, j + 1, false), Side(i, j, true) }.Where(s => s >= 0).ToArray();
                    for (int c = 0; c + 1 < cut.Length; c += 2)
                        foreach (var (a, b) in new[] { (cut[c], cut[c + 1]), (cut[c + 1], cut[c]) })
                        {
                            if (!next.TryGetValue(a, out var list)) next[a] = list = new List<int>();
                            list.Add(b);
                        }
                }
            var lines = new List<List<Vector2>>();
            var done = new HashSet<int>();
            foreach (int start in next.Keys.OrderBy(s => next[s].Count).ToArray())
            {
                if (!done.Add(start)) continue;
                var line = new List<Vector2> { at[start] };
                for (int here = start; ;)
                {
                    int to = next[here].FindIndex(s => !done.Contains(s));
                    if (to < 0) break;
                    here = next[here][to];
                    done.Add(here);
                    line.Add(at[here]);
                }
                lines.Add(line);
            }
            return lines;
        }

        /// <summary>The spring of the valley comes down here: the upper fall, then the lower one.</summary>
        public static (Vector3 at, Vector3 face)[] Falls() => new[] { 1, 0 }.Select(row =>
        {
            const float angle = 0.35f;
            return Foot(Raised[1], row, WallAt(Raised[1], row, angle - 0.04f).Value, WallAt(Raised[1], row, angle + 0.04f).Value);
        }).ToArray();

        /// <summary>Points along the water between the falls and the pond. No grass there.</summary>
        static Vector2[] Stream => stream ??= Enumerable.Range(0, 30).Select(i =>
        {
            var falls = Falls();
            Vector2 a = V(falls[0].at.x, falls[0].at.z), b = V(falls[1].at.x, falls[1].at.z);
            return i < 8 ? Vector2.Lerp(a, b, i / 8f) : Vector2.Lerp(b, Pond, (i - 8) / 21f);
        }).ToArray();
        static Vector2[] stream;

        /// <summary>On the hill or in the valley, with their sides. They have walls of their own.</summary>
        static bool Shaped(float x, float z) => Raised.Any(r =>
        {
            var way = V(x - r.x, z - r.y);
            return way.magnitude - r.z < Climb(r, way.normalized) + 0.6f;
        });

        static Color GroundColor(float x, float z) => GroundColor(x, z, out _);
        static Color GroundColor(float x, float z, out float bare)
        {
            float big = Mathf.PerlinNoise(x * 0.11f + 5, z * 0.11f), small = Mathf.PerlinNoise(x * 0.9f, z * 0.9f + 30), fine = Mathf.PerlinNoise(x * 3.7f, z * 3.7f);
            var grass = Color.Lerp(new Color(0.40f, 0.60f, 0.29f), new Color(0.60f, 0.73f, 0.38f), big * 0.75f + small * 0.35f);
            grass = Color.Lerp(grass, new Color(0.80f, 0.72f, 0.42f), Mathf.Clamp01((big - 0.52f) * 1.6f) * 0.55f);
            grass *= 0.93f + fine * 0.13f;
            var dirt = Color.Lerp(new Color(0.80f, 0.64f, 0.42f), new Color(0.69f, 0.52f, 0.33f), small) * (0.94f + fine * 0.12f);
            var stone = Color.Lerp(new Color(0.88f, 0.80f, 0.63f), new Color(0.66f, 0.57f, 0.43f), Mathf.PerlinNoise(x * 2.6f, z * 2.6f + Height(x, z) * 3));

            float yard = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.6f, 3.9f, Vector2.Distance(V(x, z), V(1.8f, 4.6f)) + (small - 0.5f)));
            // Ploughed rows between the olive trees
            float grove = Mathf.Clamp01(Mathf.Min(Mathf.Min(x + 3.1f, 6.4f - x), Mathf.Max(Mathf.Min(z + 8.1f, -4.5f - z), Mathf.Min(z + 12f, -8.6f - z))) / 0.5f);
            dirt = Color.Lerp(dirt, new Color(0.60f, 0.40f, 0.25f) * (0.90f + 0.16f * Mathf.Sin(z * 15f)), grove);
            float field = InFarm(x, z, 0) ? 1 - Mathf.Clamp01(small * 0.5f) : 0;
            bare = Mathf.Max(PathAmount(x, z), yard * 0.85f, field * 0.75f, grove * 0.92f);
            var c = Color.Lerp(grass, dirt, bare);
            float wall = Mathf.InverseLerp(0.4f, 0.7f, Slope(x, z)) * Mathf.InverseLerp(58, 46, Vector2.Distance(V(x, z), Centre)) * (1 - PathAmount(x, z));
            // Real stones stand there, or it is a bank that nobody sees from the front.
            if (wall > 0 && (Shaped(x, z) || Beyond(x, z) < 0 && Vector2.Dot(Downhill(x, z).normalized, Away) > 0.15f)) wall = 0;
            c = Color.Lerp(c, stone, wall * 0.5f);
            // Fake contact shade where buildings meet the ground.
            float house = Mathf.Max(Mathf.Abs(x - 0.5f) - 1.85f, Mathf.Abs(z - 5.3f) - 1.55f);
            c *= Mathf.Lerp(0.72f, 1, Mathf.Clamp01(house / 0.6f));
            c.a = 1 - wall; // the shader draws dry stone here
            return c;
        }
    }
}
