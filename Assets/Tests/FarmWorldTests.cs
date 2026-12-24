using System;
using System.Linq;
using NUnit.Framework;

namespace Qarya.Tests
{
    /// <summary>Seasons, weather, market, feasts, areas and small games.</summary>
    public partial class FarmLogicTests
    {
        const long Hour = 3_600_000;
        static long Ms(int y, int m, int d, int h = 12) => new DateTimeOffset(y, m, d, h, 0, 0, TimeSpan.FromHours(3)).ToUnixTimeMilliseconds();

        [TearDown] public void Forget() { FarmLogic.Fixed = null; FarmLogic.FixedFeast = null; }

        [Test]
        public void Seasons_FollowEachOther_AndHelpTheirCrops()
        {
            var farm = Rich(30);
            Assert.AreEqual(Season.Spring, farm.Season);
            long born = farm.State.bornMs;
            foreach (var s in new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring }) { now += 48 * Hour; Assert.AreEqual(s, farm.Season); }
            Assert.AreEqual(born, Make(Reload(farm.State)).State.bornMs, "saved");

            var mint = config.Item("mint");
            int inSpring = farm.PriceOf(mint);
            farm.Plant(0, "mint"); farm.Plant(1, "tomato");
            Assert.AreEqual((38, 40), (farm.SecondsLeft(0), farm.SecondsLeft(1)), "mint is quicker in spring");
            farm.Begin(Season.Summer);
            Assert.Less(farm.PriceOf(mint), inSpring);
            Assert.AreEqual(38, farm.SecondsLeft(0), "a planted crop keeps its pace");
            foreach (Season s in Enum.GetValues(typeof(Season)))
            {
                farm.Begin(s);
                Assert.IsTrue(config.crops.Any(farm.InSeason) && config.trees.Any(t => t.seasons.Contains(s)), $"{s} has something");
            }
            farm.Begin(Season.Autumn);
            Assert.AreEqual(config.trees[0].yield + 1, farm.TreeYield(0));
        }

        [Test]
        public void ClockMovedBack_StartsTheYearAgain()
        {
            var farm = Rich(5);
            now = 500_000;
            Assert.AreEqual(Season.Spring, Make(Reload(farm.State)).Season);
        }

        [Test]
        public void Rain_WatersTheOpenFields_ButNotTheGreenhouse()
        {
            var farm = Rich(30);
            farm.State.lands.Add("greenhouse");
            int inside = farm.State.plots.Count - 1;
            farm.Plant(0, "tomato"); farm.Plant(inside, "tomato");
            Assert.AreEqual((40, 30), (farm.SecondsLeft(0), farm.SecondsLeft(inside)), "always in season inside");
            FarmLogic.Fixed = Weather.Sun;
            farm.Tick();
            Assert.IsFalse(farm.State.plots[0].watered);
            FarmLogic.Fixed = Weather.Rain;
            farm.Tick();
            Assert.AreEqual((30, 30, false), (farm.SecondsLeft(0), farm.SecondsLeft(inside), farm.State.plots[inside].watered));
            farm.Tick();
            Assert.AreEqual(30, farm.SecondsLeft(0), "once per crop");
        }

        [Test]
        public void Weather_FitsTheSeason_AndNeverStartsWithRain()
        {
            var farm = Rich(5);
            Assert.AreEqual(Weather.Sun, farm.Weather);
            var seen = new System.Collections.Generic.Dictionary<(Season, Weather), int>();
            for (int i = 0; i < 4 * 48 * 60 / 8; i++) { now += 8 * 60_000; seen.TryGetValue((farm.Season, farm.Weather), out int n); seen[(farm.Season, farm.Weather)] = n + 1; }
            Assert.IsFalse(seen.ContainsKey((Season.Summer, Weather.Rain)));
            Assert.IsTrue(seen.Keys.Where(k => k.Item2 == Weather.Snow).All(k => k.Item1 == Season.Winter) && seen.ContainsKey((Season.Winter, Weather.Snow)));
            Assert.IsTrue(seen[(Season.Winter, Weather.Rain)] > 40 && seen[(Season.Summer, Weather.Sun)] > 200);
        }

        [Test]
        public void FridayMarket_OpensOneDay_AndHasLimits()
        {
            now = Ms(2026, 12, 24);
            var farm = Rich(24);
            farm.Tick();
            Assert.AreEqual((false, 1), (farm.MarketOpen, farm.DaysToMarket));
            now = Ms(2026, 12, 25, 1);
            farm.Tick();
            Assert.IsTrue(farm.MarketOpen, "Friday starts at midnight in Jordan");
            var m = farm.Market;
            Assert.AreNotEqual(m.wanted, m.cheap);
            int price = config.Item(m.wanted).sellPrice * 2, most = farm.WantedLeft, coins = farm.State.coins;
            Give(farm, m.wanted, most + 3);
            Assert.AreEqual(price * most, farm.SellAtMarket());
            Assert.AreEqual((3, 0, coins + price * most), (farm.StockOf(m.wanted), farm.SellAtMarket(), farm.State.coins));
            farm.State.coins = 1_000_000;
            Assert.Less(farm.CheapPrice, config.Item(m.cheap).sellPrice);
            while (farm.BuyAtMarket()) { }
            Assert.AreEqual(0, farm.CheapLeft);
            Assert.AreEqual(m.wanted, Make(Reload(farm.State)).Market.wanted);
            now += 24 * Hour;
            Assert.IsFalse(farm.MarketOpen);
            Assert.AreEqual(0, farm.SellAtMarket());
            now += 6 * 24 * Hour;
            farm.Tick();
            Assert.AreEqual(most > 0, farm.Market.sold == 0, "a new Friday, new goods");
        }

