using System;
using System.Collections.Generic;
using System.Linq;

namespace Qarya
{
    public enum PlotStatus { Empty, Growing, Ripe, /* not bought yet */ Closed }
    /// <summary>Shared by trees and workshops.</summary>
    public enum SiteStatus { Locked, ForSale, Idle, Busy, Ready }

    /// <summary>Game rules only: no scene, input or UI. All timers use wall-clock time, so they continue while the game is closed.</summary>
    public partial class FarmLogic
    {
        public readonly FarmState State;
        public readonly Workshop[] Workshops;

        readonly FarmConfig config;
        readonly Func<long> nowMs;
        readonly Func<int, int> random;
        bool changed;

        public FarmConfig Config => config;
        public long Now => nowMs();
        internal void MarkChanged() => changed = true;

        /// <param name="random">Returns a number from 0 up to, not including, its argument.</param>
        public FarmLogic(FarmConfig config, FarmState saved, Func<long> nowMs, Func<int, int> random = null)
        {
            this.config = config;
            this.nowMs = nowMs;
            this.random = random ?? new Random().Next;
            State = saved ?? new FarmState { coins = config.startingCoins };
            State.level = Math.Max(1, State.level);
            while (State.plots.Count < config.plotCount + config.lands.Sum(l => l.plots)) State.plots.Add(new PlotData());
            while (State.trees.Count < config.trees.Length) State.trees.Add(new TreeData());
            while (State.orders.Count < config.orders.slots) State.orders.Add(new OrderData());
            if (State.bornMs <= 0 || State.bornMs > nowMs()) State.bornMs = nowMs();
            State.store = Math.Clamp(State.store, 0, config.stores.Length - 1);
            // Things removed from the config must not break an old save.
            foreach (var p in State.plots)
                if (!string.IsNullOrEmpty(p.cropId) && config.Crop(p.cropId) == null) p.cropId = "";
            foreach (var o in State.orders)
                if (o.lines.Any(l => config.Item(l.cropId) == null)) o.lines.Clear();
            if (config.Item(State.market.wanted) == null || config.Item(State.market.cheap) == null) State.market = new MarketData();
            if (State.bus.crates.Any(c => config.Item(c.item) == null)) State.bus = new BusData();
            State.decor.RemoveAll(d => config.Decor(d.id) == null);
            State.house = Math.Clamp(State.house, 0, Math.Max(0, config.house.Length - 1));
            State.stock.RemoveAll(s => config.Item(s.cropId) == null);
            ReadOldPress();
            Workshops = config.workshops.Select(def =>
            {
                var data = State.workshops.Find(w => w.id == def.id);
                if (data == null) State.workshops.Add(data = new WorkshopData { id = def.id });
                return new Workshop(this, def, data);
            }).ToArray();
            CountWhatIsOwned();
            LookBack();
            Tick();
        }

        void ReadOldPress()
        {
            var old = State.press;
            if (!old.owned || State.workshops.Any(w => w.id == "press")) return;
            var press = new WorkshopData { id = "press", owned = true, startedAtMs = old.startedAtMs };
            press.queue.AddRange(Enumerable.Repeat("oil", old.working ? 1 : old.batches));
            press.done.AddRange(Enumerable.Repeat("oil", old.done));
            State.workshops.Add(press);
            State.press = new PressData();
        }

        public Workshop WorkshopOf(string id) => Array.Find(Workshops, w => w.Def.id == id);

        /// <summary>0 to 1. If the device clock was moved back, the timer restarts instead of hanging.</summary>
        internal float Progress(ref long startedAt, float seconds)
        {
            long now = nowMs();
            if (startedAt > now) startedAt = now;
            return (float)Math.Min(1.0, (now - startedAt) / 1000.0 / seconds);
        }

        internal static int Left(float progress, float seconds) => (int)Math.Ceiling((1f - progress) * seconds);

        /// <summary>Lets time pass. Returns true when something changed that should be saved and shown.</summary>
        public bool Tick()
        {
            foreach (var w in Workshops) w.Settle();
            FillOrders();
            RunBus();
            Rain();
            SetUpMarket();
            FinishGoals();
            FindPhotos();
            bool any = changed;
            changed = false;
            return any;
        }

        // ---------- coins and stock ----------

        internal bool Pay(int price)
        {
            if (State.coins < price) return false;
            State.coins -= price;
            return true;
        }

        void Earn(int coins)
        {
            State.coins += coins;
            Count("earn", coins);
        }

        public int StockOf(string itemId) => State.stock.Find(s => s.cropId == itemId)?.count ?? 0;
        public int TotalStock => State.stock.Sum(s => s.count);

        internal void AddStock(string itemId, int amount)
        {
            var entry = State.stock.Find(s => s.cropId == itemId);
            if (entry == null) State.stock.Add(entry = new StockData { cropId = itemId });
            entry.count += amount;
        }

        public int Capacity => config.stores[State.store].size;
        /// <summary>How much more fits. Goods never spoil; what does not fit waits where it is.</summary>
        public int Room => Math.Max(0, Capacity - TotalStock);
        public StoreDef NextStore => State.store + 1 < config.stores.Length ? config.stores[State.store + 1] : null;

        public bool GrowStore()
        {
            if (NextStore == null || State.level < NextStore.level || !Pay(NextStore.price)) return false;
            State.store++;
            Count("store");
            return true;
        }

        /// <summary>Adds goods the player made, and counts them.</summary>
        internal void Gain(string itemId, int amount)
        {
            AddStock(itemId, amount);
            Count($"get:{itemId}", amount);
        }

