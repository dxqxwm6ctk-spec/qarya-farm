using System;
using System.Collections.Generic;
using System.Linq;

namespace Qarya
{
    public enum PlotStatus { Empty, Growing, Ripe }
    /// <summary>Shared by trees and the press.</summary>
    public enum SiteStatus { Locked, ForSale, Idle, Busy, Ready }

    /// <summary>Game rules only: no scene, input or UI. All timers use wall-clock time, so they continue while the game is closed.</summary>
    public class FarmLogic
    {
        public readonly FarmState State;
        /// <summary>Raised once for every level gained, with the new level.</summary>
        public event Action<int> LeveledUp;

        readonly FarmConfig config;
        readonly Func<long> nowMs;
        readonly Func<int, int> random;

        /// <param name="random">Returns a number from 0 up to, not including, its argument.</param>
        public FarmLogic(FarmConfig config, FarmState saved, Func<long> nowMs, Func<int, int> random = null)
        {
            this.config = config;
            this.nowMs = nowMs;
            this.random = random ?? new Random().Next;
            State = saved ?? new FarmState { coins = config.startingCoins };
            State.level = Math.Max(1, State.level);
            while (State.plots.Count < config.plotCount) State.plots.Add(new PlotData());
            while (State.trees.Count < config.grove.trees) State.trees.Add(new TreeData());
            while (State.orders.Count < config.orders.slots) State.orders.Add(new OrderData());
            // Things removed from the config must not break an old save.
            foreach (var p in State.plots)
                if (!string.IsNullOrEmpty(p.cropId) && config.Find(p.cropId) == null) p.cropId = "";
            foreach (var o in State.orders)
                if (o.lines.Any(l => config.Item(l.cropId) == null)) o.lines.Clear();
            if (State.press.working) { State.press.working = false; State.press.batches = 1; }
            Tick();
        }

        /// <summary>0 to 1. If the device clock was moved back, the timer restarts instead of hanging.</summary>
        float Progress(ref long startedAt, float seconds)
        {
            long now = nowMs();
            if (startedAt > now) startedAt = now;
            return (float)Math.Min(1.0, (now - startedAt) / 1000.0 / seconds);
        }

        static int Left(float progress, float seconds) => (int)Math.Ceiling((1f - progress) * seconds);

        // ---------- stock ----------

        public int StockOf(string itemId) => State.stock.Find(s => s.cropId == itemId)?.count ?? 0;
        public int TotalStock => State.stock.Sum(s => s.count);

        void AddStock(string itemId, int amount)
        {
            var entry = State.stock.Find(s => s.cropId == itemId);
            if (entry == null) State.stock.Add(entry = new StockData { cropId = itemId });
            entry.count += amount;
        }

        /// <summary>Sells up to the given amount and returns the coins earned.</summary>
        public int Sell(string itemId, int amount)
        {
            var item = config.Item(itemId);
            amount = Math.Min(amount, StockOf(itemId));
            if (item == null || amount <= 0) return 0;
            AddStock(itemId, -amount);
            State.coins += amount * item.sellPrice;
            return amount * item.sellPrice;
        }

        // ---------- fields ----------

        public CropDef CropAt(int plot)
        {
            var id = State.plots[plot].cropId;
            return string.IsNullOrEmpty(id) ? null : config.Find(id);
        }

        public float Progress(int plot)
        {
            var crop = CropAt(plot);
            return crop == null ? 0f : Progress(ref State.plots[plot].plantedAtMs, crop.growSeconds);
        }

        public PlotStatus Status(int plot) =>
            CropAt(plot) == null ? PlotStatus.Empty : Progress(plot) >= 1f ? PlotStatus.Ripe : PlotStatus.Growing;

        public int SecondsLeft(int plot) => CropAt(plot) == null ? 0 : Left(Progress(plot), CropAt(plot).growSeconds);

