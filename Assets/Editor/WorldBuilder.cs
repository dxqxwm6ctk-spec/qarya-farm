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

        public static readonly Vector2 Kitchen = V(5.2f, 8.5f), Pantry = V(16.4f, -4.4f);
        public static readonly Vector3 Vine = new Vector3(-5.2f, 0, 6.8f);
        /// <summary>Along the main path, from the stop to out of sight.</summary>
        public static readonly Vector2[] BusRoad = { V(11.7f, -9.2f), V(16, -12), V(34, -18), V(62, -27) };
        public static readonly Vector2 Loom = V(18.2f, -0.8f), Market = V(14.3f, 6.9f), Cannon = V(6.9f, 11.4f), Pond = V(29.5f, -8.6f), Goats = V(-20.6f, 14.8f), Dog = V(-6.75f, -2.5f);
        /// <summary>Bushes of wild thyme on the hill.</summary>
        public static readonly Vector2[] Thyme = { V(-16.9f, 12.4f), V(-19.4f, 10.9f) };

        public static float Height(float x, float z)
        {
            float h = Natural(x, z);
            foreach (var r in Raised)
            {
                float d = Vector2.Distance(V(x, z), V(r.x, r.y)) - r.z;
                if (d <= 0) return r.w;
                if (d < 4.5f) h = Mathf.Lerp(r.w, h, Mathf.SmoothStep(0, 1, d / Mathf.Lerp(1, 4.5f, PathAmount(x, z))));
            }
            return h;
        }

        static float Natural(float x, float z)
        {
            float d = Vector2.Distance(V(x, z), Centre);
            float away = Mathf.InverseLerp(0, 49.5f, Outside(x, z));
            if (away <= 0) return 0;
            float back = Mathf.Clamp01((x + z) / 50f + 0.32f);
            float raw = away * (5f + 17f * back) * (0.55f + 0.75f * Mathf.PerlinNoise(x * 0.028f + 40, z * 0.028f + 17));
            float level = raw / Step, whole = Mathf.Floor(level), part = level - whole;
            float terraced = (whole + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1f, part))) * Step;
            return Mathf.Lerp(terraced, raw, Mathf.Clamp01(PathAmount(x, z) + Mathf.InverseLerp(46, 60, d)));
        }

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
            (Vector2 at, float r)[] solid = { (V(0.5f, 5.2f), 2.7f), (V(4.0f, 4.7f), 1.7f), (V(5.6f, -0.2f), 1.7f), (V(-4.6f, 3.6f), 1.2f), (PressYard, 2.9f), (Dairy, 2.4f), (Pen, 2.7f), (V(7.9f, 0.2f), 1.6f), (V(-5.6f, -1.2f), 0.9f), (CoopYard, 2.3f), (Kitchen, 2.4f), (Pantry, 2.5f), (V(-7.4f, 9.6f), 2.3f), (V(Vine.x, Vine.z), 1.6f), (BusRoad[0], 2.4f), (V(9.5f, -10.9f), 1.3f), (Loom, 2.6f), (Market, 2.5f), (Cannon, 1.1f), (Pond, 2.9f), (Goats, 2.7f), (Thyme[0], 0.9f), (Thyme[1], 0.9f), (Dog, 0.9f) };
            if (Village.Any(v => Vector2.Distance(v, V(x, z)) < 2.5f + pad) || HomeSpots.Any(h => Vector2.Distance(V(h.x, h.y), V(x, z)) < 2.4f + pad)) return true;
            return solid.Any(s => Vector2.Distance(s.at, V(x, z)) < s.r + pad);
        }

        public static void Build(Material world)
        {
            var root = new GameObject("World").transform;
            Terrain(root, world);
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
            for (int tries = 0; parts.Count < count && tries < count * 8; tries++)
            {
                double a = random.NextDouble() * Mathf.PI * 2, r = System.Math.Pow(random.NextDouble(), 0.75) * radius;
                var mid = around ?? Centre;
                float x = mid.x + (float)(System.Math.Cos(a) * r), z = mid.y + (float)(System.Math.Sin(a) * r);
                // Clumps look natural, even spacing does not.
                if (Blocked(x, z, pad) || Mathf.PerlinNoise(x * 0.35f + 9, z * 0.35f) < (grass ? 0.2f : 0.36f) || Slope(x, z) > 0.6f) continue;
                float s = Mathf.Lerp(min, max, (float)random.NextDouble());
                parts.Add(new CombineInstance
                {
                    mesh = source.sharedMesh,
                    transform = Matrix4x4.TRS(new Vector3(x, Height(x, z) - 0.02f, z), Quaternion.Euler(0, (float)random.NextDouble() * 360, 0), Vector3.one * s) * source.transform.localToWorldMatrix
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
            var uv = mesh.uv;
            var colors = new Color[mesh.vertexCount];
            var normals = new Vector3[mesh.vertexCount];
            for (int p = 0; p < parts.Count; p++)
            {
                Vector3 at = parts[p].transform.GetColumn(3);
                var ground = GroundColor(at.x, at.z);
                var tip = Color.Lerp(ground * 1.16f, new Color(0.78f, 0.86f, 0.40f), 0.22f);
                for (int v = p * per; v < (p + 1) * per; v++)
                {
                    var c = Color.Lerp(ground * 0.90f, tip, uv[v].x * 1.8f);
                    c.a = 1;
                    colors[v] = c;
                    normals[v] = Vector3.up;
                }
            }
            mesh.colors = colors;
            mesh.normals = normals;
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
            const int n = 260;
            // Dense near the farm, coarse in the distance.
            float Axis(int i) { float u = i / (float)n * 2 - 1; return u * 30 + u * u * u * 75; }
            var vertices = new Vector3[(n + 1) * (n + 1)];
            var colors = new Color[vertices.Length];
            for (int j = 0, k = 0; j <= n; j++)
                for (int i = 0; i <= n; i++, k++)
                {
                    float x = Axis(i) + 3, z = Axis(j) + 3;
                    vertices[k] = new Vector3(x, Height(x, z), z);
                    colors[k] = GroundColor(x, z);
                }
            var triangles = new int[n * n * 6];
            for (int j = 0, t = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    foreach (int v in new[] { a, c, b, b, c, d }) triangles[t++] = v;
                }
            var mesh = new Mesh { name = "Terrain", indexFormat = IndexFormat.UInt32, vertices = vertices, colors = colors, uv = new Vector2[vertices.Length], triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshObject("Terrain", mesh, root, world);
        }

        static Color GroundColor(float x, float z)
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
            var c = Color.Lerp(grass, dirt, Mathf.Max(PathAmount(x, z), yard * 0.85f, field * 0.75f, grove * 0.92f));
            float wall = Mathf.InverseLerp(0.4f, 0.7f, Slope(x, z)) * Mathf.InverseLerp(58, 46, Vector2.Distance(V(x, z), Centre)) * (1 - PathAmount(x, z));
            c = Color.Lerp(c, stone, wall * 0.5f);
            // Fake contact shade where buildings meet the ground.
            float house = Mathf.Max(Mathf.Abs(x - 0.5f) - 1.85f, Mathf.Abs(z - 5.2f) - 1.55f);
            c *= Mathf.Lerp(0.72f, 1, Mathf.Clamp01(house / 0.6f));
            c.a = 1 - wall; // the shader draws dry stone here
            return c;
        }
    }
}
