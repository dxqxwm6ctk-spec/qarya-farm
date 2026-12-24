using System.Linq;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>Orchard, bees, kitchen, pantry and the bus.</summary>
    public static partial class SceneBuilder
    {
        static TreeView FruitTree(FarmConfig config, int index, Vector3 at)
        {
            string kind = config.trees[index].itemId;
            bool vine = kind == "grape";
            var go = new GameObject($"Tree {kind}");
            go.transform.position = at;
            AddBox(go, new Vector3(0, kind == "thyme" ? 0.5f : 1.1f, 0), kind == "thyme" ? new Vector3(1.6f, 1, 1.6f) : vine ? new Vector3(2.4f, 2.3f, 2.0f) : new Vector3(1.9f, 2.2f, 1.9f));
            var tree = go.AddComponent<TreeView>();
            tree.spot = MakeSpot(go, Spot.Kind.Tree, index, vine ? 2.6f : kind == "thyme" ? 1.3f : 2.1f);
            float yaw = vine ? 205 : index * 70;
            var grown = Place($"{kind}_tree", at, yaw, 1, go.transform);
            GameObject On(string part) => Place($"{kind}_{part}", at, yaw, 1, grown.transform);
            tree.blossom = On("blossom"); tree.green = On("green"); tree.ripe = On("fruit");
            tree.site = new Swap { before = Place("tree_site", at, 200, 1, go.transform), after = grown };
            return tree;
        }

        static BeesView Bees(FarmConfig config, DayCycle day)
        {
            var at = new Vector3(config.hive.x, 0, config.hive.y);
            var view = View<BeesView>();
            var yard = new Yard("Bees", at, 210, "bees", "bees_site", new Vector3(3.4f, 1.2f, 2.0f), view, config, "bees", 2.1f);
            int slots = Slots(config, "bees");
            view.day = day;
            view.waiting = yard.Parts(slots - 1, "item_mint", i => new Vector3(-1.9f + i * 0.4f, -1.25f, 0.18f), 0, 0.7f);
            view.finished = yard.Goods(slots, new[] { "honey" }, i => new Vector3(1.2f + i % 3 * 0.25f, -1.15f + i / 3 * 0.2f, 0.31f), 0.9f);
            view.tiers = yard.Tiers(new Vector2(-1.9f, 0.1f), new Vector2(0, 1.3f));
            var cloud = new GameObject("Cloud").transform;
            cloud.SetPositionAndRotation(at, Quaternion.Euler(0, 210, 0));
            cloud.SetParent(yard.built.transform, true);
            view.bees = Enumerable.Range(0, 14).Select(i => Place("bee", at, 0, 1.5f, cloud).transform).ToArray();
            view.sound = Sound("bees", at, 0.35f);
            return view;
        }

        static KitchenView Kitchen(FarmConfig config, Material soft, Villager teta)
        {
            var at = new Vector3(WorldBuilder.Kitchen.x, 0, WorldBuilder.Kitchen.y);
            var view = View<KitchenView>();
            var yard = new Yard("Kitchen", at, 205, "kitchen", "kitchen_site", new Vector3(3.4f, 2.2f, 2.4f), view, config, "kitchen", 3f);
            int slots = Slots(config, "kitchen");
            var pot = yard.Part("pot", -1.15f, 0.2f, 0.88f);
            view.lid = Place("pot_lid", pot.transform.position + Vector3.up * 0.3f, 0, 1, pot.transform).transform;
            view.fire = yard.Part("stove_fire", -1.15f, -0.27f, 0.22f).transform;
            view.waiting = yard.Parts(slots - 1, "olive_basket", i => new Vector3(-1.9f - i % 2 * 0.1f, -0.5f - i * 0.5f, 0), 0, 0.85f);
            view.finished = yard.Goods(slots, config.Workshop("kitchen").recipes.Select(r => r.output).ToArray(), i => new Vector3(0.65f + i % 3 * 0.44f, -0.5f + i / 3 * 0.36f, 0.79f), 0.85f);
            view.tiers = yard.Tiers(new Vector2(1.95f, 0.3f), new Vector2(0, 1.4f));
            view.steam = Smoke("Kitchen steam", yard.At(-1.15f, 0.2f, 1.3f), soft);
            var emission = view.steam.emission;
            emission.enabled = false;
            var main = view.steam.main;
            main.prewarm = false;
            view.sound = Sound("pot", at, 0.6f);
            view.cook = teta;
            Villager.Stop Go(float x, float z) => new Villager.Stop { position = new Vector3(x, 0, z), facing = 205 };
            var stove = yard.At(-1.0f, -0.85f, 0);
            teta.errand = new[] { Go(5.9f, 3.2f), Go(6.5f, 5.4f), Go(4.7f, 6.65f), new Villager.Stop { position = stove, act = Villager.Act.Work, facing = 25 } };
            return view;
        }

        static PantryView Pantry(FarmConfig config)
        {
            var at = new Vector3(WorldBuilder.Pantry.x, 0, WorldBuilder.Pantry.y);
            var view = View<PantryView>();
            var yard = new Yard("Pantry", at, 225, "pantry", "pantry_site", new Vector3(3.1f, 2.2f, 2.8f), view, config, "pantry", 3f);
            int slots = Slots(config, "pantry");
            var jars = config.Workshop("pantry").recipes.Select(r => r.output).ToArray();
            view.waiting = yard.Parts(slots - 1, "olive_basket", i => new Vector3(0.75f + i * 0.5f, -1.15f + i % 2 * 0.2f, 0), 0, 0.8f);
            view.finished = yard.Goods(slots, jars, i => new Vector3(-1.25f + i * 0.3f, -1.05f + i % 2 * 0.12f, 0.41f), 0.95f);
            view.jars = jars.Select(j => yard.Part(j, -1.75f, -1.1f, 0).transform).ToArray();
            view.tiers = yard.Tiers(new Vector2(-1.75f, 0.2f), new Vector2(0, 1.6f));
            return view;
        }

        static BusView Bus(FarmConfig config)
        {
            var view = new GameObject("Bus stop").AddComponent<BusView>();
            var corners = WorldBuilder.BusRoad;
            var road = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i + 1 < corners.Length; i++)
            {
                int steps = Mathf.RoundToInt(Vector2.Distance(corners[i], corners[i + 1]));
                for (int s = 0; s < steps; s++) { var p = Vector2.Lerp(corners[i], corners[i + 1], s / (float)steps); road.Add(new Vector3(p.x, WorldBuilder.Height(p.x, p.y), p.y)); }
            }
            view.road = road.ToArray();
            var at = road[0];
            view.transform.position = at;
            AddBox(view.gameObject, new Vector3(0, 1.1f, 0), new Vector3(3f, 2.2f, 2.6f));
            view.spot = MakeSpot(view.gameObject, Spot.Kind.Bus, 0, 3f);
            Place("bus_stop", at + new Vector3(-2.2f, 0, -1.7f), 215, 1, view.transform);
            view.bus = Place("bus", at, 0, 0.95f, view.transform).transform;
            view.crates = Enumerable.Range(0, config.bus.crates).Select(i =>
            {
                var c = Place("bus_crate", Vector3.zero, 0, 1.1f);
                c.transform.SetParent(view.bus, false);
                c.transform.localPosition = new Vector3(i % 2 * 0.6f - 0.3f, 2.25f, -0.2f - i / 2 * 0.65f);
                return c;
            }).ToArray();
            view.engine = Sound("engine", at, 0.5f);
            view.engine.transform.SetParent(view.bus, true);
            view.horn = Clip("horn");
            return view;
        }

        static void Strokable(Animal animal, FarmConfig config, string shop, int number, float radius)
        {
            var ball = animal.gameObject.AddComponent<SphereCollider>();
            ball.center = Vector3.up * radius;
            ball.radius = radius;
            MakeSpot(animal.gameObject, Spot.Kind.Animal, System.Array.FindIndex(config.workshops, w => w.id == shop), 1).who = number.ToString();
        }
    }
}
