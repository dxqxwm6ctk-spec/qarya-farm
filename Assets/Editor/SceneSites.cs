using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>The workshops and the people of the scene.</summary>
    public static partial class SceneBuilder
    {
        /// <summary>Places models by the coordinates of Art/build_models.py: front is -y, z is up.</summary>
        class Yard
        {
            public readonly GameObject go, built;
            public readonly float yaw;
            public Yard(string name, Vector3 at, float yaw, string model, string site, Vector3 box, WorkshopView view, FarmConfig config, string id, float badge)
            {
                this.yaw = yaw;
                go = view.gameObject;
                go.name = name;
                go.transform.position = at;
                AddBox(go, new Vector3(0, box.y / 2, 0), box);
                int index = Array.FindIndex(config.workshops, w => w.id == id);
                view.spot = MakeSpot(go, Spot.Kind.Workshop, index, badge);
                built = Place(model, at, yaw, 1, go.transform);
                view.site = new Swap { before = Place(site, at, yaw, 1, go.transform), after = built };
            }

            public Vector3 At(float x, float y, float z) => built.transform.TransformPoint(new Vector3(-x, z, -y));
            public GameObject Part(string model, float x, float y, float z, float turn = 0, float scale = 1) => Place(model, At(x, y, z), yaw + turn, scale, built.transform);
            public GameObject[] Parts(int count, string model, Func<int, Vector3> at, float turn = 0, float scale = 1) =>
                Enumerable.Range(0, count).Select(i => { var p = at(i); return Part(model, p.x, p.y, p.z, turn, scale); }).ToArray();
            /// <summary>One place per batch, with every product of the workshop in it.</summary>
            public GameObject[] Goods(int count, string[] models, Func<int, Vector3> at, float scale = 1) => Enumerable.Range(0, count).Select(i =>
            {
                var p = at(i);
                var holder = Mark(p.x, p.y, p.z).gameObject;
                holder.name = "Batch";
                holder.transform.SetParent(built.transform, true);
                foreach (var m in models) Place(m, holder.transform.position, yaw, scale, holder.transform);
                return holder;
            }).ToArray();

            /// <summary>The first upgrade brings pots with flowers, the second a string of flags.</summary>
            public GameObject[] Tiers(Vector2 pots, Vector2 flags) => new[] { Part("tier_pots", pots.x, pots.y, 0, 0, 1.1f), Part("tier_flags", flags.x, flags.y, 0) };

            /// <summary>An empty place that faces the front.</summary>
            public Transform Mark(float x, float y, float z)
            {
                var t = new GameObject("Mark").transform;
                t.SetPositionAndRotation(At(x, y, z), Quaternion.Euler(0, yaw, 0));
                t.SetParent(go.transform, true);
                return t;
            }
        }

        static T View<T>() where T : WorkshopView => new GameObject().AddComponent<T>();
        static int Slots(FarmConfig config, string id) => config.Workshop(id).slots + config.tiers.Sum(t => t.extraSlots);

        static SoundSpot Sound(string clip, Vector3 at, float volume, bool on = false)
        {
            var spot = new GameObject($"Sound {clip}").AddComponent<SoundSpot>();
            spot.transform.position = at;
            spot.on = on;
            spot.volume = volume;
            var source = spot.GetComponent<AudioSource>();
            source.clip = Clip(clip);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.minDistance = 2.5f;
            source.maxDistance = 20;
            return spot;
        }

        static PressView PressYard(FarmConfig config)
        {
            var at = new Vector3(WorldBuilder.PressYard.x, 0, WorldBuilder.PressYard.y);
            var press = View<PressView>();
            var yard = new Yard("Press", at, 215, "press_base", "press_site", new Vector3(3.6f, 1.8f, 3.6f), press, config, "press", 2.3f);
            int slots = Slots(config, "press");
            press.olives = yard.Part("press_olives", 0, 0, 0);
            press.plate = yard.Part("press_plate", 0, 3.5f, press.plateUp).transform;
            press.stream = yard.Part("press_stream", 0, 2.64f, 0.5f);
            press.oil = yard.Part("press_oil", 0, 2.52f, 0.51f).transform;
            press.waiting = yard.Parts(slots - 1, "olive_basket", i => new Vector3(-0.45f - i * 0.58f, -2.75f + i * i * 0.13f, 0));
            press.finished = yard.Goods(slots, new[] { "oil_jar" }, i => new Vector3(0.35f + i * 0.48f, -2.8f + i * i * 0.09f, 0));
            press.tiers = yard.Tiers(new Vector2(-2.0f, 2.2f), new Vector2(0, 2.1f));
            press.sound = Sound("stone", at, 0.7f);

            var pivot = new GameObject("Turning").transform;
            pivot.SetPositionAndRotation(at, Quaternion.identity);
            Place("press_stone", at, 0, 1, pivot);
            // The beam climbs a little, so that its crossbar lies on the leather pad of the donkey.
            Place("press_beam", at, 0, 1, pivot).transform.RotateAround(at + new Vector3(-0.55f, 1.12f, 0), Vector3.forward, -5.9f);
            var place = at + new Vector3(-1.85f, 0.1f, 0.12f);
            var facing = Quaternion.Euler(0, 3.7f, 0);
            var animal = new GameObject("Donkey").transform;
            animal.position = place;
            press.beast = animal;
            press.harness = new GameObject("Harness").transform;
            press.harness.SetPositionAndRotation(place, facing);
            press.harness.SetParent(pivot, true);
            press.pasture = new Vector3(12.7f, 0, -2.6f);
            var touch = animal.gameObject.AddComponent<BoxCollider>();
            touch.center = new Vector3(0, 0.95f, 0.15f);
            touch.size = new Vector3(0.6f, 0.9f, 1.5f);
            MakeSpot(animal.gameObject, Spot.Kind.Donkey, 0, 1.8f);
            press.rig = Donkey(place, animal, new Vector4(at.x, at.z, 2.62f, 0.1f), out press.dress);
            press.donkey = press.rig.transform;
            animal.rotation = facing;
            pivot.rotation = Quaternion.Euler(0, 330, 0);
            pivot.SetParent(yard.built.transform, true);
            animal.SetParent(yard.built.transform, true);
            press.wheel = pivot;
            return press;
        }

        /// <summary>The donkey and the things it can be given, all hanging on the same bones (Art/build_real_donkey.py).</summary>
        static DonkeyRig Donkey(Vector3 at, Transform parent, Vector4 floor, out GameObject[] dress)
        {
            var root = new GameObject("donkey_body").transform;
            root.position = at;
            root.SetParent(parent, true);
            var plan = ModelImport.Bones("donkey");
            var bones = plan.Select(b => new GameObject(b.name).transform).ToArray();
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].SetParent(plan[i].parent < 0 ? root : bones[plan[i].parent], false);
                bones[i].position = at + plan[i].at;
            }
            var mat = RealMat("donkey");
            mat.SetFloat("_Cull", 0);   // hair and leaves are seen from both sides
            mat.SetFloat("_Fuzz", 0.5f);
            GameObject Skin(string name)
            {
                var skin = new GameObject(name).AddComponent<SkinnedMeshRenderer>();
                skin.transform.SetParent(root, false);
                skin.sharedMesh = AssetDatabase.LoadAllAssetsAtPath($"Assets/Models/{name}.fbx").OfType<Mesh>().First();
                if (skin.sharedMesh.bindposes.Length != bones.Length) throw new System.InvalidOperationException($"{name} has no bone shares. Run Art/build_real_donkey.py.");
                skin.sharedMaterial = mat;
                skin.bones = bones;
                skin.rootBone = bones[0];
                skin.quality = SkinQuality.Bone4;
                skin.localBounds = new Bounds(new Vector3(0, -0.1f, 0.1f), new Vector3(1.2f, 2.2f, 2.6f));
                return skin.gameObject;
            }
            Skin("donkey_body");
            dress = new[] { Skin("donkey_bells"), Skin("donkey_blanket"), Skin("donkey_crown") };
            var rig = root.gameObject.AddComponent<DonkeyRig>();
            rig.bones = bones;
            rig.floor = floor;
            return rig;
        }

        static DonkeyRide Ride(PressView press, Villager rider)
        {
            var ride = new GameObject("Ride").AddComponent<DonkeyRide>();
            ride.press = press;
            ride.rider = rider;
            ride.way = WorldBuilder.Ride.Select(Ground).ToArray();
            ride.home = WorldBuilder.RideHome.Select(Ground).ToArray();
            ride.walk = WorldBuilder.RideWalk.Select(Ground).ToArray();
            var rein = new GameObject("Rein").AddComponent<Rein>();
            rein.ride = ride;
            rein.GetComponent<MeshRenderer>().sharedMaterial = RealMat("cloth_rope");
            return ride;
        }

        static CoopView Coop(FarmConfig config)
        {
            var at = new Vector3(WorldBuilder.CoopYard.x, 0, WorldBuilder.CoopYard.y);
            var coop = View<CoopView>();
            var yard = new Yard("Coop", at, 205, "coop", "coop_site", new Vector3(2.9f, 1.7f, 2.9f), coop, config, "coop", 2.5f);
            int slots = Slots(config, "coop");
            coop.waiting = yard.Parts(slots - 1, "feed_sack", i => new Vector3(1.95f, -0.9f + i * 0.55f, 0), 0, 0.8f);
            coop.finished = yard.Goods(slots, new[] { "eggs" }, i => new Vector3(-0.92f + i % 3 * 0.62f, 0.44f, 0.74f + i / 3 * 0.12f), 1.15f);
            coop.tiers = yard.Tiers(new Vector2(-1.15f, -1.85f), new Vector2(0, 1.65f));
            coop.feed = yard.Part("coop_feed", -0.75f, -0.75f, 0.17f);
            coop.troughs = Enumerable.Range(0, 3).Select(i => yard.Mark(-1.15f + i * 0.42f, -0.38f, 0)).ToArray();
            coop.nests = Enumerable.Range(0, 3).Select(i => yard.Mark(-0.92f + i * 0.62f, 0.66f, 0.7f)).ToArray();
            coop.hens = Enumerable.Range(0, 3).Select(i =>
            {
                var hen = Place("hen", yard.At(0.15f + i * 0.42f, -0.75f + i % 2 * 0.45f, 0), i * 100, 0.9f).AddComponent<Animal>();
                hen.radius = 0.32f;
                hen.voice = Clip("cluck");
                Strokable(hen, config, "coop", i, 0.26f);
                hen.gameObject.SetActive(false);
                return hen;
            }).ToArray();
            return coop;
        }

        static OvenView Oven(FarmConfig config, DayCycle day, Material soft)
        {
            var at = new Vector3(4.1f, 0, 4.7f);
            var oven = View<OvenView>();
            var yard = new Yard("Oven", at, 200, "tabun", "oven_site", new Vector3(2f, 1.4f, 2f), oven, config, "oven", 1.9f);
            int slots = Slots(config, "oven");
            var table = new Vector2(1.55f, -1.05f);
            yard.Part("bread_table", table.x, table.y, 0, -8);
            oven.finished = yard.Goods(slots, new[] { "bread_stack", "kaak", "qatayef", "maamoul" }, i => new Vector3(table.x - 0.64f + i * 0.32f, table.y + i % 2 * 0.1f - 0.05f, 0.66f), 0.9f);
            oven.tiers = yard.Tiers(new Vector2(-1.3f, 0.35f), new Vector2(0.3f, 1.25f));
            oven.waiting = yard.Parts(slots - 1, "dough_tray", i => new Vector3(-0.95f - i % 2 * 0.45f, -0.85f - i / 2 * 0.45f, 0), 0, 0.9f);
            oven.fire = yard.Part("oven_fire", 0, -0.95f, 0.3f).transform;
            oven.smoke = Smoke("Tabun smoke", at + Vector3.up * 1.2f, soft);
            var emission = oven.smoke.emission;
            emission.enabled = false;
            var main = oven.smoke.main;
            main.prewarm = false;
            oven.sound = Sound("fire", at, 0.8f);
            // The cat has its own place on the dome.
            GameObject Cat(string model) { var c = yard.Part(model, 0.42f, -0.08f, 0.97f, 25, 1.15f); var ball = c.AddComponent<SphereCollider>(); ball.radius = 0.24f; ball.center = Vector3.up * 0.18f; MakeSpot(c, Spot.Kind.Pet, 0, 1).who = "cat"; return c; }
            oven.catAsleep = Cat("cat_sleep"); oven.catAwake = Cat("cat_sit");
            oven.day = day;
            oven.lamp = 6;
            return oven;
        }

        static SheepView Sheep(FarmConfig config)
        {
            var pen = View<SheepView>();
            var yard = new Yard("Sheep", new Vector3(WorldBuilder.Pen.x, 0, WorldBuilder.Pen.y), 205, "pen", "pen_site", new Vector3(3.7f, 1.6f, 3.1f), pen, config, "sheep", 2.4f);
            int slots = Slots(config, "sheep");
            pen.waiting = yard.Parts(slots - 1, "feed_sack", i => new Vector3(2.45f, -0.8f + i * 0.55f, 0), 0, 0.85f);
            pen.finished = yard.Goods(slots, new[] { "milk", "wool" }, i => new Vector3(-1.85f + i * 0.42f, -2.05f, 0), 1.1f);
            pen.tiers = yard.Tiers(new Vector2(1.5f, -2.1f), new Vector2(0, 1.85f));
            pen.feed = yard.Part("pen_feed", -0.9f, -0.72f, 0.36f);
            pen.troughs = Enumerable.Range(0, 3).Select(i => yard.Mark(-1.45f + i * 0.55f, -0.2f, 0)).ToArray();
            pen.wool = new Transform[3];
            pen.sheep = Enumerable.Range(0, 3).Select(i =>
            {
                var root = new GameObject("Sheep").transform;
                var body = Place("sheep_body", Vector3.zero, 0, 1, root).transform;
                pen.wool[i] = Place("sheep_wool", Vector3.zero, 0, 1, body).transform;
                var a = root.gameObject.AddComponent<Animal>();
                a.head = Place("sheep_head", new Vector3(0, 0.6f, 0.27f), 0, 1, body).transform;
                a.legs = new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }.Select(l => Place("sheep_leg", new Vector3(l.Item1 * 0.11f, 0.26f, l.Item2 * 0.16f), 0, 1, root).transform).ToArray();
                a.voice = Clip("sheep");
                a.voiceVolume = 0.4f;
                Strokable(a, config, "sheep", i, 0.42f);
                a.radius = 0.5f; a.speed = 0.45f; a.fastSpeed = 1.1f;
                root.localScale = Vector3.one * (1.05f + i * 0.06f);
                root.SetPositionAndRotation(yard.At(new[] { 0.35f, 1.3f, 0.9f }[i], new[] { -0.75f, -0.6f, 0.6f }[i], 0), Quaternion.Euler(0, 160 + i * 70, 0));
                root.gameObject.SetActive(false);
                return a;
            }).ToArray();
            return pen;
        }

        static DairyView Dairy(FarmConfig config)
        {
            var at = new Vector3(WorldBuilder.Dairy.x, 0, WorldBuilder.Dairy.y);
            var dairy = View<DairyView>();
            var yard = new Yard("Dairy", at, 210, "dairy", "dairy_site", new Vector3(3.2f, 1.7f, 2.6f), dairy, config, "dairy", 2.6f);
            int slots = Slots(config, "dairy");
            dairy.skin = yard.Part("dairy_skin", -0.75f, -0.1f, 1.68f).transform;
            dairy.waiting = yard.Parts(slots - 1, "milk", i => new Vector3(-1.75f + i * 0.42f, -1.15f + i % 2 * 0.15f, 0));
            dairy.finished = yard.Goods(slots, new[] { "labneh", "cheese", "jameed", "balls" }, i => new Vector3(0.45f + i * 0.28f, -0.6f + i % 2 * 0.2f, 0.73f), 0.72f);
            dairy.tiers = yard.Tiers(new Vector2(-1.75f, 0.1f), new Vector2(0, 1.75f));
            dairy.sound = Sound("water", at, 0.35f);
            return dairy;
        }

        static Vector3 PlotPlace(int i)
        {
            if (i < 6) return new Vector3((i % 3 - 1) * 2.35f, 0, (i / 3 - 0.5f) * 2.35f - 0.8f);
            var land = WorldBuilder.Lands[(i - 6) / 4];
            int k = (i - 6) % 4;
            return new Vector3(land.x + (k % 2 - 0.5f) * 2.35f, 0, land.y + (k / 2 - 0.5f) * 2.35f);
        }

        static LandView Land(int index)
        {
            var c = WorldBuilder.Lands[index];
            var at = new Vector3(c.x, 0, c.y);
            var go = new GameObject($"Land {index + 1}");
            go.transform.position = at;
            AddBox(go, new Vector3(0, 0.25f, 0), new Vector3(4.6f, 0.5f, 4.6f));
            var land = go.AddComponent<LandView>();
            land.spot = MakeSpot(go, Spot.Kind.Land, index, 1.2f);
            if (index == 3)
            {
                var house = Place("greenhouse", at, 180, 1, go.transform);
                var film = Place("greenhouse_film", at, 180, 1, house.transform);
                foreach (var r in film.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = Mat("Film", "Qarya/Film"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                land.site = new Swap { before = Place("land_site", at, 215, 0.95f, go.transform), after = house };
                return land;
            }
            var fence = new GameObject("Fence").transform;
            fence.position = at;
            for (int i = 0; i < 2; i++)
            {
                Place("fence", at + new Vector3(-1.0f + i * 2, 0, -2.6f), 0, 1, fence);
                Place("fence", at + new Vector3(-2.6f, 0, -1.0f + i * 2), 90, 1, fence);
            }
            fence.SetParent(go.transform, true);
            land.site = new Swap { before = Place("land_site", at, 215, 0.95f, go.transform), after = fence.gameObject };
            return land;
        }

        /// <summary>The storage is the ground beside the stall: every size adds a pile of crates.</summary>
        static GameObject[] Crates(FarmConfig config) => Enumerable.Range(0, config.stores.Length - 1).Select(i =>
        {
            var pile = Place("crates", new Vector3(7.35f + i % 2 * 0.95f, 0, 0.95f - i / 2 * 0.85f), 230, 0.85f);
            pile.SetActive(false);
            return pile;
        }).ToArray();

        static CustomerLine Customers(FarmConfig config)
        {
            var line = new GameObject("Customers").AddComponent<CustomerLine>();
            line.road = new[] { new Vector3(11.6f, 0, 10.6f), new Vector3(10, 0, 8), new Vector3(7.2f, 0, 3.2f), new Vector3(3.6f, 0, 1.9f), new Vector3(0.7f, 0, 2.1f), new Vector3(-3.6f, 0, 2.1f), new Vector3(-5.4f, 0, 1.4f) };
            line.places = new[] { new Vector3(-6.75f, 0, 0.0f), new Vector3(-7.7f, 0, 0.75f), new Vector3(-8.6f, 0, 1.5f) };
            line.people = config.customers.Select(c =>
            {
                var who = Figure<Customer>(c.id, 1.08f, false);
                who.speed = 2.1f;
                who.parcel = Place("olive_basket", who.transform.position + new Vector3(0, 0.62f, 0.4f), 0, 0.75f, who.body);
                AddBox(who.gameObject, new Vector3(0, 0.8f, 0), new Vector3(0.8f, 1.7f, 0.8f));
                MakeSpot(who.gameObject, Spot.Kind.Customer, 0, 2).who = c.id;
                who.transform.SetParent(line.transform);
                who.gameObject.SetActive(false);
                return who;
            }).ToArray();
            Sound("water", new Vector3(-4.6f, 0, 3.6f), 0.18f, true);
            return line;
        }

        static T Figure<T>(string name, float scale, bool cane) where T : Person
        {
            var root = new GameObject(name);
            Transform Part(string model, float x, float y, float z = 0)
            {
                var part = Place(model, new Vector3(x, y, z), 0, 1, root.transform);
                part.name = model;
                return part.transform;
            }
            var p = root.AddComponent<T>();
            p.body = Part($"{name}_body", 0, 0.03f);
            p.head = Part($"{name}_head", 0, 1.13f);
            p.armLeft = Part($"{name}_arm", -0.215f, 1.0f);
            p.armRight = Part($"{name}_arm", 0.215f, 1.0f);
            p.footLeft = Part("foot", -0.11f, 0.1f);
            p.footRight = Part("foot", 0.11f, 0.1f);
            p.umbrella = Place(name.Length % 2 == 0 ? "umbrella" : "umbrella_b", new Vector3(-0.215f, 1.88f, 0.15f), 0, 1, p.body);
            p.umbrella.SetActive(false);
            if (cane) Place("cane", p.armRight.position + new Vector3(0, -0.46f, 0.03f), 0, 1, p.armRight);
            p.holdsCane = cane;
            p.step = Clip("step");
            root.transform.localScale = Vector3.one * scale;
            return p;
        }

        static Villager Person(string name, float scale, bool cane, params Villager.Stop[] route)
        {
            var v = name is "jiddo" or "teta" ? Elder(name) : Figure<Villager>(name, scale, cane);
            v.route = route;
            AddBox(v.gameObject, new Vector3(0, 0.8f, 0), new Vector3(0.8f, 1.7f, 0.8f));
            MakeSpot(v.gameObject, Spot.Kind.Person, 0, 2).who = name;
            v.transform.SetPositionAndRotation(route[0].position, Quaternion.Euler(0, route[0].facing, 0));
            return v;
        }
    }
}