        /// <summary>Seeds are free for a player with nothing left to grow, sell or pay with, so nobody gets stuck.</summary>
        public int SeedCost(string cropId)
        {
            int cost = config.Find(cropId).seedCost;
            bool stuck = State.coins < cost && TotalStock == 0 && State.press.batches + State.press.done == 0 && State.plots.All(p => string.IsNullOrEmpty(p.cropId));
            return stuck ? 0 : cost;
        }

        public bool Plant(int plot, string cropId)
        {
            if (config.Find(cropId) == null || Status(plot) != PlotStatus.Empty) return false;
            int cost = SeedCost(cropId);
            if (State.coins < cost) return false;
            State.coins -= cost;
            State.plots[plot].cropId = cropId;
            State.plots[plot].plantedAtMs = nowMs();
            return true;
        }

        public bool Harvest(int plot)
        {
            if (Status(plot) != PlotStatus.Ripe) return false;
            AddStock(State.plots[plot].cropId, 1);
            State.plots[plot].cropId = "";
            AddXp(config.harvestXp);
            return true;
        }

        // ---------- olive trees ----------

        public float TreeProgress(int tree) => Progress(ref State.trees[tree].startedAtMs, config.grove.growSeconds);

        public SiteStatus TreeStatus(int tree) =>
            State.trees[tree].owned ? TreeProgress(tree) >= 1f ? SiteStatus.Ready : SiteStatus.Busy
            : State.level < config.grove.level ? SiteStatus.Locked : SiteStatus.ForSale;

        public int TreeSecondsLeft(int tree) => Left(TreeProgress(tree), config.grove.growSeconds);

        public bool BuyTree(int tree)
        {
            if (TreeStatus(tree) != SiteStatus.ForSale || State.coins < config.grove.price) return false;
            State.coins -= config.grove.price;
            State.trees[tree].owned = true;
            State.trees[tree].startedAtMs = nowMs();
            return true;
        }

        public bool PickTree(int tree)
        {
            if (TreeStatus(tree) != SiteStatus.Ready) return false;
            AddStock(config.grove.itemId, config.grove.yield);
            State.trees[tree].startedAtMs = nowMs();
            AddXp(config.harvestXp * config.grove.yield);
            return true;
        }

        // ---------- press ----------

        bool pressChanged;

        /// <summary>Moves batches whose time has passed to the finished pile, also those finished while the game was closed.</summary>
        bool Settle()
        {
            var press = State.press;
            long now = nowMs(), length = (long)(config.press.seconds * 1000);
            if (press.startedAtMs > now) press.startedAtMs = now;
            bool any = false;
            while (press.batches > 0 && now - press.startedAtMs >= length)
            {
                press.batches--;
                press.done++;
                press.startedAtMs += length;
                any = true;
            }
            pressChanged |= any;
            return any;
        }

        public bool Pressing { get { Settle(); return State.press.batches > 0; } }

        /// <summary>Progress of the current batch, 0 to 1.</summary>
        public float PressProgress => Pressing ? Progress(ref State.press.startedAtMs, config.press.seconds) : 0;

        public SiteStatus PressStatus =>
            !State.press.owned ? State.level < config.press.level ? SiteStatus.Locked : SiteStatus.ForSale
            : Pressing ? State.press.done > 0 ? SiteStatus.Ready : SiteStatus.Busy
            : State.press.done > 0 ? SiteStatus.Ready : SiteStatus.Idle;

        public int PressSecondsLeft => Pressing ? Left(PressProgress, config.press.seconds) : 0;

        public bool BuyPress()
        {
            if (PressStatus != SiteStatus.ForSale || State.coins < config.press.price) return false;
            State.coins -= config.press.price;
            State.press.owned = true;
            return true;
        }

        public bool CanStartPress =>
            State.press.owned && State.press.batches + State.press.done < config.press.slots && StockOf(config.press.inputId) >= config.press.inputCount;

