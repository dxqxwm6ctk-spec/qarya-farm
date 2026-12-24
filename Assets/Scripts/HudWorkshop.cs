using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The window of a workshop: recipes above, batches below.</summary>
    public partial class Hud
    {
        /// <summary>Workshop index and output id.</summary>
        public event Action<int, string> StartClicked;
        public event Action<int> CollectClicked, UpgradeClicked, VisitClicked;
        string recipe;

        public void OpenWorkshop(int index) =>
            Open(farm.Workshops[index].Def.title, () => BuildWorkshop(index));

        void BuildWorkshop(int index)
        {
            var shop = farm.Workshops[index];
            var chosen = shop.Recipe(recipe);
            if (chosen == null || !farm.Knows(chosen)) chosen = shop.Def.recipes[0];

            if (shop.Def.recipes.Length > 1)
            {
                var tabs = Box(window, "tabs");
                foreach (var r in shop.Def.recipes)
                {
                    bool open = farm.Knows(r);
                    if (!open && r.friend != "") continue;
                    var tab = new Button(() => { recipe = r.output; RebuildPanel(); }) { name = $"recipe-{r.output}" };
                    tab.AddToClassList("tab");
                    tab.EnableInClassList("tab-on", r == chosen);
                    tab.SetEnabled(open);
                    Icon(tab, config.Item(r.output).icon, "tab-icon");
                    if (!open) Text(tab, $"مستوى {r.level}", "tab-text");
                    tabs.Add(tab);
                }
            }

            var line = Box(window, "recipe");
            foreach (var input in chosen.inputs)
            {
                int have = farm.StockOf(input.id);
                var part = Box(line, "recipe-part");
                Icon(part, config.Item(input.id).icon, "recipe-icon");
                Text(part, $"{Math.Min(have, 99)}/{input.count}", "need-text").AddToClassList(have >= input.count ? "enough" : "missing");
            }
            var middle = Box(line, "recipe-middle");
            Text(middle, $"{shop.Seconds(chosen):0} ثانية", "card-wait");
            Text(middle, "←", "recipe-arrow");
            var result = Box(line, "recipe-part");
            Icon(result, config.Item(chosen.output).icon, "recipe-icon");
            Text(result, $"{config.Item(chosen.output).displayName} ×{chosen.count}", "slot-text");

            // Finished batches first, then the one at work, then those waiting.
            var row = Box(window, "slots");
            row.EnableInClassList("many", shop.Slots > 3);
            int done = shop.Data.done.Count, queued = shop.Data.queue.Count;
            for (int i = 0; i < shop.Slots; i++)
            {
                var slot = Box(row, "slot");
                bool ready = i < done, current = i == done && queued > 0, waits = i > done && i < done + queued;
                if (!ready && !current && !waits)
                {
                    Box(slot, "slot-hole");
                    Text(slot, "فاضي", "slot-text");
                    continue;
                }
                var output = shop.Recipe(ready ? shop.Data.done[i] : shop.Data.queue[i - done]);
                Icon(slot, config.Item(ready ? output.output : output.inputs[0].id).icon, "slot-icon");
                var text = Text(slot, ready ? "جاهز" : "بالدور", "slot-text");
                if (ready) slot.AddToClassList("slot-done");
                if (!current) continue;
                slot.AddToClassList("slot-current");
                var fill = Box(Box(slot, "slot-track"), "slot-fill");
                live += () =>
                {
                    text.text = $"{shop.SecondsLeft} ثانية";
                    fill.style.width = Length.Percent(shop.Progress * 100);
                };
            }

            var buttons = Box(window, "buttons");
            var start = TextButton(buttons, shop.Def.start, "action", () => StartClicked?.Invoke(index, chosen.output));
            start.name = "work-start";
            start.SetEnabled(shop.CanStart(chosen));
            var collect = TextButton(buttons, shop.Def.collect, "action", () => CollectClicked?.Invoke(index));
            collect.name = "work-collect";
            collect.SetEnabled(done > 0);

            if (shop.Next is not { } tier) { Text(window, "أعلى درجة", "hint"); return; }
            bool can = farm.State.level >= shop.NextLevel;
            int faster = Mathf.RoundToInt(100 - tier.timeFactor * 100);
            var up = TextButton(window, can ? $"طوّرها بـ {shop.NextPrice} ذهب: أسرع {faster}% وخانة زيادة" : $"التطوير الجاي بمستوى {shop.NextLevel}", "link", () => UpgradeClicked?.Invoke(index));
            up.name = "upgrade";
            up.EnableInClassList("offer", can && farm.State.coins >= shop.NextPrice);
            up.SetEnabled(can && farm.State.coins >= shop.NextPrice);
        }

        public void OpenBook() => Open("دفتر الوصفات", BuildBook);

        void BuildBook()
        {
            var list = Scroll("grid");
            for (int i = 0; i < farm.Workshops.Length; i++)
            {
                int index = i;
                var shop = farm.Workshops[i];
                foreach (var r in shop.Def.recipes)
                {
                    int level = Mathf.Max(shop.Def.level, r.level);
                    bool open = farm.State.level >= level && farm.Knows(r);
                    string wait = r.friend != "" && farm.State.level >= level ? $"سرّ {FarmStory.NameOf(config, r.friend)}، صاحبه أول" : $"{shop.Def.title}، مستوى {level}";
                    var tile = new Button(() => VisitClicked?.Invoke(index)) { name = $"book-{r.output}" };
                    tile.AddToClassList("badge-tile");
                    tile.EnableInClassList("tile-locked", !open);
                    list.Add(tile);
                    Icon(tile, config.Item(r.output).icon, "badge-cup");
                    var side = Box(tile, "badge-side");
                    Text(side, r.count > 1 ? $"{config.Item(r.output).displayName} ×{r.count}" : config.Item(r.output).displayName, "tile-name");
                    Text(side, open ? $"{shop.Def.title}، {shop.Seconds(r):0} ثانية" : wait, "badge-line");
                    var line = Box(side, "stars");
                    foreach (var input in r.inputs)
                    {
                        Icon(line, config.Item(input.id).icon, "book-icon");
                        Text(line, $"×{input.count}", "book-count");
                    }
                }
            }
        }
    }
}
