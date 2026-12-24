using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Qarya.Tests
{
    public class FarmLogicTests
    {
        FarmConfig config;
        long now;

        [SetUp]
        public void SetUp()
        {
            now = 1_000_000;
            config = ScriptableObject.CreateInstance<FarmConfig>();
            config.startingCoins = 5;
            config.crops = new[] { new CropDef { id = "wheat", seedCost = 2, growSeconds = 20 } };
            config.items = new[]
            {
                new ItemDef { id = "wheat", sellPrice = 5, level = 1, maxPerOrder = 5 },
                new ItemDef { id = "olive", sellPrice = 8, level = 2, maxPerOrder = 5 },
                new ItemDef { id = "oil", sellPrice = 45, level = 3, maxPerOrder = 2 },
            };
        }

        FarmLogic Make(FarmState saved = null, int seed = 1) => new FarmLogic(config, saved, () => now, new System.Random(seed).Next);
        FarmLogic Rich(int level) => Make(new FarmState { coins = 1000, level = level });
        static FarmState Reload(FarmState s) => JsonUtility.FromJson<FarmState>(JsonUtility.ToJson(s));

        [Test]
        public void FullLoop_PlantGrowHarvestSell()
        {
            var farm = Make();
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.AreEqual(3, farm.State.coins);
            now += 19_999;
            Assert.AreEqual(PlotStatus.Growing, farm.Status(0));
            Assert.IsFalse(farm.Harvest(0));
            now += 1;
            Assert.IsTrue(farm.Harvest(0));
            Assert.AreEqual(PlotStatus.Empty, farm.Status(0));
            Assert.AreEqual(1, farm.State.xp);
            Assert.AreEqual(5, farm.Sell("wheat", 99));
            Assert.AreEqual(8, farm.State.coins);
            Assert.AreEqual(0, farm.Sell("wheat", 1));
        }

        [Test]
        public void CannotPlantWithoutCoinsOrOnUsedPlot()
        {
            var farm = Make();
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.IsFalse(farm.Plant(0, "wheat"));
            Assert.IsTrue(farm.Plant(1, "wheat"));
            Assert.IsFalse(farm.Plant(2, "wheat"));
            Assert.AreEqual(1, farm.State.coins);
        }

        [Test]
        public void EverythingContinuesWhileClosed()
        {
            var farm = Rich(3);
            farm.Plant(3, "wheat");
            farm.BuyTree(1);
            farm.BuyPress();
            farm.State.stock.Add(new StockData { cropId = "olive", count = 4 });
            Assert.IsTrue(farm.StartPress());
            var saved = Reload(farm.State);
            now += 3_600_000;
            var reopened = Make(saved);
            Assert.AreEqual(PlotStatus.Ripe, reopened.Status(3));
            Assert.AreEqual(SiteStatus.Ready, reopened.TreeStatus(1));
            Assert.AreEqual(SiteStatus.Ready, reopened.PressStatus);
            Assert.AreEqual(farm.State.coins, reopened.State.coins);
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
        public void SaveFromBeforeOlives_StillLoads()
        {
            var old = JsonUtility.FromJson<FarmState>("{\"coins\":77,\"plots\":[{\"cropId\":\"wheat\",\"plantedAtMs\":5}],\"stock\":[{\"cropId\":\"wheat\",\"count\":4}]}");
            var farm = Make(old);
            Assert.AreEqual(77, farm.State.coins);
            Assert.AreEqual(1, farm.State.level);
            Assert.AreEqual(4, farm.StockOf("wheat"));
            Assert.AreEqual(PlotStatus.Ripe, farm.Status(0));
            Assert.AreEqual(3, farm.State.trees.Count);
            Assert.IsTrue(farm.State.orders.All(o => !o.Waiting));
        }

        [Test]
        public void TreesAndPress_FollowLevelPriceAndTime()
        {
            var poor = Make();
            poor.State.coins = 1000;
            Assert.AreEqual(SiteStatus.Locked, poor.TreeStatus(0));
            Assert.IsFalse(poor.BuyTree(0));
            Assert.IsFalse(poor.BuyPress());

            var farm = Rich(3);
            Assert.IsTrue(farm.BuyTree(0));
            Assert.IsFalse(farm.BuyTree(0));
            Assert.AreEqual(960, farm.State.coins);
            Assert.IsFalse(farm.PickTree(0));
            for (int i = 0; i < 2; i++) { now += 60_000; Assert.IsTrue(farm.PickTree(0)); }
            Assert.AreEqual(6, farm.StockOf("olive"));
            Assert.IsFalse(farm.StartPress());
            Assert.IsTrue(farm.BuyPress());
            Assert.IsTrue(farm.StartPress());
            Assert.AreEqual(2, farm.StockOf("olive"));
            Assert.AreEqual(0, farm.CollectPress());
            now += 40_000;
            Assert.AreEqual(1, farm.CollectPress());
            Assert.AreEqual(0, farm.CollectPress());
            Assert.AreEqual(1, farm.StockOf("oil"));
        }

        [Test]
        public void PressQueue_WorksOneBatchAfterAnother()
        {
            var farm = Rich(3);
            farm.BuyPress();
            farm.State.stock.Add(new StockData { cropId = "olive", count = 20 });
            Assert.IsTrue(farm.StartPress());
            now += 10_000;
            Assert.IsTrue(farm.StartPress());
            Assert.IsTrue(farm.StartPress());
            Assert.IsFalse(farm.StartPress(), "only three slots");
            Assert.AreEqual(8, farm.StockOf("olive"));
            now += 30_000;
            Assert.AreEqual(SiteStatus.Ready, farm.PressStatus);
            Assert.IsTrue(farm.Pressing);
            Assert.AreEqual(40, farm.PressSecondsLeft);
            Assert.IsTrue(farm.Tick());
            Assert.IsFalse(farm.StartPress(), "a finished batch keeps its slot until collected");
            Assert.AreEqual(1, farm.CollectPress());
            Assert.AreEqual(SiteStatus.Busy, farm.PressStatus);

            // Close the game: both remaining batches finish.
            var saved = Reload(farm.State);
            now += 600_000;
            farm = Make(saved);
            Assert.AreEqual(2, farm.CollectPress());
            Assert.AreEqual(SiteStatus.Idle, farm.PressStatus);

            // A new batch takes its full time, not the time since the last one ended.
            Assert.IsTrue(farm.StartPress());
            Assert.AreEqual(40, farm.PressSecondsLeft);
        }

        [Test]
        public void SaveFromBeforeTheQueue_KeepsItsBatch()
        {
            var old = JsonUtility.FromJson<FarmState>("{\"coins\":5,\"level\":3,\"press\":{\"owned\":true,\"working\":true,\"startedAtMs\":999000}}");
            var farm = Make(old);
            Assert.AreEqual(SiteStatus.Busy, farm.PressStatus);
            now += 40_000;
            Assert.AreEqual(1, farm.CollectPress());
        }

        [Test]
        public void Orders_PayMoreThanTheStall_AndTakeExactGoods()
        {
            var farm = Make();
            var order = farm.State.orders[0];
            Assert.IsFalse(farm.Deliver(0));
            int need = order.lines[0].count, pay = order.coins;
            Assert.Greater(pay, need * 5);
            farm.State.stock.Add(new StockData { cropId = "wheat", count = need + 2 });
            Assert.IsTrue(farm.Deliver(0));
            Assert.AreEqual(2, farm.StockOf("wheat"));
            Assert.AreEqual(5 + pay, farm.State.coins);
            Assert.IsFalse(farm.Deliver(0));
            Assert.IsFalse(farm.Tick());
            now += 8_000;
            Assert.IsTrue(farm.Tick());
            Assert.IsFalse(order.Waiting);
        }

        [Test]
        public void Orders_OnlyAskForWhatThePlayerCanMake()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                Assert.IsTrue(Make(new FarmState { level = 9 }, seed).State.orders.All(o => o.lines.All(l => l.cropId == "wheat")), "nothing bought yet");
                var state = new FarmState { level = 1 };
                Assert.IsTrue(Make(state, seed).State.orders.All(o => o.lines.Count > 0 && o.lines.All(l => l.count > 0)));
                Assert.AreEqual(3, state.orders.Select(o => o.customer).Distinct().Count());
            }
        }

        [Test]
        public void PlayerWithNothingLeft_GetsFreeSeeds()
        {
            var farm = Make();
            farm.State.coins = 0;
            Assert.AreEqual(0, farm.SeedCost("wheat"));
            Assert.IsTrue(farm.Plant(0, "wheat"));
            Assert.IsFalse(farm.Plant(1, "wheat"), "only the first is free");
        }

        [Test]
        public void SimplePlayer_ReachesEveryUnlock([NUnit.Framework.Range(1, 5)] int seed)
        {
            config.startingCoins = 20;
            var farm = Make(null, seed);
            int raised = 1;
            farm.LeveledUp += level => { Assert.AreEqual(raised + 1, level); raised = level; };
            long start = now, olives = 0, press = 0;
            while (farm.State.level < 6)
            {
                Assert.Less(now - start, 2 * 3_600_000, "stuck at level " + farm.State.level);
                now += 5_000;
                farm.Tick();
                for (int i = 0; i < 6; i++) { farm.Harvest(i); farm.Plant(i, "wheat"); }
                for (int i = 0; i < 3; i++) { farm.PickTree(i); if (farm.BuyTree(i) && olives == 0) olives = now; }
                if (farm.BuyPress()) press = now;
                farm.CollectPress();
                farm.StartPress();
                for (int i = 0; i < 3; i++) farm.Deliver(i);
                if (farm.StockOf("wheat") > 8) farm.Sell("wheat", 2);
                Assert.GreaterOrEqual(farm.State.coins, 0);
            }
            Assert.Greater(press, 0);
            TestContext.WriteLine($"PACE seed {seed}: olives {(olives - start) / 60000f:0.0} min, press {(press - start) / 60000f:0.0} min, level 6 {(now - start) / 60000f:0.0} min");
        }
    }
}