        /// <summary>Loads one batch. It starts now, or after the ones before it.</summary>
        public bool StartPress()
        {
            if (!CanStartPress) return false;
            if (!Pressing) State.press.startedAtMs = nowMs();
            State.press.batches++;
            AddStock(config.press.inputId, -config.press.inputCount);
            return true;
        }

        /// <summary>Collects every finished batch and returns how many items that gave.</summary>
        public int CollectPress()
        {
            Settle();
            int done = State.press.done, items = done * config.press.outputCount;
            if (done == 0) return 0;
            State.press.done = 0;
            AddStock(config.press.outputId, items);
            AddXp(config.pressXp * done);
            return items;
        }

        // ---------- orders ----------

        /// <summary>Fills free order slots whose wait is over. Returns true when something new arrived.</summary>
        public bool Tick()
        {
            bool changed = Settle() | pressChanged;
            pressChanged = false;
            foreach (var order in State.orders)
                if (order.Waiting && OrderSecondsLeft(order) == 0) { FillOrder(order); changed = true; }
            return changed;
        }

        public int OrderSecondsLeft(OrderData order)
        {
            double left = (order.readyAtMs - nowMs()) / 1000.0;
            // Longer than any possible wait means the device clock moved.
            return left <= 0 || left > Math.Max(config.orders.nextSeconds, config.orders.skipSeconds) + 1 ? 0 : (int)Math.Ceiling(left);
        }

        /// <summary>Only asks for things the player can already make.</summary>
        bool CanMake(ItemDef item) =>
            State.level >= item.level
            && (item.id != config.grove.itemId || State.trees.Any(t => t.owned))
            && (item.id != config.press.outputId || State.press.owned);

        void FillOrder(OrderData order)
        {
            var choices = config.items.Where(CanMake).ToList();
            if (choices.Count == 0) return;
            int lines = Math.Min(choices.Count, 1 + random(2)), value = 0;
            for (int i = 0; i < lines; i++)
            {
                var item = choices[random(choices.Count)];
                choices.Remove(item);
                int least = (item.maxPerOrder + 1) / 2, count = least + random(item.maxPerOrder - least + 1);
                order.lines.Add(new StockData { cropId = item.id, count = count });
                value += count * item.sellPrice;
            }
            var free = config.orders.customers.Where(c => State.orders.All(o => o.customer != c)).ToArray();
            order.customer = free.Length > 0 ? free[random(free.Length)] : config.orders.customers[0];
            order.coins = (int)Math.Round(value * config.orders.coinFactor);
            order.xp = 2 + value / 6;
        }

        public bool CanDeliver(int slot)
        {
            var order = State.orders[slot];
            return !order.Waiting && order.lines.All(l => StockOf(l.cropId) >= l.count);
        }

        public bool Deliver(int slot)
        {
            if (!CanDeliver(slot)) return false;
            var order = State.orders[slot];
            foreach (var line in order.lines) AddStock(line.cropId, -line.count);
            State.coins += order.coins;
            int xp = order.xp;
            Free(order, config.orders.nextSeconds);
            AddXp(xp);
            return true;
        }

        public bool Skip(int slot)
        {
            if (State.orders[slot].Waiting) return false;
            Free(State.orders[slot], config.orders.skipSeconds);
            return true;
        }

        void Free(OrderData order, float seconds)
        {
            order.lines.Clear();
            order.customer = "";
            order.readyAtMs = nowMs() + (long)(seconds * 1000);
        }

        // ---------- levels ----------

        public bool MaxLevel => State.level > config.xpPerLevel.Length;
        public int XpNeeded => MaxLevel ? 0 : config.xpPerLevel[State.level - 1];

        void AddXp(int amount)
        {
            State.xp += amount;
            while (!MaxLevel && State.xp >= XpNeeded)
            {
                State.xp -= XpNeeded;
                State.level++;
                State.coins += config.levelCoins * State.level;
                LeveledUp?.Invoke(State.level);
            }
        }
    }
}
