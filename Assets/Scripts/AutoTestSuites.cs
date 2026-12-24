#if DEVELOPMENT_BUILD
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
            yield return Shot("start_1");

            yield return Swipe(new[] { 0, 1, 2, 5, 4, 3 });
            yield return new WaitForSeconds(0.4f);
            Check("swipe planted 6 plots and the goal paid 5", State.coins == 13 && Count(PlotStatus.Growing) == 6 && game.Farm.Goal.id == "harvest");
            yield return Shot("start_2_planted");
            yield return Tap(PlotPos(1));
            Check("tapping a growing plot changes nothing", Count(PlotStatus.Growing) == 6);
            Wait(21);
            yield return new WaitForSeconds(0.6f);
            Check("all ripe", Count(PlotStatus.Ripe) == 6 && Hand());
            for (int p = 0; p < 6; p++) yield return Tap(PlotPos(p));
            Check("harvested 6, now the first order", game.Farm.StockOf("wheat") == 6 && game.Farm.Goal.id == "deliver");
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
            Grant(30, 90_000);
            while (game.Farm.GrowStore()) { }
            foreach (var view in game.workshops)
            {
                var shop = game.Farm.Workshops[view.spot.index];
                string id = shop.Def.id;
                yield return Visit(view);
                Check($"{id}: one tap does not buy", shop.Status == SiteStatus.ForSale);
                yield return Tap(Over(view.transform, 0.8f));
                Check($"{id}: bought", shop.Data.owned);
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
        }

        /// <summary>What must move while a workshop works. late is after most of the time has passed.</summary>
        IEnumerator During(string id, bool late)
        {
            switch (View(id))
            {
                case PressView press when !late:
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
                if (spot.kind == Spot.Kind.Customer) continue;
                bool reachable = new[] { 0.3f, 0.8f, 1.3f }.All(h => Physics.Raycast(game.cam.ScreenPointToRay(Over(spot.transform, h)), out var hit) && hit.collider.GetComponentInParent<Spot>() == spot);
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
            Vector2 ground = new Vector2(Screen.width * 0.7f, Screen.height * 0.93f);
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
            coins = State.coins;
            Shift(-3600);
            yield return Reopen();
            yield return new WaitForSeconds(0.5f);
            Check("coming back shows what happened", game.hud.PanelOpen && game.Farm.Away.plots == 3 && game.Farm.Away.made.Count == 2);
            Check("nothing was lost", State.coins == coins && Shop("oven").Data.owned && State.level == 6);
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

            foreach (var land in game.lands)
            {
                yield return Visit(land, 0.3f);
                yield return Tap(Over(land.transform, 0.3f));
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
            Check("every new plot can be reached and harvested", State.plots.Skip(6).All(p => p.cropId == "") && crops.All(c => game.Farm.StockOf(c.id) > 0));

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
