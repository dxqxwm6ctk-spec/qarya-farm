using System;
using System.Collections.Generic;
using System.Linq;

namespace Qarya
{
    /// <summary>Rules of one workshop: batches run one after another, also while the game is closed.</summary>
    public class Workshop
    {
        public readonly WorkshopDef Def;
        public readonly WorkshopData Data;
        readonly FarmLogic farm;

        public Workshop(FarmLogic farm, WorkshopDef def, WorkshopData data)
        {
            this.farm = farm;
            Def = def;
            Data = data;
            // Recipes removed from the config must not break an old save.
            Data.queue.RemoveAll(o => Recipe(o) == null);
            Data.done.RemoveAll(o => Recipe(o) == null);
        }

        public int Slots => Def.slots;
        public RecipeDef Recipe(string output) => Array.Find(Def.recipes, r => r.output == output);
        public float Seconds(RecipeDef recipe) => recipe.seconds;

        /// <summary>Moves batches whose time has passed to the finished pile.</summary>
        public void Settle()
        {
            long now = farm.Now;
            if (Data.startedAtMs > now) Data.startedAtMs = now;
            while (Data.queue.Count > 0)
            {
                long length = (long)(Seconds(Recipe(Data.queue[0])) * 1000);
                if (now - Data.startedAtMs < length) return;
                Data.done.Add(Data.queue[0]);
                Data.queue.RemoveAt(0);
                Data.startedAtMs += length;
                farm.MarkChanged();
            }
        }

        public bool Working { get { Settle(); return Data.queue.Count > 0; } }
        public RecipeDef Current => Working ? Recipe(Data.queue[0]) : null;
        /// <summary>Progress of the current batch, 0 to 1.</summary>
        public float Progress => Working ? farm.Progress(ref Data.startedAtMs, Seconds(Current)) : 0;
        public int SecondsLeft => Working ? FarmLogic.Left(Progress, Seconds(Current)) : 0;

        public SiteStatus Status =>
            !Data.owned ? farm.State.level < Def.level ? SiteStatus.Locked : SiteStatus.ForSale
            : Working ? Data.done.Count > 0 ? SiteStatus.Ready : SiteStatus.Busy
            : Data.done.Count > 0 ? SiteStatus.Ready : SiteStatus.Idle;

        public bool Buy()
        {
            if (Status != SiteStatus.ForSale || !farm.Pay(Def.price)) return false;
            Data.owned = true;
            farm.Count($"own:{Def.id}");
            return true;
        }

        public bool HasRoom => Data.queue.Count + Data.done.Count < Slots;
        public bool CanStart(RecipeDef recipe) =>
            Data.owned && farm.State.level >= recipe.level && HasRoom && recipe.inputs.All(i => farm.StockOf(i.id) >= i.count);

        /// <summary>Loads one batch. It starts now, or after the ones before it.</summary>
        public bool Start(RecipeDef recipe)
        {
            if (!CanStart(recipe)) return false;
            if (!Working) Data.startedAtMs = farm.Now;
            Data.queue.Add(recipe.output);
            foreach (var input in recipe.inputs) farm.AddStock(input.id, -input.count);
            return true;
        }

        /// <summary>Collects every finished batch and returns what that gave.</summary>
        public List<Stack> Collect()
        {
            Settle();
            var got = Data.done.GroupBy(o => o).Select(g => new Stack(g.Key, g.Count() * Recipe(g.Key).count)).ToList();
            int batches = Data.done.Count;
            Data.done.Clear();
            foreach (var g in got) farm.Gain(g.id, g.count);
            if (batches > 0) farm.AddXp(Def.xp * batches);
            return got;
        }
    }
}
