using System;
using System.Collections.Generic;
using System.Linq;

namespace Qarya
{
    /// <summary>Manure and golden crops, bees, affection of the animals, the donkey, Hani's goods and the bus to Amman.</summary>
    public partial class FarmLogic
    {
        // ---------- manure and golden crops ----------

        public static string Golden(string crop) => "gold_" + crop;

        bool GoldLuck(int oneIn) => State.level >= config.goldCropLevel && random(oneIn) == 0;

        /// <summary>Feeds a growing plot: it gives twice as much and turns golden more often.</summary>
        public bool Enrich(int plot)
        {
            if (State.manure <= 0 || Status(plot) != PlotStatus.Growing || State.plots[plot].rich) return false;
            State.plots[plot].rich = true;
            State.plots[plot].gold |= GoldLuck(config.goldCropWithManure);
            State.manure--;
            Count("manure");
            return true;
        }

        // ---------- bees ----------

        /// <summary>Trees that belong to the farm and flowers near the hives.</summary>
        public int BeeFriends => State.trees.Count(t => t.owned) + State.decor.Count(d => !d.stored && config.Decor(d.id).flowers
            && (d.x - config.hive.x) * (d.x - config.hive.x) + (d.z - config.hive.y) * (d.z - config.hive.y) < config.hiveReach * config.hiveReach);
        public int BeeBonus => Math.Min(config.beeMost, BeeFriends / config.beeStep);

        /// <summary>What one batch gives, with everything that helps.</summary>
        public int YieldOf(WorkshopDef shop, RecipeDef recipe) => recipe.count + (shop.id == "bees" ? BeeBonus : 0);

        // ---------- affection ----------

        public int PetPoints(string shop) => CounterOf($"pet:{shop}");
        public int PetHearts(string shop) => config.petSteps.Count(s => PetPoints(shop) >= s);
        /// <summary>Percent chance that a batch gives one more.</summary>
        public int PetLuck(string shop) => PetHearts(shop) * config.petLuck;

        /// <summary>Strokes one animal. It enjoys that again after a while.</summary>
        public bool Pet(string shop, int animal)
        {
            string id = $"{shop}:{animal}";
            var pet = State.pets.Find(p => p.id == id);
            if (pet == null) State.pets.Add(pet = new PetData { id = id });
            long since = Now - pet.lastMs;
            if (pet.lastMs > 0 && since >= 0 && since < config.petSeconds * 1000) return false;
            pet.lastMs = Now;
            Count("pet");
            Count($"pet:{shop}");
            return true;
        }

        /// <summary>What animals leave besides their goods.</summary>
        internal void AfterBatch(WorkshopDef shop, List<Stack> got, string output)
        {
            Count($"batch:{shop.id}");
            if (shop.animals > 0) State.manure = Math.Min(config.manureMost, State.manure + 1);
            // The best tools waste nothing.
            var tools = config.tiers.Take(WorkshopOf(shop.id).Data.tier).LastOrDefault();
            if (tools != null && tools.bonusEvery > 0 && CounterOf($"batch:{shop.id}") % tools.bonusEvery == 0) More(got, output);
            // The cat keeps mice off the flour.
            string friend = shop.id == "oven" ? "cat" : shop.id;
            if (PetHearts(friend) > 0 && random(100) < PetLuck(friend)) More(got, output);
        }

        void More(List<Stack> got, string output)
        {
            if (Room < 1) return;
            got.Find(g => g.id == output).count++;
            Gain(output, 1);
        }

        // ---------- donkey ----------

        public DonkeyDef NextDonkey => State.donkey < config.donkey.Length ? config.donkey[State.donkey] : null;
        public string DonkeyName => State.donkeyName == "" ? "الحمار" : State.donkeyName;
        public void NameDonkey(string name) { State.donkeyName = name; MarkChanged(); }

        internal float SpeedOf(WorkshopDef shop) => shop.id == "press" ? (float)Math.Pow(config.donkeyTime, Math.Min(State.donkey, config.donkey.Length)) : 1;

