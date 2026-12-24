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
                if (order.Waiting && OrderSecondsLeft(order) == 0) { FillOrder(order); MarkChanged(); }
        }

        public int OrderSecondsLeft(OrderData order)
        {
            double left = (order.readyAtMs - nowMs()) / 1000.0;
            // Longer than any possible wait means the device clock moved.
            return left <= 0 || left > Math.Max(config.orders.nextSeconds, config.orders.skipSeconds) + 1 ? 0 : (int)Math.Ceiling(left);
        }

        /// <summary>True when the player owns everything needed to make this item.</summary>
        public bool CanMake(string itemId)
        {
            if (State.level < config.Item(itemId).level) return false;
            if (config.Crop(itemId) != null) return true;
            for (int i = 0; i < config.trees.Length; i++)
                if (config.trees[i].itemId == itemId && State.trees[i].owned) return true;
            foreach (var w in Workshops)
                if (w.Data.owned && w.Recipe(itemId) is { } r && r.level <= State.level && r.inputs.All(i => CanMake(i.id))) return true;
            return false;
        }

        void FillOrder(OrderData order)
        {
            var choices = config.items.Where(i => CanMake(i.id)).ToList();
            if (choices.Count == 0) return;
            bool first = CounterOf("deliver") == 0 && State.level == 1 && order == State.orders[0];
            int lines = Math.Min(choices.Count, 1 + random(State.level < 12 ? 2 : 3)), value = 0;
            for (int i = 0; i < lines; i++)
            {
                var item = choices[random(choices.Count)];
                choices.Remove(item);
                int least = (item.maxPerOrder + 1) / 2, count = first ? least : least + random(item.maxPerOrder - least + 1);
                order.lines.Add(new StockData { cropId = item.id, count = count });
                value += count * item.sellPrice;
            }
            var free = config.customers.Select(c => c.name).Where(c => State.orders.All(o => o.customer != c)).ToArray();
            order.customer = free.Length > 0 ? free[random(free.Length)] : config.customers[0].name;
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
            Earn(order.coins);
            int xp = order.xp;
            Free(order, config.orders.nextSeconds);
            Count("deliver");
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
            order.readyAtMs = nowMs() + (long)(seconds * 1000);
        }
    }
}
