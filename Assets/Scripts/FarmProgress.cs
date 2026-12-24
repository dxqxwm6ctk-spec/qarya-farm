using System;
using System.Collections.Generic;
using System.Linq;

namespace Qarya
{
    /// <summary>What happened while the game was closed.</summary>
    public class AwayReport
    {
        public int minutes, plots, trees;
        /// <summary>The order places where somebody new stands now.</summary>
        public List<int> came = new List<int>();
        public bool bus;
        public List<Stack> made = new List<Stack>();
        public bool Any => bus || plots + trees + came.Count + made.Count > 0;
    }

    /// <summary>Levels, goals, achievements and the look back after a break.</summary>
    public partial class FarmLogic
    {
        /// <summary>Raised once for every level gained, with the new level.</summary>
        public event Action<int> LeveledUp;
        public event Action<GoalDef> GoalFinished;
        /// <summary>The achievement and its step, from 1.</summary>
        public event Action<AchievementDef, int> Achieved;

        public AwayReport Away { get; } = new AwayReport();

        public bool MaxLevel => State.level > config.xpPerLevel.Length;
        public int XpNeeded => MaxLevel ? 0 : config.xpPerLevel[State.level - 1];

        internal void AddXp(int amount)
        {
            State.xp += amount;
            while (!MaxLevel && State.xp >= XpNeeded)
            {
                State.xp -= XpNeeded;
                State.level++;
                State.coins += config.levelCoins * State.level;
                AtLeast("level", State.level);
                LeveledUp?.Invoke(State.level);
            }
        }

        // ---------- counters ----------

        public int CounterOf(string id) => State.counters.Find(c => c.id == id)?.count ?? 0;

        internal void Count(string id, int amount = 1) => AtLeast(id, CounterOf(id) + amount);

        void AtLeast(string id, int value)
        {
            var counter = State.counters.Find(c => c.id == id);
            if (counter == null) State.counters.Add(counter = new CounterData { id = id });
            if (value <= counter.count) return;
            counter.count = value;
            foreach (var a in config.achievements)
                if (a.counter == id)
                    for (int step = 1; step <= a.targets.Length; step++)
                        if (value >= a.targets[step - 1] && Once($"{a.id}-{step}")) Achieved?.Invoke(a, step);
        }

        /// <summary>True only the first time it is asked for this id.</summary>
        public bool Once(string id)
        {
            if (State.done.Contains(id)) return false;
            State.done.Add(id);
            MarkChanged();
            return true;
        }

        public bool Did(string id) => State.done.Contains(id);

        /// <summary>Saves made before counters existed still know what the player owns.</summary>
        void CountWhatIsOwned()
        {
            AtLeast("level", State.level);
            foreach (var w in Workshops) if (w.Data.owned) AtLeast($"own:{w.Def.id}", 1);
            for (int i = 0; i < config.trees.Length; i++)
                if (State.trees[i].owned) AtLeast($"own:{config.trees[i].itemId}", config.trees.Where((t, k) => t.itemId == config.trees[i].itemId && State.trees[k].owned).Count());
        }

        public int AchievementStep(AchievementDef a) => a.targets.Count(t => CounterOf(a.counter) >= t);

        // ---------- goals ----------

        /// <summary>The first unfinished goal of this level, or null.</summary>
        public GoalDef Goal => Array.Find(config.goals, g => g.level <= State.level && !Did($"goal:{g.id}"));
        public int GoalProgress => Goal is { } g ? Math.Min(g.target, CounterOf(g.counter)) : 0;

        void FinishGoals()
        {
            while (Goal is { } goal && CounterOf(goal.counter) >= goal.target)
            {
                Once($"goal:{goal.id}");
                Earn(goal.coins);
                GoalFinished?.Invoke(goal);
            }
        }

        // ---------- after a break ----------

        void LookBack()
        {
            long last = State.lastSeenMs, now = nowMs();
            if (last <= 0 || now - last < 180_000) return;
            Away.minutes = (int)((now - last) / 60_000);
            for (int i = 0; i < State.plots.Count; i++)
                if (Status(i) == PlotStatus.Ripe && State.plots[i].plantedAtMs + GrowSeconds(i) * 1000 > last) Away.plots++;
            for (int i = 0; i < config.trees.Length; i++)
                if (TreeStatus(i) == SiteStatus.Ready && State.trees[i].startedAtMs + config.trees[i].growSeconds * 1000 > last) Away.trees++;
            foreach (var w in Workshops)
            {
                int before = w.Data.done.Count;
                w.Settle();
                foreach (var g in w.Data.done.Skip(before).GroupBy(o => o)) Away.made.Add(new Stack(g.Key, g.Count() * w.Recipe(g.Key).count));
            }
            Away.bus = Bus.phase == BusPhase.Selling && BusSecondsLeft == 0;
            for (int i = 0; i < State.orders.Count; i++) if (State.orders[i].Waiting && OrderSecondsLeft(State.orders[i]) == 0) Away.came.Add(i);
        }
    }
}
