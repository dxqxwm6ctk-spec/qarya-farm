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
                    var shop = farm.WorkshopOf(def.id);
                    Assert.IsFalse(shop.Start(recipe), "not owned");
                    Assert.IsTrue(shop.Buy(), def.id);
                    Assert.IsFalse(shop.Start(recipe), "no goods");
                    foreach (var input in recipe.inputs) { Assert.IsNotNull(config.Item(input.id), input.id); Give(farm, input.id, input.count); }
                    Assert.IsTrue(shop.Start(recipe), recipe.output);
                    foreach (var input in recipe.inputs) Assert.AreEqual(0, farm.StockOf(input.id));
                    Assert.IsEmpty(shop.Collect());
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
                Assert.IsTrue(config.Item(id) != null || config.Workshop(id) != null, g.id);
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
                for (int i = 0; i < farm.State.plots.Count; i++)
                {
                    farm.Harvest(i);
                    if (i < 3 || !farm.Plant(i, "tomato")) farm.Plant(i, "wheat");
                }
                for (int i = 0; i < config.trees.Length; i++) { farm.PickTree(i); farm.BuyTree(i); }
                foreach (var w in farm.Workshops)
                {
                    if (w.Buy()) pace.Append($", {w.Def.id} {(now - start) / 60000f:0.0}");
                    w.Collect();
                    foreach (var r in w.Def.recipes) w.Start(r);
                }
                for (int i = 0; i < 3; i++) farm.Deliver(i);
                foreach (var item in config.items) if (farm.StockOf(item.id) > 8) farm.Sell(item.id, 2);
                Assert.GreaterOrEqual(farm.State.coins, 0);
            }
            Assert.IsTrue(farm.Workshops.All(w => w.Data.owned));
            TestContext.WriteLine($"PACE seed {seed}: level 8 {(now - start) / 60000f:0.0} min{pace}");
        }
    }
}
