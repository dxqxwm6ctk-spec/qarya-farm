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
        [Min(1), Tooltip("Most of this item one order line may ask for.")] public int maxPerOrder = 4;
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
    }

    [Serializable]
    public class RecipeDef
    {
        public string output;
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
    }

    /// <summary>A better version of a workshop. Counts from the second one.</summary>
    [Serializable]
    public class TierDef
    {
        [Tooltip("Compared with the first price.")] public float priceFactor = 1.5f;
        [Tooltip("Levels after the workshop itself opens.")] public int levelsLater = 4;
        [Tooltip("Compared with the first speed.")] public float timeFactor = 0.85f;
        public int extraSlots = 1;
    }

    /// <summary>More ground for fields.</summary>
    [Serializable]
    public class LandDef
    {
        public string id;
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
    }

    [Serializable]
    public class CustomerDef { public string id, name; }

    [Serializable]
    public class OrdersDef
    {
        [Min(1)] public int slots = 3;
        [Tooltip("Reward compared with selling the same goods at the stall.")] public float coinFactor = 1.6f;
        [Min(0)] public float nextSeconds = 8, skipSeconds = 45;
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
        public OrdersDef orders = new OrdersDef();
        [Tooltip("Experience needed to leave level 1, 2, 3...")]
        public int[] xpPerLevel = { };
        [Min(0)] public int levelCoins = 10;

        public CropDef Crop(string id) => Array.Find(crops, c => c.id == id);
        public ItemDef Item(string id) => Array.Find(items, i => i.id == id);
        public WorkshopDef Workshop(string id) => Array.Find(workshops, w => w.id == id);
        public CustomerDef Customer(string name) => Array.Find(customers, c => c.name == name);

        /// <summary>What a level opens, for the level-up banner.</summary>
        public string[] UnlocksAt(int level) =>
            crops.Where(c => c.level == level).Select(c => $"زراعة {c.displayName}")
                .Concat(trees.Where(t => t.level == level).Select(t => t.displayName).Distinct())
                .Concat(workshops.Where(w => w.level == level).Select(w => w.title))
                .Concat(workshops.SelectMany(w => w.recipes.Where(r => r.level == level && r.level > w.level).Select(r => Item(r.output).displayName)))
                .Concat(level == waterLevel ? new[] { "السقاية من البير" } : new string[0])
                .Concat(lands.Where(l => l.level == level).Select(_ => "أرض جديدة"))
                .Concat(stores.Where(s => s.level == level && level > 1).Select(_ => "توسيع المخزن")).ToArray();
    }
}
