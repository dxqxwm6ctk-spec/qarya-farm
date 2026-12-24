using System;
using System.Collections.Generic;

namespace Qarya
{
    [Serializable] public class PlotData { public string cropId = ""; public long plantedAtMs; }
    [Serializable] public class TreeData { public bool owned; public long startedAtMs; }
    [Serializable]
    public class PressData
    {
        public bool owned;
        /// <summary>Loaded batches that are not finished, the current one included.</summary>
        public int batches;
        /// <summary>Finished batches that wait to be collected.</summary>
        public int done;
        /// <summary>When the current batch began.</summary>
        public long startedAtMs;
        /// <summary>Only read from saves made before the press had a queue.</summary>
        public bool working;
    }
    [Serializable] public class StockData { public string cropId; public int count; }

    [Serializable]
    public class OrderData
    {
        public string customer = "";
        /// <summary>Empty while the slot waits for its next customer.</summary>
        public List<StockData> lines = new List<StockData>();
        public int coins, xp;
        public long readyAtMs;
        public bool Waiting => lines.Count == 0;
    }

    /// <summary>Everything that is saved. New fields need defaults that suit older saves.</summary>
    [Serializable]
    public class FarmState
    {
        public int coins, level = 1, xp;
        public List<PlotData> plots = new List<PlotData>();
        public List<StockData> stock = new List<StockData>();
        public List<TreeData> trees = new List<TreeData>();
        public PressData press = new PressData();
        public List<OrderData> orders = new List<OrderData>();
    }
}
