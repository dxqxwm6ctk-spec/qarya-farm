using System;
using UnityEngine;

namespace Qarya
{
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
        [Min(0)] public int seedCost;
        [Min(1)] public float growSeconds;
        [Tooltip("Visuals from just planted to ripe. The last one shows only when ripe.")]
        public GameObject[] stages;
    }

    /// <summary>Trees are bought once and bear fruit again and again.</summary>
    [Serializable]
    public class GroveDef
    {
        public string itemId = "olive";
        [Min(1)] public int level = 2;
        [Min(0)] public int trees = 3, price = 40;
        [Min(1)] public int yield = 3;
        [Min(1)] public float growSeconds = 60;
    }

    [Serializable]
    public class PressDef
    {
        public string inputId = "olive", outputId = "oil";
        [Min(1)] public int level = 3;
        [Min(0)] public int price = 120;
        [Min(1)] public int inputCount = 4, outputCount = 1;
        [Min(1)] public float seconds = 40;
        [Min(1), Tooltip("Batches it holds: waiting, working and finished together.")] public int slots = 3;
    }

    [Serializable]
    public class OrdersDef
    {
        [Min(1)] public int slots = 3;
        [Tooltip("Reward compared with selling the same goods at the stall.")] public float coinFactor = 1.6f;
        [Min(0)] public float nextSeconds = 8, skipSeconds = 45;
        public string[] customers = { "أم خالد", "أبو سليم", "الحجّة فاطمة", "المختار", "سمير الخبّاز", "ليلى المعلّمة" };
    }

    /// <summary>All balancing numbers. Edit Assets/Resources/FarmConfig.asset, not code.</summary>
    [CreateAssetMenu(menuName = "Qarya/Farm Config")]
    public class FarmConfig : ScriptableObject
    {
        [Min(0)] public int startingCoins = 20;
        [Min(1)] public int plotCount = 6;
        public CropDef[] crops;
        public ItemDef[] items;
        public GroveDef grove = new GroveDef();
        public PressDef press = new PressDef();
        public OrdersDef orders = new OrdersDef();
        [Tooltip("Experience needed to leave level 1, 2, 3...")]
        public int[] xpPerLevel = { 10, 30, 60, 100, 150, 220, 300, 400, 520 };
        [Min(0)] public int harvestXp = 1, pressXp = 4, levelCoins = 10;

        public CropDef Find(string id) => Array.Find(crops, c => c.id == id);
        public ItemDef Item(string id) => Array.Find(items, i => i.id == id);
    }
}
