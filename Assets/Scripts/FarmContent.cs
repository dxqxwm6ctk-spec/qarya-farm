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
        static CropDef Crop(string id, string name, int level, int seed, float seconds) => new CropDef { id = id, displayName = name, level = level, seedCost = seed, growSeconds = seconds };
        static RecipeDef Recipe(string output, int count, float seconds, params Stack[] inputs) => new RecipeDef { output = output, count = count, seconds = seconds, inputs = inputs };
        static GoalDef Goal(string id, int level, string text, string counter, int target, string focus, int coins = 10, bool guide = false) =>
            new GoalDef { id = id, level = level, text = text, counter = counter, target = target, focus = focus, coins = coins, guide = guide };
        static AchievementDef Badge(string id, string title, string text, string counter, params int[] targets) =>
            new AchievementDef { id = id, title = title, text = text, counter = counter, targets = targets };

        static ItemDef[] Items => new[]
        {
            Item("wheat", "قمح", 5, 1, 5), Item("tomato", "بندورة", 10, 2, 4), Item("olive", "زيتون", 8, 2, 5), Item("oil", "زيت", 45, 3, 2),
            Item("egg", "بيض", 9, 4, 6), Item("bread", "خبز", 26, 5, 3),
        };

        static CropDef[] Crops => new[] { Crop("wheat", "قمح", 1, 2, 20), Crop("tomato", "بندورة", 2, 4, 40) };

        static TreeDef[] Trees => Enumerable.Range(0, 3).Select(_ => new TreeDef { itemId = "olive", displayName = "شجر الزيتون" }).ToArray();

        static WorkshopDef[] Workshops => new[]
        {
            new WorkshopDef { id = "press", title = "المعصرة", start = "اعصر", collect = "استلم الزيت", level = 3, price = 120, recipes = new[] { Recipe("oil", 1, 40, S("olive", 4)) } },
            new WorkshopDef { id = "coop", title = "خم الدجاج", start = "أطعم الدجاج", collect = "لمّ البيض", level = 4, price = 150, xp = 3, recipes = new[] { Recipe("egg", 3, 35, S("wheat", 3)) } },
            new WorkshopDef { id = "oven", title = "الطابون", start = "اخبز", collect = "استلم الخبز", level = 5, price = 180, recipes = new[] { Recipe("bread", 1, 30, S("wheat", 3)) } },
        };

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
            Goal("tomato", 2, "ازرع 3 أحواض بندورة", "plant:tomato", 3, "seeds"),
            Goal("olives", 2, "اقطف 3 حبات زيتون", "get:olive", 3, "olive"),
            Goal("press", 3, "عمّر معصرة الجد", "own:press", 1, "press", 20),
            Goal("oil", 3, "اعصر أول جرة زيت", "get:oil", 1, "press", 20),
            Goal("coop", 4, "اشتري خم الدجاج", "own:coop", 1, "coop", 20),
            Goal("eggs", 4, "أطعم الدجاج ولمّ 3 بيضات", "get:egg", 3, "coop", 20),
            Goal("oven", 5, "رمّم الطابون", "own:oven", 1, "oven", 25),
            Goal("bread", 5, "اخبز 3 أرغفة", "get:bread", 3, "oven", 25),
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
            Badge("deliver", "ما بيرد حدا", "سلّم طلبات", "deliver", 5, 50, 250),
            Badge("earn", "جيبته مليانة", "اكسب ذهب", "earn", 200, 3000, 25000),
            Badge("sell", "أبو البسطة", "بيع غراض عالبسطة", "sell", 10, 100, 600),
            Badge("level", "كبير البلد", "اوصل مستوى", "level", 3, 10, 25),
            Badge("skip", "نيقة", "بدّل طلبات", "skip", 3, 25, 100),
        };
    }
}
