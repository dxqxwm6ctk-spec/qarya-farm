#if DEVELOPMENT_BUILD || STORE_SHOTS
using System.Collections;
using System.Linq;
using UnityEngine;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Qarya
{
    /// <summary>Seasons, weather, market, feasts, pets, far areas, loom, greenhouse, wedding and small games.</summary>
    public partial class AutoTest
    {
        /// <summary>Pictures of a finished farm without any buttons, to judge the art by.</summary>
        IEnumerator Look()
        {
            yield return SkipIntro();
            Grant(30, 500_000);
            State.store = game.config.stores.Length - 1;
            foreach (var w in State.workshops) w.owned = true;
            foreach (var t in State.trees) t.owned = true;
            foreach (var l in game.config.lands) State.lands.Add(l.id);
            foreach (var p in game.config.places.Take(5)) while (!game.Farm.Restored(p.id)) { foreach (var i in p.steps[game.Farm.PlaceStep(p)].items) Give(i.id, i.count); if (!game.Farm.Restore(p)) break; }
            for (int i = 0; i < 22; i++) game.Farm.Plant(i, game.config.crops[i % game.config.crops.Length].id);
            Wait(400);
            game.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.opacity = 0;
            yield return new WaitForSeconds(3);
            foreach (var (name, time) in new[] { ("dawn", 0.02f), ("day", 0.25f), ("sunset", 0.58f), ("night", 0.78f) })
            {
                day.time = time;
                yield return LookAt(new Vector3(1.1f, 0, 1.3f));
                yield return new WaitForSeconds(0.4f);
                yield return Shot($"look_1_{name}");
            }
            day.time = 0.1f;
            yield return LookAt(new Vector3(13, 0, 14));
            yield return Shot("look_2_village");
            foreach (var (name, at, from) in new[]
            {
                ("valley", View("pond").transform.position + new Vector3(1.5f, 1.2f, 1.5f), new Vector3(-7.5f, 3.6f, -9.5f)), ("spring", View("pond").transform.position + new Vector3(4, 0.8f, 1.6f), new Vector3(-4.6f, 2.0f, -4.6f)),
                ("hill", View("goats").transform.position + new Vector3(0.6f, 0, -1), new Vector3(-5.5f, 2.6f, -10)), ("square", new Vector3(12.8f, 1.6f, 13), new Vector3(-6.5f, 2.8f, -8.5f)),
                ("house", new Vector3(0.5f, 1.5f, 5.2f), new Vector3(-4.6f, 3.0f, -7.2f)), ("field", new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-4, 2.6f, -5.6f)),
                ("press", View("press").transform.position + Vector3.up, new Vector3(-4, 3.2f, -6)), ("coop", View("coop").transform.position + Vector3.up * 0.5f, new Vector3(-2.6f, 2.4f, -4.2f)),
                ("jiddo", game.juice.villagers[0].transform.position + Vector3.up * 0.9f, Quaternion.Euler(0, 25, 0) * game.juice.villagers[0].transform.forward * 3 + Vector3.up * 0.8f),
                ("teta", game.juice.villagers[1].transform.position + Vector3.up * 0.9f, Quaternion.Euler(0, -25, 0) * game.juice.villagers[1].transform.forward * 3 + Vector3.up * 0.8f),
                ("dog", game.dog.animal.transform.position + Vector3.up * 0.4f, Quaternion.Euler(0, 40, 0) * game.dog.animal.transform.forward * 2 + Vector3.up * 0.8f),
                ("sheep", View("sheep").transform.position + Vector3.up * 0.5f, new Vector3(-2.6f, 2.4f, -4.2f)), ("cat", View("oven").transform.position + Vector3.up * 0.7f, new Vector3(-2.4f, 2.2f, -2.8f))
            }) yield return CloseUp($"look_3_{name}", at, from);
            float frames = Time.frameCount, start = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(3);
            Debug.Log($"AUTOTEST info: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - start):0} fps with everything built");
        }

        /// <summary>The realistic pieces up close, at work, in every light.</summary>
        IEnumerator Realistic()
        {
            yield return SkipIntro();
            Grant(30, 500_000);
            foreach (var w in State.workshops) w.owned = true;
            Give("olive", 8);
            var press = Shop("press");
            press.Start(press.Def.recipes[0]);
            game.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.opacity = 0;
            yield return new WaitForSeconds(4);
            var at = View("press").transform.position + Vector3.up * 0.8f;
            foreach (var (name, time) in new[] { ("morning", 0.1f), ("sunset", 0.58f), ("night", 0.78f) })
            {
                day.time = time; yield return new WaitForSeconds(0.6f);
                yield return CloseUp($"real_press_{name}", at + Vector3.up * 0.2f, new Vector3(-4, 3.2f, -6));
            }
            day.time = 0.1f; yield return new WaitForSeconds(0.6f);
            yield return CloseUp("real_press_near", at, new Vector3(-1.7f, 1.5f, -2.6f));
            var beast = ((PressView)View("press")).beast;
            yield return CloseUp("real_donkey", beast.position + Vector3.up * 0.95f, beast.rotation * new Vector3(-2.2f, 0.7f, 2.4f));
            yield return CloseUp("real_meadow", new Vector3(4.6f, 0.2f, -3.6f), new Vector3(-1.5f, 1.6f, -3.2f));
            yield return CloseUp("real_press_high", at, new Vector3(-6.5f, 8, -9));
            float frames = Time.frameCount, start = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(3);
            Debug.Log($"AUTOTEST info: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - start):0} fps");
        }

        /// <summary>The donkey from all sides, grazing and at work, and its walk frame by frame.</summary>
        IEnumerator DonkeyShow()
        {
            yield return SkipIntro();
            Grant(30, 500_000);
            foreach (var w in State.workshops) w.owned = true;
            game.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.opacity = 0;
            day.time = 0.1f;
            var press = (PressView)View("press");
            var beast = press.beast;
            IEnumerator From(string name, Vector3 eye, Vector3 at) => CloseUp("donkey_" + name, beast.TransformPoint(at), beast.rotation * eye);
            for (float t = 0; t < 25 && (press.Harnessed || Vector3.Distance(beast.position, press.pasture) > 0.9f); t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2.5f);
            yield return From("graze", new Vector3(-3.0f, 0.7f, 1.6f), new Vector3(0, 0.6f, 0.2f));
            State.donkeyName = "أبو صابر";
            yield return DonkeyTalks("donkey_talk_free", 80);
            Give("olive", 8);
            Shop("press").Start(Shop("press").Def.recipes[0]);
            for (float t = 0; t < 20 && !press.Harnessed; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2);
            yield return DonkeyTalks("donkey_talk_mill", 80);
            yield return From("side", new Vector3(-3.5f, 0.2f, 0.1f), new Vector3(0, 0.8f, 0.12f));
            yield return From("quarter", new Vector3(-2.3f, 0.7f, 2.5f), new Vector3(0, 0.8f, 0.1f));
            yield return From("front", new Vector3(-0.7f, 0.3f, 3.4f), new Vector3(0, 0.8f, 0.2f));
            yield return From("back", new Vector3(-2.2f, 0.9f, -2.7f), new Vector3(0, 0.75f, 0));
            yield return From("head", new Vector3(-1.35f, 0.15f, 1.05f), new Vector3(0, 1.2f, 0.62f));
            // One whole round of the mill.
            yield return Film("donkey_mill", press.transform, Quaternion.Inverse(press.transform.rotation) * new Vector3(-3.6f, 1.9f, -5.6f), 0.7f, 132, 0.08f);
            State.donkey = 3; press.Refresh(game.Farm);
            yield return From("dressed", new Vector3(-2.3f, 0.7f, 2.5f), new Vector3(0, 0.8f, 0.1f));

            // The same in the open, with the sun over the shoulder of the camera. The mill goes on with nobody at the beam.
            State.donkey = 0; press.Refresh(game.Farm);
            var rig = press.rig;
            var nobody = new GameObject("Nobody");
            nobody.SetActive(false);
            press.beast = nobody.transform; press.rig = nobody.AddComponent<DonkeyRig>();
            rig.eat = 0;
            var things = FindObjectsByType<Renderer>().Where(r => r.enabled && r.bounds.size.x < 12 && r.bounds.size.z < 12 && !r.transform.IsChildOf(beast)).Select(r => r.bounds).ToArray();
            float Room(Vector3 p) => things.Min(b => Vector3.Distance(p, b.ClosestPoint(p)));
            var spots = from x in Enumerable.Range(-12, 36) from z in Enumerable.Range(-13, 26) select new Vector3(x, 0.5f, z);
            var open = spots.OrderByDescending(Room).First();
            var sun = -RenderSettings.sun.transform.forward;
            float yaw = Mathf.Atan2(sun.x, sun.z) * Mathf.Rad2Deg + 43 - 30;
            Debug.Log($"AUTOTEST info: open spot {open}, {Room(open):0.0} m to the next thing");
            beast.SetPositionAndRotation(new Vector3(open.x, 0, open.z), Quaternion.Euler(0, yaw, 0));
            yield return new WaitForSeconds(1.5f);
            yield return From("open_side", new Vector3(-4.0f, 0.15f, 0.12f), new Vector3(0, 0.76f, 0.12f));
            yield return From("open_quarter", new Vector3(-2.5f, 0.6f, 2.8f), new Vector3(0, 0.78f, 0.1f));
            yield return From("open_front", new Vector3(-0.5f, 0.3f, 3.9f), new Vector3(0, 0.8f, 0.2f));
            yield return From("open_back", new Vector3(-2.4f, 0.8f, -3.0f), new Vector3(0, 0.72f, 0));
            yield return From("open_head", new Vector3(-1.45f, 0.1f, 1.15f), new Vector3(0, 1.2f, 0.62f));
            Vector3 start = beast.position - beast.forward * 1.6f;
            beast.position = start;
            float walked = 0;
            IEnumerator Go() { while (true) { walked += Time.deltaTime * 1.1f; beast.position = start + beast.forward * walked; yield return null; } }
            var going = StartCoroutine(Go());
            yield return new WaitForSeconds(0.8f);
            yield return Film("donkey_open_walk", beast, new Vector3(-4.0f, 0.15f, 0.12f), 0.76f, 44, 0.04f);
            StopCoroutine(going);
            rig.eat = 1;
            yield return new WaitForSeconds(3);
            yield return From("open_graze", new Vector3(-3.4f, 0.3f, 1.4f), new Vector3(0, 0.55f, 0.25f));
            yield return Film("donkey_open_graze", beast, new Vector3(-3.2f, 0.4f, 2.0f), 0.55f, 40, 0.08f);
        }

        /// <summary>A tap on the donkey: it stops, looks at the player and speaks, and its mouth follows the letters.</summary>
        IEnumerator DonkeyTalks(string name, int count)
        {
            var press = (PressView)View("press");
            var ui = game.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            ui.style.opacity = 1;
            yield return LookAt(press.beast.position);
            yield return Tap(Over(press.beast, 0.9f));
            Check($"{name}: a tap makes the donkey speak", game.hud.Talking && game.hud.Line.who == "donkey" && press.rig.Speaking);
            var stood = press.beast.position;
            float open = 0, shut = 99;
            Time.captureDeltaTime = 0.05f;
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"{name}_{i:00}.png"));
                yield return null;
                if (i == 16) stood = press.beast.position;   // the stone takes a moment to come to rest
                if (i > 10 && press.rig.Speaking) { open = Mathf.Max(open, press.rig.Gape); shut = Mathf.Min(shut, press.rig.Gape); }
            }
            Time.captureDeltaTime = 0;
            Check($"{name}: its mouth opens and shuts ({shut:0.0} to {open:0.0} degrees)", open > 3.5f && shut < 1.5f);
            Check($"{name}: it stands still while it speaks", Vector3.Distance(stood, press.beast.position) < 0.03f);
            for (float t = 0; t < 8 && press.rig.Speaking; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.4f);
            Check($"{name}: then the mouth is shut", press.rig.Gape < 0.3f);
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.4f);
            Check($"{name}: and its window opens", game.hud.PanelOpen && !game.hud.Talking);
            yield return Click("close");
            ui.style.opacity = 0;
            for (float t = 0; t < 3 && game.rig.InMoment; t += Time.deltaTime) yield return null;
        }

        /// <summary>Every frame of a short while as pictures, looking at something that moves.</summary>
        IEnumerator Film(string name, Transform of, Vector3 eye, float height, int count, float step)
        {
            game.rig.enabled = false;
            game.cam.fieldOfView = 34;
            Time.captureDeltaTime = step;
            for (int i = 0; i < count; i++)
            {
                yield return null;
                var at = of.position + Vector3.up * height;
                game.cam.transform.position = at + of.rotation * eye;
                game.cam.transform.LookAt(at);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"{name}_{i:00}.png"));
            }
            Time.captureDeltaTime = 0;
            game.rig.enabled = true;
            yield return Frames();
        }

        /// <summary>The year, the calendar, the market and the feasts.</summary>
        IEnumerator Year()
        {
            yield return SkipIntro();
            Grant(30, 500_000);
            State.store = game.config.stores.Length - 1;
            foreach (var w in State.workshops) w.owned = true;
            foreach (var t in State.trees) t.owned = true;
            foreach (var l in game.config.lands.Take(3)) State.lands.Add(l.id);
            for (int i = 0; i < 18; i++) game.Farm.Plant(i, game.config.crops[i % game.config.crops.Length].id);
            Wait(60);
            day.time = 0.25f;
            foreach (var season in new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter })
            {
                game.Farm.Begin(season);
                yield return new WaitForSeconds(4.5f);
                Check($"{season} shows its flowers", game.sky.poppies.All(p => p.activeSelf == (season == Season.Spring)));
                yield return Shot($"world_1_{season}");
            }
            FarmLogic.Fixed = Weather.Snow;
            yield return new WaitForSeconds(5);
            yield return Shot("world_2_snow");
            FarmLogic.Fixed = Weather.Rain;
            game.Farm.Begin(Season.Spring);
            game.Farm.Harvest(0);
            State.plots[1].cropId = ""; game.Farm.Plant(1, "watermelon");
            yield return new WaitForSeconds(5);
            Check("rain waters the field, umbrellas are up", State.plots[1].watered && SkyView.Raining && game.juice.villagers.All(v => v.umbrella.activeSelf));
            yield return Shot("world_3_rain");
            yield return CloseUp("world_3_umbrella", game.juice.villagers[0].transform.position + Vector3.up, new Vector3(-3.5f, 2.6f, -4));
            FarmLogic.Fixed = Weather.Wind;
            yield return new WaitForSeconds(2);
            FarmLogic.Fixed = Weather.Sun;
            yield return new WaitForSeconds(3);
            Check("umbrellas go away", game.juice.villagers.All(v => !v.umbrella.activeSelf));
            yield return Click("calendar");
            yield return new WaitForSeconds(0.4f);
            Check("the calendar opens", game.hud.PanelOpen);
            yield return Shot("world_4_calendar");
            yield return Click("close");

            // The dog and the cat.
            var dogSpot = game.dog.animal.transform;
            yield return LookAt(dogSpot.position);
            yield return Tap(Over(dogSpot, 0.4f));
            Check("the dog is stroked", game.Farm.PetPoints("dog") > 0);
            yield return CloseUp("world_5_dog", dogSpot.position + Vector3.up * 0.4f, new Vector3(-2, 1.6f, -2.4f));
            var oven = (OvenView)View("oven");
            Give("wheat", 40);
            Shop("oven").Start(Shop("oven").Def.recipes[0]);
            yield return new WaitForSeconds(1);
            yield return LookAt(oven.transform.position);
            Check("the cat sleeps on the warm oven", oven.catAsleep.activeInHierarchy);
            yield return Tap(Over(oven.catAsleep.transform, 0.18f));
            Check("the cat is stroked", game.Farm.PetPoints("cat") > 0);
            if (game.hud.PanelOpen) yield return Click("close");
            yield return CloseUp("world_5_cat", oven.transform.position + Vector3.up * 0.9f, new Vector3(-2.6f, 2.4f, -3));

            // The Friday market.
            Wait(((int)System.DayOfWeek.Friday - (int)game.Farm.Today.DayOfWeek + 7) % 7 * 86400f);
            yield return new WaitForSeconds(0.5f);
            Check("the market opens on Friday", game.market.open.activeSelf && game.Farm.Market.wanted != "");
            Give(game.Farm.Market.wanted, 3);
            int coins = State.coins, price = game.Farm.WantedPrice;
            var stand = game.market.spot.transform;
            yield return LookAt(stand.position);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("world_6_market");
            yield return Tap(Over(stand, 1));
            yield return Click("market-sell");
            Check("the wanted goods pay double", State.coins >= coins + 3 * price && State.market.sold >= 3);
            yield return Click("market-buy");
            Check("the cheap goods can be bought", State.market.bought == 1);
            yield return Shot("world_6_market_window");
            yield return Click("close");

            // Ramadan and Eid.
            FarmLogic.FixedFeast = Feast.Ramadan;
            yield return new WaitForSeconds(0.5f);
            yield return SeeScenes();
            Check("lanterns hang and the cannon stands", game.feast.ramadan.All(g => g.activeSelf) && game.feast.cannon.gameObject.activeSelf);
            yield return LookAt(new Vector3(8, 0, 8.5f));
            day.time = 0.655f;
            float wait = 0;
            while (State.iftarDay < 0 && wait < 15) { wait += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.25f);
            yield return Shot("world_7_ramadan");
            Check("the cannon fires at sunset and the neighbours send qatayef", State.iftarDay > 0 && game.Farm.StockOf("qatayef") > 0);
            yield return LookAt(new Vector3(1.1f, 0, 3));
            yield return Shot("world_7_ramadan_farm");
            game.hud.OpenWorkshop(System.Array.FindIndex(game.config.workshops, w => w.id == "oven"));
            yield return Click("recipe-qatayef");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("world_7_qatayef");
            yield return Click("close");
            day.time = 0.25f;
            FarmLogic.FixedFeast = Feast.Eid;
            yield return new WaitForSeconds(0.5f);
            yield return SeeScenes();
            yield return LookAt(new Vector3(17, 0, 15));
            yield return Shot("world_8_eid");
            coins = State.coins;
            yield return Tap(Over(game.homes[3], 1.5f));
            Check("a neighbour gives money for Eid", State.coins >= coins + 450 && State.eidiya.Count == 1);
            yield return SeeScenes();
            yield return LookAt(new Vector3(1.1f, 0, 3));
            yield return Shot("world_8_eid_farm");
            FarmLogic.FixedFeast = Feast.None;
            yield return null;
            Check("the feast is put away", game.feast.eid.All(g => !g.activeSelf));
            int day0 = State.iftarDay;
            yield return Reopen();
            Check("the year is saved", State.iftarDay == day0 && State.eidiya.Count == 1 && State.market.bought == 1);
        }

        /// <summary>Loom, greenhouse, valley, hill, the wedding and the small games.</summary>
        IEnumerator Far()
        {
            yield return SkipIntro();
            Grant(30, 2_000_000);
            State.store = game.config.stores.Length - 1;
            day.time = 0.25f;
            // Areas open with a word from the story.
            State.done.Remove("area:valley");
            while (!game.hud.Talking) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("far_1_valley_story");
            yield return SeeScenes();
            Check("the valley can be reached", game.rig.opened.Length == 2);

            foreach (var (id, inputs) in new[] { ("loom", "wool:8"), ("pond", "bread:4"), ("goats", "wheat:20") })
            {
                var view = View(id);
                yield return Visit(view);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id} is bought with two taps", Shop(id).Data.owned);
                yield return SeeScenes();
                var part = inputs.Split(':');
                Give(part[0], int.Parse(part[1]));
                yield return new WaitForSeconds(0.6f);
                yield return Visit(view);
                if (!game.hud.PanelOpen) yield return Tap(Over(view.transform, 0.3f));
                yield return Click("work-start");
                Check($"{id} works", Shop(id).Working);
                if (id == "loom") yield return Shot("far_2_loom_window");
                yield return Click("close");
                Wait(Shop(id).Seconds(Shop(id).Def.recipes[0]) * 0.6f);
                yield return new WaitForSeconds(1.2f);
                yield return Shot($"far_2_{id}");
                yield return CloseUp($"far_2_{id}_close", view.transform.position + Vector3.up * 0.8f, new Vector3(-4.6f, 4, -5.4f));
                Wait(900);
                yield return Frames();
                yield return Visit(view);
                Check($"{id} gives its goods", game.Farm.StockOf(Shop(id).Def.recipes[0].output) > 0);
            }
            foreach (int tree in new[] { 7, 8 })
            {
                yield return Visit(game.trees[tree], 0.4f);
                yield return Tap(Over(game.trees[tree].transform, 0.4f));
                Wait(300);
                yield return new WaitForSeconds(0.7f);
                yield return Tap(Over(game.trees[tree].transform, 0.4f));
            }
            Check("wild thyme is picked", game.Farm.StockOf("thyme") >= 8);
            Wait(300);
            yield return new WaitForSeconds(0.6f);
            yield return LookAt(new Vector3(-18.5f, 0, 12.5f));
            yield return Shot("far_3_hill");
            day.time = 0.8f;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("far_3_hill_night");
            yield return LookAt(new Vector3(28, 0, -9));
            yield return new WaitForSeconds(0.5f);
            yield return Shot("far_3_valley_night");
            day.time = 0.25f;

            // The map leads to the areas.
            yield return Click("level");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("far_4_map");
            yield return Click("area-farm");
            while (!game.rig.Settled) yield return null;
            Check("the map leads home", Vector3.Distance(game.rig.Centre, new Vector3(1.1f, 0, 1.3f)) < 0.5f && !game.hud.PanelOpen);

            // The greenhouse.
            var house = game.lands[3];
            yield return Visit(house, 0.3f);
            yield return Tap(Over(house.transform, 0.3f));
            yield return SeeScenes();
            Check("the greenhouse is bought", game.Farm.Owns(game.config.lands[3]));
            yield return new WaitForSeconds(0.8f);
            for (int i = 18; i < 22; i++) game.Farm.Plant(i, new[] { "tomato", "watermelon", "cucumber", "onion" }[i - 18]);
            Check("everything is in season inside", State.plots.Skip(18).All(p => p.quick));
            Wait(400);
            yield return new WaitForSeconds(0.7f);
            yield return LookAt(new Vector3(17, 0, -5));
            yield return Shot("far_5_greenhouse");
            yield return CloseUp("far_5_greenhouse_close", house.transform.position + Vector3.up * 0.8f, new Vector3(-5, 4.4f, -6));
            yield return Visit(game.plots[18], 0.3f);
            Check("crops can be picked inside", game.Farm.StockOf("tomato") > 0);

            // Woven things for the farm.
            yield return LookAt(new Vector3(9, 0, -5));
            Give("rug", 1); Give("cushion", 1);
            yield return Click("decorate");
            yield return new WaitForSeconds(0.6f);
            foreach (var id in new[] { "rug", "cushions" }) { yield return Click($"decor-{id}"); yield return Click("decor-put"); }
            yield return Click("decor-done");
            Check("a rug and cushions lie on the ground", State.decor.Count == 2 && game.Farm.StockOf("rug") == 0);
            yield return CloseUp("far_6_rug", new Vector3(State.decor[0].x, 0.2f, State.decor[0].z), new Vector3(-3, 3.2f, -3.6f));

            // The wedding.
            foreach (var p in game.config.places.Take(5)) while (!game.Farm.Restored(p.id)) { foreach (var i in p.steps[game.Farm.PlaceStep(p)].items) Give(i.id, i.count); if (!game.Farm.Restore(p)) break; }
            var square = game.places[4];
            yield return new WaitForSeconds(0.7f);
            var wedding = game.config.places[5];
            for (int step = 0; step < 3; step++)
            {
                foreach (var i in wedding.steps[step].items) Give(i.id, i.count);
                yield return Visit(square, 0.7f);
                yield return new WaitForSeconds(0.3f);
                if (step == 1) yield return Shot("far_7_wedding_window");
                yield return Click("restore");
                if (game.hud.PanelOpen) yield return Click("close");
            }
            Check("the wedding starts with dabke", game.Farm.Restored("wedding") && game.party.On && game.party.dancers.All(d => d.gameObject.activeSelf));
            yield return LookAt(square.transform.position);
            yield return new WaitForSeconds(1);
            yield return Shot("far_7_wedding");
            day.time = 0.78f;
            yield return new WaitForSeconds(0.6f);
            yield return CloseUp("far_7_wedding_night", square.transform.position + Vector3.up * 1.2f, new Vector3(-5.6f, 4, -6.6f));
            day.time = 0.25f;
            game.party.Begin(0);
            yield return Frames();
            yield return Tap(Over(square.transform, 0.7f));
            yield return new WaitForSeconds(0.5f);
            Check("a tap on the square dances again", game.party.On);
            yield return SeeScenes();

            // Small games.
            foreach (var kind in new[] { "olives", "dough" })
            {
                Shop(kind == "olives" ? "press" : "oven").Data.owned = true;
                game.hud.OpenWorkshop(System.Array.FindIndex(game.config.workshops, w => w.id == (kind == "olives" ? "press" : "oven")));
                yield return Click($"play-{kind}");
                var stage = Element("game-stage").worldBound.center;
                var size = Element("game-stage").panel.visualTree.worldBound.size;
                var pos = new Vector2(stage.x / size.x * Screen.width, (1 - stage.y / size.y) * Screen.height);
                yield return Frames();
                yield return Frames();
                int round = 0;
                for (float t = 0; !game.hud.GameOver && t < 40; t += Time.deltaTime)
                {
                    if (kind == "olives")
                    {
                        if (Mathf.Abs(game.hud.GameGap) < 0.12f)
                        {
                            if (round++ == 1) yield return Shot("far_8_olives");
                            Send(pos, TouchPhase.Began); yield return null; yield return null;
                            Send(pos, TouchPhase.Ended); yield return Frames();
                        }
                    }
                    else
                    {
                        Send(pos, TouchPhase.Began);
                        yield return Frames();
                        if (round++ == 1) yield return Shot("far_8_dough");
                        while (!game.hud.GameOver && game.hud.GameGap < -0.03f && t < 40) { t += Time.deltaTime; yield return null; }
                        Send(pos, TouchPhase.Ended);
                        yield return Frames();
                    }
                    yield return null;
                }
                yield return new WaitForSeconds(0.3f);
                Check($"{kind}: a good player gets stars and a prize ({game.hud.GameStars})", game.hud.GameOver && game.hud.GameStars >= 2 && game.Farm.GameSecondsLeft(kind) > 0);
                yield return Shot($"far_8_{kind}_end");
                yield return Click("game-done");
            }
            yield return Reopen();
            Check("all of it is saved", game.Farm.Restored("wedding") && Shop("pond").Data.owned && game.Farm.Owns(game.config.lands[3]) && State.decor.Count == 2);
            float frames = Time.frameCount, start = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(3);
            Debug.Log($"AUTOTEST info: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - start):0} fps in the valley world");
        }
    }
}
#endif
