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
            Data.tier = Math.Clamp(Data.tier, 0, farm.Config.tiers.Length);
        }

        public int Slots => Def.slots + farm.Config.tiers.Take(Data.tier).Sum(t => t.extraSlots);
        public RecipeDef Recipe(string output) => Array.Find(Def.recipes, r => r.output == output);
        public float Seconds(RecipeDef recipe) => recipe.seconds * (Data.tier > 0 ? farm.Config.tiers[Data.tier - 1].timeFactor : 1) * farm.SpeedOf(Def);

        /// <summary>Changes something that sets the speed. The batch at work stays as far as it is.</summary>
        internal void KeepProgress(Action change)
        {
            float progress = Progress;
            change();
            if (Data.queue.Count > 0) Data.startedAtMs = farm.Now - (long)(progress * Seconds(Recipe(Data.queue[0])) * 1000);
        }

        /// <summary>The upgrade that comes next, or null.</summary>
        public TierDef Next => Data.owned && Data.tier < farm.Config.tiers.Length ? farm.Config.tiers[Data.tier] : null;
        public int NextPrice => (int)(Math.Round(Def.price * Next.priceFactor / 10) * 10);
        public int NextLevel => Math.Min(Def.level + Next.levelsLater, farm.Config.xpPerLevel.Length);

        public bool Upgrade()
        {
            if (Next == null || farm.State.level < NextLevel) return false;
            if (!farm.Pay(NextPrice)) return false;
            KeepProgress(() => Data.tier++);
            farm.Count("upgrade");
            return true;
        }

        /// <summary>A video finishes the batch at work, a few times a day. Never needed: time does the same.</summary>
        public bool CanFinish => Working && SecondsLeft >= farm.Config.adWorth && farm.AdsLeft > 0;
        public bool FinishNow()
        {
            if (!Working || farm.AdsLeft <= 0) return false;
            farm.AdSeen();
            Data.startedAtMs = farm.Now - (long)(Seconds(Current) * 1000);
            Settle();
            farm.MarkChanged();
            return true;
        }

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
            Data.owned && farm.Knows(recipe) && HasRoom && recipe.inputs.All(i => farm.StockOf(i.id) >= i.count);

        /// <summary>Loads one batch. It starts now, or after the ones before it.</summary>
        public bool Start(RecipeDef recipe)
        {
            if (!CanStart(recipe)) return false;
            if (!Working) Data.startedAtMs = farm.Now;
            Data.queue.Add(recipe.output);
            foreach (var input in recipe.inputs) farm.AddStock(input.id, -input.count);
            return true;
        }

        /// <summary>Collects the finished batches the storage has room for and returns what that gave.</summary>
        public List<Stack> Collect()
        {
            Settle();
            var got = new List<Stack>();
            while (Data.done.Count > 0 && farm.Room >= farm.YieldOf(Def, Recipe(Data.done[0])))
            {
                var recipe = Recipe(Data.done[0]);
                int count = farm.YieldOf(Def, recipe);
                Data.done.RemoveAt(0);
                var same = got.Find(g => g.id == recipe.output);
                if (same == null) got.Add(new Stack(recipe.output, count)); else same.count += count;
                farm.Gain(recipe.output, count);
                farm.AfterBatch(Def, got, recipe.output);
                farm.AddXp(recipe.xp);
            }
            return got;
        }
    }
}
