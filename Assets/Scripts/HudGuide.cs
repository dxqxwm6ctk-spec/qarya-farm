using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Seeds, the current goal, the pointing hand and short notices.</summary>
    public partial class Hud
    {
        public event Action GoalClicked, GuideSkipped;
        public string Seed { get; private set; } = "wheat";
        /// <summary>True while touches on growing plots spread manure.</summary>
        public bool Spreading { get; private set; }
        Vector2 handAt;
        float handSince;
        VisualElement skipGuide;

        VisualElement ToolButton(string name, Texture2D icon, Action click)
        {
            var button = new Button(click) { name = name };
            button.AddToClassList("tool");
            tools.Add(button);
            return Icon(button, icon, "tool-icon");
        }

        // ---------- seeds ----------

        void RefreshSeeds()
        {
            seeds.Clear();
            bool nextShown = false;
            foreach (var crop in config.crops)
            {
                bool open = crop.level <= farm.State.level;
                if (!open && nextShown) continue;
                nextShown |= !open;
                var button = new Button(() => { Seed = crop.id; Spreading = false; RefreshSeeds(); }) { name = $"seed-{crop.id}" };
                button.AddToClassList("seed");
                button.EnableInClassList("seed-on", crop.id == Seed && !Spreading);
                button.SetEnabled(open);
                Icon(button, config.Item(crop.id).icon, "seed-icon");
                var cost = Box(button, "seed-cost");
                if (open) Icon(cost, coinIcon, "seed-coin");
                Text(cost, open ? farm.SeedCost(crop.id).ToString() : $"مستوى {crop.level}", "seed-text");
                seeds.Add(button);
            }
            if (farm.State.manure == 0) Spreading = false;
            if (farm.CounterOf("batch:coop") + farm.CounterOf("batch:sheep") == 0) return;
            var dung = new Button(() => { Spreading = !Spreading; RefreshSeeds(); }) { name = "manure" };
            dung.AddToClassList("seed");
            dung.EnableInClassList("seed-on", Spreading);
            dung.SetEnabled(farm.State.manure > 0);
            Icon(dung, manureIcon, "seed-icon");
            Text(Box(dung, "seed-cost"), $"×{farm.State.manure}", "seed-text");
            seeds.Add(dung);
        }

        // ---------- goal ----------

        void BuildGoalBar(VisualElement top)
        {
            var button = new Button(() => GoalClicked?.Invoke()) { name = "goal" };
            button.AddToClassList("goal");
            goalBar = button;
            Icon(goalBar, null, "goal-face").name = "goal-face";
            var side = Box(goalBar, "goal-side");
            goalText = Text(side, "", "goal-text");
            goalFill = Box(Box(side, "goal-track"), "goal-fill");
            top.Add(goalBar);
            var skip = new Button(() => GuideSkipped?.Invoke()) { name = "skip-guide", text = "تخطّي" };
            skip.AddToClassList("skip-guide");
            goalBar.Add(skip);
            skipGuide = skip;
        }

        void RefreshGoal()
        {
            var goal = farm.Goal;
            goalBar.style.display = goal == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (goal == null) return;
            goalBar[0].style.backgroundImage = Face("jiddo");
            goalText.text = goal.target > 1 ? $"{goal.text}  {farm.GoalProgress}/{goal.target}" : goal.text;
            goalFill.style.width = Length.Percent(100f * farm.GoalProgress / goal.target);
            skipGuide.style.display = Guiding ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public bool Guiding => farm.Goal is { guide: true } && !farm.Did("guide-off");

        // ---------- hand ----------

        /// <summary>Shows the hand at a place on the screen, or hides it.</summary>
        public void Point(Vector2? screen)
        {
            bool show = screen != null;
            if (show && hand.style.display == DisplayStyle.None) handSince = Time.time;
            hand.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (screen is { } s) handAt = ToPanel(s);
        }

        /// <summary>Shows the hand at a button. Returns false when there is no such button now.</summary>
        public bool PointAt(string element)
        {
            var e = root.Q(element);
            if (e == null || !e.enabledInHierarchy || float.IsNaN(e.worldBound.width)) return false;
            if (hand.style.display == DisplayStyle.None) handSince = Time.time;
            hand.style.display = DisplayStyle.Flex;
            handAt = e.worldBound.center;
            hand.BringToFront();
            return true;
        }

        void AnimateHand()
        {
            float t = Options.Calm ? 0 : Mathf.Abs(Mathf.Sin((Time.time - handSince) * 3.4f));
            hand.style.left = handAt.x - 34;
            hand.style.top = handAt.y + 6 + t * 22;
        }

        // ---------- notices ----------

        public event Action Stamped;
        readonly System.Collections.Generic.Queue<Action> notices = new System.Collections.Generic.Queue<Action>();
        float nextNotice;

        /// <summary>A small card that slides in at the side for an achievement or a finished goal. One after the other.</summary>
        public void Notice(Texture2D icon, string title, string text, bool stamped = false) => notices.Enqueue(() =>
        {
            var card = Box(root, "notice");
            card.style.marginLeft = root.Q(null, "top").resolvedStyle.marginLeft;
            card.PlaceBehind(overlay);
            var picture = Icon(card, icon, "notice-icon");
            if (stamped)
            {
                picture.AddToClassList("notice-stamp");
                picture.AddToClassList("stamp-raised");
                picture.schedule.Execute(() => { picture.RemoveFromClassList("stamp-raised"); Stamped?.Invoke(); }).StartingIn(520);
            }
            var side = Box(card, "goal-side");
            Text(side, title, "notice-title");
            Text(side, text, "notice-text");
            card.AddToClassList("notice-out");
            card.schedule.Execute(() => card.RemoveFromClassList("notice-out")).StartingIn(30);
            card.schedule.Execute(() => card.AddToClassList("notice-out")).StartingIn(2300);
            card.schedule.Execute(() => card.RemoveFromHierarchy()).StartingIn(2700);
        });

        void ShowNotices()
        {
            if (notices.Count == 0 || Time.time < nextNotice || root.ClassListContains("intro")) return;
            nextNotice = Time.time + 2.7f;
            notices.Dequeue()();
        }

        /// <summary>Arabic counting: one, two, three to ten, and more.</summary>
        public static string Counted(int n, string one, string two, string few, string many) =>
            n == 1 ? one : n == 2 ? two : n <= 10 ? $"{n} {few}" : $"{n} {many}";
    }
}
