using System;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    [Serializable]
    public class Stack
    {
        public string id;
        [Min(1)] public int count = 1;
        public Stack() { }
        public Stack(string id, int count) { this.id = id; this.count = count; }
    }

    [Serializable]
    public class ItemDef
    {
        public string id, displayName;
        [Min(0)] public int sellPrice;
        [Min(1), Tooltip("Orders ask for this item from this level on.")] public int level = 1;
        [Min(0), Tooltip("Most of this item one order line may ask for. 0 keeps it out of orders.")] public int maxPerOrder = 4;
        [Min(0), Tooltip("Price in Hani's shop. 0 when he does not have it.")] public int buyPrice;
        public Texture2D icon;
    }

    [Serializable]
    public class CropDef
    {
        [Tooltip("Also the id of the item it yields.")] public string id;
        public string displayName;
        [Min(1)] public int level = 1;
        [Min(0)] public int seedCost;
        [Min(1)] public float growSeconds;
        [Min(1)] public int xp = 1;
        [Tooltip("Grows faster and sells for more in these.")] public Season[] seasons = { };
        [Tooltip("Visuals from just planted to ripe. The last one shows only when ripe.")]
        public GameObject[] stages;
    }

    /// <summary>One tree in the world. Bought once, bears fruit again and again.</summary>
    [Serializable]
    public class TreeDef
    {
        public string itemId, displayName;
        [Min(1)] public int level = 2;
        [Min(0)] public int price = 40;
        [Min(1)] public int yield = 3, xp = 3;
        [Min(1)] public float growSeconds = 60;
        [Tooltip("Gives one more in these.")] public Season[] seasons = { };
    }

    [Serializable]
    public class RecipeDef
    {
        public string output;
        [Tooltip("Id of the friend who teaches it. Empty for recipes that come with the level.")] public string friend = "";
        [Tooltip("Only made during this feast.")] public Feast feast;
        [Min(1)] public int count = 1, level = 1;
        [Min(1)] public float seconds = 40;
        [Min(1)] public int xp = 4;
        public Stack[] inputs;
    }

    /// <summary>A place that turns goods into other goods: press, oven, and also the hen house, where the input is feed.</summary>
    [Serializable]
    public class WorkshopDef
    {
        public string id, title;
        [Tooltip("Texts of the two buttons.")] public string start, collect;
        [Min(1)] public int level = 1;
        [Min(0)] public int price = 100;
        [Min(1), Tooltip("Batches it holds: waiting, working and finished together.")] public int slots = 3;
        public RecipeDef[] recipes;
        [Tooltip("Animals living there. They like to be stroked and give manure.")] public int animals;
    }

    /// <summary>Something the donkey wears. Each piece makes the press faster.</summary>
    [Serializable]
    public class DonkeyDef { public string title; [Min(1)] public int level = 12; [Min(0)] public int price = 1000; }

    [Serializable]
    public class BusDef
    {
        [Min(1)] public int level = 20, crates = 4;
        public float awaySeconds = 5400, skipSeconds = 600, payFactor = 2.1f;
        [Tooltip("The dearest decoration it brings.")] public int giftWorth = 1600;
    }

    /// <summary>A better version of a workshop. Counts from the second one.</summary>
    [Serializable]
    public class TierDef
    {
        [Tooltip("Compared with the first price.")] public float priceFactor = 1.5f;
        [Tooltip("Levels after the workshop itself opens.")] public int levelsLater = 4;
        [Tooltip("Compared with the first speed.")] public float timeFactor = 0.85f;
        public int extraSlots = 1;
        [Tooltip("Every so many batches give one piece more. 0 = never.")] public int bonusEvery = 0;
    }

    /// <summary>More ground for fields.</summary>
    [Serializable]
    public class LandDef
    {
        public string id, title = "أرض جديدة";
        [Tooltip("Under a roof: every crop is in season there, and no rain falls.")] public bool covered;
        [Min(1)] public int level = 7, plots = 4;
        [Min(0)] public int price = 300;
    }

    [Serializable]
    public class StoreDef { [Min(1)] public int size = 50, level = 1; [Min(0)] public int price; }

    /// <summary>A step the player is led to. Progress is a counter in the save.</summary>
    [Serializable]
    public class GoalDef
    {
        public string id, text, counter;
        [Min(1)] public int target = 1, level = 1;
        [Min(0)] public int coins = 5;
        [Tooltip("What the camera and the pointing hand show: a workshop id, tree, plot, orders or seeds.")] public string focus;
        [Tooltip("Part of the first minutes: the hand points without being asked.")] public bool guide;
    }

    [Serializable]
    public class AchievementDef
    {
        public string id, title, text, counter;
        public int[] targets;
        public Texture2D stamp;
    }

    [Serializable]
    public class CustomerDef
    {
        public string id, name, job;
        [Tooltip("Asked for more often than other goods.")] public string likes;
        [Tooltip("One per friendship step: tale, coins:200, decor:id or recipe:id.")] public string[] gifts = { };
        [Tooltip("What is said at each friendship step.")] public string[] tales = { };
    }

    [Serializable]
    public class LineDef
    {
        public string who, text;
        public LineDef() { }
        public LineDef(string who, string text) { this.who = who; this.text = text; }
    }

    [Serializable]
    public class StepDef { [Min(0)] public int coins; public Stack[] items = { }; }

    /// <summary>A ruin of the village, repaired step by step.</summary>
    [Serializable]
    public class PlaceDef
    {
        public string id, title, perk;
        [Min(1)] public int level = 4;
        [Tooltip("Word on the button, and the names of the steps.")] public string verb = "رمّم";
        public string[] stepNames = { "تنظيف", "حجر وخشب", "البناء" };
        public StepDef[] steps = { };
    }

    /// <summary>A part of the world the view can go to.</summary>
    [Serializable]
    public class AreaDef
    {
        public string id, title;
        [Min(1)] public int level = 1;
        [Tooltip("Ground the view may be centred on: xz centre and z radius.")] public Vector3 ground;
        [Tooltip("Said when it opens.")] public LineDef[] opening = { };
    }

    [Serializable]
    public class MarketDef
    {
        [Min(1)] public int level = 24;
        [Min(1), Tooltip("Pay for the wanted goods, compared with the stall.")] public int wantedFactor = 2;
        public float cheapFactor = 0.6f;
        [Min(1), Tooltip("How much of each it deals with, compared with the biggest order line.")] public int most = 4;
    }

    /// <summary>A part of the story. Starts at its level and ends when its place is repaired or the house is finished.</summary>
    [Serializable]
    public class ChapterDef
    {
        public string id, title;
        [Min(1)] public int level = 4;
        [Tooltip("A place id, or house.")] public string about;
        [Min(0)] public int coins = 100;
        public LineDef[] opening = { }, ending = { };
    }

    [Serializable]
    public class HouseDef { public string title; [Min(1)] public int level = 1; [Min(0)] public int price; public int beauty; }

    /// <summary>An old picture that turns up during work.</summary>
    [Serializable]
    public class PhotoDef
    {
        public string id, title, text, hint, counter;
        [Min(1)] public int target = 1;
        public Texture2D picture;
    }

    [Serializable]
    public class DecorDef
    {
        public string id, title;
        [Min(1)] public int level = 3, beauty = 1;
        [Min(0)] public int price = 50;
        [Tooltip("Made from this item instead of bought.")] public string item = "";
        [Tooltip("Bees like it.")] public bool flowers;
        [Tooltip("Ground it needs, in metres around its centre.")] public float radius = 0.5f;
        public Texture2D icon;
    }

    [Serializable]
    public class OrdersDef
    {
        [Min(1)] public int slots = 3;
        [Tooltip("Reward compared with selling the same goods at the stall.")] public float coinFactor = 1.6f;
        [Min(0)] public float nextSeconds = 8, skipSeconds = 45;
        [Min(1), Tooltip("Golden orders: from this level, one in so many, with this much more pay, for so many seconds.")] public int goldLevel = 5, goldOneIn = 9;
        public float goldFactor = 1.8f, goldSeconds = 900;
    }

    /// <summary>All balancing numbers. Edit Assets/Resources/FarmConfig.asset, not code. FarmContent only adds what is missing.</summary>
    [CreateAssetMenu(menuName = "Qarya/Farm Config")]
    public class FarmConfig : ScriptableObject
    {
        [Tooltip("Tick this after changing numbers here, so rebuilding the scene keeps them.")] public bool keepMyNumbers;
        [Min(0)] public int startingCoins = 20;
        [Min(1)] public int plotCount = 6;
        public ItemDef[] items = { };
        public CropDef[] crops = { };
        public TreeDef[] trees = { };
        public WorkshopDef[] workshops = { };
        public TierDef[] tiers = { };
        public LandDef[] lands = { };
        [Tooltip("The first size is free.")] public StoreDef[] stores = { };
        [Min(1)] public int waterLevel = 6, waterPerFill = 6;
        [Tooltip("Part of the remaining time that watering saves.")] public float waterSaves = 0.25f;
        public CustomerDef[] customers = { };
        public GoalDef[] goals = { };
        public AchievementDef[] achievements = { };
        public PlaceDef[] places = { };
        public ChapterDef[] chapters = { };
        [Tooltip("The first look is the one the game starts with.")] public HouseDef[] house = { };
        public PhotoDef[] photos = { };
        public DecorDef[] decor = { };
        public string[] donkeyNames = { "أبو صابر", "مشمش", "غندور", "سمسم", "زعتر" };
        public DonkeyDef[] donkey = { };
        [Tooltip("Press time with each thing the donkey wears.")] public float donkeyTime = 0.9f;
        public BusDef bus = new BusDef();
        public MarketDef market = new MarketDef();
        public AreaDef[] areas = { };
        [Min(0.01f), Tooltip("Real days of one season, and minutes until the weather may change.")] public float seasonDays = 2, weatherMinutes = 8;
        [Tooltip("Growing time and price of a crop in its season.")] public float seasonTime = 0.75f, seasonPrice = 1.2f;
        [Tooltip("Wait between two prizes of a small game.")] public float gameSeconds = 600;
        [Min(1), Tooltip("Golden crops: from this level, one in so many, and one in so many with manure.")] public int goldCropLevel = 9, goldCropOneIn = 16, goldCropWithManure = 6;
        [Min(1), Tooltip("The dog moves in at this level.")] public int dogLevel = 4;
        [Min(1)] public int manureMost = 20;
        [Tooltip("Strokes for each heart of the animals, percent of luck for each heart, and the wait between strokes.")] public int[] petSteps = { 3, 10, 24, 50, 90 };
        public int petLuck = 7;
        public float petSeconds = 900;
        [Tooltip("Where the hives stand and how far bees fly for flowers. Every few friends give one more jar, up to a limit.")] public Vector2 hive = new Vector2(-7.4f, 9.6f);
        public float hiveReach = 12;
        [Min(1)] public int beeStep = 4, beeMost = 2;
        [Tooltip("Videos a player may watch in a day, and the shortest wait worth one, in seconds.")] public int adsPerDay = 5, adWorth = 30;
        [Tooltip("Points of friendship for each heart. One delivery gives one point.")] public int[] friendSteps = { };
        public OrdersDef orders = new OrdersDef();
        [Tooltip("Experience needed to leave level 1, 2, 3...")]
        public int[] xpPerLevel = { };
        [Min(0)] public int levelCoins = 10;

        public CropDef Crop(string id) => Array.Find(crops, c => c.id == id);
        public ItemDef Item(string id) => Array.Find(items, i => i.id == id);
        public WorkshopDef Workshop(string id) => Array.Find(workshops, w => w.id == id);
        public PlaceDef Place(string id) => Array.Find(places, p => p.id == id);
        public DecorDef Decor(string id) => Array.Find(decor, d => d.id == id);
        public CustomerDef Customer(string name) => Array.Find(customers, c => c.name == name);

        /// <summary>What a level opens, for the level-up banner.</summary>
        public string[] UnlocksAt(int level) =>
            crops.Where(c => c.level == level).Select(c => $"زراعة {c.displayName}")
                .Concat(trees.Where(t => t.level == level).Select(t => t.displayName).Distinct())
                .Concat(workshops.Where(w => w.level == level).Select(w => w.title))
                .Concat(workshops.SelectMany(w => w.recipes.Where(r => r.level == level && r.level > w.level && r.friend == "" && r.feast == Feast.None).Select(r => Item(r.output).displayName)))
                .Concat(level == waterLevel ? new[] { "السقاية من البير" } : new string[0])
                .Concat(donkey.Where(d => d.level == level).Select(d => $"للحمار: {d.title}"))
                .Concat(level == goldCropLevel ? new[] { "المحصول الذهبي" } : new string[0])
                .Concat(level == bus.level ? new[] { "باص عمّان" } : new string[0])
                .Concat(level == market.level ? new[] { "سوق الجمعة" } : new string[0])
                .Concat(areas.Where(a => a.level == level && level > 1).Select(a => a.title))
                .Concat(lands.Where(l => l.level == level).Select(l => l.title))
                .Concat(places.Where(p => p.level == level).Select(p => p.id == "wedding" ? p.title : $"ترميم {p.title}"))
                .Concat(house.Where(h => h.level == level && level > 1).Select(h => $"البيت: {h.title}"))
                .Concat(decor.Where(d => d.level == level).Select(d => d.title).Take(1).Select(t => $"زينة: {t}"))
                .Concat(stores.Where(s => s.level == level && level > 1).Select(_ => "توسيع المخزن")).ToArray();
    }
}
