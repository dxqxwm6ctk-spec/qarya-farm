using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Qarya.Tests
{
    /// <summary>The rules, with the content of the real game.</summary>
    public partial class FarmLogicTests
    {
        FarmConfig config;
        long now;

        [SetUp]
        public void SetUp()
        {
            now = 1_000_000;
            config = ScriptableObject.CreateInstance<FarmConfig>();
            FarmContent.AddMissing(config);
        }

        FarmLogic Make(FarmState saved = null, int seed = 1) => new FarmLogic(config, saved, () => now, new System.Random(seed).Next);
        /// <summary>A farm at this level whose goals are done, so gifts do not disturb the sums.</summary>
        FarmLogic Rich(int level)
        {
            var state = new FarmState { coins = 1000, level = level };
            state.done.AddRange(config.goals.Select(g => $"goal:{g.id}"));
            return Make(state);
        }
        static FarmState Reload(FarmState s) => JsonUtility.FromJson<FarmState>(JsonUtility.ToJson(s));
        static void Give(FarmLogic farm, string item, int count) => farm.AddStock(item, count);

        [Test]
        public void FullLoop_PlantGrowHarvestSell()
        {
            var farm = Make(new FarmState { coins = 5 });
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.AreEqual(3, farm.State.coins);
            now += 19_999;
            Assert.AreEqual(PlotStatus.Growing, farm.Status(0));
            Assert.IsNull(farm.Harvest(0));
            now += 1;
            Assert.AreEqual("wheat", farm.Harvest(0).id);
            Assert.AreEqual(PlotStatus.Empty, farm.Status(0));
            Assert.AreEqual(1, farm.State.xp);
            Assert.AreEqual(5, farm.Sell("wheat", 99));
            Assert.AreEqual(8, farm.State.coins);
            Assert.AreEqual(0, farm.Sell("wheat", 1));
        }

        [Test]
        public void CannotPlantWithoutCoinsLevelOrFreePlot()
        {
            var farm = Make(new FarmState { coins = 5 });
            Assert.IsFalse(farm.Plant(0, "tomato"), "level 1");
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.IsFalse(farm.Plant(0, "wheat"));
            Assert.IsTrue(farm.Plant(1, "wheat"));
            Assert.IsFalse(farm.Plant(2, "wheat"));
            Assert.AreEqual(1, farm.State.coins);
        }

        [Test]
        public void EverythingContinuesWhileClosed_AndIsReported()
        {
            var farm = Rich(3);
            var press = farm.WorkshopOf("press");
            farm.Plant(3, "wheat");
            farm.BuyTree(1);
            press.Buy();
            Give(farm, "olive", 4);
            Assert.IsTrue(press.Start(press.Def.recipes[0]));
            farm.State.lastSeenMs = now;
            int coins = farm.State.coins;
            var saved = Reload(farm.State);
            now += 3_600_000;
            var reopened = Make(saved);
            Assert.AreEqual(PlotStatus.Ripe, reopened.Status(3));
            Assert.AreEqual(SiteStatus.Ready, reopened.TreeStatus(1));
            Assert.AreEqual(SiteStatus.Ready, reopened.WorkshopOf("press").Status);
            Assert.AreEqual(coins, reopened.State.coins);
            Assert.AreEqual((60, 1, 1, "oil"), (reopened.Away.minutes, reopened.Away.plots, reopened.Away.trees, reopened.Away.made.Single().id));

            // What was already ready before the break is not news, and a short break is no break.
            reopened.State.lastSeenMs = now;
            saved = Reload(reopened.State);
            now += 600_000;
            Assert.IsFalse(Make(saved).Away.Any);
        }

        [Test]
        public void ClockMovedBack_RestartsTimersInsteadOfHanging()
        {
            var farm = Rich(2);
            farm.Plant(0, "wheat");
            farm.BuyTree(0);
            farm.Skip(0);
            now -= 500_000;
            Assert.AreEqual(0f, farm.Progress(0));
            Assert.AreEqual(20, farm.SecondsLeft(0));
            Assert.AreEqual(60, farm.TreeSecondsLeft(0));
            Assert.AreEqual(0, farm.OrderSecondsLeft(farm.State.orders[0]));
            now += 20_000;
            Assert.AreEqual(PlotStatus.Ripe, farm.Status(0));
        }

        [Test]
        public void SavesOfEarlierVersions_StillLoad()
        {
            var farm = Make(JsonUtility.FromJson<FarmState>("{\"coins\":77,\"plots\":[{\"cropId\":\"wheat\",\"plantedAtMs\":5}],\"stock\":[{\"cropId\":\"wheat\",\"count\":4}]}"));
            Assert.AreEqual((77, 1, 4), (farm.State.coins, farm.State.level, farm.StockOf("wheat")));
            Assert.AreEqual(PlotStatus.Ripe, farm.Status(0));
            Assert.IsTrue(farm.State.orders.All(o => !o.Waiting));

            // One press, first with a single batch, later with a queue.
            farm = Make(JsonUtility.FromJson<FarmState>("{\"coins\":5,\"level\":3,\"press\":{\"owned\":true,\"working\":true,\"startedAtMs\":999000}}"));
            Assert.AreEqual(SiteStatus.Busy, farm.WorkshopOf("press").Status);
            now += 40_000;
            Assert.AreEqual(1, farm.WorkshopOf("press").Collect().Single().count);
            farm = Make(JsonUtility.FromJson<FarmState>("{\"level\":3,\"trees\":[{\"owned\":true,\"startedAtMs\":7}],\"press\":{\"owned\":true,\"batches\":1,\"done\":1,\"startedAtMs\":" + now + "}}"));
            Assert.AreEqual((1, 1), (farm.WorkshopOf("press").Data.queue.Count, farm.WorkshopOf("press").Data.done.Count));
            Assert.AreEqual(SiteStatus.Ready, farm.TreeStatus(0));
            Assert.IsFalse(Make(Reload(farm.State)).State.press.owned, "moved only once");
        }

        [Test]
        public void TreesAndWorkshops_FollowLevelPriceAndTime()
        {
            var low = Rich(1);
            Assert.AreEqual(SiteStatus.Locked, low.TreeStatus(0));
            Assert.IsFalse(low.BuyTree(0));
            foreach (var w in low.Workshops) Assert.IsFalse(w.Buy(), w.Def.id);

            var farm = Rich(3);
            Assert.IsTrue(farm.BuyTree(0));
            Assert.IsFalse(farm.BuyTree(0));
            Assert.AreEqual(960, farm.State.coins);
            Assert.IsNull(farm.PickTree(0));
            for (int i = 0; i < 2; i++) { now += 60_000; Assert.AreEqual(3, farm.PickTree(0).count); }
            Assert.AreEqual(6, farm.StockOf("olive"));
        }

        [Test]
        public void EveryRecipe_TakesItsInputsAndGivesItsOutput()
        {
            foreach (var def in config.workshops)
                foreach (var recipe in def.recipes)
                {
                    var farm = Rich(30);
                    farm.State.coins = 100_000;
                    if (recipe.friend != "") farm.Once($"recipe:{recipe.output}");
                    var shop = farm.WorkshopOf(def.id);
                    Assert.IsFalse(shop.Start(recipe), "not owned");
                    Assert.IsTrue(shop.Buy(), def.id);
                    Assert.IsFalse(shop.Start(recipe), "no goods");
                    FarmLogic.FixedFeast = recipe.feast;
                    foreach (var input in recipe.inputs) { Assert.IsNotNull(config.Item(input.id), input.id); Give(farm, input.id, input.count); }
                    Assert.IsTrue(shop.Start(recipe), recipe.output);
                    foreach (var input in recipe.inputs) Assert.AreEqual(0, farm.StockOf(input.id));
                    Assert.IsEmpty(shop.Collect());
                    Assert.LessOrEqual(recipe.level, 30);
                    now += (long)(shop.Seconds(recipe) * 1000);
                    Assert.AreEqual(recipe.count, shop.Collect().Single().count);
                    Assert.AreEqual(recipe.count, farm.StockOf(recipe.output));
                    int cost = recipe.inputs.Sum(i => i.count * config.Item(i.id).sellPrice), value = recipe.count * config.Item(recipe.output).sellPrice;
                    Assert.Greater(value, cost, $"{recipe.output} must be worth more than what goes in");
                }
        }

        [Test]
        public void Queue_WorksOneBatchAfterAnother()
        {
            var farm = Rich(3);
            var press = farm.WorkshopOf("press");
            var oil = press.Def.recipes[0];
            press.Buy();
            Give(farm, "olive", 20);
            Assert.IsTrue(press.Start(oil));
            now += 10_000;
            Assert.IsTrue(press.Start(oil));
            Assert.IsTrue(press.Start(oil));
            Assert.IsFalse(press.Start(oil), "only three slots");
            Assert.AreEqual(8, farm.StockOf("olive"));
            now += 30_000;
            Assert.AreEqual(SiteStatus.Ready, press.Status);
            Assert.IsTrue(press.Working);
            Assert.AreEqual(40, press.SecondsLeft);
            Assert.IsTrue(farm.Tick());
            Assert.IsFalse(press.Start(oil), "a finished batch keeps its slot until collected");
            Assert.AreEqual(1, press.Collect().Single().count);
            Assert.AreEqual(SiteStatus.Busy, press.Status);

            // Close the game: both remaining batches finish.
            var saved = Reload(farm.State);
            now += 600_000;
            press = Make(saved).WorkshopOf("press");
            Assert.AreEqual(2, press.Collect().Single().count);
            Assert.AreEqual(SiteStatus.Idle, press.Status);

            // A new batch takes its full time, not the time since the last one ended.
            Assert.IsTrue(press.Start(oil));
            Assert.AreEqual(40, press.SecondsLeft);
        }

        [Test]
        public void Orders_PayMoreThanTheStall_AndTakeExactGoods()
        {
            var farm = Rich(1);
            farm.State.coins = 5;
            var order = farm.State.orders[0];
            Assert.IsFalse(farm.Deliver(0));
            int need = order.lines[0].count, pay = order.coins;
            Assert.Greater(pay, need * 5);
            Give(farm, "wheat", need + 2);
            Assert.IsTrue(farm.Deliver(0));
            Assert.AreEqual(2, farm.StockOf("wheat"));
            Assert.AreEqual(5 + pay, farm.State.coins);
            Assert.IsFalse(farm.Deliver(0));
            farm.Tick();
            Assert.IsTrue(order.Waiting);
            now += 8_000;
            Assert.IsTrue(farm.Tick());
            Assert.IsFalse(order.Waiting);
        }

        [Test]
        public void Orders_OnlyAskForWhatThePlayerCanMake()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var state = new FarmState { level = 9 };
                var farm = Make(state, seed);
                Assert.IsTrue(state.orders.All(o => o.lines.Count > 0 && o.lines.All(l => l.count > 0 && farm.CanMake(l.cropId))));
                Assert.IsTrue(state.orders.All(o => o.lines.All(l => config.Crop(l.cropId) != null)), "nothing bought yet");
                Assert.AreEqual(3, state.orders.Select(o => o.customer).Distinct().Count());
                Assert.IsTrue(state.orders.All(o => config.Customer(o.customer) != null));
            }
            var owner = Rich(5);
            Assert.IsFalse(owner.CanMake("oil"));
            owner.WorkshopOf("press").Buy();
            Assert.IsFalse(owner.CanMake("oil"), "a press without olive trees");
            owner.BuyTree(0);
            Assert.IsTrue(owner.CanMake("oil"));
        }

        [Test]
        public void PlayerWithNothingLeft_GetsFreeSeeds()
        {
            var farm = Make(new FarmState());
            Assert.AreEqual(0, farm.SeedCost("wheat"));
            Assert.AreNotEqual(0, farm.SeedCost("tomato"));
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.IsFalse(farm.Plant(1, "wheat"), "only the first is free");
        }

        [Test]
        public void Goals_FinishInOrderAndPayOnce()
        {
            var farm = Make();
            var finished = new System.Collections.Generic.List<string>();
            farm.GoalFinished += g => finished.Add(g.id);
            Assert.AreEqual("plant", farm.Goal.id);
            for (int i = 0; i < 3; i++) farm.Plant(i, "wheat");
            Assert.AreEqual(14, farm.State.coins);
            farm.Tick();
            Assert.AreEqual((19, "harvest"), (farm.State.coins, farm.Goal.id));
            farm.Tick();
            Assert.AreEqual(19, farm.State.coins);
            Assert.AreEqual(new[] { "plant" }, finished.ToArray());
            var reopened = Make(Reload(farm.State));
            Assert.AreEqual("harvest", reopened.Goal.id);
        }

        [Test]
        public void Achievements_AreEarnedOnceAndSurviveSaving()
        {
            var farm = Rich(1);
            int earned = 0;
            farm.Achieved += (a, step) => { if (a.id == "wheat") earned = step; };
            farm.Gain("wheat", 14);
            Assert.AreEqual(0, earned);
            farm.Gain("wheat", 1);
            Assert.AreEqual(1, earned);
            var again = Make(Reload(farm.State));
            earned = 0;
            again.Achieved += (a, step) => earned = step;
            again.Gain("wheat", 1);
            Assert.AreEqual(0, earned);
            Assert.AreEqual(1, again.AchievementStep(config.achievements.First(a => a.id == "wheat")));
        }

        [Test]
        public void Content_IsComplete()
        {
            Assert.IsTrue(config.achievements.Sum(a => a.targets.Length) >= 39);
            Assert.IsTrue(config.achievements.All(a => a.targets.SequenceEqual(a.targets.OrderBy(t => t))));
            foreach (var c in config.crops) Assert.IsNotNull(config.Item(c.id), c.id);
            foreach (var t in config.trees) Assert.IsNotNull(config.Item(t.itemId), t.itemId);
            foreach (var list in new[] { config.goals.Select(g => g.id), config.achievements.Select(a => a.id), config.items.Select(i => i.id), config.workshops.Select(w => w.id) })
                Assert.IsTrue(list.Distinct().Count() == list.Count());
            foreach (var g in config.goals.Where(g => g.counter.Contains(':')))
            {
                var id = g.counter.Split(':')[1];
                Assert.IsTrue(config.Item(id) != null || config.Workshop(id) != null || config.Place(id) != null, g.id);
            }
        }

        [Test]
        public void SimplePlayer_ReachesEveryUnlock([NUnit.Framework.Range(1, 5)] int seed)
        {
            var farm = Make(null, seed);
            int raised = 1;
            farm.LeveledUp += level => { Assert.AreEqual(raised + 1, level); raised = level; };
            long start = now;
            var pace = new System.Text.StringBuilder();
            while (farm.State.level < 8)
            {
                Assert.Less(now - start, 3 * 3_600_000, "stuck at level " + farm.State.level);
                now += 5_000;
                farm.Tick();
                Play(farm, w => pace.Append($", {w} {(now - start) / 60000f:0.0}"));
                Assert.GreaterOrEqual(farm.State.coins, 0);
            }
            Assert.IsTrue(farm.Workshops.All(w => w.Data.owned || w.Def.level > 8));
            TestContext.WriteLine($"PACE seed {seed}: level 8 {(now - start) / 60000f:0.0} min{pace}");
        }

        [Test]
        public void Water_SavesAQuarterOnce()
        {
            Assert.IsFalse(Rich(5).FillCan());
            var farm = Rich(6);
            farm.Plant(0, "wheat");
            Assert.IsFalse(farm.Water(0), "empty can");
            Assert.IsTrue(farm.FillCan());
            Assert.IsFalse(farm.FillCan(), "already full");
            now += 4_000;
            Assert.AreEqual(16, farm.SecondsLeft(0));
            Assert.IsTrue(farm.Water(0));
            Assert.AreEqual(12, farm.SecondsLeft(0));
            Assert.IsFalse(farm.Water(0), "once per crop");
            Assert.AreEqual(config.waterPerFill - 1, farm.State.water);
            now += 12_000;
            farm.Harvest(0);
            farm.Plant(0, "wheat");
            Assert.IsTrue(farm.Water(0), "a new crop can be watered again");
        }

        [Test]
        public void Land_OpensItsPlots()
        {
            var farm = Rich(7);
            Assert.AreEqual(22, farm.State.plots.Count);
            Assert.AreEqual(6, Enumerable.Range(0, 18).Count(farm.PlotOpen));
            Assert.IsFalse(farm.Plant(6, "wheat"));
            Assert.IsFalse(farm.BuyLand(config.lands[1]), "level 14");
            Assert.IsTrue(farm.BuyLand(config.lands[0]));
            Assert.IsFalse(farm.BuyLand(config.lands[0]));
            Assert.IsTrue(farm.Plant(9, "wheat"));
            Assert.AreEqual(PlotStatus.Closed, farm.Status(10));
            Assert.AreEqual(10, Enumerable.Range(0, 18).Count(Make(Reload(farm.State)).PlotOpen));
        }

        [Test]
        public void FullStore_KeepsGoodsWaiting()
        {
            var farm = Rich(5);
            var oven = farm.WorkshopOf("oven");
            farm.Plant(0, "wheat");
            farm.BuyTree(0);
            oven.Buy();
            Give(farm, "wheat", 6);
            oven.Start(oven.Def.recipes[0]);
            oven.Start(oven.Def.recipes[0]);
            Give(farm, "wheat", farm.Room - 1);
            now += 100_000;
            Assert.IsNull(farm.PickTree(0));
            Assert.AreEqual(1, oven.Collect().Single().count, "only one fits");
            Assert.IsEmpty(oven.Collect());
            Assert.IsNull(farm.Harvest(0));
            Assert.AreEqual((SiteStatus.Ready, PlotStatus.Ripe, 1), (farm.TreeStatus(0), farm.Status(0), oven.Data.done.Count), "nothing is lost");
            Assert.IsTrue(farm.GrowStore());
            Assert.IsFalse(farm.GrowStore(), "the next size needs a higher level");
            Assert.IsNotNull(farm.Harvest(0));
            Assert.AreEqual(1, oven.Collect().Single().count);

            // Saves from before there was a limit may hold more.
            var old = new FarmState();
            old.stock.Add(new StockData { cropId = "wheat", count = 500 });
            Assert.AreEqual((500, 0), (Make(old).StockOf("wheat"), Make(old).Room));
        }

        [Test]
        public void Video_FinishesOneBatch_FiveTimesADay()
        {
            var farm = Rich(8);
            var press = farm.WorkshopOf("press");
            press.Buy();
            for (int i = 0; i < 6; i++)
            {
                Give(farm, "olive", 8);
                press.Start(press.Def.recipes[0]);
                press.Start(press.Def.recipes[0]);
                Assert.AreEqual(i < 5, press.CanFinish);
                Assert.AreEqual(i < 5, press.FinishNow());
                if (i < 5) Assert.AreEqual((1, 1), (press.Data.done.Count, press.Data.queue.Count), "only the batch at work");
                now += 600_000;
                press.Collect();
            }
            Assert.AreEqual(0, farm.AdsLeft);
            now += 86_400_000;
            Assert.AreEqual(5, farm.AdsLeft, "a new day");
        }

        [Test]
        public void Upgrade_AddsASlotAndSpeed_AndKeepsProgress()
        {
            var farm = Rich(8);
            var press = farm.WorkshopOf("press");
            press.Buy();
            Give(farm, "olive", 4);
            press.Start(press.Def.recipes[0]);
            now += 20_000;
            Assert.IsFalse(press.Upgrade(), "level 9");
            farm.State.level = 9;
            int coins = farm.State.coins;
            Assert.IsTrue(press.Upgrade());
            Assert.AreEqual((coins - 240, 4, 17), (farm.State.coins, press.Slots, press.SecondsLeft));
            Assert.IsFalse(press.Upgrade(), "the next one needs level 15");
            farm.State.level = 15;
            farm.State.coins = 5000;
            Assert.IsTrue(press.Upgrade());
            Assert.IsNull(press.Next);
            Assert.AreEqual(5, Make(Reload(farm.State)).WorkshopOf("press").Slots);
            // The best press gives one more every fourth time.
            now += 60_000; farm.Tick(); press.Collect();
            int oil = 0;
            for (int i = 0; i < 8; i++) { Give(farm, "olive", 4); press.Start(press.Def.recipes[0]); now += 60_000; farm.Tick(); oil += press.Collect().Sum(g => g.count); }
            Assert.AreEqual(8 * press.Def.recipes[0].count + 2, oil);
        }

        /// <summary>One round of a sensible player: everything ripe is taken, everything empty is filled, surplus is sold.</summary>
        void Play(FarmLogic farm, System.Action<string> bought = null)
        {
            // Needs of the open orders and of the workshops come first.
            var need = new System.Collections.Generic.Dictionary<string, int>();
            void Want(string id, int n) { need.TryGetValue(id, out int had); need[id] = had + n; }
            // What the next repair needs is not cooked or baked away.
            var saved = new Stack[0];
            foreach (var line in farm.State.orders.SelectMany(o => o.lines)) Want(line.cropId, line.count);
            foreach (var w in farm.Workshops.Where(w => w.Data.owned))
                foreach (var r in w.Def.recipes.Where(farm.Knows)) foreach (var i in r.inputs) Want(i.id, i.count);

            if (config.places.FirstOrDefault(p => farm.PlaceOpen(p) && !farm.Restored(p.id)) is { } ruin) saved = ruin.steps[farm.PlaceStep(ruin)].items;
            foreach (var i in saved) Want(i.id, i.count);

            for (int i = 0; i < 3; i++) farm.Deliver(i);
            farm.GreetBus();
            farm.SellAtMarket();
            for (int i = 0; i < farm.Bus.crates.Count; i++) if (farm.StockOf(farm.Bus.crates[i].item) >= farm.Bus.crates[i].count + 2) farm.FillCrate(i);
            foreach (var crate in farm.Bus.crates.Where(k => !k.full)) Want(crate.item, crate.count);
            foreach (var shop in new[] { "coop", "sheep", "press" }) if (farm.WorkshopOf(shop).Data.owned) farm.Pet(shop, 0);
            if (farm.State.coins > 3000 && farm.StockOf("meat") < 1) farm.Purchase("meat");
            if (farm.NextDonkey != null && farm.State.coins > farm.NextDonkey.price * 2) farm.DressDonkey();
            if (farm.CounterOf("decor") < 40 && config.decor.LastOrDefault(d => d.level <= farm.State.level && d.price * 4 < farm.State.coins) is { } piece) farm.PlaceDecor(piece, farm.State.decor.Count * 3, 40, 0);
            var crops = config.crops.Where(c => c.level <= farm.State.level).ToArray();
            for (int i = 0; i < farm.State.plots.Count; i++)
            {
                farm.Harvest(i);
                if (farm.Status(i) != PlotStatus.Empty) continue;
                int Coming(string id) => farm.StockOf(id) + farm.State.plots.Count(p => p.cropId == id);
                var next = crops.FirstOrDefault(c => need.TryGetValue(c.id, out int n) && Coming(c.id) < n) ?? crops[i % crops.Length];
                if (!farm.Plant(i, next.id)) farm.Plant(i, "wheat");
                if (farm.State.water == 0) farm.FillCan();
                farm.Water(i);
                farm.Enrich(i);
            }
            for (int i = 0; i < config.trees.Length; i++) { farm.PickTree(i); farm.BuyTree(i); }
            foreach (var w in farm.Workshops)
            {
                if (w.Buy()) bought?.Invoke(w.Def.id);
                w.Collect();
                // The recipe there is least of goes first.
                foreach (var r in w.Def.recipes.OrderBy(r => farm.StockOf(r.output)))
                    if (r.inputs.All(i => farm.StockOf(i.id) - i.count >= saved.Where(s => s.id == i.id).Sum(s => s.count))) w.Start(r);
                if (w.Next != null && farm.State.coins > w.NextPrice * 2 && w.Upgrade()) bought?.Invoke(w.Def.id + "+");
            }
            foreach (var place in config.places) if (farm.State.coins > (farm.Restored(place.id) ? 0 : place.steps[farm.PlaceStep(place)].coins * 1.3f) && farm.Restore(place)) bought?.Invoke(place.id);
            if (farm.NextHouse != null && farm.State.coins > farm.NextHouse.price * 1.5f && farm.GrowHouse()) bought?.Invoke("house");
            if (farm.Chapter is { } c && farm.ChapterReady(c)) farm.EndChapter(c);
            foreach (var land in config.lands) if (farm.BuyLand(land)) bought?.Invoke(land.id);
            if (farm.NextStore != null && farm.State.coins > farm.NextStore.price * 1.5f) farm.GrowStore();
            foreach (var item in config.items)
            {
                need.TryGetValue(item.id, out int keep);
                int extra = farm.StockOf(item.id) - keep - 4;
                if (extra > 0 && (farm.Room < farm.Capacity / 3 || farm.State.level < 6)) farm.Sell(item.id, extra);
            }
        }

        /// <summary>Two weeks of five short visits a day. Prints the pace that the numbers give.</summary>
        [Test]
        public void TwoWeeks_OfShortVisits([NUnit.Framework.Range(1, 3)] int seed)
        {
            var farm = Make(null, seed);
            var days = new System.Text.StringBuilder();
            var bought = new System.Text.StringBuilder();
            int stuck = 0;
            for (int day = 1; day <= 14; day++)
            {
                for (int visit = 0; visit < 5; visit++)
                {
                    int before = farm.State.xp + farm.State.level * 100_000;
                    for (int step = 0; step < 120; step++)
                    {
                        now += 5_000;
                        farm.Tick();
                        int d = day;
                        Play(farm, w => bought.Append($" {w}:{farm.State.level}"));
                        Assert.GreaterOrEqual(farm.State.coins, 0);
                        Assert.LessOrEqual(farm.TotalStock, farm.Capacity);
                    }
                    if (farm.State.xp + farm.State.level * 100_000 == before) stuck++;
                    now += 3 * 3_600_000;
                }
                days.Append($" {farm.State.level}/{farm.State.coins}");
            }
            TestContext.WriteLine($"PACE two weeks, seed {seed}, level/coins per day:{days} | bought at level:{bought} | goal {farm.Goal?.id}");
            Assert.AreEqual(0, stuck, "every visit must bring progress");
            Assert.GreaterOrEqual(farm.State.level, 24);
        }

        [Test]
        public void Places_AreRepairedInOrder_AndHelp()
        {
            var farm = Rich(30);
            var (spring, shop) = (config.places[0], config.places[1]);
            Assert.IsFalse(farm.Restore(spring), "needs goods");
            Assert.IsFalse(farm.PlaceOpen(shop), "the spring comes first");
            while (!farm.Restored(spring.id))
            {
                foreach (var i in spring.steps[farm.PlaceStep(spring)].items) Give(farm, i.id, i.count);
                Assert.IsTrue(farm.Restore(spring));
            }
            Assert.IsFalse(farm.Restore(spring));
            Assert.AreEqual((config.waterPerFill + 4, true), (farm.WaterMax, farm.PlaceOpen(shop)));
            Assert.AreEqual(spring.id, farm.Chapter.about);
            Assert.IsTrue(farm.ChapterReady(farm.Chapter));
            farm.EndChapter(farm.Chapter);
            Assert.AreEqual("shop", farm.Chapter.about);
        }

        [Test]
        public void Friends_GiveWhatTheyPromise()
        {
            var farm = Rich(12);
            foreach (var who in config.customers)
            {
                Assert.AreEqual((config.friendSteps.Length, config.friendSteps.Length), (who.gifts.Length, who.tales.Length), who.id);
                foreach (var g in who.gifts.Select(g => g.Split(':')))
                    Assert.IsTrue(g[0] == "tale" || g[0] == "coins" && int.Parse(g[1]) > 0 || g[0] == "decor" && config.Decor(g[1]) != null || g[0] == "recipe" && config.Item(g[1]) != null, string.Join(":", g));
            }
            var sameer = config.Customer("سمير الخبّاز");
            int hearts = 0;
            farm.Befriended += (_, h) => hearts = h;
            var kaak = farm.WorkshopOf("oven").Recipe("kaak");
            Assert.IsFalse(farm.Knows(kaak));
            for (int i = 0; i < 8; i++)
            {
                var o = farm.State.orders[0];
                o.customer = sameer.name; o.lines.Clear(); o.lines.Add(new StockData { cropId = "wheat", count = 1 });
                Give(farm, "wheat", 1);
                Assert.IsTrue(farm.Deliver(0));
            }
            Assert.AreEqual((2, true), (hearts, farm.Knows(kaak)));
        }

        [Test]
        public void GoldenOrders_ComePayMore_AndLeave()
        {
            var farm = Make(null, 4);
            farm.State.level = 20;
            OrderData gold = null;
            for (int i = 0; i < 400 && gold == null; i++)
            {
                foreach (int s in new[] { 0, 1, 2 }) farm.Skip(s);
                now += 46_000;
                farm.Tick();
                Assert.LessOrEqual(farm.State.orders.Count(o => o.Gold), 1);
                gold = farm.State.orders.FirstOrDefault(o => o.Gold);
            }
            Assert.IsNotNull(gold);
            Assert.Greater(gold.coins, gold.lines.Sum(l => l.count * config.Item(l.cropId).sellPrice) * 2.5f);
            now += (long)(config.orders.goldSeconds * 1000) + 1000;
            farm.Tick();
            Assert.IsFalse(gold.Gold);
        }

        [Test]
        public void Decorations_CostOnce_AndBringBeauty()
        {
            var farm = Rich(10);
            var (jar, bench) = (config.Decor("jar"), config.Decor("bench"));
            int coins = farm.State.coins;
            var piece = farm.PlaceDecor(jar, 5, 5, 0);
            Assert.AreEqual((coins - jar.price, jar.beauty), (farm.State.coins, farm.Beauty));
            Assert.IsFalse(farm.DecorFits(bench, 5.3f, 5));
            Assert.IsTrue(farm.DecorFits(jar, 5.3f, 5, piece));
            farm.StoreDecor(piece);
            Assert.AreEqual((1, 0), (farm.Stored("jar"), farm.Beauty));
            farm.PlaceDecor(jar, 7, 7, 2);
            Assert.AreEqual((coins - jar.price, 1), (farm.State.coins, farm.State.decor.Count), "a stored piece is free");
            Assert.IsNull(farm.PlaceDecor(config.Decor("fountain"), 0, 0, 0), "level 21");
        }

        [Test]
        public void Manure_Doubles_AndGoldIsWorthMore()
        {
            var farm = Rich(12);
            farm.State.manure = 1;
            Assert.IsFalse(farm.Enrich(0), "nothing grows there");
            farm.Plant(0, "wheat"); farm.Plant(1, "wheat");
            Assert.IsTrue(farm.Enrich(0));
            Assert.IsFalse(farm.Enrich(1), "used up");
            farm.State.plots[0].gold = false; farm.State.plots[1].gold = true;
            now += 20_000;
            Assert.AreEqual(("wheat", 2), (farm.Harvest(0).id, farm.StockOf("wheat")));
            Assert.AreEqual("gold_wheat", farm.Harvest(1).id);
            Assert.AreEqual(3 * config.Item("wheat").sellPrice, farm.Sell("gold_wheat", 1));
            Assert.AreEqual(3, farm.CounterOf("get:wheat"), "golden wheat counts as wheat");
            farm.Plant(0, "wheat");
            Assert.IsFalse(farm.State.plots[0].rich, "one harvest per portion");
        }

        [Test]
        public void Bus_FillsAtLeisure_AndReturnsWithAPrize()
        {
            var farm = Rich(25);
            Assert.AreEqual(BusPhase.Loading, farm.Bus.phase);
            Assert.AreEqual(config.bus.crates, farm.Bus.crates.Select(c => c.item).Distinct().Count());
            foreach (var c in farm.Bus.crates) Give(farm, c.item, c.count);
            Assert.IsTrue(farm.FillCrate(0));
            Assert.IsFalse(farm.FillCrate(0));
            Assert.IsFalse(farm.SkipBus(), "goods are on it");
            now += 40 * 3_600_000L;
            farm = Make(Reload(farm.State));
            Assert.IsTrue(farm.Bus.crates[0].full, "it waits as long as it takes");
            for (int i = 1; i < config.bus.crates; i++) Assert.IsTrue(farm.FillCrate(i));
            Assert.IsNull(farm.GreetBus());
            farm.State.lastSeenMs = now;
            now += (long)(config.bus.awaySeconds * 1000);
            farm = Make(Reload(farm.State));
            Assert.IsTrue(farm.Away.bus);
            int coins = farm.State.coins, pay = farm.Bus.coins;
            var gift = farm.GreetBus();
            Assert.AreEqual((1, true), (farm.Stored(gift.id), farm.State.coins >= coins + pay));
            Assert.IsNull(farm.GreetBus());
            now += 61_000;
            farm.Tick();
            Assert.AreEqual(BusPhase.Loading, farm.Bus.phase);
            Assert.AreEqual(BusPhase.Gone, Rich(19).Bus.phase);
        }

        [Test]
        public void Donkey_SpeedsThePress_AndKeepsTheBatch()
        {
            var farm = Rich(12);
            farm.State.coins = 9000;
            var press = farm.WorkshopOf("press");
            Assert.IsFalse(farm.DressDonkey(), "no press, no donkey");
            press.Buy();
            Give(farm, "olive", 4);
            press.Start(press.Def.recipes[0]);
            now += 20_000;
            Assert.IsTrue(farm.DressDonkey());
            Assert.AreEqual((18, false), (press.SecondsLeft, farm.DressDonkey()));
        }

        [Test]
        public void Affection_WaitsAndBringsLuck_AndBeesLikeFlowers()
        {
            var farm = Rich(20);
            farm.State.coins = 100_000;
            Assert.IsTrue(farm.Pet("coop", 0));
            Assert.IsFalse(farm.Pet("coop", 0));
            Assert.IsTrue(farm.Pet("coop", 1));
            now += (long)(config.petSeconds * 1000);
            Assert.IsTrue(farm.Pet("coop", 0));
            Assert.AreEqual((1, config.petLuck), (farm.PetHearts("coop"), farm.PetLuck("coop")));
            var coop = farm.WorkshopOf("coop");
            coop.Buy();
            farm.State.store = 6;
            int eggs = 0;
            for (int i = 0; i < 200; i++) { Give(farm, "wheat", 3); coop.Start(coop.Def.recipes[0]); now += 40_000; eggs += coop.Collect().Single().count; farm.Sell("egg", 9); }
            Assert.That(eggs, Is.InRange(602, 640));
            Assert.AreEqual(config.manureMost, farm.State.manure);

            Assert.AreEqual(0, farm.BeeBonus);
            for (int i = 0; i < 4; i++) farm.PlaceDecor(config.Decor("jar"), config.hive.x + i, config.hive.y - 2, 0);
            farm.PlaceDecor(config.Decor("jar"), config.hive.x + 30, 0, 0);
            Assert.AreEqual((4, 1), (farm.BeeFriends, farm.BeeBonus));
            Assert.IsFalse(farm.Purchase("meat"), "Hani's shop is a ruin");
        }

        [Test]
        public void Story_IsComplete()
        {
            Assert.AreEqual(7, config.chapters.Length);
            foreach (var c in config.chapters)
            {
                Assert.IsTrue(c.about == "house" || config.Place(c.about) != null, c.id);
                Assert.IsTrue(c.opening.Length > 0 && c.ending.Length > 0);
            }
            foreach (var p in config.photos) Assert.IsTrue(p.counter != "" && p.text != "" && p.hint != "");
            for (int level = 2; level <= 30; level++) TestContext.WriteLine($"level {level}: {string.Join(", ", config.UnlocksAt(level))}");
        }
    }
}
