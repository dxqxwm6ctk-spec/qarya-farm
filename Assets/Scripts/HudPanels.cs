using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The orders and storage windows.</summary>
    public partial class Hud
    {
        public event Action<int> DeliverClicked, SkipClicked;
        public event Action PressStartClicked, PressCollectClicked;
        /// <summary>Item id and amount.</summary>
        public event Action<string, int> SellClicked;

        enum Panel { None, Orders, Storage, Press }
        Panel open;
        VisualElement overlay, window;
        int openedFrame;
        bool closeOnClick;
        VisualElement pressFill;
        Label pressTime;
        readonly Label[] waits = new Label[8];

        public bool PanelOpen => open != Panel.None;
        public void OpenOrders() => Open(Panel.Orders);
        public void OpenStorage() => Open(Panel.Storage);
        public void OpenPress() => Open(Panel.Press);
        public void ClosePanel() => Open(Panel.None);

        void BuildOverlay()
        {
            overlay = new VisualElement { name = "overlay" };
            overlay.AddToClassList("overlay");
            // The touch that opened the window ends on the overlay too; only a touch that began after it may close it.
            overlay.RegisterCallback<PointerDownEvent>(e => closeOnClick = e.target == overlay && Time.frameCount > openedFrame + 1);
            overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay && closeOnClick) ClosePanel(); });
            window = new VisualElement { name = "window" };
            window.AddToClassList("window");
            window.style.backgroundImage = paperPanel;
            overlay.Add(window);
            root.Add(overlay);
        }

        void Open(Panel panel)
        {
            open = panel;
            openedFrame = Time.frameCount;
            closeOnClick = false;
            overlay.EnableInClassList("open", PanelOpen);
            overlay.pickingMode = PanelOpen ? PickingMode.Position : PickingMode.Ignore;
            overlay.style.display = PanelOpen ? DisplayStyle.Flex : DisplayStyle.None;
            RebuildPanel();
        }

        void RebuildPanel()
        {
            window.Clear();
            Array.Clear(waits, 0, waits.Length);
            pressFill = null;
            pressTime = null;
            if (!PanelOpen) return;
            Text(window, open switch { Panel.Orders => "طلبات أهل القرية", Panel.Press => "المعصرة", _ => "المخزن" }, "window-title");
            var close = TextButton(window, "×", "close", ClosePanel);
            close.name = "close";
            if (open == Panel.Orders) BuildOrders();
            else if (open == Panel.Press) BuildPress();
            else BuildStorage();
        }

        void BuildOrders()
        {
            var row = Box(window, "cards");
            for (int i = 0; i < farm.State.orders.Count; i++)
            {
                int slot = i;
                var order = farm.State.orders[i];
                var card = Box(row, "card");
                if (order.Waiting)
                {
                    card.AddToClassList("card-waiting");
                    Text(card, "زبون جاي بالطريق", "card-name");
                    waits[i] = Text(card, "", "card-wait");
                    continue;
                }
                Text(card, order.customer, "card-name");
                foreach (var line in order.lines)
                {
                    int have = farm.StockOf(line.cropId);
                    var need = Box(card, "need");
                    Icon(need, config.Item(line.cropId).icon, "need-icon");
                    Text(need, $"{Math.Min(have, line.count)}/{line.count}", "need-text").AddToClassList(have >= line.count ? "enough" : "missing");
                }
                Box(card, "spacer");
                var reward = Box(card, "reward");
                Icon(reward, coinIcon, "reward-icon");
                Text(reward, order.coins.ToString(), "reward-text");
                Icon(reward, starIcon, "reward-icon");
                Text(reward, order.xp.ToString(), "reward-text");
                var deliver = TextButton(card, "سلّم", "action", () => DeliverClicked?.Invoke(slot));
                deliver.name = $"deliver-{i}";
                deliver.SetEnabled(farm.CanDeliver(i));
                TextButton(card, "بدّل الطلب", "link", () => SkipClicked?.Invoke(slot)).name = $"skip-{i}";
            }
            UpdateWaits();
        }

        void BuildPress()
        {
            var def = config.press;
            var state = farm.State.press;
            var input = config.Item(def.inputId);
            var output = config.Item(def.outputId);
            int have = farm.StockOf(def.inputId);

            var recipe = Box(window, "recipe");
            Icon(recipe, input.icon, "recipe-icon");
            Text(recipe, $"{have}/{def.inputCount}", "need-text").AddToClassList(have >= def.inputCount ? "enough" : "missing");
            var middle = Box(recipe, "recipe-middle");
            Text(middle, $"{def.seconds:0} ثانية", "card-wait");
            Text(middle, "←", "recipe-arrow");
            Icon(recipe, output.icon, "recipe-icon");
            Text(recipe, def.outputCount.ToString(), "need-text").AddToClassList("enough");

            // Finished batches first, then the one at work, then those waiting.
            var row = Box(window, "slots");
            for (int i = 0; i < def.slots; i++)
            {
                var slot = Box(row, "slot");
                bool done = i < state.done, current = !done && i == state.done && state.batches > 0, waiting = !done && !current && i < state.done + state.batches;
                if (done || current || waiting) Icon(slot, done ? output.icon : input.icon, "slot-icon");
                else Box(slot, "slot-hole");
                var text = Text(slot, done ? "جاهز" : current ? "" : waiting ? "بالدور" : "فاضي", "slot-text");
                if (done) slot.AddToClassList("slot-done");
                if (!current) continue;
                slot.AddToClassList("slot-current");
                pressTime = text;
                pressFill = Box(Box(slot, "slot-track"), "slot-fill");
            }

            var buttons = Box(window, "buttons");
            var start = TextButton(buttons, "اعصر", "action", () => PressStartClicked?.Invoke());
            start.name = "press-start";
            start.SetEnabled(farm.CanStartPress);
            var collect = TextButton(buttons, "استلم الزيت", "action", () => PressCollectClicked?.Invoke());
            collect.name = "press-collect";
            collect.SetEnabled(state.done > 0);
            UpdatePress();
        }

        void UpdatePress()
        {
            if (pressFill == null) return;
            pressFill.style.width = Length.Percent(farm.PressProgress * 100);
            pressTime.text = $"{farm.PressSecondsLeft} ثانية";
        }

        void UpdateWaits()
        {
            UpdatePress();
            for (int i = 0; i < waits.Length; i++)
                if (waits[i] != null) waits[i].text = $"{farm.OrderSecondsLeft(farm.State.orders[i])} ثانية";
        }

        void BuildStorage()
        {
            var list = Box(window, "rows");
            foreach (var item in config.items)
            {
                int count = farm.StockOf(item.id);
                if (count == 0 && farm.State.level < item.level) continue;
                var row = Box(list, "row");
                Icon(row, item.icon, "row-icon");
                Text(row, item.displayName, "row-name");
                Text(row, count.ToString(), "row-count");
                Icon(row, coinIcon, "reward-icon");
                Text(row, item.sellPrice.ToString(), "reward-text");
                Box(row, "spacer");
                Sell(row, "بيع 1", item.id, 1, count);
                Sell(row, "بيع الكل", item.id, count, count);
            }
            Text(window, "الطلبات بتدفع أكثر من البسطة", "hint");
        }

        void Sell(VisualElement row, string text, string item, int amount, int count)
        {
            var button = TextButton(row, text, "action", () => SellClicked?.Invoke(item, amount));
            button.AddToClassList("small");
            button.name = amount == 1 && text != "بيع الكل" ? $"sell-one-{item}" : $"sell-all-{item}";
            button.SetEnabled(count > 0);
        }

        Button TextButton(VisualElement parent, string text, string cls, Action click)
        {
            var button = new Button(click) { text = text };
            button.AddToClassList(cls);
            if (cls == "action") button.style.backgroundImage = goldPanel;
            parent.Add(button);
            return button;
        }
    }
}
