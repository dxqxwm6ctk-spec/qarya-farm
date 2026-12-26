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
    public static partial class SceneBuilder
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

            var glow = Mat("Glow", "Qarya/Glow", ("_Additive", 1), ("_Boost", 3));
            var soft = Mat("Soft", "Qarya/Glow", ("_Additive", 0), ("_Boost", 1));
            var plots = new PlotView[config.plotCount + config.lands.Sum(l => l.plots)];
            for (int i = 0; i < plots.Length; i++)
            {
                var go = Place("plot", PlotPlace(i), 0);
                go.name = $"Plot {i}";
                AddBox(go, new Vector3(0, 0.3f, 0), new Vector3(2.3f, 0.6f, 2.3f));
                plots[i] = go.AddComponent<PlotView>();
                plots[i].index = i;
                plots[i].wet = Place("plot_wet", go.transform.position, 0, 1, go.transform);
                plots[i].wet.SetActive(false);
                plots[i].rich = Place("plot_rich", go.transform.position, 0, 1, go.transform);
                plots[i].rich.SetActive(false);
                plots[i].shine = Particles("Shine", go.transform.position + Vector3.up * 0.7f, glow, new Color(1, 0.85f, 0.35f, 1), 0.1f, 0.26f, 1.1f, 14, new Vector3(1.9f, 0.9f, 1.9f));
                plots[i].shine.transform.SetParent(go.transform, true);
                var shine = plots[i].shine.emission;
                shine.enabled = false;
            }
            var lands = Enumerable.Range(0, config.lands.Length).Select(Land).ToArray();

            var wellGo = Place("well", new Vector3(-4.6f, 0, 3.6f), 35);
            AddBox(wellGo, new Vector3(0, 0.9f, 0), new Vector3(1.7f, 1.8f, 1.7f));
            var well = MakeSpot(wellGo, Spot.Kind.Well, 0, 2.5f);
            foreach (var p in new[] { new Vector3(-1.75f, 0, 3.3f), new Vector3(-3.9f, 0, 1.75f), new Vector3(4.0f, 0, -3.3f), new Vector3(7.6f, 0, 2.6f) }) Place("lantern", p, p.x * 40);
            var stallGo = Place("stall", new Vector3(5.7f, 0, -0.2f), 270);
            AddBox(stallGo, new Vector3(0, 1.1f, 0), new Vector3(2.6f, 2.4f, 2.2f));
            var stall = MakeSpot(stallGo, Spot.Kind.Stall, 0, 2.6f);
            var board = Place("order_board", new Vector3(-5.6f, 0, -1.2f), 215, 1.15f);
            AddBox(board, new Vector3(0, 1.1f, 0), new Vector3(2f, 2.2f, 1f));
            var boardSpot = MakeSpot(board, Spot.Kind.OrderBoard, 0, 2.5f);

            var groveSpots = new[] { new Vector3(-1.3f, 0, -6.35f), new Vector3(1.5f, 0, -6.35f), new Vector3(4.3f, 0, -6.35f), new Vector3(-1.3f, 0, -10.2f), new Vector3(1.5f, 0, -10.2f), WorldBuilder.Vine, new Vector3(4.3f, 0, -10.2f), Ground(WorldBuilder.Thyme[0]), Ground(WorldBuilder.Thyme[1]) };
            var trees = new TreeView[groveSpots.Length];
            for (int i = 0; i < trees.Length; i++) trees[i] = config.trees[i].itemId == "olive" ? OliveTree(i, groveSpots[i]) : FruitTree(config, i, groveSpots[i]);
            for (int i = 0; i < 5; i++) Place("low_wall", new Vector3(-1.95f + i * 1.98f, 0, -8.05f), i % 2 * 180);
            for (int i = 0; i < 2; i++) Place("low_wall", new Vector3(-3.0f, 0, -7.05f + i * 1.75f), 90);
            Place("ladder", new Vector3(0.1f, 0, -7.0f), 60);
            Place("olive_basket", new Vector3(5.75f, 0, -5.4f), 0);
            for (int i = 0; i < 4; i++) Place("fence", new Vector3(-3 + i * 2, 0, -3.75f), 0);
            for (int i = 0; i < 3; i++) Place("fence", new Vector3(-4.05f, 0, -2.75f + i * 2), 90);

            Place("jars", new Vector3(2.75f, 0, 5.6f), 150);
            Place("laundry", new Vector3(-2.9f, 0, 5.3f), 160);
            Villager.Stop Stop(float x, float z, Villager.Act act = Villager.Act.Pass, float facing = 225) => new Villager.Stop { position = new Vector3(x, 0, z), act = act, facing = facing };
            var villagers = new[]
            {
                Person("jiddo", 1.12f, true, Stop(4.15f, 1.15f, Villager.Act.Wave), Stop(3.3f, 1.85f), Stop(0.6f, 1.83f, Villager.Act.Look, 200), Stop(-3.1f, 1.83f), Stop(-3.75f, 2.75f, Villager.Act.Look, 300)),
                Person("teta", 1.06f, false, Stop(3.45f, 3.45f, Villager.Act.Work, 25), Stop(2.5f, 2.55f, Villager.Act.Wave), Stop(-2.5f, 2.55f), Stop(-2.75f, 4.55f, Villager.Act.Work, 340)),
            };
            // With a new player: along the house to the edge of the field, later round its corner to the board.
            villagers[0].errand = new[] { Stop(3.3f, 1.85f), Stop(0.6f, 1.83f), Stop(-1.5f, 1.83f, Villager.Act.Wave), Stop(-3.1f, 1.83f), Stop(-3.62f, 1.05f), Stop(-3.62f, -0.3f, Villager.Act.Wave) };
            var flock = new GameObject("Flock").AddComponent<Flock>();
            for (int i = 0; i < 7; i++)
            {
                int side = i % 2 == 0 ? 1 : -1, row = (i + 1) / 2;
                var bird = Place("bird_body", new Vector3(side * row * 0.9f, i * 0.07f, -row * 0.8f), 0, 1, flock.transform);
                for (int w = 0; w < 2; w++) Place("bird_wing", bird.transform.position, w * 180, 1, bird.transform);
            }

            Smoke("Chimney smoke", WorldBuilder.HomePlace(0) + new Vector3(0.6f, 3.2f, 0.4f), soft);
            var pollen = Particles("Pollen", new Vector3(1, 2, 1), glow, new Color(1, 0.86f, 0.5f, 0.5f), 0.03f, 0.08f, 7, 14, new Vector3(18, 4, 18));
            var fireflies = Particles("Fireflies", new Vector3(0, 1.1f, 1), glow, new Color(0.85f, 1, 0.35f, 1), 0.06f, 0.14f, 5, 11, new Vector3(16, 1.6f, 14));

            var day = new GameObject("Day").AddComponent<DayCycle>();
            day.sun = sun; day.pollen = pollen; day.fireflies = fireflies;
            day.lamps = new[]
            {
                new Vector4(-1.75f, 1.9f, 3.3f, 3.6f), new Vector4(-3.9f, 1.9f, 1.75f, 3.6f), new Vector4(4.0f, 1.9f, -3.3f, 3.6f), new Vector4(7.6f, 1.9f, 2.6f, 3.6f),
                new Vector4(1.2f, 1.95f, 3.3f, 3.2f), new Vector4(4.4f, 1.5f, -1.2f, 2.8f), new Vector4(3.7f, 0.5f, 3.5f, 0), new Vector4(0.6f, 1.75f, 5.2f, 3.0f),
                new Vector4(16.6f, 1.6f, 10.4f, 0), new Vector4(15.6f, 1.8f, 15.0f, 0), new Vector4(11.2f, 0.7f, 17.0f, 0), new Vector4(12.45f, 1.9f, 12.45f, 0),
                new Vector4(14.2f, 1.9f, 2.3f, 3.2f), new Vector4(27.6f, 0.6f, -5.9f, 4.8f), new Vector4(-18.0f, 4.2f, 11.0f, 4.4f), new Vector4(12.45f, 2.7f, 12.45f, 0)
            };
            day.keys = DayKeys();
            day.time = 0.06f;
            day.Apply();

            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 260;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            // Thin things such as grass, fringes and hair flicker with multisampling alone.
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var rig = cam.gameObject.AddComponent<CameraRig>();
            rig.focus = new Vector3(1.1f, 0.4f, 1.3f);
            rig.areas = new[] { new Vector3(1.1f, 1.3f, 7), new Vector3(-8, 2, 6), new Vector3(-13, 4, 5), new Vector3(-11, -5, 5), new Vector3(10, 0, 6), new Vector3(1.5f, -5, 5), new Vector3(12.5f, -5.5f, 5.5f), new Vector3(8, 7.5f, 4), new Vector3(13, 14, 5.5f) };
            rig.ear = new GameObject("Ear").AddComponent<AudioListener>().transform;
            rig.intro = new[]
            {
                new CameraRig.Shot { position = new Vector3(-9, 1.7f, -7.5f), lookAt = new Vector3(3, 3.6f, 7), fov = 42 },
                new CameraRig.Shot { position = new Vector3(-4.6f, 1.5f, -6.4f), lookAt = new Vector3(3, 2.6f, 7), fov = 44 },
                new CameraRig.Shot { position = new Vector3(3.2f, 3.4f, -9.5f), lookAt = new Vector3(2.2f, 2.0f, 5), fov = 40 },
            };
            cam.transform.position = rig.intro[0].position;
            cam.transform.LookAt(rig.intro[0].lookAt);
            rig.look = PostProcessing();
            SunBeams(day, cam.transform);

            var juice = new GameObject("Juice").AddComponent<Juice>();
            juice.effects = Audio(juice, null);
            juice.voice = Audio(juice, null);
            juice.speaker = Audio(juice, null);
            juice.spoken = Voices();
            juice.donkey = new[] { Clip("donkey_a"), Clip("donkey_o"), Clip("donkey_i") };
            juice.jiddo = new[] { Clip("jiddo_a"), Clip("jiddo_o"), Clip("jiddo_i") };
            juice.teta = new[] { Clip("teta_a"), Clip("teta_o"), Clip("teta_i") };
            juice.villagers = villagers;
            juice.day = day;
            juice.nightMusic = Audio(juice, "music_night");
            juice.goal = Clip("goal"); juice.click = Clip("click"); juice.stamp = Clip("stamp");
            juice.music = Audio(juice, "music");
            juice.ambience = Audio(juice, "ambience");
            juice.plant = Clip("plant"); juice.harvest = Clip("harvest"); juice.coins = Clip("coins"); juice.deny = Clip("deny"); juice.levelUp = Clip("levelup");
            juice.dirt = Burst("Dirt", soft, new Color(0.42f, 0.26f, 0.15f, 1), 0.09f, 0.24f, 3);
            juice.grain = Burst("Grain", soft, new Color(1, 0.76f, 0.22f, 1), 0.06f, 0.17f, 4.5f);
            juice.splash = Clip("splash"); juice.talk = Clip("talk"); juice.build = Clip("build"); juice.photo = Clip("photo"); juice.moment = Clip("moment"); juice.love = Clip("love"); juice.bray = Clip("donkey"); juice.meow = Clip("meow"); juice.feast = Clip("feast");
            juice.drops = Burst("Drops", soft, new Color(0.45f, 0.78f, 0.95f, 0.9f), 0.05f, 0.13f, 3.2f);
            juice.olives = Burst("Olives", soft, new Color(0.27f, 0.12f, 0.30f, 1), 0.10f, 0.17f, 2.2f);
            juice.sparkle = Burst("Sparkle", glow, new Color(1, 0.75f, 0.25f, 1), 0.08f, 0.22f, 5);

            var hudGo = new GameObject("HUD");
            hudGo.SetActive(false);
            hudGo.AddComponent<UIDocument>().panelSettings = Panel();
            var hud = hudGo.AddComponent<Hud>();
            hud.style = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Hud.uss");
            hud.coinIcon = Picture("icon_coin"); hud.starIcon = Picture("icon_star"); hud.ordersIcon = Picture("icon_orders"); hud.storageIcon = Picture("icon_storage");
            hud.settingsIcon = Picture("icon_settings"); hud.trophyIcon = Picture("icon_trophy"); hud.handIcon = Picture("icon_hand"); hud.canIcon = Picture("icon_can"); hud.bookIcon = Picture("icon_book");
            hud.heartIcon = Picture("icon_heart"); hud.hammerIcon = Picture("icon_hammer"); hud.albumIcon = Picture("icon_album"); hud.decorIcon = Picture("icon_decor_jar"); hud.manureIcon = Picture("icon_manure"); hud.busIcon = Picture("icon_bus"); hud.donkeyIcon = Picture("icon_donkey");
            hud.marketIcon = Picture("icon_market");
            hud.skyIcons = AssetDatabase.FindAssets("icon_sky_ t:Texture2D", new[] { "Assets/UI" }).Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            hud.faces = AssetDatabase.FindAssets("face_ t:Texture2D", new[] { "Assets/UI" }).Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            hud.paperPanel = Picture("panel_paper"); hud.pageImage = Picture("page");
            hud.woodPanel = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/panel_wood.png");
            hud.goldPanel = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/panel_gold.png");
            hud.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/logo.png");
            hudGo.SetActive(true);

            var game = new GameObject("Game").AddComponent<FarmGame>();
            game.config = config; game.plots = plots; game.stall = stall; game.trees = trees; game.board = boardSpot; game.customers = Customers(config);
            game.jiddo = villagers[0];
            game.workshops = new WorkshopView[] { PressYard(config), Coop(config), Oven(config, day, soft), Sheep(config), Dairy(config), Bees(config, day), Kitchen(config, soft, villagers[1]), Pantry(config), Loom(config), Pond(config, soft), Goats(config) };
            game.ride = Ride((PressView)game.workshops[0], villagers[0]);
            game.bus = Bus(config);
            game.lands = lands; game.well = well; game.crates = Crates(config);
            game.places = Ruins(config, day); game.house = FamilyHouse(); game.visit = Visit(game.house, villagers[0]); game.homes = Homes(config); game.yard = DecorGround(config);
            foreach (var p in new[] { new Vector2(14.2f, 2.3f), new Vector2(27.6f, -5.9f), new Vector2(-18.0f, 11.0f) }) Place("lantern", Ground(p), 30);
            game.sky = Sky(day, rig, soft); game.market = Market(); game.feast = Feasts(soft); game.dog = Dog(game.customers); game.party = Party(glow);
            game.hud = hud; game.cam = cam; game.rig = rig; rig.contact = AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }).Select(g => AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(g))).SelectMany(d => d.rendererFeatures).FirstOrDefault(f => f && f.name == "Contact shade"); game.juice = juice;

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
            foreach (var r in temp.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Real(name) is { } set ? RealMat(set) : Evergreen(name) ? Mat("Goods", "Qarya/World", ("_Season", 0)) : Mat("World", "Qarya/World");
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        /// <summary>Realistic pieces have their own baked pictures (Art/build_real_*.py). Returns the name of the set, or null.</summary>
        static string Real(string name) => name switch
        {
            "press_base" => "press_base",
            "press_plate" or "press_stone" or "press_beam" or "press_olives" => "press_parts",
            "house_base" or "house_front" or "house_roof" => "house",
            "house_room" => "house_room",
            "house_paint" or "house_paint2" or "house_paint3" or "house_leaf" => "house_paint",
            "house_up2" or "house_up3" or "house_up4" or "house_worn" => "house_more",
            "house_green" or "house_green2" or "house_green4" => "leaves",
            _ => null
        };

        static Texture2D Texture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{name}") is { } t && t ? t : throw new FileNotFoundException($"Picture {name} is missing. Run Art/build_real_*.py.");

        /// <summary>The terrain: photographed meadow and trodden soil under the painted colours.</summary>
        public static Material GroundMat()
        {
            var mat = Mat("Meadow", "Qarya/World", ("_Season", 1));
            foreach (var (slot, set) in new[] { ("_Meadow", "meadow"), ("_Soil", "soil") })
            {
                mat.SetTexture(slot, Texture(set + "_color.jpg")); mat.SetTexture(slot + "Normal", Texture(set + "_normal.jpg")); mat.SetTexture(slot + "Mask", Texture(set + "_mask.jpg"));
                var raw = new Texture2D(2, 2); raw.LoadImage(File.ReadAllBytes($"Assets/Textures/{set}_color.jpg"));
                var all = raw.GetPixels32().Where((_, i) => i % 97 == 0).Select(c => ((Color)c).linear).ToArray();
                mat.SetVector(slot + "Mean", new Vector4(all.Average(c => c.r), all.Average(c => c.g), all.Average(c => c.b), 1));
                UnityEngine.Object.DestroyImmediate(raw);
            }
            mat.EnableKeyword("_GROUND");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material GrassMat()
        {
            var mat = Mat("Grass", "Qarya/World", ("_Season", 1), ("_Soft", 1));
            mat.SetTexture("_Blades", Texture("blades_color.png"));
            mat.EnableKeyword("_BLADES");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>kind "_cut": the same, but it can be cut off above a height.</summary>
        static Material RealMat(string set, string kind = "")
        {
            var mat = Mat("Real_" + set + kind, "Qarya/Real");
            if (kind == "_cut") { mat.SetFloat("_Sliced", 1); mat.EnableKeyword("_SLICE"); }
            if (set == "leaves")
            {
                mat.SetFloat("_Kind", 3); mat.EnableKeyword("_KIND_LEAF");
                mat.SetFloat("_Cull", 0); mat.SetFloat("_Fine", 1);
            }
            foreach (var (slot, picture) in new[] { ("_Color", "color"), ("_Normal", "normal"), ("_Mask", "mask") })
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{set}_{picture}.jpg");
                if (!texture) texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{set}_{picture}.png");
                if (!texture) throw new FileNotFoundException($"Picture {set}_{picture} is missing. Run Art/build_real_*.py.");
                mat.SetTexture(slot, texture);
            }
            return mat;
        }

        /// <summary>Crops and goods keep their colours in every season.</summary>
        static bool Evergreen(string name) => name.StartsWith("item_") || name.Length > 2 && name[^2] == '_' && char.IsDigit(name[^1]) && !name.StartsWith("house") || name is "plot" or "plot_wet" or "plot_rich" or "greenhouse" or "market" or "feast_ramadan" or "feast_eid";
        static Vector3 Ground(Vector2 at) => new Vector3(at.x, WorldBuilder.Height(at.x, at.y), at.y);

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

        static Spot MakeSpot(GameObject go, Spot.Kind kind, int index, float badgeHeight)
        {
            var spot = go.AddComponent<Spot>();
            spot.kind = kind; spot.index = index; spot.badgeHeight = badgeHeight;
            return spot;
        }

        static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/UI/{name}.png");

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

        /// <summary>The recorded lines: Assets/Audio/voices/lines.txt has file, speaker and text of each. Made by Art/voices/export.py.</summary>
        static Spoken[] Voices()
        {
            const string folder = "Assets/Audio/voices/";
            if (!System.IO.File.Exists(folder + "lines.txt")) return new Spoken[0];
            return System.IO.File.ReadAllLines(folder + "lines.txt").Select(l => l.Split('|')).Where(p => p.Length == 3)
                .Select(p => new Spoken { who = p[1], text = p[2], clip = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + p[0] + ".wav") }).ToArray();
        }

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

        static ParticleSystem Smoke(string name, Vector3 at, Material mat)
        {
            var p = Particles(name, at, mat, new Color(0.93f, 0.9f, 0.86f, 0.3f), 0.35f, 0.6f, 5, 5, Vector3.one * 0.12f);
            var main = p.main; main.gravityModifier = -0.035f; main.prewarm = true;
            var velocity = p.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0.28f; velocity.y = 0.35f; velocity.z = 0.18f;
            var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 3.2f));
            return p;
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

        /// <summary>Quads beside trees and houses, where light would really be cut into beams.</summary>
        static void SunBeams(DayCycle day, Transform cam)
        {
            var mat = new Material(Shader.Find("Qarya/Shaft")) { name = "Shaft" };
            AssetDatabase.DeleteAsset("Assets/Generated/Shaft.mat");
            AssetDatabase.CreateAsset(mat, "Assets/Generated/Shaft.mat");
            var shafts = new GameObject("Sun beams").AddComponent<Shafts>();
            shafts.day = day; shafts.cam = cam;
            shafts.beams = new[]
            {
                (-3.4f, 7.2f, 2.6f, 11f), (-1.2f, 9.6f, 1.6f, 13f), (4.8f, 6.6f, 2.2f, 10f), (-7.6f, 3.4f, 1.8f, 11f), (5.8f, -2.2f, 1.7f, 9f), (-11.0f, 8.4f, 2.8f, 13f), (11.6f, 5.0f, 2.0f, 11f),
                (12.4f, 15.6f, 2.8f, 13f), (17.0f, 12.0f, 1.8f, 12f), (8.4f, 14.0f, 2.0f, 12f), (-18.6f, 12.6f, 2.4f, 12f), (28.4f, -7.4f, 3.0f, 13f), (18.6f, -3.6f, 2.0f, 11f), (0.6f, -8.0f, 2.2f, 10f)
            }.Select(b =>
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "Beam";
                quad.transform.SetParent(shafts.transform);
                quad.transform.position = new Vector3(b.Item1, WorldBuilder.Height(b.Item1, b.Item2) + b.Item4 * 0.27f, b.Item2);
                quad.transform.localScale = new Vector3(b.Item3, b.Item4, 1);
                var renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return quad.transform;
            }).ToArray();
        }

        /// <summary>Soft contact shade where things meet the ground and each other.</summary>
        static void ContactShade(UniversalRendererData data)
        {
            var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            var shade = data.rendererFeatures.FirstOrDefault(f => f && f.GetType() == type);
            if (!shade)
            {
                shade = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
                shade.name = "Contact shade";
                AssetDatabase.AddObjectToAsset(shade, data);
                data.rendererFeatures.Add(shade);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(shade, out _, out long id);
                var map = new SerializedObject(data);
                map.FindProperty("m_RendererFeatureMap").arraySize = 1;
                map.FindProperty("m_RendererFeatureMap").GetArrayElementAtIndex(0).longValue = id;
                map.ApplyModifiedPropertiesWithoutUndo();
            }
            var s = new SerializedObject(shade);
            void Set(string name, float value)
            {
                var p = s.FindProperty("m_Settings." + name);
                if (p.propertyType == SerializedPropertyType.Float) p.floatValue = value;
                else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value > 0;
                else p.intValue = (int)value;
            }
            Set("AOMethod", 0); Set("Downsample", 0); Set("AfterOpaque", 1); Set("Source", 0); Set("NormalSamples", 2); Set("Samples", 1); Set("BlurQuality", 0);
            Set("Intensity", 0.85f); Set("Radius", 0.32f); Set("Falloff", 90);
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shade);
        }

        static Volume PostProcessing()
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
            var bloom = Add<Bloom>(); bloom.threshold.value = 1.0f; bloom.intensity.value = 0.7f; bloom.scatter.value = 0.72f; bloom.tint.value = Hex("FFE9C8");
            var grade = Add<ColorAdjustments>(); grade.postExposure.value = 0.14f; grade.contrast.value = 13; grade.saturation.value = 13;
            var split = Add<SplitToning>(); split.shadows.value = Hex("6A7E9C"); split.highlights.value = Hex("F6D9B4"); split.balance.value = 8;
            var balance = Add<WhiteBalance>(); balance.temperature.value = 7;
            var focus = Add<DepthOfField>(); focus.mode.value = DepthOfFieldMode.Gaussian; focus.gaussianStart.value = 42; focus.gaussianEnd.value = 75; focus.gaussianMaxRadius.value = 1.1f; focus.highQualitySampling.value = true;
            var vignette = Add<Vignette>(); vignette.intensity.value = 0.24f; vignette.smoothness.value = 0.55f; vignette.color.value = Hex("2A1408");
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.sharedProfile = profile;
            return volume;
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
            if (!config.keepMyNumbers) { EditorUtility.CopySerialized(ScriptableObject.CreateInstance<FarmConfig>(), config); config.name = "FarmConfig"; }
            FarmContent.AddMissing(config);
            foreach (var item in config.items) item.icon = Picture($"icon_{item.id}");
            foreach (var photo in config.photos) photo.picture = Picture($"photo_{photo.id}");
            foreach (var a in config.achievements) a.stamp = Picture($"stamp_{a.id}");
            foreach (var d in config.decor) d.icon = Picture($"icon_decor_{d.id}");
            foreach (var crop in config.crops) crop.stages = Enumerable.Range(0, 4).Select(i => Model($"{crop.id}_{i}")).ToArray();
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
            ContactShade(rendererData);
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

        /// <summary>A player without the development mark, for the pictures in the stores.</summary>
        public static void BuildStoreShots()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Build/Store/QaryaFarm.exe", target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "STORE_SHOTS" }
            });
            Debug.Log($"QARYA store build {report.summary.result}, errors: {report.summary.totalErrors}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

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
