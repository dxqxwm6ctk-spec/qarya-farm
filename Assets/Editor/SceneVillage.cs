using System;
using System.Linq;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>The village square with its ruins, the homes of the customers, the family house and the ground for decorations.</summary>
    public static partial class SceneBuilder
    {
        static readonly (string id, string ruin, float yaw, float scale, int lamp, float reach)[] Sites =
        {
            ("spring", "spring_site", 200, 1f, -1, 0), ("shop", "ruin", 240, 1f, 8, 4.5f), ("school", "ruin", 225, 1.1f, 9, 5), ("madafa", "ruin", 205, 1.05f, 10, 4.5f), ("square", "square_site", 215, 1f, 11, 5.5f), ("wedding", "", 215, 1f, 15, 7)
        };

        static PlaceView[] Ruins(FarmConfig config, DayCycle day) => Sites.Select(site =>
        {
            int index = Array.FindIndex(config.places, p => p.id == site.id);
            if (site.id == "wedding") return Wedding(index, day);
            var c = WorldBuilder.Village[index];
            var at = new Vector3(c.x, 0, c.y);
            var go = new GameObject($"Place {site.id}");
            go.transform.position = at;
            bool square = site.id == "square";
            AddBox(go, new Vector3(0, square ? 0.7f : 1.1f, 0), square ? new Vector3(2.4f, 1.4f, 2.4f) : new Vector3(3.2f, 2.2f, 2.8f));
            var view = go.AddComponent<PlaceView>();
            view.spot = MakeSpot(go, Spot.Kind.Place, index, square ? 3.6f : 3);
            view.site = new Swap { before = Place(site.ruin, at, site.yaw, site.scale, go.transform), after = Place(site.id, at, site.yaw, site.scale, go.transform) };
            var front = Quaternion.Euler(0, site.yaw, 0);
            view.works = new[] { Place("materials", at + front * new Vector3(square ? 2.2f : 0.4f, 0, 2.3f), site.yaw + 8, 0.9f, go.transform), Place("scaffold", at + front * new Vector3(0, 0, square ? 0.4f : 0.2f), site.yaw, 0.95f, go.transform) };
            view.day = day; view.lamp = site.lamp; view.reach = site.reach;
            Villager Who(string name, float scale, params Villager.Stop[] stops)
            {
                for (int i = 0; i < stops.Length; i++) { stops[i].position = at + front * stops[i].position; stops[i].facing += site.yaw; }
                var p = Person(name, scale, false, stops);
                p.stopSeconds = name.StartsWith("kid") ? 2.5f : 6;
                if (name.StartsWith("kid")) p.speed = 1.5f;
                p.gameObject.SetActive(false);
                return p;
            }
            Villager.Stop At(float x, float z, Villager.Act act = Villager.Act.Look, float turn = 0) => new Villager.Stop { position = new Vector3(x, 0, z), act = act, facing = turn };
            view.life = (site.id switch
            {
                "spring" => new[] { Who("kid_b", 0.78f, At(0.6f, 1.75f, Villager.Act.Work, 180), At(2.2f, 2.0f), At(-1.9f, 1.8f, Villager.Act.Wave)) },
                "shop" => new[] { Who("hani", 1.08f, At(2.5f, 1.4f, Villager.Act.Wave), At(0.2f, 2.35f, Villager.Act.Work, 180)) },
                "school" => new[] { Who("kid_a", 0.8f, At(-1.6f, 2.0f, Villager.Act.Wave), At(1.8f, 2.6f), At(0, 1.9f)), Who("kid_b", 0.74f, At(0.4f, 2.8f), At(-2.2f, 2.8f, Villager.Act.Wave)) },
                "madafa" => new[] { Who("elder", 1.06f, At(0.9f, 1.9f, Villager.Act.Wave), At(-1.1f, 0.6f, Villager.Act.Work, 90)) },
                _ => new[] { Who("bride", 1.0f, At(-2.0f, 1.6f, Villager.Act.Wave), At(2.0f, 1.7f)), Who("groom", 1.06f, At(1.9f, -0.4f, Villager.Act.Look), At(1.4f, 2.1f, Villager.Act.Wave)), Who("kid_a", 0.78f, At(0, 2.3f), At(-2.3f, 0.4f), At(-1.5f, 2.6f, Villager.Act.Wave)) },
            }).Select(p => p.gameObject).ToArray();
            return view;
        }).ToArray();

        static Transform[] Homes(FarmConfig config) => config.customers.Select((c, i) =>
        {
            var home = Place($"home_{c.id}", WorldBuilder.HomePlace(i), WorldBuilder.HomeSpots[i].z, 1.05f);
            AddBox(home, new Vector3(0, 1.3f, 0), new Vector3(3.8f, 2.6f, 3.4f));
            MakeSpot(home, Spot.Kind.Home, i, 3.4f);
            return home.transform;
        }).ToArray();

        static HouseView FamilyHouse()
        {
            var at = new Vector3(0.5f, 0, 5.2f);
            var go = new GameObject("Family house");
            go.transform.position = at;
            AddBox(go, new Vector3(0, 1.3f, 0), new Vector3(3.5f, 2.6f, 2.9f));
            MakeSpot(go, Spot.Kind.House, 0, 4);
            var view = go.AddComponent<HouseView>();
            GameObject On(string model) => Place(model, at, 180, 1, go.transform);
            view.colours = new[] { "house", "house_1", "house_2", "house_3", "house_4" }.Select(On).ToArray();
            for (int i = 1; i < view.colours.Length; i++) view.colours[i].SetActive(false);
            view.worn = On("house_worn");
            view.parts = new[] { "house_up2", "house_up3", "house_up4" }.Select(On).ToArray();
            foreach (var p in view.parts) p.SetActive(false);
            return view;
        }

        static DecorYard DecorGround(FarmConfig config)
        {
            var yard = new GameObject("Decorations").AddComponent<DecorYard>();
            yard.models = config.decor.Select(d => Model(d.id switch { "fence" => "fence", "lantern" => "lantern", _ => "decor_" + d.id })).ToArray();
            GameObject Ring(string name) { var r = Place(name, Vector3.zero, 0, 1, yard.transform); r.SetActive(false); return r; }
            yard.ringOk = Ring("ring_ok"); yard.ringBad = Ring("ring_bad");
            var cover = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.name.EndsWith(" field")).OrderBy(f => f.name).ToArray();
            yard.cover = cover;
            yard.coverSize = cover.Select(f => Model(f.name.Split(' ')[0]).GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount).ToArray();
            yard.corner = new Vector2(-21, -13);
            yard.columns = 84;
            var trees = GameObject.Find("World").transform.Cast<Transform>().Where(t => t.name.StartsWith("olive") || t.name.StartsWith("cypress")).Select(t => t.position).ToArray();
            yard.free = Enumerable.Range(0, yard.columns * 70).Select(i =>
            {
                float x = yard.corner.x + (i % yard.columns + 0.5f) * yard.cell, z = yard.corner.y + (i / yard.columns + 0.5f) * yard.cell;
                return (byte)(WorldBuilder.OpenGround(x, z) && trees.All(t => Vector2.Distance(new Vector2(t.x, t.z), new Vector2(x, z)) > 0.9f) ? 1 : 0);
            }).ToArray();
            return yard;
        }
    }
}
