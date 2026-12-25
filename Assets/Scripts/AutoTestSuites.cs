#if DEVELOPMENT_BUILD || STORE_SHOTS
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Qarya
{
    public partial class AutoTest
    {
        /// <summary>A new player, led by the hand from the opening to the first tree.</summary>
        IEnumerator FirstMinutes()
        {
            while (game.rig.IntroProgress < 0.45f) yield return null;
            yield return Shot("start_0_intro");
            yield return SkipIntro();
            Check("skipping plants nothing", Count(PlotStatus.Empty) == 6);
            var hand = Element("goal").panel.visualTree.Q(className: "hand");
            bool Hand() => hand.resolvedStyle.display == DisplayStyle.Flex;
            Check("the hand points at a plot", Hand() && game.hud.Guiding);
            var fieldside = game.jiddo.errand[2].position;
            yield return Shot("start_1");

            yield return Swipe(new[] { 0, 1, 2, 5, 4, 3 });
            yield return new WaitForSeconds(0.4f);
            Check("swipe planted 6 plots and the goal paid 5", State.coins == 13 && Count(PlotStatus.Growing) == 6 && game.Farm.Goal.id == "harvest");
            yield return Shot("start_2_planted");
            yield return Tap(PlotPos(1));
            Check("tapping a growing plot changes nothing", Count(PlotStatus.Growing) == 6);
            bool There() => Vector3.Distance(game.jiddo.transform.position, fieldside) < 0.05f && !game.jiddo.Walking;
            for (float t = 0; t < 12 && !There(); t += Time.deltaTime) yield return null;
            Check("grandfather comes along to the field", There());
            yield return Shot("start_2_jiddo_at_the_field");
            Wait(21);
            yield return new WaitForSeconds(0.6f);
            Check("all ripe", Count(PlotStatus.Ripe) == 6 && Hand());
            for (int p = 0; p < 6; p++) yield return Tap(PlotPos(p));
            Check("harvested 6, now the first order", game.Farm.StockOf("wheat") == 6 && game.Farm.Goal.id == "deliver");
            for (float t = 0; t < 8 && !game.jiddo.AtWork; t += Time.deltaTime) yield return null;
            Check("and on to the order board", game.jiddo.AtWork);
            yield return Shot("start_3_order_goal");
            yield return Click("orders");
            yield return new WaitForSeconds(0.5f);
            Check("orders open and the hand points at deliver", game.hud.PanelOpen && Hand());
            yield return Shot("start_4_orders");
            int coins = State.coins, pay = State.orders[0].coins;
            yield return Click("deliver-0");
            Check("the first order pays with the goal gift", State.coins >= coins + pay + 10 && State.orders[0].Waiting && !game.hud.Guiding);
            yield return Click("close");
            yield return new WaitForSeconds(0.9f);
            yield return Shot("start_5_after_delivery");
            for (float t = 0; t < 8 && game.jiddo.AtWork; t += Time.deltaTime) yield return null;
            Check("later he goes back to his own day", !game.jiddo.called && !game.jiddo.AtWork);

            Grant(2, 200);
            yield return new WaitForSeconds(0.2f);
            yield return Click("goal");
            Check("the goal shows an olive tree", game.Farm.Goal.id == "grove" && Hand());
            var first = game.trees[0];
            yield return Visit(first);
            Check("one tap does not buy a tree", game.Farm.TreeStatus(0) == SiteStatus.ForSale);
            yield return Tap(Over(first.transform, 0.8f));
            Check("second tap buys it", game.Farm.TreeStatus(0) == SiteStatus.Busy);
            Wait(61);
            yield return new WaitForSeconds(0.8f);
            yield return Tap(Over(first.transform, 1.2f));
            Check("picked 3 olives", game.Farm.StockOf("olive") == 3);

            Check("tomatoes are open", Element("seed-tomato").enabledInHierarchy);
            yield return LookAt(game.rig.focus);
            yield return Click("seed-tomato");
            yield return Swipe(new[] { 0, 1, 2 });
            yield return Click("seed-wheat");
            yield return Swipe(new[] { 3, 4, 5 });
            Check("two crops grow side by side", game.Farm.CropAt(0).id == "tomato" && game.Farm.CropAt(5).id == "wheat");
            Wait(25);
            yield return new WaitForSeconds(0.6f);
            yield return CloseUp("start_6_tomatoes_green", game.plots[1].transform.position + Vector3.up * 0.4f, new Vector3(-3.5f, 3.6f, -4.5f));
            Wait(20);
            yield return new WaitForSeconds(0.6f);
            yield return CloseUp("start_7_tomatoes_red", game.plots[1].transform.position + Vector3.up * 0.4f, new Vector3(-3.5f, 3.6f, -4.5f));
            yield return Shot("start_8_crops");
            yield return Swipe(new[] { 0, 1, 2 });
            Check("a swipe harvests tomatoes", game.Farm.StockOf("tomato") == 3);
        }

        /// <summary>Every workshop: buy, load, watch it work, collect.</summary>
        IEnumerator Shops()
        {
            yield return SkipIntro();
            Grant(30, 900_000);
            while (game.Farm.GrowStore()) { }
            foreach (var view in game.workshops)
            {
                var shop = game.Farm.Workshops[view.spot.index];
                string id = shop.Def.id;
                yield return Visit(view);
                Check($"{id}: one tap does not buy", shop.Status == SiteStatus.ForSale);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id}: bought", shop.Data.owned);
                for (int i = 0; i < shop.Def.animals; i++) game.Farm.Pet(id, i);
                yield return new WaitForSeconds(0.7f);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id}: tapping opens its window", game.hud.PanelOpen);
                yield return Tap(new Vector2(Screen.width * 0.95f, Screen.height * 0.5f));
                Check($"{id}: a touch outside closes it", !game.hud.PanelOpen);

                var recipe = shop.Def.recipes[0];
                var had = recipe.inputs.Select(i => game.Farm.StockOf(i.id)).ToArray();
                foreach (var i in recipe.inputs) Give(i.id, i.count * 2);
                yield return Tap(Over(view.transform, 0.8f));
                if (shop.Def.recipes.Length > 1) yield return Click($"recipe-{recipe.output}");
                yield return Click("work-start");
                if (id == "press")
                {
                    int seen = game.Farm.AdsLeft;
                    Ads.Pretend = true;
                    yield return Click("close");
                    yield return Tap(Over(view.transform, 0.8f));
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot("video");
                    yield return Click("work-video");
                    yield return new WaitForSeconds(0.4f);
                    Check("a video finishes the work once", shop.Data.done.Count == 1 && !shop.Working && game.Farm.AdsLeft == seen - 1);
                    Ads.Pretend = false;
                    shop.Data.queue.Add(shop.Data.done[0]);
                    shop.Data.done.Clear();
                    shop.Data.startedAtMs = game.Farm.Now;
                    game.Farm.MarkChanged();
                }
                yield return Click("work-start");
                Check($"{id}: two batches loaded", shop.Data.queue.Count == 2 && recipe.inputs.Select(i => game.Farm.StockOf(i.id)).SequenceEqual(had));
                Wait(shop.Seconds(recipe) * 0.3f);
                yield return new WaitForSeconds(0.5f);
                yield return Shot($"shop_{id}_window");
                yield return Click("close");
                Check($"{id}: one batch waits outside", view.waiting.Count(w => w.activeInHierarchy) == 1 && view.finished.All(f => !f.activeInHierarchy));
                yield return new WaitForSeconds(1.6f);
                yield return During(id, false);
                Wait(shop.Seconds(recipe) * 0.4f);
                yield return new WaitForSeconds(2.2f);
                yield return During(id, true);
                yield return CloseUp($"shop_{id}_working", view.transform.position + Vector3.up * 0.8f, new Vector3(-4.6f, 4.4f, -6.2f));
                Wait(shop.Seconds(recipe) * 0.35f);
                yield return new WaitForSeconds(0.4f);
                Check($"{id}: the first batch stands there, the second works", view.finished[0].activeInHierarchy && shop.Working);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id}: tapping collects", game.Farm.StockOf(recipe.output) >= recipe.count && shop.Data.done.Count == 0);
                Wait(shop.Seconds(recipe));
                yield return new WaitForSeconds(0.6f);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id}: empty again", shop.Status == SiteStatus.Idle);
            }
            // Every recipe shows its own goods.
            foreach (var view in game.workshops)
            {
                var shop = game.Farm.Workshops[view.spot.index];
                State.coins = 5_000_000;
                while (shop.Upgrade()) { }
                foreach (var r in shop.Def.recipes) shop.Data.done.Add(r.output);
                while (shop.Data.done.Count < shop.Slots) shop.Data.done.Add(shop.Def.recipes[0].output);
                yield return LookAt(view.transform.position);
                yield return null;
                Check($"{shop.Def.id}: every slot shows its product", view.finished.Length == shop.Slots && view.finished.All(f => f.activeInHierarchy && f.transform.Cast<Transform>().Count(c => c.gameObject.activeSelf) == 1));
                Check($"{shop.Def.id}: both upgrades are visible", view.tiers.All(t => t.activeInHierarchy));
                yield return CloseUp($"shop_{shop.Def.id}_full", view.transform.position + Vector3.up * 0.8f, new Vector3(-4.6f, 4.4f, -6.2f));
            }
            Give("wheat", 10);
            var pen2 = (SheepView)View("sheep");
            pen2.Refresh(game.Farm);
            Shop("sheep").Data.done.Clear();
            yield return new WaitForSeconds(1.5f);
            yield return CloseUp("shop_sheep_shorn", pen2.transform.position + Vector3.up * 0.5f, new Vector3(-3f, 3f, -5.8f));
            game.rig.LookAt(game.rig.focus);
            yield return new WaitForSeconds(1);
            yield return Shot("shop_all_owned");
            // With everything built: how much of each place is in view when the camera goes there?
            var back = game.cam.transform.position - game.rig.focus;
            static bool Walks(Spot s) => s.kind is Spot.Kind.Person or Spot.Kind.Customer or Spot.Kind.Donkey or Spot.Kind.Animal or Spot.Kind.Pet;
            foreach (var spot in FindObjectsByType<Spot>().Where(s => s.gameObject.activeInHierarchy && !Walks(s)))
            {
                if (!spot.TryGetComponent(out BoxCollider box)) continue;
                int seen = 0, all = 0;
                for (int x = -2; x <= 2; x++)
                    for (int y = 0; y <= 2; y++)
                    {
                        var to = box.transform.TransformPoint(box.center + new Vector3(x * 0.2f * box.size.x, (y * 0.4f - 0.4f) * box.size.y, 0));
                        var eye = spot.transform.position + back;
                        var first = Physics.RaycastAll(eye, to - eye, 200).OrderBy(h => h.distance).Select(h => h.collider.GetComponentInParent<Spot>())
                            .FirstOrDefault(s => s && !Walks(s));
                        all++;
                        if (first == spot) seen++;
                    }
                string free = $"{spot.name} ({spot.kind}) at {spot.transform.position.x:0.0}, {spot.transform.position.z:0.0}: {100 * seen / all}% in view";
                if (spot.kind is Spot.Kind.Workshop or Spot.Kind.Stall or Spot.Kind.OrderBoard or Spot.Kind.Well or Spot.Kind.Bus) Check(free, seen >= all * 0.6f);
                else Debug.Log($"AUTOTEST info: {free}");
            }
        }

        /// <summary>What must move while a workshop works. late is after most of the time has passed.</summary>
        IEnumerator During(string id, bool late)
        {
            switch (View(id))
            {
                case PressView press when !late:
                    for (float t = 0; t < 9 && !press.Harnessed; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(0.5f);
                    float turned = press.wheel.eulerAngles.y;
                    yield return new WaitForSeconds(0.7f);
                    Check("the donkey turns the mill", Mathf.Abs(Mathf.DeltaAngle(turned, press.wheel.eulerAngles.y)) > 5);
                    float Around(Vector3 at) => Vector2.Distance(new Vector2(at.x, at.z), new Vector2(press.transform.position.x, press.transform.position.z));
                    Check("the donkey passes clear of the oil vat", Around(press.donkey.TransformPoint(0.12f, 0, 1.12f)) < Around(press.oil.position) - 0.34f);
                    Check("olives lie under the stone", press.olives.activeSelf);
                    break;
                case PressView press: Check("oil runs while the screw presses", press.stream.activeSelf); break;
                case CoopView coop when !late:
                    yield return new WaitForSeconds(1);
                    Check("the hens eat at the trough", coop.feed.activeInHierarchy && Near(coop.hens, coop.troughs));
                    yield return CloseUp("shop_coop_eating", coop.transform.position + Vector3.up * 0.5f, new Vector3(-2.6f, 2.6f, -5.4f));
                    break;
                case CoopView coop:
                    yield return new WaitForSeconds(1);
                    Check("the hens sit on their nests", !coop.feed.activeInHierarchy && Near(coop.hens, coop.nests));
                    break;
                case SheepView pen when !late:
                    yield return new WaitForSeconds(1.5f);
                    Check("the sheep eat at the trough", pen.feed.activeInHierarchy && Near(pen.sheep, pen.troughs));
                    yield return CloseUp("shop_sheep_eating", pen.transform.position + Vector3.up * 0.5f, new Vector3(-3f, 3f, -5.8f));
                    break;
                case SheepView pen: Check("the sheep graze again", !pen.feed.activeInHierarchy); break;
                case DairyView dairy:
                    float most = 0;
                    for (float t = 0; t < 1.6f; t += Time.deltaTime) { most = Mathf.Max(most, Mathf.Abs(Mathf.DeltaAngle(0, dairy.skin.localEulerAngles.z))); yield return null; }
                    Check("the goat skin swings", most > 10);
                    break;
                case BeesView bees:
                    var buzz = bees.bees[0].position;
                    yield return new WaitForSeconds(0.3f);
                    Check("bees fly around the hives", bees.bees.Count(b => b.gameObject.activeInHierarchy) > 8 && bees.bees[0].position != buzz);
                    break;
                case KitchenView kitchen when !late:
                    for (float t = 0; t < 25 && !kitchen.cook.AtWork; t += Time.deltaTime) yield return null;
                    Check("teta stands at the stove", kitchen.cook.AtWork && Vector3.Distance(kitchen.cook.transform.position, kitchen.transform.position) < 2);
                    Check("the fire burns under the pot", kitchen.fire.gameObject.activeInHierarchy && kitchen.steam.emission.enabled);
                    break;
                case PantryView pantry: Check("the jar fills up", pantry.jars.Count(j => j.gameObject.activeInHierarchy) == 1); break;
                case OvenView oven: Check("fire and smoke while baking", oven.fire.gameObject.activeInHierarchy && oven.smoke.emission.enabled && oven.sound.on); break;
            }
        }

        static bool Near(Animal[] hens, Transform[] places) =>
            Enumerable.Range(0, hens.Length).All(i => Vector2.Distance(new Vector2(hens[i].transform.position.x, hens[i].transform.position.z), new Vector2(places[i].position.x, places[i].position.z)) < 0.12f);

        /// <summary>People, customers, the day, and whether every place can be reached.</summary>
        IEnumerator Life()
        {
            yield return SkipIntro();
            var villagers = FindObjectsByType<Villager>();
            Check("customers stand at the board from the start", Enumerable.Range(0, 3).All(i => game.customers.At(i) && game.customers.At(i).Here));
            foreach (var spot in FindObjectsByType<Spot>().Where(s => s.gameObject.activeInHierarchy))
            {
                yield return LookAt(spot.transform.position);
                Vector2 at = Over(spot.transform, 1);
                Check($"{spot.name} can be brought on screen", at.x > 90 && at.x < Screen.width - 90 && at.y > 130 && at.y < Screen.height - 60);
                if (spot.kind is Spot.Kind.Customer or Spot.Kind.Person or Spot.Kind.Donkey or Spot.Kind.Animal) continue;
                if (spot.name == "Place wedding") continue; // the square passes its taps on, see the suite "far"
                bool reachable = new[] { 0.3f, 0.8f, 1.3f }.All(h => Physics.RaycastAll(game.cam.ScreenPointToRay(Over(spot.transform, h))).OrderBy(hit => hit.distance)
                    .Select(hit => hit.collider.GetComponentInParent<Spot>()).First(s => !s || s.kind is not (Spot.Kind.Person or Spot.Kind.Customer)) == spot); // people walk on
                Check($"{spot.name} is not covered by another place", reachable);
            }
            yield return LookAt(game.rig.focus);

            // Serve one customer and watch the handover.
            Grant(2, 50);
            foreach (var line in State.orders[0].lines) Give(line.cropId, line.count);
            var served = game.customers.At(0);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("life_1_customers");
            yield return CloseUp("life_2_customers_close", game.board.transform.position + new Vector3(-1.4f, 0.8f, 1), new Vector3(-4.6f, 3.4f, -5.4f));
            yield return Tap(Over(served.transform, 1));
            Check("tapping a customer opens the orders", game.hud.PanelOpen);
            yield return Click("deliver-0");
            yield return Click("skip-1");
            yield return Click("close");
            Check("the customer cheers with the goods", served.Cheering && served.parcel.activeSelf);
            yield return new WaitForSeconds(3.2f);
            Check("and walks home", served.Walking && !served.Here);
            yield return Shot("life_3_walking_home");
            Wait(46);
            yield return new WaitForSeconds(0.5f);
            Check("new customers set off", !State.orders[0].Waiting && !State.orders[1].Waiting && !game.customers.At(1).Here);

            float seconds = 0; int frames = 0;
            while (seconds < 2) { seconds += Time.unscaledDeltaTime; frames++; yield return null; }
            Debug.Log($"AUTOTEST info: {frames / seconds:0} fps (capped at 60) on {SystemInfo.graphicsDeviceName}");
            var walked = new System.Collections.Generic.HashSet<Villager>();
            bool trespass = false;
            float closest = 99;
            for (float t = 0; t < 14; t += Time.deltaTime)
            {
                if (t < 6 && day.time < 0.3f) day.time = 0.3f;
                closest = Mathf.Min(closest, Vector3.Distance(villagers[0].transform.position, villagers[1].transform.position));
                foreach (var v in villagers)
                {
                    if (v.Walking) walked.Add(v);
                    trespass |= game.plots.Any(p => Mathf.Abs(v.transform.position.x - p.transform.position.x) < 1.2f && Mathf.Abs(v.transform.position.z - p.transform.position.z) < 1.2f);
                }
                yield return null;
            }
            Check("new customers have arrived", game.customers.At(0).Here && game.customers.At(1).Here);
            Check("villagers walked", villagers.All(walked.Contains));
            Check("villagers stayed off the plots", !trespass);
            Check($"villagers do not walk through each other (closest {closest:0.00} m)", closest > 0.6f);
            yield return Shot("life_4_noon");
            day.time = 0.82f;
            yield return new WaitForSeconds(4f);
            Check("night music takes over", game.juice.nightMusic.volume > game.juice.music.volume);
            yield return Shot("life_5_night");

            var before = game.cam.transform.position;
            var ground = Enumerable.Range(0, 200).Select(i => new Vector2(Screen.width * (0.3f + i % 20 * 0.03f), Screen.height * (0.35f + i / 20 * 0.05f)))
                .First(p => !game.hud.IsOverUi(p) && Physics.OverlapSphere(game.cam.ScreenPointToRay(p).GetPoint(-game.cam.transform.position.y / game.cam.ScreenPointToRay(p).direction.y), 0.1f).Length == 0 && !Physics.Raycast(game.cam.ScreenPointToRay(p)));
            Send(ground, UnityEngine.InputSystem.TouchPhase.Began); yield return Frames();
            Send(ground + new Vector2(-150, -60), UnityEngine.InputSystem.TouchPhase.Moved); yield return Frames();
            Send(ground + new Vector2(-150, -60), UnityEngine.InputSystem.TouchPhase.Ended); yield return Frames();
            Check("dragging the ground pans the view", Vector3.Distance(before, game.cam.transform.position) > 0.8f);
        }

        /// <summary>Storage, settings, achievements, saving, coming back, and starting over.</summary>
        IEnumerator Menus()
        {
            yield return SkipIntro();
            Grant(6, 5000);
            foreach (var id in new[] { "wheat", "tomato", "olive", "oil", "egg", "bread" }) game.Farm.Gain(id, 30);
            yield return Tap(Over(game.stall.transform, 1));
            yield return new WaitForSeconds(0.5f);
            Check("tapping the stall opens the storage", game.hud.PanelOpen);
            yield return Shot("menu_1_storage");
            int coins = State.coins;
            yield return Click("sell-all-wheat");
            Check("sold 30 wheat for 150", State.coins == coins + 150 && game.Farm.StockOf("wheat") == 0);
            yield return Click("close");

            yield return Click("achievements");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("menu_2_achievements");
            yield return Click("close");
            yield return Click("settings");
            yield return Click("option-large");
            yield return Click("option-calm");
            yield return Click("option-clear");
            Check("switches change the settings", Options.LargeText && Options.Calm && Options.ClearColors);
            Options.Sound = 0.3f;
            yield return Shot("menu_3_settings_large_text");
            yield return Click("close");
            yield return Click("orders");
            yield return Shot("menu_4_orders_large_text");
            yield return Click("close");
            Options.LargeText = Options.Calm = Options.ClearColors = false;

            // Leave with things growing, come back an hour later.
            State.store = 3;
            yield return Swipe(new[] { 0, 1, 2 });
            foreach (var id in new[] { "coop", "oven" })
            {
                Shop(id).Buy();
                Give("wheat", 3);
                Shop(id).Start(Shop(id).Def.recipes[0]);
            }
            yield return Click("seed-tomato");
            game.Farm.Skip(1);
            coins = State.coins;
            Shift(-3600);
            yield return Reopen();
            yield return new WaitForSeconds(0.5f);
            Check("coming back shows what happened", game.hud.PanelOpen && game.Farm.Away.plots == 3 && game.Farm.Away.made.Count == 2);
            Check("nothing was lost", State.coins == coins && Shop("oven").Data.owned && State.level == 6);
            var news = Element("away-ok").panel.visualTree.Query<Label>(className: "news-text").ToList();
            Check("and it names who came by", game.Farm.Away.came.Count == 1 && news.Any(l => l.text.Contains(State.orders[1].customer)));
            yield return Shot("menu_5_away");
            yield return Click("away-ok");

            yield return Click("settings");
            yield return Click("reset");
            Check("one tap does not reset", State.level == 6);
            yield return Shot("menu_6_reset");
            yield return Click("reset");
            yield return new WaitForSeconds(0.5f);
            Find();
            Check("starting over gives a new farm", State.level == 1 && State.coins == game.config.startingCoins && !Shop("oven").Data.owned);
        }

        /// <summary>Water, new land, five more crops, storage, upgrades and the recipe book.</summary>
        IEnumerator Lands()
        {
            yield return SkipIntro();
            Grant(5, 100);
            yield return Tap(Over(game.well.transform, 0.8f));
            Check("the well waits for level 6", State.water == 0);
            Grant(30, 60_000);
            yield return Swipe(new[] { 0, 1, 2 });
            yield return Tap(Over(game.well.transform, 0.8f));
            Check("the well fills the can", State.water == 6);
            int left = game.Farm.SecondsLeft(1);
            yield return Swipe(new[] { 0, 1, 2 });
            Check("a swipe waters three plots", State.water == 3 && State.plots.Take(3).All(p => p.watered) && game.Farm.SecondsLeft(1) < left - 3);
            yield return new WaitForSeconds(0.3f);
            yield return CloseUp("land_1_watered", game.plots[1].transform.position, new Vector3(-3.5f, 4.2f, -4.5f));

            foreach (var land in game.lands.Take(3))
            {
                yield return Visit(land, 0.3f);
                yield return Tap(Over(land.transform, 0.3f));
                yield return SeeScenes();
                Check($"{land.name} is bought with two taps", game.Farm.Owns(game.config.lands[land.spot.index]));
            }
            yield return new WaitForSeconds(0.8f);
            Check("eighteen plots are open", game.plots.Count(p => p.gameObject.activeSelf) == 18);
            var crops = game.config.crops.Skip(2).ToArray();
            for (int i = 0; i < 12; i++) game.Farm.Plant(6 + i, crops[i % crops.Length].id);
            yield return LookAt(new Vector3(-12, 0, -4));
            Wait(100);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("land_2_fields_growing");
            Wait(400);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("land_3_fields_ripe");
            yield return CloseUp("land_4_crops_close", game.lands[0].transform.position + Vector3.up * 0.3f, new Vector3(-4.2f, 4.6f, -5f));
            for (int p = 6; p < 18; p++) { yield return LookAt(game.plots[p].transform.position); yield return Tap(PlotPos(p)); }
            Check("every new plot can be reached and harvested", State.plots.Skip(6).All(p => p.cropId == "") && crops.All(c => game.Farm.StockOf(c.id) + game.Farm.StockOf(FarmLogic.Golden(c.id)) > 0));

            yield return Visit(game.stall, 1);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("land_5_storage");
            yield return Click("grow-store");
            Check("the storage grows for coins", State.store == 1 && game.crates[0].activeSelf);
            yield return Click("close");
            Give("wheat", game.Farm.Room);
            Wait(100);
            yield return LookAt(game.rig.focus);
            yield return new WaitForSeconds(0.4f);
            yield return Tap(PlotPos(0));
            Check("a full storage leaves the crop on the field", game.Farm.Status(0) == PlotStatus.Ripe);
            State.stock.Clear();
            while (game.Farm.GrowStore()) { }

            Shop("press").Buy();
            yield return Visit(View("press"));
            yield return Click("upgrade");
            yield return new WaitForSeconds(0.3f);
            Check("the press is upgraded", Shop("press").Data.tier == 1 && View("press").tiers[0].activeSelf);
            yield return Shot("land_6_upgrade_window");
            yield return Click("close");
            yield return Click("book");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("land_7_book");
            yield return Click("book-egg");
            yield return new WaitForSeconds(1);
            Check("a recipe leads to its place", !game.hud.PanelOpen && Over(View("coop").transform, 1).x > 200);
            yield return Shot("land_8_all");
        }

        /// <summary>Manure, golden crops, strokes, the donkey, bees and flowers, Hani's meat, the bus and the map.</summary>
        IEnumerator FarmLife()
        {
            yield return SkipIntro();
            Grant(30, 200_000);
            State.store = 6;
            foreach (var id in new[] { "coop", "sheep", "press", "bees", "kitchen", "pantry" }) Shop(id).Buy();
            for (int i = 3; i < State.trees.Count; i++) game.Farm.BuyTree(i);
            Give("wheat", 40);
            Shop("coop").Start(Shop("coop").Def.recipes[0]);
            Wait(60);
            yield return Visit(View("coop"));
            Check("animals leave manure", State.manure == 1 && Element("manure") != null);
            State.manure = 5;
            yield return LookAt(game.rig.focus);
            yield return Swipe(new[] { 0, 1, 2, 3, 4, 5 });
            yield return Click("manure");
            yield return Swipe(new[] { 0, 1, 2 });
            Check("a swipe spreads manure", State.manure == 2 && State.plots.Take(3).All(p => p.rich) && !State.plots[3].rich);
            for (int i = 0; i < 6; i++) State.plots[i].gold = i % 2 == 0;
            Wait(30);
            yield return new WaitForSeconds(1.6f);
            yield return CloseUp("life2_1_golden", game.plots[1].transform.position + Vector3.up * 0.4f, new Vector3(-3.5f, 3.9f, -4.6f));
            int before = game.Farm.StockOf("wheat");
            yield return Click("seed-wheat");
            yield return Swipe(new[] { 0, 1, 2, 3, 4, 5 });
            Check("manure doubles and gold comes in", game.Farm.StockOf("gold_wheat") == 5 && game.Farm.StockOf("wheat") == before + 4);

            // Strokes.
            var coop = (CoopView)View("coop");
            yield return LookAt(coop.transform.position);
            yield return new WaitForSeconds(0.5f);
            int points = game.Farm.PetPoints("coop");
            for (int i = 0; i < 3; i++) { yield return Tap(Over(coop.hens[i].transform, 0.25f)); if (i == 0) yield return Shot("life2_2_stroke"); if (game.hud.PanelOpen) yield return Click("close"); }
            Check("hens like to be stroked", game.Farm.PetPoints("coop") > points);
            for (int i = 0; i < 30; i++) { Wait(1000); game.Farm.Pet("coop", i % 3); }
            Check("affection brings luck", game.Farm.PetLuck("coop") >= 21);

            // The donkey grazes when there is no work, answers a tap and wears bells.
            var press = (PressView)View("press");
            yield return LookAt(press.transform.position);
            for (float t = 0; t < 14 && (press.Harnessed || Vector3.Distance(press.beast.position, press.pasture) > 1.2f); t += Time.deltaTime) yield return null;
            Check("the idle donkey goes to graze", !press.Harnessed && Vector3.Distance(press.beast.position, press.pasture) < 1.3f);
            yield return Tap(Over(press.beast, 0.9f));
            yield return new WaitForSeconds(0.4f);
            Check("a tap opens the donkey's window", game.hud.PanelOpen);
            yield return Click("name-1");
            for (int i = 0; i < 3; i++) yield return Click("dress");
            Check("it has a name and nice things", State.donkeyName == "مشمش" && State.donkey == 3 && press.dress.All(d => d.activeInHierarchy));
            yield return Shot("life2_3_donkey_window");
            yield return Click("close");
            yield return CloseUp("life2_4_donkey", press.beast.position + Vector3.up * 0.7f, new Vector3(-2.4f, 2.2f, -3.2f));
            Give("olive", 8);
            Shop("press").Start(Shop("press").Def.recipes[0]);
            for (float t = 0; t < 14 && !press.Harnessed; t += Time.deltaTime) { if (Shop("press").Current == null) { Give("olive", 4); Shop("press").Start(Shop("press").Def.recipes[0]); } yield return null; }
            Check("and it comes back to work", press.Harnessed);

            // Fruit, bees, kitchen and pantry.
            Wait(500);
            yield return new WaitForSeconds(0.6f);
            yield return LookAt(new Vector3(1.5f, 0, -8));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("life2_5_orchard");
            foreach (var tree in game.trees.Skip(3))
            {
                string fruit = game.config.trees[tree.spot.index].itemId;
                Check($"{fruit} shows its fruit", tree.ripe.activeInHierarchy);
                int had = game.Farm.StockOf(fruit), due = game.Farm.TreeYield(tree.spot.index);
                yield return Visit(tree, fruit == "thyme" ? 0.4f : 1.1f);
                Check($"{fruit} is picked with a tap", game.Farm.StockOf(fruit) == had + due);
            }
            Wait(500);
            Check("trees and flowers help the bees", game.Farm.BeeFriends >= 4 && game.Farm.BeeBonus >= 1);
            Give("mint", 3);
            Shop("bees").Start(Shop("bees").Def.recipes[0]);
            yield return new WaitForSeconds(1);
            yield return CloseUp("life2_6_bees_and_vine", new Vector3(-6.3f, 0.9f, 8.2f), new Vector3(-6.2f, 5.6f, -8f));

            // Hani's meat for the mansaf.
            foreach (var p in game.config.places) while (!game.Farm.Restored(p.id)) { foreach (var i in p.steps[game.Farm.PlaceStep(p)].items) Give(i.id, i.count); if (!game.Farm.Restore(p)) break; }
            game.hud.OpenPlace(1);
            yield return Click("buy-meat");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("life2_7_hani");
            Check("Hani sells meat", game.Farm.StockOf("meat") == 1);
            yield return Click("close");
            Give("jameed", 1); Give("bread", 2);
            game.hud.OpenWorkshop(View("kitchen").spot.index);
            yield return Click("recipe-mansaf");
            yield return Click("work-start");
            Check("teta cooks a mansaf", Shop("kitchen").Current?.output == "mansaf");
            yield return Click("close");

            // The bus.
            yield return LookAt(game.bus.transform.position);
            for (float t = 0; t < 12 && !game.bus.Parked; t += Time.deltaTime) yield return null;
            Check("the bus waits at its stop", game.bus.Parked && game.Farm.Bus.phase == BusPhase.Loading);
            foreach (var c in State.bus.crates.Take(3)) Give(c.item, c.count);
            yield return Tap(Over(game.bus.transform, 1));
            for (int i = 0; i < 2; i++) yield return Click($"crate-{i}");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("life2_8_bus_window");
            yield return Click("close");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("life2_9_bus");
            yield return CloseUp("life2_9_bus_close", game.bus.transform.position + Vector3.up, new Vector3(-5.2f, 4.2f, -6.4f));
            for (int i = 0; i < 4; i++) { Give(State.bus.crates[i].item, State.bus.crates[i].full ? 0 : State.bus.crates[i].count); game.Farm.FillCrate(i); }
            Check("with the last crate it leaves", game.Farm.Bus.phase == BusPhase.Selling);
            for (float t = 0; t < 20 && game.bus.bus.gameObject.activeSelf; t += Time.deltaTime) yield return null;
            Check("it drives out of sight", !game.bus.bus.gameObject.activeSelf);
            Wait(game.config.bus.awaySeconds);
            for (float t = 0; t < 20 && !game.bus.Parked; t += Time.deltaTime) yield return null;
            int coins = State.coins, pay = State.bus.coins, pieces = State.decor.Count;
            yield return Tap(Over(game.bus.transform, 1));
            Check("it brings money and a gift", State.coins >= coins + pay && State.decor.Count == pieces + 1);

            yield return Click("level");
            yield return new WaitForSeconds(0.5f);
            Check("the level opens the map", game.hud.PanelOpen);
            yield return Shot("life2_10_map");
            yield return Click("close");
            yield return Reopen();
            Check("all of it is saved", State.donkey == 3 && State.donkeyName == "مشمش" && game.Farm.PetHearts("coop") >= 3 && State.trees[6].owned);
        }

        PlaceView Ruin(string id) => game.places.First(p => game.config.places[p.spot.index].id == id);

        /// <summary>The story from its first scene, repairs, friends, photos, the house, golden orders.</summary>
        IEnumerator Village()
        {
            yield return SkipIntro();
            State.level = 4;
            State.coins = 5000;
            foreach (var g in game.config.goals) if (g.guide) game.Farm.Once($"goal:{g.id}");
            while (!game.hud.Talking) yield return null;
            yield return new WaitForSeconds(0.9f);
            yield return Shot("village_1_first_scene");
            Check("the story opens at level 4", game.rig.InMoment && State.done.Contains("scene:spring"));
            yield return SeeScenes();
            Check("the scene ends and gives the farm back", !game.rig.InMoment && !game.hud.Talking);

            var spring = Ruin("spring");
            yield return Visit(spring);
            yield return new WaitForSeconds(0.4f);
            Check("a tap on the ruin opens its window", game.hud.PanelOpen);
            yield return Click("restore");
            Check("nothing happens without the goods", game.Farm.PlaceStep(game.config.places[0]) == 0);
            Give("wheat", 10); Give("tomato", 10); Give("oil", 2);
            game.hud.Refresh();
            yield return Shot("village_2_repair_window");
            yield return Click("restore");
            yield return Click("restore");
            yield return Click("close");
            yield return CloseUp("village_3_scaffold", spring.transform.position + Vector3.up, new Vector3(-5, 4.5f, -6));
            Check("the works are visible", spring.works.All(w => w.activeInHierarchy));
            yield return Visit(spring);
            yield return Click("restore");
            while (!game.hud.Talking) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("village_4_spring_done");
            yield return SeeScenes();
            Check("the spring runs, its people are back and the chapter ended", spring.site.after.activeInHierarchy && spring.life[0].activeInHierarchy && State.done.Contains("chapter:spring") && game.Farm.WaterMax == 10);

            // Everything repaired.
            Grant(30, 500_000);
            foreach (var p in game.config.places) while (!game.Farm.Restored(p.id)) { foreach (var i in p.steps[game.Farm.PlaceStep(p)].items) Give(i.id, i.count); if (!game.Farm.Restore(p)) { Check($"{p.id} can be repaired", false); break; } }
            yield return LookAt(new Vector3(13.2f, 0, 14));
            yield return new WaitForSeconds(2);
            yield return Shot("village_5_square_day");
            foreach (var view in game.places) yield return CloseUp($"village_place_{game.config.places[view.spot.index].id}", view.transform.position + Vector3.up * 1.1f, new Vector3(-6.4f, 5.2f, -7.4f));
            day.time = 0.8f;
            yield return new WaitForSeconds(1);
            yield return Shot("village_6_square_night");
            day.time = 0.25f;
            yield return Tap(Over(game.places[1].life[0].transform, 1));
            yield return new WaitForSeconds(0.5f);
            Check("people talk when tapped", game.hud.Talking);
            yield return Shot("village_7_talk");
            yield return SeeScenes();

            yield return Tap(Over(game.homes[2], 1.5f));
            yield return new WaitForSeconds(0.4f);
            Check("a home opens the friend window", game.hud.PanelOpen);
            yield return Click("close");
            State.stock.Clear();
            State.store = 6;
            for (int n = 0; n < 8; n++)
            {
                var order = State.orders[0];
                order.customer = "سمير الخبّاز";
                order.lines.Clear();
                order.lines.Add(new StockData { cropId = "wheat", count = 1 });
                Give("wheat", 1);
                game.Farm.Deliver(0);
            }
            Check("friendship grows with deliveries and teaches a recipe", game.Farm.Hearts(game.config.customers[4]) == 2 && game.Farm.Knows(Shop("oven").Recipe("kaak")));
            yield return new WaitForSeconds(0.5f);
            yield return SeeScenes();
            yield return Tap(Over(game.homes[2], 1.5f));
            yield return Click("friend-sameer");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("village_8_friend");
            yield return Click("close");

            // A golden order.
            game.rig.LookAt(game.rig.focus);
            var gold = State.orders[1];
            gold.lines.Clear();
            gold.lines.Add(new StockData { cropId = "wheat", count = 3 });
            gold.customer = "المختار"; gold.coins = 90; gold.xp = 20; gold.goldUntilMs = game.Farm.Now + 600_000;
            Give("wheat", 5);
            game.hud.Refresh();
            yield return new WaitForSeconds(1);
            game.hud.OpenOrders(new LineDef("mukhtar", FarmStory.Saying("mukhtar", 0, false)));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("village_9_golden_order");
            yield return Click("close");
            Wait(700);
            yield return Frames();
            Check("a golden order leaves in peace", !State.orders[1].Gold);

            // The house.
            yield return CloseUp("village_house_1", game.house.transform.position + Vector3.up * 1.8f, new Vector3(-6.5f, 5, -8));
            yield return LookAt(game.rig.focus);
            yield return Tap(Over(game.house.transform, 1.2f));
            yield return Click("doors-3");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("village_house_window");
            for (int i = 0; i < 3; i++) { game.hud.OpenHouse(); yield return Click("grow-house"); yield return SeeScenes(); }
            Check("the house is complete in the chosen colour", State.house == 3 && game.house.parts.All(p => p.activeInHierarchy) && game.house.colours[3].activeInHierarchy);
            yield return CloseUp("village_house_4", game.house.transform.position + Vector3.up * 1.8f, new Vector3(-6.5f, 5, -8));
            day.time = 0.8f;
            yield return new WaitForSeconds(0.5f);
            yield return CloseUp("village_house_4_night", game.house.transform.position + Vector3.up * 1.8f, new Vector3(-6.5f, 5, -8));
            day.time = 0.25f;

            // Photos.
            State.done.Remove("photo:donkey");
            game.Farm.Count("get:oil", 10);
            while (!game.hud.Talking) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Shot("village_photo_found");
            yield return SeeScenes();
            yield return Click("album");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("village_album");
            Check("the album opens", game.hud.PanelOpen);
            yield return Reopen();
            Check("the village is saved", game.Farm.Restored("square") && State.house == 3 && State.doors == 3 && game.Farm.Hearts(game.config.customers[4]) == 2);
        }

        /// <summary>Buying, moving, turning and storing decorations.</summary>
        IEnumerator Decorating()
        {
            yield return SkipIntro();
            Grant(30, 60_000);
            yield return Click("decorate");
            yield return new WaitForSeconds(0.8f);
            Check("the shelf opens", game.yard.Open);
            yield return Click("decor-roses");
            Check("the piece finds free ground", game.yard.Held != null && game.yard.Fits);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("decor_1_holding");
            int coins = State.coins;
            yield return Click("decor-turn");
            yield return Click("decor-put");
            Check("putting it down costs its price", State.decor.Count == 1 && State.coins == coins - game.config.Decor("roses").price && State.decor[0].turn == 5);
            // On the field it must not fit.
            yield return Click("decor-bench");
            Vector2 from = game.cam.WorldToScreenPoint(game.yard.At), to = PlotPos(1);
            Send(from, UnityEngine.InputSystem.TouchPhase.Began); yield return Frames();
            Send((from + to) / 2, UnityEngine.InputSystem.TouchPhase.Moved); yield return Frames();
            Send(to, UnityEngine.InputSystem.TouchPhase.Moved); yield return Frames();
            Send(to, UnityEngine.InputSystem.TouchPhase.Ended); yield return Frames();
            Debug.Log($"AUTOTEST info: bench at {game.yard.At}, from {from}, to {to}, plot {game.plots[1].transform.position}, free {game.yard.Fits}");
            Check("a field is no place for a bench", !game.yard.Fits);
            yield return Shot("decor_2_blocked");
            yield return Click("decor-put");
            Check("it stays in the hand", State.decor.Count == 1);
            yield return Click("decor-store");

            // A garden with every piece.
            var spots = new[] { (-4.5f, -6.5f), (-4.5f, -5f), (-6f, -6f), (-6f, -4.2f), (6.5f, -7.5f), (14.6f, -7f), (9.5f, -9f), (11f, -8f), (7.5f, -10f), (7.2f, -6.0f), (12.5f, -5.5f), (13f, -0.6f), (8f, -8f), (-6f, -7.6f), (10.3f, -6.8f) };
            Give("rug", 1); Give("cushion", 1);
            for (int i = 0; i < game.config.decor.Length; i++) game.Farm.PlaceDecor(game.config.decor[i], spots[i].Item1, spots[i].Item2, 4);
            State.coins += 10_000;
            yield return Frames();
            Check("every piece stands on the ground", State.decor.Count == 16 && game.Farm.BeautyBonus > 10);
            var bench = State.decor.First(d => d.id == "fountain");
            yield return LookAt(new Vector3(bench.x, 0, bench.z));
            yield return Tap(game.cam.WorldToScreenPoint(new Vector3(bench.x, 0.5f, bench.z)));
            Check("a tap picks a piece up", game.yard.Moved == bench);
            yield return Click("decor-store");
            Check("and it can be stored", bench.stored && game.Farm.Stored("fountain") == 1);
            yield return Click("decor-done");
            yield return LookAt(new Vector3(9, 0, -5));
            yield return new WaitForSeconds(0.6f);
            Check("arranging ends", !game.yard.Open);
            yield return Shot("decor_3_garden");
            yield return Reopen();
            Check("decorations are saved", State.decor.Count == 16 && game.Farm.Stored("fountain") == 1);
        }

        /// <summary>Moves everything in the save into the past.</summary>
        void Shift(int seconds)
        {
            game.SendMessage("OnApplicationQuit");
            game.enabled = false;
            var s = SaveFile.Load();
            long by = seconds * 1000L;
            s.lastSeenMs += by;
            foreach (var p in s.plots) p.plantedAtMs += by;
            foreach (var t in s.trees) t.startedAtMs += by;
            foreach (var w in s.workshops) w.startedAtMs += by;
            foreach (var o in s.orders.Where(o => o.Waiting)) o.readyAtMs += by;
            SaveFile.Write(s);
        }

        IEnumerator Reopen()
        {
            Destroy(game);
            yield return null;
            SceneManager.LoadScene(0);
            yield return null;
            yield return null;
            Find();
            yield return SkipIntro();
        }
    }
}
#endif
