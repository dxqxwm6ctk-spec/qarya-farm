using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The window that opens over the farm, and the orders and storage in it.</summary>
    public partial class Hud
    {
        public event Action<int> DeliverClicked, SkipClicked;
        /// <summary>Item id and amount.</summary>
        public event Action<string, int> SellClicked;
        public event Action PanelOpened, GrowStoreClicked;

        VisualElement overlay, window;
        string windowTitle;
        /// <summary>Fills the window. Runs again whenever the farm changes.</summary>
        Action content;
        /// <summary>Runs every frame while the window is open, for countdowns.</summary>
        Action live;
        ScrollView scroll;
        int openedFrame;
        bool closeOnClick;

        public bool PanelOpen => content != null;
        LineDef greeting;
        public void OpenOrders() { greeting = null; Open("طلبات أهل القرية", BuildOrders); }
        /// <summary>The orders, with a word from the customer who was tapped.</summary>
        public void OpenOrders(LineDef from) { greeting = from; Open("طلبات أهل القرية", BuildOrders); }
        public void OpenStorage() => Open("المخزن", BuildStorage);
        public void ClosePanel() => Open(null, null);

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

        void Open(string title, Action build)
        {
            bool wasOpen = PanelOpen;
            windowTitle = title;
            content = build;
            openedFrame = Time.frameCount;
            closeOnClick = false;
            scroll = null;
            overlay.pickingMode = PanelOpen ? PickingMode.Position : PickingMode.Ignore;
            overlay.style.display = PanelOpen ? DisplayStyle.Flex : DisplayStyle.None;
            RebuildPanel();
            if (!PanelOpen || wasOpen) return;
            PanelOpened?.Invoke();
            if (Options.Calm) return;
            window.AddToClassList("window-in");
            window.schedule.Execute(() => window.RemoveFromClassList("window-in")).StartingIn(20);
        }

        void RebuildPanel()
        {
            var offset = scroll?.scrollOffset ?? Vector2.zero;
            window.Clear();
            live = null;
            scroll = null;
            if (!PanelOpen) return;
            Text(window, windowTitle, "window-title");
            TextButton(window, "×", "close", ClosePanel).name = "close";
            content();
            live?.Invoke();
            if (scroll != null) { var s = scroll; s.schedule.Execute(() => s.scrollOffset = offset); }
        }

        /// <summary>A scrolling page of a ruled notebook.</summary>
        VisualElement Notebook()
        {
            var page = Scroll("grid");
            page.AddToClassList("page");
            page.style.backgroundImage = pageImage;
            page.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.Repeat);
            page.style.backgroundSize = new BackgroundSize(Length.Percent(100), new Length(384));
            return page;
        }

        VisualElement Scroll(string cls)
        {
            scroll = new ScrollView(ScrollViewMode.Vertical) { touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 60 };
            scroll.AddToClassList("scroll");
            scroll.contentContainer.AddToClassList(cls);
            window.Add(scroll);
            return scroll.contentContainer;
        }

        void Need(VisualElement parent, string item, int have, int need)
        {
            var row = Box(parent, "need");
            Icon(row, config.Item(item).icon, "need-icon");
            Text(row, $"{Math.Min(have, 99)}/{need}", "need-text").AddToClassList(have >= need ? "enough" : "missing");
        }

        void BuildOrders()
        {
            if (greeting != null)
            {
                var strip = Box(window, "greeting");
                Icon(strip, Face(greeting.who), "face");
                Text(strip, greeting.text, "greeting-text");
            }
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
                    var wait = Text(card, "", "card-wait");
                    live += () => wait.text = Lasting(farm.OrderSecondsLeft(order));
                    continue;
                }
                card.EnableInClassList("card-gold", order.Gold);
                if (order.Gold)
                {
                    var left = Text(card, "", "gold-time");
                    live += () => left.text = $"طلب ذهبي: {farm.GoldSecondsLeft(order) / 60}:{farm.GoldSecondsLeft(order) % 60:00}";
                }
                var head = new Button(() => OpenFriend(Array.FindIndex(config.customers, c => c.name == order.customer))) { name = $"who-{i}" };
                head.AddToClassList("card-head");
                card.Add(head);
                Icon(head, Face(order.customer), "face");
                Text(head, order.customer, "card-name");
                foreach (var line in order.lines) Need(card, line.cropId, farm.StockOf(line.cropId), line.count);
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
        }

        void BuildStorage()
        {
            var bar = Box(window, "store");
            Text(bar, $"{farm.TotalStock}/{farm.Capacity}", "store-text").EnableInClassList("missing", farm.Room == 0);
            Box(Box(bar, "store-track"), "slot-fill").style.width = Length.Percent(Mathf.Min(100, 100f * farm.TotalStock / farm.Capacity));
            if (farm.NextStore is { } next)
            {
                bool open = farm.State.level >= next.level;
                var grow = TextButton(bar, open ? $"وسّع إلى {next.size}: {next.price} ذهب" : $"التوسيع بمستوى {next.level}", "action", () => GrowStoreClicked?.Invoke());
                grow.AddToClassList("small");
                grow.AddToClassList("grow");
                grow.name = "grow-store";
                grow.SetEnabled(open && farm.State.coins >= next.price);
            }
            var grid = Scroll("grid");
            foreach (var item in config.items)
            {
                int count = farm.StockOf(item.id);
                if (count == 0 && !farm.CanMake(item.id)) continue;
                var tile = Box(grid, "tile");
                var head = Box(tile, "tile-head");
                Icon(head, item.icon, "tile-icon");
                var names = Box(head, "tile-names");
                Text(names, item.displayName, "tile-name");
                Text(names, count.ToString(), "tile-count");
                var price = Box(names, "reward");
                Icon(price, coinIcon, "reward-icon");
                Text(price, farm.PriceOf(item).ToString(), "reward-text");
                var buttons = Box(tile, "tile-buttons");
                SellButton(buttons, "بيع 1", $"sell-one-{item.id}", item.id, 1, count > 0);
                SellButton(buttons, "بيع الكل", $"sell-all-{item.id}", item.id, count, count > 0);
            }
            Text(window, "الطلبات بتدفع أكثر من البسطة", "hint");
        }

        void SellButton(VisualElement parent, string text, string name, string item, int amount, bool can)
        {
            var button = TextButton(parent, text, "action", () => SellClicked?.Invoke(item, amount));
            button.AddToClassList("small");
            button.name = name;
            button.SetEnabled(can);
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
