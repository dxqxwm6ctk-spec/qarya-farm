using System;
using System.Collections.Generic;

namespace Qarya
{
    [Serializable] public class PlotData { public string cropId = ""; public long plantedAtMs; public bool watered, rich, gold, /* planted in its season */ quick; }
    /// <summary>What one Friday brings.</summary>
    [Serializable] public class MarketData { public int day = -1; public string wanted = "", cheap = ""; public int sold, bought; }
    [Serializable] public class PetData { public string id; public long lastMs; }
    [Serializable] public class CrateData { public string item; public int count; public bool full; }
    public enum BusPhase { Gone, Loading, Selling, Back }
    [Serializable] public class BusData { public BusPhase phase; public List<CrateData> crates = new List<CrateData>(); public int coins, xp; public long untilMs; }
    [Serializable] public class TreeData { public bool owned; public long startedAtMs; }
    /// <summary>Only read from saves made when the press was the one workshop.</summary>
    [Serializable] public class PressData { public bool owned, working; public int batches, done; public long startedAtMs; }
    [Serializable] public class StockData { public string cropId; public int count; }
    [Serializable] public class CounterData { public string id; public int count; }

    [Serializable]
    public class WorkshopData
    {
        public string id;
        public bool owned;
        /// <summary>Upgrades bought.</summary>
        public int tier;
        /// <summary>Output ids of the batches not finished yet, the current one first.</summary>
        public List<string> queue = new List<string>();
        /// <summary>Output ids of finished batches that wait to be collected.</summary>
        public List<string> done = new List<string>();
        /// <summary>When the current batch began.</summary>
        public long startedAtMs;
    }

    /// <summary>One piece of decoration, on the ground or put away.</summary>
    [Serializable] public class DecorData { public string id; public float x, z; public int turn; public bool stored; }

    [Serializable]
    public class OrderData
    {
        public string customer = "";
        /// <summary>Empty while the slot waits for its next customer.</summary>
        public List<StockData> lines = new List<StockData>();
        public int coins, xp;
        public long readyAtMs;
        /// <summary>When a golden order leaves; 0 for the others.</summary>
        public long goldUntilMs;
        public bool Gold => goldUntilMs > 0;
        public bool Waiting => lines.Count == 0;
    }

    /// <summary>Everything that is saved. New fields need defaults that suit older saves.</summary>
    [Serializable]
    public class FarmState
    {
        public int coins, level = 1, xp;
        public long lastSeenMs;
        /// <summary>When the first spring of the farm began.</summary>
        public long bornMs;
        public MarketData market = new MarketData();
        /// <summary>Last day with an iftar gift, the last Eid, and who gave money on it.</summary>
        public int iftarDay = -1;
        public string eid = "";
        public List<string> eidiya = new List<string>();
        /// <summary>Upgrades of the storage, and water left in the can.</summary>
        public int store, water;
        /// <summary>The day of the last videos watched, and how many.</summary>
        public int adDay = -1, adsSeen;
        /// <summary>Ids of the land bought.</summary>
        public List<string> lands = new List<string>();
        /// <summary>Repairs made to the family house, and the colour of its doors.</summary>
        public int house, doors;
        /// <summary>Manure at hand, and what the donkey wears.</summary>
        public int manure, donkey;
        public string donkeyName = "";
        public List<PetData> pets = new List<PetData>();
        public BusData bus = new BusData();
        public List<DecorData> decor = new List<DecorData>();
        public List<PlotData> plots = new List<PlotData>();
        public List<StockData> stock = new List<StockData>();
        public List<TreeData> trees = new List<TreeData>();
        public PressData press = new PressData();
        public List<WorkshopData> workshops = new List<WorkshopData>();
        public List<OrderData> orders = new List<OrderData>();
        /// <summary>How often things happened, for goals and achievements.</summary>
        public List<CounterData> counters = new List<CounterData>();
        /// <summary>Ids of finished goals, earned achievement steps and other one-time events.</summary>
        public List<string> done = new List<string>();
    }
}
