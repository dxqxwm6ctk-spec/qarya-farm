using System;
using System.Linq;

namespace Qarya
{
    /// <summary>The game's content with its first numbers. Entries already in the config keep the numbers set there.</summary>
    public static class FarmContent
    {
        public static void AddMissing(FarmConfig config)
        {
            Merge(ref config.items, Items, i => i.id);
            Merge(ref config.crops, Crops, c => c.id);
            Merge(ref config.workshops, Workshops, w => w.id);
            Merge(ref config.customers, Customers, c => c.id);
            Merge(ref config.goals, Goals, g => g.id);
            Merge(ref config.achievements, Achievements, a => a.id);
            Merge(ref config.lands, Lands, l => l.id);
            config.tiers = config.tiers.Concat(Tiers.Skip(config.tiers.Length)).ToArray();
            config.stores = config.stores.Concat(Stores.Skip(config.stores.Length)).ToArray();
            config.xpPerLevel = config.xpPerLevel.Concat(Xp.Skip(config.xpPerLevel.Length)).ToArray();
            // Trees have no id: their place in the list is their place in the save.
            config.trees = config.trees.Concat(Trees.Skip(config.trees.Length)).ToArray();
        }

        static void Merge<T>(ref T[] have, T[] all, Func<T, string> id)
        {
            var old = have;
            // Content order wins, so lists in the game stay sensible; entries only the asset knows go last.
            have = all.Select(a => old.FirstOrDefault(o => id(o) == id(a)) ?? a).Concat(old.Where(o => all.All(a => id(a) != id(o)))).ToArray();
        }

        static Stack S(string id, int count) => new Stack(id, count);
        static ItemDef Item(string id, string name, int price, int level, int most) => new ItemDef { id = id, displayName = name, sellPrice = price, level = level, maxPerOrder = most };
        static CropDef Crop(string id, string name, int level, int seed, float seconds, int xp = 1) => new CropDef { id = id, displayName = name, level = level, seedCost = seed, growSeconds = seconds, xp = xp };
        static RecipeDef Recipe(int level, int xp, string output, int count, float seconds, params Stack[] inputs) => new RecipeDef { level = level, xp = xp, output = output, count = count, seconds = seconds, inputs = inputs };
        static GoalDef Goal(string id, int level, string text, string counter, int target, string focus, int coins = 10, bool guide = false) =>
            new GoalDef { id = id, level = level, text = text, counter = counter, target = target, focus = focus, coins = coins, guide = guide };
        static AchievementDef Badge(string id, string title, string text, string counter, params int[] targets) =>
            new AchievementDef { id = id, title = title, text = text, counter = counter, targets = targets };

        static ItemDef[] Items => new[]
        {
            Item("wheat", "قمح", 5, 1, 5), Item("tomato", "بندورة", 10, 2, 4), Item("olive", "زيتون", 8, 2, 5), Item("oil", "زيت", 45, 3, 2),
            Item("egg", "بيض", 9, 4, 6), Item("bread", "خبز", 26, 5, 3), Item("mint", "نعنع", 14, 8, 4), Item("milk", "حليب", 24, 10, 4),
            Item("labneh", "لبنة", 72, 11, 2), Item("onion", "بصل", 19, 12, 5), Item("cucumber", "خيار", 22, 12, 5), Item("wool", "صوف", 58, 10, 2),
            Item("cheese", "جبنة", 115, 13, 2), Item("jameed", "جميد", 170, 15, 2), Item("lentil", "عدس", 32, 16, 5), Item("watermelon", "بطيخ", 75, 27, 3),
        };

        static CropDef[] Crops => new[] { Crop("wheat", "قمح", 1, 2, 20), Crop("tomato", "بندورة", 2, 4, 40), Crop("mint", "نعنع", 8, 5, 50, 2), Crop("onion", "بصل", 12, 7, 75, 3), Crop("cucumber", "خيار", 12, 8, 90, 3), Crop("lentil", "عدس", 16, 12, 140, 5), Crop("watermelon", "بطيخ", 27, 25, 330, 12) };

        static TreeDef[] Trees => Enumerable.Range(0, 3).Select(_ => new TreeDef { itemId = "olive", displayName = "شجر الزيتون" }).ToArray();

