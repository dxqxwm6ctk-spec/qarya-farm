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
            Merge(ref config.places, Places, p => p.id);
            Merge(ref config.chapters, FarmStory.Chapters, c => c.id);
            Merge(ref config.photos, FarmStory.Photos, p => p.id);
            Merge(ref config.decor, Decor, d => d.id);
            Merge(ref config.areas, Areas, a => a.id);
            config.donkey = config.donkey.Concat(Donkey.Skip(config.donkey.Length)).ToArray();
            config.house = config.house.Concat(House.Skip(config.house.Length)).ToArray();
            if (config.friendSteps.Length == 0) config.friendSteps = new[] { 3, 8, 16, 28, 45 };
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
        static CropDef Crop(string id, string name, int level, int seed, float seconds, int xp, params Season[] seasons) => new CropDef { seasons = seasons, id = id, displayName = name, level = level, seedCost = seed, growSeconds = seconds, xp = xp };
        static RecipeDef Recipe(int level, int xp, string output, int count, float seconds, params Stack[] inputs) => new RecipeDef { level = level, xp = xp, output = output, count = count, seconds = seconds, inputs = inputs };
        static StepDef Step(int coins, params Stack[] items) => new StepDef { coins = coins, items = items };
        static DecorDef Piece(string id, string title, int level, int price, int beauty, float radius) => new DecorDef { flowers = id is "jar" or "roses" or "sunflowers" or "arch", id = id, title = title, level = level, price = price, beauty = beauty, radius = radius };
        static DecorDef Woven(string id, string title, string item, int beauty, float radius) { var piece = Piece(id, title, 26, 0, beauty, radius); piece.item = item; return piece; }
        static GoalDef Goal(string id, int level, string text, string counter, int target, string focus, int coins = 10, bool guide = false) =>
            new GoalDef { id = id, level = level, text = text, counter = counter, target = target, focus = focus, coins = coins, guide = guide };
        static AchievementDef Badge(string id, string title, string text, string counter, params int[] targets) =>
            new AchievementDef { id = id, title = title, text = text, counter = counter, targets = targets };

        static RecipeDef At(Feast feast, RecipeDef recipe) { recipe.feast = feast; return recipe; }
        static RecipeDef Taught(string friend, RecipeDef recipe) { recipe.friend = friend; return recipe; }

        static ItemDef[] Items => new[]
        {
            Item("wheat", "قمح", 5, 1, 5), Item("tomato", "بندورة", 10, 2, 4), Item("olive", "زيتون", 8, 2, 5), Item("oil", "زيت", 45, 3, 2),
            Item("egg", "بيض", 9, 4, 6), Item("bread", "خبز", 26, 5, 3), Item("mint", "نعنع", 14, 8, 4), Item("milk", "حليب", 24, 10, 4),
            Item("labneh", "لبنة", 72, 11, 2), Item("onion", "بصل", 19, 12, 5), Item("cucumber", "خيار", 22, 12, 5), Item("wool", "صوف", 58, 10, 2),
            Item("cheese", "جبنة", 115, 13, 2), Item("jameed", "جميد", 170, 15, 2), Item("lentil", "عدس", 32, 16, 5), Item("watermelon", "بطيخ", 75, 27, 3),
            Item("kaak", "كعك بسمسم", 48, 5, 4), Item("fig", "تين", 34, 13, 5), Item("lemon", "ليمون", 28, 13, 5), Item("grape", "عنب", 40, 15, 5), Item("pomegranate", "رمان", 72, 21, 4),
            Item("honey", "عسل", 95, 17, 2), new ItemDef { id = "meat", displayName = "لحمة", sellPrice = 40, buyPrice = 65, level = 20, maxPerOrder = 0 },
            Item("qallaya", "قلاية بندورة", 180, 18, 2), Item("mujaddara", "مجدّرة", 270, 19, 2), Item("mansaf", "منسف", 460, 21, 1),
            Item("rasees", "زيتون مكبوس", 260, 22, 2), Item("pickles", "مخلل", 270, 22, 2), Item("figjam", "مربّى تين", 390, 23, 2), Item("molasses", "دبس رمان", 620, 24, 1),
            Item("qatayef", "قطايف", 150, 5, 4), Item("maamoul", "كعك العيد", 170, 5, 4), Item("cushion", "مخدّة", 255, 26, 2), Item("rug", "بساط", 520, 26, 1),
            Item("fish", "سمك", 120, 28, 4), Item("grilled", "سمك مشوي", 560, 28, 2), Item("goatmilk", "حليب ماعز", 42, 29, 4), Item("thyme", "زعتر بري", 45, 29, 5), Item("manaqeesh", "مناقيش", 300, 29, 3), Item("balls", "لبنة مكعزلة", 390, 29, 2),
        }.Concat(Crops.Select(c => new ItemDef { id = FarmLogic.Golden(c.id), displayName = c.displayName + (c.id == "tomato" ? " ذهبية" : " ذهبي"), sellPrice = Prices[c.id] * 3, level = 9, maxPerOrder = 0 })).ToArray();

        static readonly System.Collections.Generic.Dictionary<string, int> Prices = new System.Collections.Generic.Dictionary<string, int> { ["wheat"] = 5, ["tomato"] = 10, ["mint"] = 14, ["onion"] = 19, ["cucumber"] = 22, ["lentil"] = 32, ["watermelon"] = 75 };

        static CropDef[] Crops => new[] { Crop("wheat", "قمح", 1, 2, 20, 1, Season.Autumn), Crop("tomato", "بندورة", 2, 4, 40, 1, Season.Summer), Crop("mint", "نعنع", 8, 5, 50, 2, Season.Spring), Crop("onion", "بصل", 12, 7, 75, 3, Season.Winter), Crop("cucumber", "خيار", 12, 8, 90, 3, Season.Spring), Crop("lentil", "عدس", 16, 12, 140, 5, Season.Autumn, Season.Winter), Crop("watermelon", "بطيخ", 27, 25, 330, 12, Season.Summer) };

        static TreeDef[] Trees => Enumerable.Range(0, 3).Select(_ => new TreeDef { itemId = "olive", displayName = "شجر الزيتون", seasons = new[] { Season.Autumn } }).Concat(new[]
        {
            Tree("fig", "شجرة التين", 13, 1400, 4, 240, 9, Season.Summer), Tree("lemon", "شجرة الليمون", 13, 1200, 4, 200, 8, Season.Winter), Tree("grape", "دالية العنب", 15, 2600, 5, 300, 12, Season.Summer), Tree("pomegranate", "شجرة الرمان", 21, 9000, 4, 420, 18, Season.Autumn),
            Tree("thyme", "الزعتر البري", 29, 12000, 4, 240, 12, Season.Spring), Tree("thyme", "الزعتر البري", 29, 15000, 4, 240, 12, Season.Spring),
        }).ToArray();

        static TreeDef Tree(string item, string name, int level, int price, int yield, float seconds, int xp, Season season) => new TreeDef { seasons = new[] { season }, itemId = item, displayName = name, level = level, price = price, yield = yield, growSeconds = seconds, xp = xp };

        static DonkeyDef[] Donkey => new[]
        {
            new DonkeyDef { title = "طوق أجراس", level = 12, price = 1500 }, new DonkeyDef { title = "بردعة ملوّنة", level = 18, price = 6000 }, new DonkeyDef { title = "إكليل ورد", level = 25, price = 20000 },
        };

        static WorkshopDef[] Workshops => new[]
        {
            new WorkshopDef { id = "press", title = "المعصرة", start = "اعصر", collect = "استلم الزيت", level = 3, price = 120, recipes = new[] { Recipe(3, 4, "oil", 1, 40, S("olive", 4)) } },
            new WorkshopDef { id = "coop", title = "خم الدجاج", start = "أطعم الدجاج", collect = "لمّ البيض", animals = 3, level = 4, price = 150, recipes = new[] { Recipe(4, 3, "egg", 3, 35, S("wheat", 3)) } },
            new WorkshopDef { id = "oven", title = "الطابون", start = "اخبز", collect = "استلم الخبز", level = 5, price = 180, recipes = new[] { Recipe(5, 4, "bread", 1, 30, S("wheat", 3)), Taught("sameer", Recipe(5, 6, "kaak", 1, 45, S("wheat", 3), S("egg", 1))),
                At(Feast.Ramadan, Recipe(5, 10, "qatayef", 1, 60, S("wheat", 5), S("egg", 2), S("oil", 1))), At(Feast.Eid, Recipe(5, 11, "maamoul", 1, 60, S("wheat", 8), S("egg", 3), S("oil", 1))) } },
            new WorkshopDef { id = "sheep", title = "حظيرة الغنم", start = "أطعم الغنم", collect = "استلم", animals = 3, level = 10, price = 1200, recipes = new[] { Recipe(10, 6, "milk", 2, 60, S("wheat", 5)), Recipe(10, 9, "wool", 1, 120, S("wheat", 4), S("mint", 1)) } },
            new WorkshopDef { id = "dairy", title = "الملبنة", start = "اشتغل", collect = "استلم", level = 11, price = 2200, recipes = new[] { Recipe(11, 9, "labneh", 1, 60, S("milk", 2)), Recipe(13, 14, "cheese", 1, 100, S("milk", 3)), Recipe(15, 20, "jameed", 1, 200, S("milk", 4)), Recipe(29, 34, "balls", 1, 180, S("goatmilk", 3), S("oil", 1), S("thyme", 1)) } },
            new WorkshopDef { id = "bees", title = "المنحلة", start = "ازرع حولهم نعنع", collect = "اقطف العسل", level = 17, price = 7000, recipes = new[] { Recipe(17, 14, "honey", 1, 240, S("mint", 3)) } },
            new WorkshopDef { id = "kitchen", title = "مطبخ التيتا", start = "اطبخي يا تيتا", collect = "استلم الطبخة", level = 18, price = 9000, recipes = new[] { Recipe(18, 18, "qallaya", 1, 120, S("tomato", 4), S("onion", 2), S("oil", 1)), Recipe(19, 24, "mujaddara", 1, 160, S("lentil", 4), S("onion", 2), S("oil", 1)), Recipe(21, 38, "mansaf", 1, 300, S("jameed", 1), S("bread", 2), S("meat", 1)), Recipe(28, 44, "grilled", 1, 240, S("fish", 2), S("lemon", 1), S("oil", 1)), Recipe(29, 28, "manaqeesh", 1, 150, S("bread", 1), S("thyme", 2), S("oil", 1)) } },
            new WorkshopDef { id = "pantry", title = "بيت المونة", start = "كبّس مونة", collect = "نزّل المرطبانات", level = 22, price = 24000, recipes = new[] { Recipe(22, 34, "rasees", 1, 1200, S("olive", 10), S("lemon", 2)), Recipe(22, 32, "pickles", 1, 900, S("cucumber", 6), S("onion", 2)), Recipe(23, 44, "figjam", 1, 1500, S("fig", 6), S("lemon", 1)), Recipe(24, 60, "molasses", 1, 2400, S("pomegranate", 5)) } },
            new WorkshopDef { id = "loom", title = "النول", start = "انسج", collect = "لفّ الشغل", level = 26, price = 45000, recipes = new[] { Recipe(26, 26, "cushion", 1, 300, S("wool", 2)), Recipe(26, 48, "rug", 1, 600, S("wool", 4)) } },
            new WorkshopDef { id = "pond", title = "بركة السمك", start = "ارمي الطُعم", collect = "طلّع الشبكة", level = 28, price = 60000, recipes = new[] { Recipe(28, 22, "fish", 2, 300, S("bread", 1)) } },
            new WorkshopDef { id = "goats", title = "صيرة الماعز", start = "أطعم الماعز", collect = "احلب", animals = 3, level = 29, price = 70000, recipes = new[] { Recipe(29, 14, "goatmilk", 2, 100, S("wheat", 6)) } },
        };

        static TierDef[] Tiers => new[]
        {
            new TierDef { priceFactor = 2, levelsLater = 6, timeFactor = 0.85f, extraSlots = 1 },
            new TierDef { priceFactor = 6, levelsLater = 12, timeFactor = 0.7f, extraSlots = 1, bonusEvery = 4 },
        };

        static LandDef[] Lands => new[]
        {
            new LandDef { id = "land1", level = 7, price = 350 }, new LandDef { id = "land2", level = 14, price = 6000 }, new LandDef { id = "land3", level = 23, price = 30000 },
            new LandDef { id = "greenhouse", title = "البيت البلاستيكي", covered = true, level = 25, price = 45000 },
        };

        static AreaDef[] Areas => new[]
        {
            new AreaDef { id = "farm", title = "المزرعة", ground = new UnityEngine.Vector3(1.1f, 1.3f, 7) },
            new AreaDef { id = "village", title = "القرية", ground = new UnityEngine.Vector3(13, 14, 5.5f) },
            new AreaDef { id = "valley", title = "الوادي", level = 28, ground = new UnityEngine.Vector3(24, -8.8f, 6.5f), opening = FarmStory.Valley },
            new AreaDef { id = "hill", title = "التلة", level = 29, ground = new UnityEngine.Vector3(-18.5f, 12.5f, 5.8f), opening = FarmStory.Hill },
        };

        static StoreDef[] Stores => new[] { (60, 1, 0), (90, 5, 150), (130, 9, 600), (180, 13, 2000), (240, 17, 5000), (320, 21, 12000), (420, 26, 25000) }
            .Select(s => new StoreDef { size = s.Item1, level = s.Item2, price = s.Item3 }).ToArray();

        /// <summary>Experience to leave each level up to 29.</summary>
        static int[] Xp => new[] { 10, 30, 60, 100, 150, 220, 300, 400, 520, 700, 900, 1150, 1400, 1700, 2050, 2400, 2800, 3250, 3700, 4300, 5000, 5800, 6700, 7700, 8800, 10000, 11300, 12700, 14200 };

        static CustomerDef[] Customers => new[]
        {
            Person("umkhaled", "أم خالد", "أحلى ناطقة عالصبح، وبيتها بيفوح خبز", "bread", "tale coins:150 decor:roses tale decor:arch"),
            Person("abusaleem", "أبو سليم", "بيعرف الزيت من ريحته", "oil", "tale decor:jar coins:300 tale decor:bench"),
            Person("fatima", "الحجّة فاطمة", "حكيمة القرية بالأعشاب", "mint", "tale coins:150 decor:sunflowers tale decor:majlis"),
            Person("mukhtar", "المختار", "إذا ما بيعرف الخبر، ما صار", "egg", "tale coins:250 decor:lantern tale decor:fountain"),
            Person("sameer", "سمير الخبّاز", "بيصحى قبل الديك", "wheat", "tale recipe:kaak coins:300 tale decor:swing"),
            Person("layla", "ليلى المعلّمة", "بتستنى الجرس يرنّ", "tomato", "tale decor:tiles coins:300 tale decor:dovecote"),
        };

        static CustomerDef Person(string id, string name, string job, string likes, string gifts) =>
            new CustomerDef { id = id, name = name, job = job, likes = likes, gifts = gifts.Split(' '), tales = FarmStory.Tales(id) };

        static PlaceDef[] Places => new[]
        {
            new PlaceDef { id = "spring", title = "العين", perk = "المرشّة بتسقي 4 أحواض زيادة", level = 4, steps = new[] { Step(40, S("wheat", 4)), Step(70, S("tomato", 4)), Step(100, S("oil", 1)) } },
            new PlaceDef { id = "shop", title = "دكان هاني", perk = "البسطة بتبيع أغلى 10%", level = 8, steps = new[] { Step(350, S("bread", 3)), Step(500, S("oil", 3)), Step(700, S("egg", 8)) } },
            new PlaceDef { id = "school", title = "المدرسة", perk = "الطلبات بتعطي خبرة أكثر 10%", level = 13, steps = new[] { Step(1800, S("milk", 4)), Step(2600, S("bread", 5)), Step(3600, S("cheese", 2)) } },
            new PlaceDef { id = "madafa", title = "المضافة", perk = "الطلبات بتدفع أكثر 10%", level = 18, steps = new[] { Step(6000, S("wool", 3)), Step(8000, S("lentil", 8)), Step(11000, S("jameed", 3)) } },
            new PlaceDef { id = "square", title = "الساحة", perk = "الطلبات الذهبية بتيجي أكثر", level = 23, steps = new[] { Step(15000, S("cucumber", 10)), Step(20000, S("mint", 10)), Step(26000, S("labneh", 6)) } },
            new PlaceDef { id = "wedding", title = "عرس القرية", perk = "اكبس على الساحة، وبتقوم الدبكة", verb = "حضّر", stepNames = new[] { "العشا", "الزينة", "الزفّة" }, level = 30, steps = new[] { Step(40000, S("mansaf", 4), S("bread", 10)), Step(50000, S("rug", 3), S("cushion", 3)), Step(60000, S("honey", 4), S("pomegranate", 12)) } },
        };

        static HouseDef[] House => new[]
        {
            new HouseDef { title = "بيت الجد القديم" }, new HouseDef { title = "ترميم وعريشة", level = 9, price = 1200, beauty = 16 },
            new HouseDef { title = "علّية وقبّة", level = 17, price = 8000, beauty = 32 }, new HouseDef { title = "قوس الورد والضو", level = 26, price = 35000, beauty = 56 },
        };

        static DecorDef[] Decor => new[]
        {
            Piece("jar", "جرة جهنمية", 3, 50, 2, 0.45f), Piece("fence", "سياج", 4, 30, 1, 1.0f), Piece("tiles", "بلاط ملوّن", 4, 25, 1, 0.65f), Piece("roses", "حوض ورد", 5, 120, 4, 0.65f),
            Piece("bench", "مقعد خشب", 6, 160, 4, 0.7f), Piece("lantern", "فانوس", 7, 220, 5, 0.35f), Piece("sunflowers", "عبّاد شمس", 8, 280, 6, 0.6f), Piece("scarecrow", "فزّاعة", 9, 400, 7, 0.6f),
            Piece("swing", "مرجيحة", 11, 900, 10, 1.1f), Piece("majlis", "جلسة عربية", 13, 1600, 13, 1.1f), Piece("arch", "قوس ورد", 15, 2600, 16, 0.8f), Piece("dovecote", "برج حمام", 18, 5000, 20, 0.75f), Piece("fountain", "نافورة", 21, 11000, 30, 1.0f),
            Woven("cushions", "جلسة مخدّات", "cushion", 12, 0.7f), Woven("rug", "بساط مفروش", "rug", 22, 0.95f),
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
            Goal("pet", 4, "ربّت على 3 دجاجات", "pet", 3, "coop", 20),
            Goal("spring", 4, "رجّع الميّ للعين", "place:spring", 3, "spring", 40),
            Goal("oven", 5, "رمّم الطابون", "own:oven", 1, "oven", 25),
            Goal("bread", 5, "اخبز 3 أرغفة", "get:bread", 3, "oven", 25),
            Goal("water", 6, "عبّي المرشّة من البير واسقي 4 أحواض", "water", 4, "well", 30),
            Goal("land", 7, "وسّع أرضك", "land", 1, "land1", 40),
            Goal("manure", 7, "حطّ سماد على حوضين مزروعين", "manure", 2, "manure", 40),
            Goal("decor", 7, "زيّن مزرعتك بقطعتين", "decor", 2, "", 50),
            Goal("mint", 8, "احصد 6 ضمم نعنع", "get:mint", 6, "seeds:mint", 40),
            Goal("shop", 8, "رمّم دكان هاني", "place:shop", 3, "shop", 100),
            Goal("house", 9, "رمّم بيت جدّك", "house", 1, "house", 100),
            Goal("upgrade", 9, "طوّر أي ورشة عندك", "upgrade", 1, "press", 60),
            Goal("sheep", 10, "اشتري حظيرة الغنم", "own:sheep", 1, "sheep", 80),
            Goal("milk", 10, "اجمع 4 سطول حليب", "get:milk", 4, "sheep", 60),
            Goal("dairy", 11, "عمّر الملبنة", "own:dairy", 1, "dairy", 100),
            Goal("labneh", 11, "اعمل صحنين لبنة", "get:labneh", 2, "dairy", 80),
            Goal("cheese", 13, "اعمل 3 أقراص جبنة", "get:cheese", 3, "dairy", 120),
            Goal("fig", 13, "اشتري شجرة تين", "own:fig", 1, "fig", 120),
            Goal("grape", 15, "اقطف 5 قطوف عنب", "get:grape", 5, "grape", 150),
            Goal("bees", 17, "جيب المنحلة", "own:bees", 1, "bees", 200),
            Goal("honey", 17, "اقطف 3 مرطبانات عسل", "get:honey", 3, "bees", 200),
            Goal("kitchen", 18, "عمّر مطبخ التيتا", "own:kitchen", 1, "kitchen", 300),
            Goal("qallaya", 18, "اطبخوا قلايتين بندورة", "get:qallaya", 2, "kitchen", 250),
            Goal("bus", 20, "عبّي أول باص لعمّان", "bus", 1, "bus", 500),
            Goal("mansaf", 21, "اطبخوا أول منسف", "get:mansaf", 1, "kitchen", 500),
            Goal("pantry", 22, "عمّر بيت المونة", "own:pantry", 1, "pantry", 600),
            Goal("school", 13, "رمّم المدرسة", "place:school", 3, "school", 300),
            Goal("land2", 14, "اشتري الأرض الثانية", "land", 2, "land2", 200),
            Goal("jameed", 15, "نشّف 3 أكوام جميد", "get:jameed", 3, "dairy", 150),
            Goal("lentil", 16, "احصد 10 عدس", "get:lentil", 10, "seeds:lentil", 150),
            Goal("madafa", 18, "رمّم المضافة", "place:madafa", 3, "madafa", 600),
            Goal("square", 23, "رجّع الساحة لأهلها", "place:square", 3, "square", 1200),
            Goal("home", 26, "كمّل بيت العيلة", "house", 3, "house", 2000),
            Goal("land3", 23, "اشتري الأرض الثالثة", "land", 3, "land3", 500),
            Goal("watermelon", 27, "احصد 5 بطيخات", "get:watermelon", 5, "seeds:watermelon", 400),
            Goal("greenhouse", 25, "ركّب البيت البلاستيكي", "greenhouse", 1, "greenhouse", 800),
            Goal("loom", 26, "ركّب نول الجدّة", "own:loom", 1, "loom", 800),
            Goal("rug", 26, "انسج بساطين", "get:rug", 2, "loom", 900),
            Goal("pond", 28, "نظّف بركة الوادي", "own:pond", 1, "pond", 1000),
            Goal("grilled", 28, "اشوي 3 سمكات", "get:grilled", 3, "kitchen", 900),
            Goal("goats", 29, "جيب ماعز على التلة", "own:goats", 1, "goats", 1000),
            Goal("thyme", 29, "اقطف 8 ضمم زعتر بري", "get:thyme", 8, "thyme", 900),
            Goal("wedding", 30, "حضّر عرس القرية", "place:wedding", 3, "wedding", 5000),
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
            Badge("gold", "صيد ثمين", "سلّم طلبات ذهبية", "gold", 1, 10, 50),
            Badge("heart", "كلهم حبايبه", "اكسب قلوب أهل القرية", "heart", 3, 12, 30),
            Badge("repair", "معمّر البلد", "رمّم خطوات بالقرية", "repair", 3, 9, 18),
            Badge("decor", "ذوقه رفيع", "اشتري زينة", "decor", 3, 15, 40),
            Badge("photo", "ذاكرة العيلة", "لاقي صور قديمة", "photo", 2, 5, 8),
            Badge("house", "بيت كرم", "كبّر بيت جدّك", "house", 1, 2, 3),
            Badge("golden", "غلّة ذهب", "احصد محصول ذهبي", "golden", 1, 25, 150),
            Badge("pet", "حنون", "ربّت على الحيوانات", "pet", 5, 60, 300),
            Badge("honey", "صاحب النحل", "اقطف عسل", "get:honey", 5, 50, 250),
            Badge("cook", "نفَس التيتا", "اطبخ طبخات", "batch:kitchen", 5, 50, 250),
            Badge("pantry", "بيت المونة", "كبّس مونة", "batch:pantry", 3, 25, 120),
            Badge("bus", "تاجر عمّان", "عبّي باصات", "bus", 1, 10, 50),
            Badge("rain", "ابن المطر", "المطر سقى أحواض", "rain", 5, 60, 300),
            Badge("market", "شهبندر السوق", "بيع بسوق الجمعة", "market", 5, 40, 150),
            Badge("game", "إيده خفيفة", "العب ألعاب الدار", "game", 1, 10, 40),
            Badge("feast", "كل عام وإنت بخير", "هدايا رمضان والعيد", "feast", 1, 10, 30),
            Badge("rug", "نسّاج البلد", "انسج بسط", "get:rug", 1, 10, 50),
            Badge("fish", "صيّاد الوادي", "صيد سمك", "get:fish", 4, 40, 200),
            Badge("skip", "نيقة", "بدّل طلبات", "skip", 3, 25, 100),
        };
    }
}
