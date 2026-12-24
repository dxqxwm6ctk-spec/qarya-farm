using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Qarya.EditorTools
{
    /// <summary>Rebuilds the prototype scene from the models. Rerunning replaces the scene, but keeps FarmConfig numbers.</summary>
    public static class SceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Farm.unity";
        const string ConfigPath = "Assets/Resources/FarmConfig.asset";

        [MenuItem("Qarya/Rebuild Scene")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Settings");
            AssetDatabase.DeleteAsset("Assets/Prefabs");
            Directory.CreateDirectory("Assets/Prefabs");
            AssetDatabase.Refresh();
            SetupProject();
            AssetDatabase.ImportAsset("Assets/Models", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = LoadConfig();

            var world = Mat("World", "Qarya/World");
            WorldBuilder.Build(world);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = Mat("Sky", "Qarya/Sky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45;
            RenderSettings.fogEndDistance = 150;

            var plots = new PlotView[config.plotCount];
            for (int i = 0; i < plots.Length; i++)
            {
                var go = Place("plot", new Vector3((i % 3 - 1) * 2.35f, 0, (i / 3 - 0.5f) * 2.35f - 0.8f), 0);
                go.name = $"Plot {i}";
                AddBox(go, new Vector3(0, 0.3f, 0), new Vector3(2.3f, 0.6f, 2.3f));
                plots[i] = go.AddComponent<PlotView>();
                plots[i].index = i;
            }

            Place("house", new Vector3(0.5f, 0, 5.2f), 180);
            Place("tabun", new Vector3(4.1f, 0, 4.7f), 200);
            Place("well", new Vector3(-4.6f, 0, 3.6f), 35);
            foreach (var p in new[] { new Vector3(-1.75f, 0, 3.3f), new Vector3(-3.9f, 0, 1.75f), new Vector3(4.0f, 0, -3.3f), new Vector3(7.6f, 0, 2.6f) }) Place("lantern", p, p.x * 40);
            var stallGo = Place("stall", new Vector3(5.7f, 0, -0.2f), 270);
            AddBox(stallGo, new Vector3(0, 1.1f, 0), new Vector3(2.6f, 2.4f, 2.2f));
            var stall = MakeSpot(stallGo, Spot.Kind.Stall, 0, 2.6f);
            var board = Place("order_board", new Vector3(-5.6f, 0, -1.2f), 215, 1.15f);
            AddBox(board, new Vector3(0, 1.1f, 0), new Vector3(2f, 2.2f, 1f));
            MakeSpot(board, Spot.Kind.OrderBoard, 0, 2.5f);

            var groveSpots = new[] { new Vector3(-1.3f, 0, -6.35f), new Vector3(1.5f, 0, -6.35f), new Vector3(4.3f, 0, -6.35f) };
            var trees = new TreeView[Mathf.Min(config.grove.trees, groveSpots.Length)];
            for (int i = 0; i < trees.Length; i++) trees[i] = OliveTree(i, groveSpots[i]);
            config.grove.trees = trees.Length;
            for (int i = 0; i < 5; i++) Place("low_wall", new Vector3(-1.95f + i * 1.98f, 0, -8.05f), i % 2 * 180);
            for (int i = 0; i < 2; i++) Place("low_wall", new Vector3(-3.0f, 0, -7.05f + i * 1.75f), 90);
            Place("ladder", new Vector3(0.1f, 0, -7.0f), 60);
            Place("olive_basket", new Vector3(5.75f, 0, -5.4f), 0);
            var press = PressYard(new Vector3(WorldBuilder.PressYard.x, 0, WorldBuilder.PressYard.y), config.press.slots);
            for (int i = 0; i < 4; i++) Place("fence", new Vector3(-3 + i * 2, 0, -3.75f), 0);
            for (int i = 0; i < 3; i++) Place("fence", new Vector3(-4.05f, 0, -2.75f + i * 2), 90);

            foreach (var p in new[] { new Vector3(2.4f, 0, 3.0f), new Vector3(-2.2f, 0, 3.0f), new Vector3(5.6f, 0, 3.2f), new Vector3(-2.6f, 0, 4.6f) })
            {
                var hen = Place("hen", p, p.x * 77);
                hen.AddComponent<Hen>().radius = 0.75f;
            }
            
            Place("jars", new Vector3(2.75f, 0, 5.6f), 150);
            Place("laundry", new Vector3(-2.9f, 0, 5.3f), 160);
            Villager.Stop Stop(float x, float z, Villager.Act act = Villager.Act.Pass, float facing = 225) => new Villager.Stop { position = new Vector3(x, 0, z), act = act, facing = facing };
            var villagers = new[]
            {
                Person("jiddo", 1.12f, true, Stop(4.15f, 1.15f, Villager.Act.Wave), Stop(3.3f, 1.85f), Stop(0.6f, 1.83f, Villager.Act.Look, 200), Stop(-3.1f, 1.83f), Stop(-3.75f, 2.75f, Villager.Act.Look, 300)),
                Person("teta", 1.06f, false, Stop(3.45f, 3.45f, Villager.Act.Work, 25), Stop(2.5f, 2.55f, Villager.Act.Wave), Stop(-2.5f, 2.55f), Stop(-2.75f, 4.55f, Villager.Act.Work, 340)),
            };
            var flock = new GameObject("Flock").AddComponent<Flock>();
            for (int i = 0; i < 7; i++)
            {
                int side = i % 2 == 0 ? 1 : -1, row = (i + 1) / 2;
                var bird = Place("bird_body", new Vector3(side * row * 0.9f, i * 0.07f, -row * 0.8f), 0, 1, flock.transform);
                for (int w = 0; w < 2; w++) Place("bird_wing", bird.transform.position, w * 180, 1, bird.transform);
            }

            var glow = Mat("Glow", "Qarya/Glow", ("_Additive", 1), ("_Boost", 3));
            var soft = Mat("Soft", "Qarya/Glow", ("_Additive", 0), ("_Boost", 1));
            Smoke("Tabun smoke", new Vector3(4.1f, 1.2f, 4.7f), soft);
            Smoke("Chimney smoke", new Vector3(15.5f, WorldBuilder.Height(15.5f, 17) + 3.2f, 17), soft);
            var pollen = Particles("Pollen", new Vector3(1, 2, 1), glow, new Color(1, 0.86f, 0.5f, 0.5f), 0.03f, 0.08f, 7, 14, new Vector3(18, 4, 18));
            var fireflies = Particles("Fireflies", new Vector3(0, 1.1f, 1), glow, new Color(0.85f, 1, 0.35f, 1), 0.06f, 0.14f, 5, 11, new Vector3(16, 1.6f, 14));

            var day = new GameObject("Day").AddComponent<DayCycle>();
            day.sun = sun; day.pollen = pollen; day.fireflies = fireflies;
            day.lamps = new[]
            {
                new Vector4(-1.75f, 1.9f, 3.3f, 3.6f), new Vector4(-3.9f, 1.9f, 1.75f, 3.6f), new Vector4(4.0f, 1.9f, -3.3f, 3.6f), new Vector4(7.6f, 1.9f, 2.6f, 3.6f),
                new Vector4(-0.1f, 1.6f, 3.1f, 3.2f), new Vector4(4.4f, 1.5f, -1.2f, 2.8f), new Vector4(3.7f, 0.5f, 3.5f, 2.4f), new Vector4(-1.9f, 1.3f, 5.2f, 2.4f)
            };
            day.keys = DayKeys();
            day.time = 0.06f;
            day.Apply();

            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 260;
            cam.gameObject.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            var rig = cam.gameObject.AddComponent<CameraRig>();
            rig.focus = new Vector3(1.1f, 0.4f, 1.3f);
            rig.intro = new[]
            {
                new CameraRig.Shot { position = new Vector3(-9, 1.7f, -7.5f), lookAt = new Vector3(3, 3.6f, 7), fov = 42 },
                new CameraRig.Shot { position = new Vector3(-4.6f, 1.5f, -6.4f), lookAt = new Vector3(3, 2.6f, 7), fov = 44 },
                new CameraRig.Shot { position = new Vector3(3.2f, 3.4f, -9.5f), lookAt = new Vector3(2.2f, 2.0f, 5), fov = 40 },
            };
            cam.transform.position = rig.intro[0].position;
            cam.transform.LookAt(rig.intro[0].lookAt);
            PostProcessing();

            var juice = new GameObject("Juice").AddComponent<Juice>();
            juice.effects = Audio(juice, null);
            juice.villagers = villagers;
            juice.music = Audio(juice, "music");
            juice.ambience = Audio(juice, "ambience");
            juice.plant = Clip("plant"); juice.harvest = Clip("harvest"); juice.coins = Clip("coins"); juice.deny = Clip("deny"); juice.levelUp = Clip("levelup");
            juice.dirt = Burst("Dirt", soft, new Color(0.42f, 0.26f, 0.15f, 1), 0.09f, 0.24f, 3);
            juice.grain = Burst("Grain", soft, new Color(1, 0.76f, 0.22f, 1), 0.06f, 0.17f, 4.5f);
            juice.olives = Burst("Olives", soft, new Color(0.27f, 0.12f, 0.30f, 1), 0.10f, 0.17f, 2.2f);
            juice.sparkle = Burst("Sparkle", glow, new Color(1, 0.75f, 0.25f, 1), 0.08f, 0.22f, 5);

            var hudGo = new GameObject("HUD");
            hudGo.SetActive(false);
            hudGo.AddComponent<UIDocument>().panelSettings = Panel();
            var hud = hudGo.AddComponent<Hud>();
            hud.style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hud.uss");
            hud.coinIcon = Picture("icon_coin"); hud.starIcon = Picture("icon_star"); hud.ordersIcon = Picture("icon_orders"); hud.storageIcon = Picture("icon_storage");
            hud.paperPanel = Picture("panel_paper");
            hud.woodPanel = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/panel_wood.png");
            hud.goldPanel = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/panel_gold.png");
            hud.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/logo.png");
            hudGo.SetActive(true);

            var game = new GameObject("Game").AddComponent<FarmGame>();
            game.config = config; game.plots = plots; game.stall = stall; game.trees = trees; game.press = press; game.hud = hud; game.cam = cam; game.rig = rig; game.juice = juice;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("QARYA scene built");
        }

        /// <summary>The model as a prefab that uses the shared World material.</summary>
        public static GameObject Model(string name)
        {
            var path = $"Assets/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab) return prefab;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.fbx");
            if (!model) throw new FileNotFoundException($"Model {name} is missing. Run Art/build_models.py.");
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(model);
            foreach (var r in temp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat("World", "Qarya/World");
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        public static GameObject Place(string name, Vector3 position, float yaw, float scale = 1, Transform parent = null)
        {
            var root = new GameObject(name);
            PrefabUtility.InstantiatePrefab(Model(name), root.transform);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            root.transform.localScale = Vector3.one * scale;
            root.transform.SetParent(parent, true);
            return root;
        }

        static TreeView OliveTree(int index, Vector3 at)
        {
            var go = new GameObject($"Olive {index}");
            go.transform.position = at;
            AddBox(go, new Vector3(0, 1.1f, 0), new Vector3(1.9f, 2.2f, 1.9f));
            var tree = go.AddComponent<TreeView>();
            tree.spot = MakeSpot(go, Spot.Kind.Tree, index, 2.1f);
            var grown = Place("olive_tree_b", at, 0, 1, go.transform);
            GameObject On(string model) => Place(model, at, 0, 1, grown.transform);
            tree.blossom = On("olive_blossom"); tree.green = On("olive_green"); tree.ripe = On("olive_fruit");
            tree.net = Place("olive_net", at, index * 40, 1, go.transform);
            tree.site = new Swap { before = Place("tree_site", at, 200, 1, go.transform), after = grown };
            return tree;
        }

        static PressView PressYard(Vector3 at, int slots)
        {
            var go = new GameObject("Press");
            go.transform.position = at;
            AddBox(go, new Vector3(0, 0.9f, 0), new Vector3(3.6f, 1.8f, 3.6f));
            var press = go.AddComponent<PressView>();
            press.spot = MakeSpot(go, Spot.Kind.Press, 0, 2.3f);
            const float yaw = 215;
            var mill = Place("press_base", at, yaw, 1, go.transform);
            // Coordinates as in Art/build_models.py: front is -y, z is up.
            GameObject Part(string model, float x, float y, float z) =>
                Place(model, mill.transform.TransformPoint(new Vector3(-x, z, -y)), yaw, 1, mill.transform);

            press.olives = Part("press_olives", 0, 0, 0);
            press.plate = Part("press_plate", 0, 3.5f, press.plateUp).transform;
            press.stream = Part("press_stream", 0, 2.64f, 0.5f);
            press.oil = Part("press_oil", 0, 2.52f, 0.51f).transform;
            press.baskets = Enumerable.Range(0, slots - 1).Select(i => Part("olive_basket", -0.5f - i * 0.65f, -2.7f + i * 0.28f, 0)).ToArray();
            press.jars = Enumerable.Range(0, slots).Select(i => Part("oil_jar", 0.45f + i * 0.55f, -2.72f + i * 0.25f, 0)).ToArray();

            var pivot = new GameObject("Turning").transform;
            pivot.SetPositionAndRotation(at, Quaternion.identity);
            Place("press_stone", at, 0, 1, pivot);
            Place("press_beam", at, 0, 1, pivot);
            var place = at + new Vector3(-1.85f, 0.1f, 0);
            var animal = new GameObject("Donkey").transform;
            animal.position = place;
            animal.SetParent(pivot, true);
            press.donkey = Place("donkey_body", place, 0, 1, animal).transform;
            press.legs = new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }
                .Select(l => Place("donkey_leg", place + new Vector3(l.Item1 * 0.13f, 0.6f, l.Item2 * 0.3f), 0, 1, animal).transform).ToArray();
            pivot.rotation = Quaternion.Euler(0, 330, 0);
            pivot.SetParent(mill.transform, true);
            press.wheel = pivot;
            press.site = new Swap { before = Place("press_site", at, yaw, 1, go.transform), after = mill };
            return press;
        }

        static Spot MakeSpot(GameObject go, Spot.Kind kind, int index, float badgeHeight)
        {
            var spot = go.AddComponent<Spot>();
            spot.kind = kind; spot.index = index; spot.badgeHeight = badgeHeight;
            return spot;
        }

        static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/UI/{name}.png");

        static Villager Person(string name, float scale, bool cane, params Villager.Stop[] route)
        {
            var root = new GameObject(name);
            Transform Part(string model, float x, float y, float z = 0)
            {
                var part = Place(model, new Vector3(x, y, z), 0, 1, root.transform);
                part.name = model;
                return part.transform;
            }
            var v = root.AddComponent<Villager>();
            v.body = Part($"{name}_body", 0, 0.03f);
            v.head = Part($"{name}_head", 0, 1.13f);
            v.armLeft = Part($"{name}_arm", -0.215f, 1.0f);
            v.armRight = Part($"{name}_arm", 0.215f, 1.0f);
            v.footLeft = Part("foot", -0.11f, 0.1f);
            v.footRight = Part("foot", 0.11f, 0.1f);
            if (cane) Place("cane", v.armRight.position + new Vector3(0, -0.46f, 0.03f), 0, 1, v.armRight);
            v.holdsCane = cane;
            v.route = route;
            root.transform.localScale = Vector3.one * scale;
            root.transform.SetPositionAndRotation(route[0].position, Quaternion.Euler(0, route[0].facing, 0));
            return v;
        }

        static Material Mat(string name, string shaderName, params (string, float)[] values)
        {
            var path = $"Assets/Settings/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new System.InvalidOperationException($"Shader {shaderName} is missing or has errors");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) AssetDatabase.CreateAsset(mat = new Material(shader), path);
            foreach (var (key, value) in values) mat.SetFloat(key, value);
            return mat;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{name}.wav");

        static AudioSource Audio(Component on, string loop)
        {
            var source = on.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = loop != null;
            if (loop == null) return source;
            source.clip = Clip(loop);
            source.loop = true;
            source.volume = 0;
            return source;
        }

        static ParticleSystem Particles(string name, Vector3 at, Material mat, Color color, float minSize, float maxSize, float life, float rate, Vector3 box)
        {
            var p = new GameObject(name).AddComponent<ParticleSystem>();
            p.transform.position = at;
            var main = p.main;
            main.startLifetime = life; main.startSpeed = 0; main.startColor = color; main.maxParticles = 300;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = p.emission; emission.rateOverTime = rate;
            var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var noise = p.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.35f;
            Fade(p, 0.25f);
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return p;
        }

        static void Fade(ParticleSystem p, float fadeIn)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, fadeIn), new GradientAlphaKey(0, 1) });
            var over = p.colorOverLifetime; over.enabled = true; over.color = gradient;
        }

        static void Smoke(string name, Vector3 at, Material mat)
        {
            var p = Particles(name, at, mat, new Color(0.93f, 0.9f, 0.86f, 0.3f), 0.35f, 0.6f, 5, 5, Vector3.one * 0.12f);
            var main = p.main; main.gravityModifier = -0.035f; main.prewarm = true;
            var velocity = p.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0.28f; velocity.y = 0.35f; velocity.z = 0.18f;
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 3.2f));
        }

        static ParticleSystem Burst(string name, Material mat, Color color, float minSize, float maxSize, float speed)
        {
            var p = Particles(name, Vector3.zero, mat, color, minSize, maxSize, 0.8f, 0, Vector3.one);
            var emission = p.emission; emission.enabled = false;
            var main = p.main; main.gravityModifier = 1.1f; main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); main.playOnAwake = true;
            var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 38; shape.radius = 0.6f; shape.scale = Vector3.one; shape.rotation = new Vector3(-90, 0, 0);
            var noise = p.noise; noise.enabled = false;
            Fade(p, 0.02f);
            return p;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : throw new System.FormatException(hex);

        static DayCycle.Key[] DayKeys()
        {
            DayCycle.Key K(float time, float elevation, float yaw, float intensity, float night, string sun, string top, string horizon, string ambientSky, string ambientGround) => new DayCycle.Key
            {
                time = time, elevation = elevation, yaw = yaw, intensity = intensity, night = night, sun = Hex(sun), skyTop = Hex(top), horizon = Hex(horizon),
                ambientSky = Hex(ambientSky), ambientGround = Hex(ambientGround)
            };
            // Light always comes from the left or behind the houses, so faces towards the camera keep shape.
            return new[]
            {
                K(0.00f, 20, 118, 1.7f, 0.25f, "FFB072", "5E8FC4", "FFD3A1", "8C9CC0", "6B5748"),
                K(0.12f, 32, 108, 2.0f, 0.00f, "FFDCA8", "4B94D8", "F6E3C0", "93A9C8", "6F604C"),
                K(0.30f, 50, 92, 1.75f, 0.00f, "FFF0D2", "3F8FDE", "DCEBF0", "9DB4D0", "746A54"),
                K(0.48f, 38, 74, 2.0f, 0.00f, "FFE0A8", "4A8FD2", "F5DEB4", "98A9C6", "73614C"),
                K(0.60f, 17, 100, 1.9f, 0.35f, "FF9450", "56609E", "FFB27A", "8A80A8", "6E4C40"),
                K(0.70f, 24, 110, 0.65f, 0.90f, "8FA6E8", "1B2757", "4C4F86", "4A5890", "2E2C48"),
                K(0.80f, 42, 104, 0.75f, 1.00f, "8FB0FF", "0D1740", "2C3A70", "42528C", "28284A"),
                K(0.93f, 24, 112, 0.65f, 0.85f, "A5A8E8", "2C3870", "8C7898", "5C6498", "3A3450"),
            };
        }

        static void PostProcessing()
        {
            const string path = "Assets/Settings/Look.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            Add<Tonemapping>().mode.value = TonemappingMode.Neutral;
            var bloom = Add<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.68f; bloom.tint.value = Hex("FFE9C8");
            var grade = Add<ColorAdjustments>(); grade.postExposure.value = 0.12f; grade.contrast.value = 14; grade.saturation.value = 8;
            var balance = Add<WhiteBalance>(); balance.temperature.value = 7;
            var focus = Add<DepthOfField>(); focus.mode.value = DepthOfFieldMode.Gaussian; focus.gaussianStart.value = 42; focus.gaussianEnd.value = 75; focus.gaussianMaxRadius.value = 1.1f; focus.highQualitySampling.value = true;
            var vignette = Add<Vignette>(); vignette.intensity.value = 0.24f; vignette.smoothness.value = 0.55f; vignette.color.value = Hex("2A1408");
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.sharedProfile = profile;
        }

        static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) AssetDatabase.CreateAsset(asset = ScriptableObject.CreateInstance<T>(), path);
            return asset;
        }

        static FarmConfig LoadConfig()
        {
            var config = LoadOrCreate<FarmConfig>(ConfigPath);
            if (config.crops == null || config.crops.Length == 0)
                config.crops = new[] { new CropDef { id = "wheat", displayName = "قمح", seedCost = 2, growSeconds = 20 } };
            if (config.items == null || config.items.Length == 0)
                config.items = new[]
                {
                    new ItemDef { id = "wheat", displayName = "قمح", sellPrice = 5, level = 1, maxPerOrder = 5 },
                    new ItemDef { id = "olive", displayName = "زيتون", sellPrice = 8, level = 2, maxPerOrder = 5 },
                    new ItemDef { id = "oil", displayName = "زيت", sellPrice = 45, level = 3, maxPerOrder = 2 },
                };
            foreach (var item in config.items) item.icon = Picture($"icon_{item.id}");
            config.crops[0].stages = Enumerable.Range(0, 4).Select(i => Model($"wheat_{i}")).ToArray();
            EditorUtility.SetDirty(config);
            return config;
        }

        static PanelSettings Panel()
        {
            var panel = LoadOrCreate<PanelSettings>("Assets/UI/Panel.asset");
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static void SetupProject()
        {
            const string path = "Assets/Settings/URP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!urp)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, "Assets/Settings/Renderer.asset");
                ResourceReloader.TryReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, path);
            }
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Renderer.asset");
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            EditorUtility.SetDirty(rendererData);
            var urpFields = new SerializedObject(urp);
            urpFields.FindProperty("m_SoftShadowsSupported").boolValue = true;
            urpFields.ApplyModifiedPropertiesWithoutUndo();
            urp.supportsHDR = true;
            urp.supportsCameraDepthTexture = true;
            urp.mainLightShadowmapResolution = 4096;
            urp.shadowCascadeCount = 2;
            urp.cascade2Split = 0.6f;
            urp.shadowDistance = 85;
            urp.msaaSampleCount = 4;
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;

            PlayerSettings.companyName = "Qarya";
            PlayerSettings.productName = "Qarya Farm";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;

            // 1 = new Input System only.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>One editor launch for both steps.</summary>
        public static void BuildAll() { Build(); BuildWindows(); }

        [MenuItem("Qarya/Build Windows Test")]
        public static void BuildWindows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/Windows/QaryaFarm.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            Debug.Log($"QARYA build {report.summary.result}, errors: {report.summary.totalErrors}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