        static WorkshopDef[] Workshops => new[]
        {
            new WorkshopDef { id = "press", title = "المعصرة", start = "اعصر", collect = "استلم الزيت", level = 3, price = 120, recipes = new[] { Recipe(3, 4, "oil", 1, 40, S("olive", 4)) } },
            new WorkshopDef { id = "coop", title = "خم الدجاج", start = "أطعم الدجاج", collect = "لمّ البيض", level = 4, price = 150, recipes = new[] { Recipe(4, 3, "egg", 3, 35, S("wheat", 3)) } },
            new WorkshopDef { id = "oven", title = "الطابون", start = "اخبز", collect = "استلم الخبز", level = 5, price = 180, recipes = new[] { Recipe(5, 4, "bread", 1, 30, S("wheat", 3)) } },
            new WorkshopDef { id = "sheep", title = "حظيرة الغنم", start = "أطعم الغنم", collect = "استلم", level = 10, price = 1200, recipes = new[] { Recipe(10, 6, "milk", 2, 60, S("wheat", 5)), Recipe(10, 9, "wool", 1, 120, S("wheat", 4), S("mint", 1)) } },
            new WorkshopDef { id = "dairy", title = "الملبنة", start = "اشتغل", collect = "استلم", level = 11, price = 2200, recipes = new[] { Recipe(11, 9, "labneh", 1, 60, S("milk", 2)), Recipe(13, 14, "cheese", 1, 100, S("milk", 3)), Recipe(15, 20, "jameed", 1, 200, S("milk", 4)) } },
        };

        static TierDef[] Tiers => new[]
        {
            new TierDef { priceFactor = 2, levelsLater = 6, timeFactor = 0.85f, extraSlots = 1 },
            new TierDef { priceFactor = 6, levelsLater = 12, timeFactor = 0.7f, extraSlots = 1 },
        };

        static LandDef[] Lands => new[]
        {
            new LandDef { id = "land1", level = 7, price = 350 }, new LandDef { id = "land2", level = 14, price = 6000 }, new LandDef { id = "land3", level = 23, price = 30000 },
        };

        static StoreDef[] Stores => new[] { (60, 1, 0), (90, 5, 150), (130, 9, 600), (180, 13, 2000), (240, 17, 5000), (320, 21, 12000), (420, 26, 25000) }
            .Select(s => new StoreDef { size = s.Item1, level = s.Item2, price = s.Item3 }).ToArray();

        /// <summary>Experience to leave each level up to 29.</summary>
        static int[] Xp => new[] { 10, 30, 60, 100, 150, 220, 300, 400, 520, 700, 900, 1150, 1400, 1700, 2050, 2400, 2800, 3250, 3700, 4200, 4750, 5300, 5900, 6500, 7200, 7900, 8700, 9500, 10400 };

        static CustomerDef[] Customers => new[]
        {
            new CustomerDef { id = "umkhaled", name = "أم خالد" }, new CustomerDef { id = "abusaleem", name = "أبو سليم" }, new CustomerDef { id = "fatima", name = "الحجّة فاطمة" },
            new CustomerDef { id = "mukhtar", name = "المختار" }, new CustomerDef { id = "sameer", name = "سمير الخبّاز" }, new CustomerDef { id = "layla", name = "ليلى المعلّمة" },
        };

