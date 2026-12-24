using System;
using System.Linq;

namespace Qarya
{
    /// <summary>Orders of the village people.</summary>
    public partial class FarmLogic
    {
        void FillOrders()
        {
            foreach (var order in State.orders)
                if (order.Gold && !order.Waiting && (nowMs() > order.goldUntilMs || order.goldUntilMs - nowMs() > config.orders.goldSeconds * 1000 + 1000))
                {
                    Free(order, config.orders.nextSeconds);
                    MarkChanged();
                }
            foreach (var order in State.orders)
                if (order.Waiting && OrderSecondsLeft(order) == 0) { FillOrder(order); MarkChanged(); }
        }

        public int OrderSecondsLeft(OrderData order)
        {
            double left = (order.readyAtMs - nowMs()) / 1000.0;
            // Longer than any possible wait means the device clock moved.
            return left <= 0 || left > Math.Max(config.orders.nextSeconds, config.orders.skipSeconds) + 1 ? 0 : (int)Math.Ceiling(left);
        }

        public int GoldSecondsLeft(OrderData order) => (int)Math.Max(0, (order.goldUntilMs - nowMs()) / 1000);

        /// <summary>True when the player owns everything needed to make this item.</summary>
        public bool CanMake(string itemId)
        {
            if (State.level < config.Item(itemId).level) return false;
            if (config.Crop(itemId) != null) return true;
            if (HaniSells(config.Item(itemId))) return true;
            for (int i = 0; i < config.trees.Length; i++)
                if (config.trees[i].itemId == itemId && State.trees[i].owned) return true;
            foreach (var w in Workshops)
                if (w.Data.owned && w.Recipe(itemId) is { } r && Knows(r) && r.inputs.All(i => CanMake(i.id))) return true;
            return false;
        }

        void FillOrder(OrderData order)
        {
            var choices = config.items.Where(i => i.maxPerOrder > 0 && CanMake(i.id)).ToList();
            if (choices.Count == 0) return;
            bool first = CounterOf("deliver") == 0 && State.level == 1 && order == State.orders[0];
            var free = config.customers.Where(c => State.orders.All(o => o.customer != c.name)).ToArray();
            var who = free.Length > 0 ? free[random(free.Length)] : config.customers[0];
            bool gold = State.level >= config.orders.goldLevel && State.orders.All(o => !o.Gold) && random(100) >= 100 - 100 / Math.Max(1, config.orders.goldOneIn - (Restored("square") ? 3 : 0));
            int lines = Math.Min(choices.Count, 1 + random(State.level < 12 ? 2 : 3)), value = 0;
            // Golden goods are asked for by name, but only when some are there.
            var golden = config.items.Where(i => i.id.StartsWith("gold_") && StockOf(i.id) > 0 && State.orders.All(o => o.lines.All(l => l.cropId != i.id))).ToArray();
            if (golden.Length > 0 && random(3) == 0)
            {
                var item = golden[random(golden.Length)];
                int count = Math.Min(2, StockOf(item.id));
                order.lines.Add(new StockData { cropId = item.id, count = count });
                value += count * item.sellPrice;
                lines--;
            }
            for (int i = 0; i < lines; i++)
            {
                var item = i == 0 && random(3) == 2 && choices.Find(c => c.id == who.likes) is { } liked ? liked : choices[random(choices.Count)];
                choices.Remove(item);
                int least = (item.maxPerOrder + 1) / 2, count = first ? least : least + random(item.maxPerOrder - least + 1);
                if (gold) count += (item.maxPerOrder + 1) / 2;
                order.lines.Add(new StockData { cropId = item.id, count = count });
                value += count * item.sellPrice;
            }
            order.customer = who.name;
            order.goldUntilMs = gold ? nowMs() + (long)(config.orders.goldSeconds * 1000) : 0;
            float more = (gold ? config.orders.goldFactor : 1) * (1 + BeautyBonus / 100f) * (Restored("madafa") ? 1.1f : 1);
            order.coins = (int)Math.Round(value * config.orders.coinFactor * more);
            order.xp = (int)Math.Round((2 + value / 6) * (gold ? 1.5f : 1) * (Restored("school") ? 1.1f : 1));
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
            Earn(order.coins);
            int xp = order.xp;
            var who = config.Customer(order.customer);
            bool gold = order.Gold;
            Free(order, config.orders.nextSeconds);
            Count("deliver");
            if (gold) Count("gold");
            if (who != null) Befriend(who, gold ? 2 : 1);
            AddXp(xp);
            return true;
        }

        public bool Skip(int slot)
        {
            if (State.orders[slot].Waiting) return false;
            Free(State.orders[slot], config.orders.skipSeconds);
            Count("skip");
            return true;
        }

        void Free(OrderData order, float seconds)
        {
            order.lines.Clear();
            order.customer = "";
            order.goldUntilMs = 0;
            order.readyAtMs = nowMs() + (long)(seconds * 1000 * (1 - 0.08f * PetHearts("dog"))); // the dog calls people over
        }
    }
}