        public bool DressDonkey()
        {
            var press = WorkshopOf("press");
            if (NextDonkey is not { } next || !press.Data.owned || State.level < next.level || !Pay(next.price)) return false;
            press.KeepProgress(() => State.donkey++);
            Count("donkey");
            return true;
        }

        // ---------- Hani's shelf ----------

        public bool HaniSells(ItemDef item) => item.buyPrice > 0 && State.level >= item.level && Restored("shop");

        public bool Purchase(string itemId)
        {
            var item = config.Item(itemId);
            if (!HaniSells(item) || Room < 1 || !Pay(item.buyPrice)) return false;
            AddStock(itemId, 1);
            Count("buy");
            return true;
        }

        // ---------- bus ----------

        public BusData Bus => State.bus;

        public int BusSecondsLeft
        {
            get
            {
                double left = (Bus.untilMs - Now) / 1000.0;
                return left <= 0 || left > Math.Max(config.bus.awaySeconds, config.bus.skipSeconds) + 1 ? 0 : (int)Math.Ceiling(left);
            }
        }

        void RunBus()
        {
            if (State.level < config.bus.level || BusSecondsLeft > 0) return;
            if (Bus.phase == BusPhase.Gone) NewLoad();
            if (Bus.phase != BusPhase.Selling) return;
            Bus.phase = BusPhase.Back;
            MarkChanged();
        }

        void NewLoad()
        {
            var choices = config.items.Where(i => i.maxPerOrder > 0 && CanMake(i.id)).ToList();
            if (choices.Count == 0) return;
            Bus.crates.Clear();
            int value = 0;
            for (int i = 0; i < config.bus.crates && choices.Count > 0; i++)
            {
                var item = choices[random(choices.Count)];
                choices.Remove(item);
                int count = item.maxPerOrder * 2 + random(item.maxPerOrder + 1);
                Bus.crates.Add(new CrateData { item = item.id, count = count });
                value += count * item.sellPrice;
            }
            Bus.coins = (int)(value * config.bus.payFactor * (1 + BeautyBonus / 100f));
            Bus.xp = 5 + value / 6;
            Bus.phase = BusPhase.Loading;
            MarkChanged();
        }

        public bool CanFill(int crate) => Bus.phase == BusPhase.Loading && !Bus.crates[crate].full && StockOf(Bus.crates[crate].item) >= Bus.crates[crate].count;

        /// <summary>Fills one crate. With the last one the bus sets off.</summary>
        public bool FillCrate(int crate)
        {
            if (!CanFill(crate)) return false;
            AddStock(Bus.crates[crate].item, -Bus.crates[crate].count);
            Bus.crates[crate].full = true;
            if (Bus.crates.All(c => c.full))
            {
                Bus.phase = BusPhase.Selling;
                Bus.untilMs = Now + (long)(config.bus.awaySeconds * 1000);
                Count("bus");
            }
            return true;
        }

        /// <summary>Another load, as long as nothing is on the bus yet.</summary>
        public bool SkipBus()
        {
            if (Bus.phase != BusPhase.Loading || Bus.crates.Any(c => c.full)) return false;
            Bus.phase = BusPhase.Gone;
            Bus.crates.Clear();
            Bus.untilMs = Now + (long)(config.bus.skipSeconds * 1000);
            return true;
        }

        /// <summary>Takes the money and the gift from Amman. Returns the gift, or null when the bus is not back.</summary>
        public DecorDef GreetBus()
        {
            if (Bus.phase != BusPhase.Back) return null;
            int xp = Bus.xp;
            Earn(Bus.coins);
            var gifts = config.decor.Where(d => d.level <= State.level && d.item == "" && d.price <= config.bus.giftWorth).ToArray();
            var gift = gifts[random(gifts.Length)];
            State.decor.Add(new DecorData { id = gift.id, stored = true });
            Bus.phase = BusPhase.Gone;
            Bus.crates.Clear();
            Bus.untilMs = Now + 60_000;
            AddXp(xp);
            return gift;
        }
    }
}