        static GoalDef[] Goals => new[]
        {
            Goal("plant", 1, "اسحب إصبعك وازرع 3 أحواض قمح", "plant", 3, "plot", 5, true),
            Goal("harvest", 1, "القمح استوى! احصد 3 أحواض", "harvest", 3, "plot", 5, true),
            Goal("deliver", 1, "في زبون بيستنى. سلّم أول طلب", "deliver", 1, "orders", 10, true),
            Goal("grove", 2, "اشتري أول زيتونة", "own:olive", 1, "olive"),
            Goal("tomato", 2, "ازرع 3 أحواض بندورة", "plant:tomato", 3, "seeds:tomato"),
            Goal("olives", 2, "اقطف 3 حبات زيتون", "get:olive", 3, "olive"),
            Goal("press", 3, "عمّر معصرة الجد", "own:press", 1, "press", 20),
            Goal("oil", 3, "اعصر أول جرة زيت", "get:oil", 1, "press", 20),
            Goal("coop", 4, "اشتري خم الدجاج", "own:coop", 1, "coop", 20),
            Goal("eggs", 4, "أطعم الدجاج ولمّ 3 بيضات", "get:egg", 3, "coop", 20),
            Goal("oven", 5, "رمّم الطابون", "own:oven", 1, "oven", 25),
            Goal("bread", 5, "اخبز 3 أرغفة", "get:bread", 3, "oven", 25),
            Goal("water", 6, "عبّي المرشّة من البير واسقي 4 أحواض", "water", 4, "well", 30),
            Goal("land", 7, "وسّع أرضك", "land", 1, "land1", 40),
            Goal("mint", 8, "احصد 6 ضمم نعنع", "get:mint", 6, "seeds:mint", 40),
            Goal("upgrade", 9, "طوّر أي ورشة عندك", "upgrade", 1, "press", 60),
            Goal("sheep", 10, "اشتري حظيرة الغنم", "own:sheep", 1, "sheep", 80),
            Goal("milk", 10, "اجمع 4 سطول حليب", "get:milk", 4, "sheep", 60),
            Goal("dairy", 11, "عمّر الملبنة", "own:dairy", 1, "dairy", 100),
            Goal("labneh", 11, "اعمل صحنين لبنة", "get:labneh", 2, "dairy", 80),
            Goal("cheese", 13, "اعمل 3 أقراص جبنة", "get:cheese", 3, "dairy", 120),
            Goal("land2", 14, "اشتري الأرض الثانية", "land", 2, "land2", 200),
            Goal("jameed", 15, "نشّف 3 أكوام جميد", "get:jameed", 3, "dairy", 150),
            Goal("lentil", 16, "احصد 10 عدس", "get:lentil", 10, "seeds:lentil", 150),
            Goal("land3", 23, "اشتري الأرض الثالثة", "land", 3, "land3", 500),
            Goal("watermelon", 27, "احصد 5 بطيخات", "get:watermelon", 5, "seeds:watermelon", 400),
            Goal("deliver10", 3, "سلّم 10 طلبات لأهل القرية", "deliver", 10, "orders", 30),
            Goal("deliver30", 6, "سلّم 30 طلب لأهل القرية", "deliver", 30, "orders", 60),
        };

        static AchievementDef[] Achievements => new[]
        {
            Badge("harvest", "إيده خضرا", "احصد من الأرض", "harvest", 20, 200, 1000),
            Badge("plant", "الأرض بتعرفه", "ازرع أحواض", "plant", 20, 200, 1000),
            Badge("wheat", "ملك السنابل", "احصد قمح", "get:wheat", 15, 150, 800),
            Badge("tomato", "خدود البندورة", "احصد بندورة", "get:tomato", 10, 100, 500),
            Badge("olive", "ابن الزيتونة", "اقطف زيتون", "get:olive", 12, 120, 600),
            Badge("oil", "زيته بزيتونه", "اعصر زيت", "get:oil", 3, 40, 200),
            Badge("egg", "صاحب الديك", "لمّ بيض", "get:egg", 12, 120, 600),
            Badge("bread", "ريحة الطابون", "اخبز خبز", "get:bread", 5, 60, 300),
            Badge("mint", "ريحة النعنع", "احصد نعنع", "get:mint", 10, 100, 500),
            Badge("milk", "صاحب الغنم", "احلب حليب", "get:milk", 10, 100, 500),
            Badge("cheese", "ملك الجبنة", "اعمل جبنة", "get:cheese", 3, 30, 150),
            Badge("jameed", "كرك بتشهد", "نشّف جميد", "get:jameed", 3, 30, 150),
            Badge("water", "سقاية الخير", "اسقي أحواض", "water", 10, 150, 800),
            Badge("land", "أرض الجدود", "وسّع أرضك", "land", 1, 2, 3),
            Badge("upgrade", "إيد معلّم", "طوّر الورش", "upgrade", 1, 5, 10),
            Badge("deliver", "ما بيرد حدا", "سلّم طلبات", "deliver", 5, 50, 250),
            Badge("earn", "جيبته مليانة", "اكسب ذهب", "earn", 200, 3000, 25000),
            Badge("sell", "أبو البسطة", "بيع غراض عالبسطة", "sell", 10, 100, 600),
            Badge("level", "كبير البلد", "اوصل مستوى", "level", 3, 10, 25),
            Badge("skip", "نيقة", "بدّل طلبات", "skip", 3, 25, 100),
        };
    }
}