        /// <summary>Sells up to the given amount and returns the coins earned.</summary>
        public int Sell(string itemId, int amount)
        {
            var item = config.Item(itemId);
            amount = Math.Min(amount, StockOf(itemId));
            if (item == null || amount <= 0) return 0;
            AddStock(itemId, -amount);
            Earn(amount * PriceOf(item));
            Count("sell", amount);
            return amount * PriceOf(item);
        }

        // ---------- land and water ----------

        /// <summary>The land a plot lies on, or null for the first field.</summary>
        public LandDef LandOf(int plot)
        {
            int first = config.plotCount;
            if (plot < first) return null;
            foreach (var land in config.lands) if (plot < (first += land.plots)) return land;
            return null;
        }

        public bool PlotOpen(int plot) => plot < config.plotCount || Owns(LandOf(plot));
        public bool Owns(LandDef land) => land != null && State.lands.Contains(land.id);
        public SiteStatus LandStatus(LandDef land) => Owns(land) ? SiteStatus.Idle : State.level < land.level ? SiteStatus.Locked : SiteStatus.ForSale;

        public bool BuyLand(LandDef land)
        {
            if (LandStatus(land) != SiteStatus.ForSale || !Pay(land.price)) return false;
            State.lands.Add(land.id);
            Count("land");
            if (land.covered) Count(land.id);
            return true;
        }

        public bool FillCan()
        {
            if (State.level < config.waterLevel || State.water >= WaterMax) return false;
            State.water = WaterMax;
            return true;
        }

        public bool Water(int plot)
        {
            if (State.water <= 0 || Status(plot) != PlotStatus.Growing || State.plots[plot].watered) return false;
            Soak(plot);
            State.water--;
            Count("water");
            return true;
        }

        // ---------- fields ----------

        public CropDef CropAt(int plot)
        {
            var id = State.plots[plot].cropId;
            return string.IsNullOrEmpty(id) ? null : config.Crop(id);
        }

        public float Progress(int plot)
        {
            var crop = CropAt(plot);
            return crop == null ? 0f : Progress(ref State.plots[plot].plantedAtMs, GrowSeconds(plot));
        }

        public PlotStatus Status(int plot) =>
            !PlotOpen(plot) ? PlotStatus.Closed : CropAt(plot) == null ? PlotStatus.Empty : Progress(plot) >= 1f ? PlotStatus.Ripe : PlotStatus.Growing;

        public int SecondsLeft(int plot) => CropAt(plot) == null ? 0 : Left(Progress(plot), GrowSeconds(plot));

        /// <summary>The cheapest seed is free for a player with nothing left to grow, sell or pay with, so nobody gets stuck.</summary>
        public int SeedCost(string cropId)
        {
            int cost = config.Crop(cropId).seedCost;
            bool stuck = State.coins < cost && cost == config.crops.Min(c => c.seedCost) && TotalStock == 0
                && State.workshops.All(w => w.queue.Count + w.done.Count == 0) && State.plots.All(p => string.IsNullOrEmpty(p.cropId));
            return stuck ? 0 : cost;
        }

        public bool Plant(int plot, string cropId)
        {
            var crop = config.Crop(cropId);
            if (crop == null || State.level < crop.level || Status(plot) != PlotStatus.Empty || !Pay(SeedCost(cropId))) return false;
            State.plots[plot].cropId = cropId;
            State.plots[plot].plantedAtMs = nowMs();
            State.plots[plot].watered = State.plots[plot].rich = false;
            State.plots[plot].gold = GoldLuck(config.goldCropOneIn);
            State.plots[plot].quick = Covered(plot) || InSeason(crop);
            Count("plant");
            Count($"plant:{cropId}");
            return true;
        }

        /// <summary>Returns what the plot gave, or null when nothing was ripe.</summary>
        public Stack Harvest(int plot)
        {
            var p = State.plots[plot];
            int count = p.rich ? 2 : 1;
            if (Status(plot) != PlotStatus.Ripe || Room < count) return null;
            int xp = CropAt(plot).xp * (p.gold ? 3 : 1);
            var got = new Stack(p.gold ? Golden(p.cropId) : p.cropId, count);
            Gain(got.id, got.count);
            if (p.gold) { Count("golden", count); Count($"get:{p.cropId}", count); }
            p.cropId = "";
            Count("harvest");
            AddXp(xp);
            return got;
        }

        // ---------- trees ----------

        public float TreeProgress(int tree) => Progress(ref State.trees[tree].startedAtMs, config.trees[tree].growSeconds);

        public SiteStatus TreeStatus(int tree) =>
            State.trees[tree].owned ? TreeProgress(tree) >= 1f ? SiteStatus.Ready : SiteStatus.Busy
            : State.level < config.trees[tree].level ? SiteStatus.Locked : SiteStatus.ForSale;

        public int TreeSecondsLeft(int tree) => Left(TreeProgress(tree), config.trees[tree].growSeconds);

        public bool BuyTree(int tree)
        {
            if (TreeStatus(tree) != SiteStatus.ForSale || !Pay(config.trees[tree].price)) return false;
            State.trees[tree].owned = true;
            State.trees[tree].startedAtMs = nowMs();
            Count($"own:{config.trees[tree].itemId}");
            return true;
        }

        public Stack PickTree(int tree)
        {
            if (TreeStatus(tree) != SiteStatus.Ready || Room < TreeYield(tree)) return null;
            var def = config.trees[tree];
            var got = new Stack(def.itemId, TreeYield(tree));
            State.trees[tree].startedAtMs = nowMs();
            Gain(got.id, got.count);
            AddXp(def.xp);
            return got;
        }
    }
}
