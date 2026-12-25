using System;
using System.Linq;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>Weather, market, feasts, loom, valley, hill, dog and wedding.</summary>
    public static partial class SceneBuilder
    {
        static SkyView Sky(DayCycle day, CameraRig rig, Material soft)
        {
            var sky = new GameObject("Weather").AddComponent<SkyView>();
            sky.day = day; sky.rig = rig;
            ParticleSystem Fall(string name, Color color, float min, float max, float life, float rate, Vector3 speed, int most)
            {
                var p = Particles(name, new Vector3(0, 8, 0), soft, color, min, max, life, rate, new Vector3(30, 1, 30));
                p.transform.SetParent(sky.transform, false);
                var main = p.main; main.maxParticles = most;
                var move = p.velocityOverLifetime; move.enabled = true; move.space = ParticleSystemSimulationSpace.World;
                move.x = speed.x; move.y = speed.y; move.z = speed.z;
                var emission = p.emission; emission.enabled = false;
                Fade(p, 0.08f);
                return p;
            }
            sky.rain = Fall("Rain", new Color(0.80f, 0.88f, 1, 0.75f), 0.035f, 0.06f, 0.62f, 1100, new Vector3(-1.6f, -14, 0), 900);
            var noise = sky.rain.noise; noise.enabled = false;
            var drops = sky.rain.GetComponent<ParticleSystemRenderer>(); drops.renderMode = ParticleSystemRenderMode.Stretch; drops.velocityScale = 0.045f; drops.lengthScale = 1;
            sky.snow = Fall("Snow", new Color(1, 1, 1, 0.95f), 0.07f, 0.15f, 5.5f, 130, new Vector3(-0.5f, -1.5f, 0.1f), 900);
            sky.leaves = Fall("Leaves", Color.white, 0.1f, 0.2f, 6, 6, new Vector3(1.5f, -1.3f, 0.4f), 80);
            var leaf = sky.leaves.main; leaf.startColor = new ParticleSystem.MinMaxGradient(Hex("E08A2C"), Hex("B4531F"));
            sky.rainSound = Sound("rain", Vector3.zero, 0.5f); sky.windSound = Sound("wind", Vector3.zero, 0.4f);
            foreach (var s in new[] { sky.rainSound, sky.windSound }) { s.transform.SetParent(sky.transform, false); s.GetComponent<AudioSource>().spatialBlend = 0; }
            GameObject[] Fields(string name) => GameObject.Find("World").transform.Cast<Transform>().Where(t => t.name.StartsWith(name + " field")).Select(t => t.gameObject).ToArray();
            sky.poppies = Fields("poppy"); sky.daisies = Fields("daisy");
            return sky;
        }

        static MarketView Market()
        {
            var at = Ground(WorldBuilder.Market);
            var go = new GameObject("Friday market");
            go.transform.position = at;
            AddBox(go, new Vector3(0, 1.1f, 0), new Vector3(3.4f, 2.2f, 3.2f));
            var view = new MarketView { spot = MakeSpot(go, Spot.Kind.Market, 0, 3.2f) };
            view.open = Place("market", at, 215, 1, go.transform);
            view.closed = Place("market_closed", at, 215, 1, go.transform);
            view.open.SetActive(false);
            return view;
        }

        static FeastView Feasts(Material soft)
        {
            GameObject[] Hang(string model) => new[] { (0.4f, 3.45f, 200f), (10.9f, 9.7f, 208f) }.Select(p => { var g = Place(model, new Vector3(p.Item1, 0, p.Item2), p.Item3); g.SetActive(false); return g; }).ToArray();
            var at = Ground(WorldBuilder.Cannon);
            var cannon = Place("cannon", at, 150, 1.15f);
            AddBox(cannon, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1, 1.8f));
            var view = new FeastView { ramadan = Hang("feast_ramadan"), eid = Hang("feast_eid"), cannon = MakeSpot(cannon, Spot.Kind.Cannon, 0, 1.8f), shot = Clip("cannon") };
            view.smoke = Burst("Cannon smoke", soft, new Color(0.95f, 0.93f, 0.9f, 0.7f), 0.4f, 1.1f, 5);
            var main = view.smoke.main; main.gravityModifier = -0.05f; main.startLifetime = 2.2f;
            view.smoke.transform.position = cannon.transform.TransformPoint(new Vector3(0, 0.95f, 1.0f));
            cannon.SetActive(false);
            return view;
        }

        static YardPet Dog(CustomerLine line)
        {
            var pet = new GameObject("Dog").AddComponent<YardPet>();
            var at = Ground(WorldBuilder.Dog);
            var root = new GameObject("Farm dog").transform;
            var body = Place("dog_body", Vector3.zero, 0, 1, root).transform;
            var a = root.gameObject.AddComponent<Animal>();
            a.head = Place("dog_head", new Vector3(0, 0.6f, 0.27f), 0, 1, body).transform;
            pet.tail = Place("dog_tail", new Vector3(0, 0.45f, -0.36f), 0, 1, body).transform;
            a.legs = new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }.Select(l => Place("dog_leg", new Vector3(l.Item1 * 0.09f, 0.28f, l.Item2 * 0.19f), 0, 1, root).transform).ToArray();
            a.radius = 0.6f; a.speed = 0.6f; a.fastSpeed = 2.4f;
            var ball = root.gameObject.AddComponent<SphereCollider>();
            ball.center = Vector3.up * 0.4f; ball.radius = 0.45f;
            MakeSpot(root.gameObject, Spot.Kind.Pet, 0, 1.2f).who = "dog";
            root.SetPositionAndRotation(at, Quaternion.Euler(0, 215, 0));
            root.SetParent(pet.transform, true);
            var greet = new GameObject("Greeting").transform;
            greet.SetPositionAndRotation(new Vector3(-7.7f, 0, -0.7f), Quaternion.Euler(0, 10, 0));
            greet.SetParent(pet.transform, true);
            pet.animal = a; pet.greet = greet; pet.line = line; pet.bark = Clip("bark");
            return pet;
        }

        static LoomView Loom(FarmConfig config)
        {
            var view = View<LoomView>();
            var yard = new Yard("Loom", Ground(WorldBuilder.Loom), 210, "loom", "loom_site", new Vector3(3.6f, 2, 2.4f), view, config, "loom", 2.9f);
            int slots = Slots(config, "loom");
            view.cloth = yard.Part("loom_cloth", 0, -0.05f, 0.82f).transform;
            view.shuttle = yard.Part("loom_shuttle", 0, -0.4f, 0.87f).transform;
            view.waiting = yard.Parts(slots - 1, "wool", i => new Vector3(-1.7f - i % 2 * 0.1f, -0.9f + i * 0.45f, 0), 0, 0.95f);
            view.finished = yard.Goods(slots, new[] { "cushion", "rug" }, i => new Vector3(-0.9f + i * 0.5f, -1.65f - i % 2 * 0.12f, 0), 0.8f);
            view.tiers = yard.Tiers(new Vector2(1.95f, 0.5f), new Vector2(0, 1.35f));
            view.sound = Sound("loom", yard.go.transform.position, 0.4f);
            return view;
        }

        static PondView Pond(FarmConfig config, Material soft)
        {
            var view = View<PondView>();
            var yard = new Yard("Pond", Ground(WorldBuilder.Pond), 215, "pond", "pond_site", new Vector3(4.2f, 0.7f, 4.2f), view, config, "pond", 1.9f);
            int slots = Slots(config, "pond");
            view.rod = yard.Part("rod", 0.2f, -0.75f, 0.15f).transform;
            view.bobber = yard.Part("fish_float", 0.2f, 0.25f, 0.06f).transform;
            view.fish = yard.Part("fish_jump", 0, 0, 0).transform;
            view.drops = Burst("Pond drops", soft, new Color(0.7f, 0.88f, 0.96f, 0.9f), 0.04f, 0.1f, 2);
            view.splash = Clip("splash");
            view.waiting = yard.Parts(slots - 1, "bread_stack", i => new Vector3(0.75f + i * 0.4f, -2.85f + i * i * 0.05f, 0), 0, 0.8f);
            view.finished = yard.Goods(slots, new[] { "fish" }, i => new Vector3(-0.75f - i * 0.48f, -2.85f + i * i * 0.07f, 0), 0.9f);
            view.tiers = yard.Tiers(new Vector2(2.7f, 0.2f), new Vector2(0, 2.8f));
            view.sound = Sound("water", yard.go.transform.position, 0.3f);
            // The spring comes down two walls of the valley and runs through the grass into the pond.
            var falls = WorldBuilder.Falls();
            for (int i = 0; i < 2; i++) Place(i == 0 ? "fall_top" : "fall", falls[i].at, Quaternion.LookRotation(falls[i].face).eulerAngles.y, 1.06f, yard.built.transform);
            Brook(falls[0].at + falls[0].face * 0.95f, falls[1].at - falls[1].face * 0.3f, 2, yard.built.transform);
            var middle = yard.built.transform.position;
            Brook(falls[1].at + falls[1].face * 1.05f, middle + (falls[1].at - middle).normalized * 2.3f, 3, yard.built.transform);
            return view;
        }

        /// <summary>Running water from one place to another, on the ground.</summary>
        static void Brook(Vector3 from, Vector3 to, int pieces, Transform parent)
        {
            for (int i = 0; i < pieces; i++)
            {
                Vector3 On(float t) { var p = Vector3.Lerp(from, to, t); return Ground(new Vector2(p.x, p.z)); }
                Vector3 a = On(i / (float)pieces), b = On((i + 1f) / pieces);
                var piece = new GameObject("Brook").transform;
                Place("brook", Vector3.zero, 0, 1, piece);
                piece.SetPositionAndRotation((a + b) / 2 + Vector3.up * 0.05f, Quaternion.LookRotation(b - a));
                piece.localScale = new Vector3(1, 1, Vector3.Distance(a, b) / 2 * 1.04f);
                piece.SetParent(parent, true);
            }
        }

        static SheepView Goats(FarmConfig config)
        {
            var pen = View<SheepView>();
            var yard = new Yard("Goats", Ground(WorldBuilder.Goats), 205, "pen", "pen_site", new Vector3(3.7f, 1.6f, 3.1f), pen, config, "goats", 2.4f);
            int slots = Slots(config, "goats");
            pen.waiting = yard.Parts(slots - 1, "feed_sack", i => new Vector3(2.45f, -0.8f + i * 0.55f, 0), 0, 0.85f);
            pen.finished = yard.Goods(slots, new[] { "goatmilk" }, i => new Vector3(-1.85f + i * 0.42f, -2.05f, 0), 1.1f);
            pen.tiers = yard.Tiers(new Vector2(1.5f, -2.1f), new Vector2(0, 1.85f));
            pen.feed = yard.Part("pen_feed", -0.9f, -0.72f, 0.36f);
            pen.troughs = Enumerable.Range(0, 3).Select(i => yard.Mark(-1.45f + i * 0.55f, -0.2f, 0)).ToArray();
            pen.wool = new Transform[0];
            pen.sheep = Enumerable.Range(0, 3).Select(i =>
            {
                var root = new GameObject("Goat").transform;
                var body = Place("goat_body", Vector3.zero, 0, 1, root).transform;
                var a = root.gameObject.AddComponent<Animal>();
                a.head = Place("goat_head", new Vector3(0, 0.68f, 0.3f), 0, 1, body).transform;
                a.legs = new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }.Select(l => Place("sheep_leg", new Vector3(l.Item1 * 0.1f, 0.3f, l.Item2 * 0.2f), 0, 1.15f, root).transform).ToArray();
                a.voice = Clip("goat"); a.voiceVolume = 0.4f;
                Strokable(a, config, "goats", i, 0.42f);
                a.radius = 0.5f; a.speed = 0.6f; a.fastSpeed = 1.3f;
                root.localScale = Vector3.one * (0.9f + i * 0.08f);
                root.SetPositionAndRotation(yard.At(new[] { 0.35f, 1.3f, 0.9f }[i], new[] { -0.75f, -0.6f, 0.6f }[i], 0), Quaternion.Euler(0, 160 + i * 70, 0));
                root.gameObject.SetActive(false);
                return a;
            }).ToArray();
            return pen;
        }

        /// <summary>The wedding is prepared around the finished square, which passes its taps on.</summary>
        static PlaceView Wedding(int index, DayCycle day)
        {
            var c = WorldBuilder.Village[4];
            var at = new Vector3(c.x, 0, c.y);
            var go = new GameObject("Place wedding");
            go.transform.position = at;
            var view = go.AddComponent<PlaceView>();
            view.spot = MakeSpot(go, Spot.Kind.Place, index, 3.8f);
            GameObject Group(params string[] models)
            {
                var g = new GameObject("Wedding").transform;
                g.position = at;
                foreach (var m in models) Place(m, at, 215, 1, g);
                g.SetParent(go.transform, true);
                return g.gameObject;
            }
            view.site = new Swap { before = Group(), after = Group("wedding_tables", "wedding_lights", "wedding_seat") };
            view.works = new[] { Group("wedding_tables"), Group("wedding_lights") };
            view.life = new GameObject[0];
            view.day = day; view.lamp = 15; view.reach = 7;
            return view;
        }

        static WeddingParty Party(Material glow)
        {
            var c = WorldBuilder.Village[4];
            var party = new GameObject("Dabke").AddComponent<WeddingParty>();
            party.transform.SetPositionAndRotation(new Vector3(c.x, 0, c.y), Quaternion.Euler(0, 215, 0));
            party.dancers = new[] { "abusaleem", "umkhaled", "groom", "bride", "mukhtar", "layla", "sameer" }.Select(n =>
            {
                var d = Figure<Dancer>(n, 1.05f, false);
                d.transform.SetParent(party.transform, false);
                d.gameObject.SetActive(false);
                return d;
            }).ToArray();
            party.music = Sound("dabke", party.transform.position, 0.8f);
            party.sparks = Burst("Party sparks", glow, Color.white, 0.07f, 0.2f, 4);
            var main = party.sparks.main; main.startColor = new ParticleSystem.MinMaxGradient(Hex("FFD24A"), Hex("FF5C8A")); main.gravityModifier = 0.5f; main.startLifetime = 1.3f;
            var shape = party.sparks.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.1f;
            return party;
        }
    }
}
