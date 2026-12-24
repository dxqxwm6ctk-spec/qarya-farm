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
        static int Slots(FarmConfig config, string id) => config.Workshop(id).slots;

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
            press.waiting = yard.Parts(slots - 1, "olive_basket", i => new Vector3(-0.5f - i * 0.65f, -2.7f + i * 0.28f, 0));
            press.finished = yard.Parts(slots, "oil_jar", i => new Vector3(0.45f + i * 0.55f, -2.72f + i * 0.25f, 0));
            press.sound = Sound("stone", at, 0.7f);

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
            pivot.SetParent(yard.built.transform, true);
            press.wheel = pivot;
            return press;
        }

        static CoopView Coop(FarmConfig config)
        {
            var at = new Vector3(WorldBuilder.CoopYard.x, 0, WorldBuilder.CoopYard.y);
            var coop = View<CoopView>();
            var yard = new Yard("Coop", at, 205, "coop", "coop_site", new Vector3(2.9f, 1.7f, 2.9f), coop, config, "coop", 2.5f);
            int slots = Slots(config, "coop");
            coop.waiting = yard.Parts(slots - 1, "feed_sack", i => new Vector3(1.95f, -0.9f + i * 0.55f, 0), 0, 0.8f);
            coop.finished = yard.Parts(slots, "eggs", i => new Vector3(-0.92f + i % 3 * 0.62f, 0.44f, 0.74f), 0, 1.15f);
            coop.feed = yard.Part("coop_feed", -0.75f, -0.75f, 0.17f);
            coop.troughs = Enumerable.Range(0, 3).Select(i => yard.Mark(-1.15f + i * 0.42f, -0.38f, 0)).ToArray();
            coop.nests = Enumerable.Range(0, 3).Select(i => yard.Mark(-0.92f + i * 0.62f, 0.66f, 0.7f)).ToArray();
            coop.hens = Enumerable.Range(0, 3).Select(i =>
            {
                var hen = Place("hen", yard.At(0.15f + i * 0.42f, -0.75f + i % 2 * 0.45f, 0), i * 100, 0.9f).AddComponent<Hen>();
                hen.radius = 0.32f;
                hen.cluck = Clip("cluck");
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
            oven.finished = yard.Parts(slots, "bread_stack", i => new Vector3(table.x - 0.55f + i * 0.5f, table.y, 0.66f));
            oven.waiting = yard.Parts(slots - 1, "dough_tray", i => new Vector3(-1.05f - i * 0.1f, -0.75f - i * 0.5f, 0), 0, 0.9f);
            oven.fire = yard.Part("oven_fire", 0, -0.95f, 0.3f).transform;
            oven.smoke = Smoke("Tabun smoke", at + Vector3.up * 1.2f, soft);
            var emission = oven.smoke.emission;
            emission.enabled = false;
            var main = oven.smoke.main;
            main.prewarm = false;
            oven.sound = Sound("fire", at, 0.8f);
            oven.day = day;
            oven.lamp = 6;
            return oven;
        }

        static CustomerLine Customers(FarmConfig config)
        {
            var line = new GameObject("Customers").AddComponent<CustomerLine>();
            line.road = new[] { new Vector3(-21, 0, 6.2f), new Vector3(-15, 0, 4.2f), new Vector3(-10, 0, 2.6f) };
            line.places = new[] { new Vector3(-6.75f, 0, 0.0f), new Vector3(-7.7f, 0, 0.75f), new Vector3(-8.6f, 0, 1.5f) };
            line.people = config.customers.Select(c =>
            {
                var who = Figure<Customer>(c.id, 1.08f, false);
                who.speed = 1.7f;
                who.parcel = Place("olive_basket", who.transform.position + new Vector3(0, 0.62f, 0.4f), 0, 0.75f, who.body);
                AddBox(who.gameObject, new Vector3(0, 0.8f, 0), new Vector3(0.8f, 1.7f, 0.8f));
                MakeSpot(who.gameObject, Spot.Kind.Customer, 0, 2);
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
            if (cane) Place("cane", p.armRight.position + new Vector3(0, -0.46f, 0.03f), 0, 1, p.armRight);
            p.holdsCane = cane;
            p.step = Clip("step");
            root.transform.localScale = Vector3.one * scale;
            return p;
        }

        static Villager Person(string name, float scale, bool cane, params Villager.Stop[] route)
        {
            var v = Figure<Villager>(name, scale, cane);
            v.route = route;
            v.transform.SetPositionAndRotation(route[0].position, Quaternion.Euler(0, route[0].facing, 0));
            return v;
        }
    }
}