        [Test]
        public void Ramadan_AndEid_ComeByTheCalendar()
        {
            Assert.AreEqual((Feast.Ramadan, Feast.Eid, Feast.None), (FarmLogic.FeastOn(new DateTime(2027, 2, 20)), FarmLogic.FeastOn(new DateTime(2027, 3, 10)), FarmLogic.FeastOn(new DateTime(2027, 4, 10))));
            now = Ms(2027, 2, 20);
            var farm = Rich(10);
            var oven = farm.WorkshopOf("oven");
            Assert.IsTrue(farm.Knows(oven.Recipe("qatayef")));
            Assert.IsFalse(farm.Knows(oven.Recipe("maamoul")));
            Assert.AreEqual(100, farm.Iftar().count);
            Assert.IsNull(farm.Iftar(), "once a day");
            now += 24 * Hour;
            Assert.IsNotNull(farm.Iftar());
            now = Ms(2027, 3, 10);
            Assert.AreEqual(150, farm.Eidiya(config.customers[0]));
            Assert.AreEqual(0, farm.Eidiya(config.customers[0]));
            Assert.AreEqual(150, farm.Eidiya(config.customers[1]));
            farm = Make(Reload(farm.State));
            Assert.AreEqual(0, farm.Eidiya(config.customers[1]), "saved");
            now = Ms(2027, 5, 17);
            Assert.AreEqual(Feast.Eid, farm.Feast);
            Assert.AreEqual(150, farm.Eidiya(config.customers[1]), "the other Eid");
            now = Ms(2026, 12, 24);
            Assert.AreEqual(Feast.Ramadan, farm.NextFeast.feast);
        }

        [Test]
        public void Rugs_AreMadeAndLaidOut()
        {
            var farm = Rich(30);
            var rug = config.Decor("rug");
            Assert.IsFalse(farm.CanTake(rug));
            Assert.IsNull(farm.PlaceDecor(rug, 5, 5, 0));
            Give(farm, "rug", 1);
            int coins = farm.State.coins;
            var piece = farm.PlaceDecor(rug, 5, 5, 0);
            Assert.AreEqual((0, coins, 22), (farm.StockOf("rug"), farm.State.coins, farm.Beauty));
            farm.StoreDecor(piece);
            Assert.IsNotNull(farm.PlaceDecor(rug, 7, 7, 0), "a stored one needs no new rug");
        }

        [Test]
        public void SmallTalk_FollowsSeasonWeatherAndFeast()
        {
            var farm = Rich(5);
            string All() => string.Concat(Enumerable.Range(0, 300).Select(_ => FarmStory.Saying("teta", 0, false, farm)));
            FarmLogic.Fixed = Weather.Sun;
            StringAssert.Contains("الدحنون", All());
            farm.Begin(Season.Winter);
            StringAssert.Contains("العدس", All());
            StringAssert.DoesNotContain("الدحنون", All());
            FarmLogic.Fixed = Weather.Rain;
            StringAssert.Contains("شمسية", All());
            FarmLogic.FixedFeast = Feast.Eid;
            StringAssert.Contains("الكعك", All());
        }

        [Test]
        public void SmallGames_PayOnceInAWhile()
        {
            var farm = Rich(5);
            Assert.IsNull(farm.FinishGame("olives", 0));
            Assert.AreEqual(6, farm.FinishGame("olives", 3).count);
            Assert.IsNull(farm.FinishGame("olives", 3));
            Assert.AreEqual(("bread", 2), (farm.FinishGame("dough", 2).id, farm.StockOf("bread")));
            Assert.AreEqual(600, farm.GameSecondsLeft("olives"));
            now += 600_000;
            Assert.AreEqual(6, farm.FinishGame("olives", 3).count);
        }

        [Test]
        public void DogAndCat_Help()
        {
            var farm = Rich(5);
            int Wait() { farm.Skip(0); return farm.OrderSecondsLeft(farm.State.orders[0]); }
            int before = Wait();
            for (int i = 0; i < 100; i++) { farm.Pet("dog", 0); farm.Pet("cat", 0); now += 1_000_000; farm.Tick(); }
            Assert.AreEqual(5, farm.PetHearts("dog"));
            Assert.Less(Wait(), before);
            var oven = farm.WorkshopOf("oven");
            oven.Data.owned = true;
            int bread = 0;
            for (int i = 0; i < 60; i++) { Give(farm, "wheat", oven.Def.recipes[0].inputs[0].count); Assert.IsTrue(oven.Start(oven.Def.recipes[0]));  now += 600_000; farm.Tick(); bread += oven.Collect().Sum(g => g.count); foreach (var s in farm.State.stock.ToArray()) farm.Sell(s.cropId, s.count); }
            Assert.Greater(bread, 60 * oven.Def.recipes[0].count + 6, "the cat brings luck");
        }
    }
}
