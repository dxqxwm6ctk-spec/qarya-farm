using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    [RequireComponent(typeof(UIDocument))]
    public partial class Hud : MonoBehaviour
    {
        public StyleSheet style;
        public Texture2D coinIcon, starIcon, ordersIcon, storageIcon, settingsIcon, trophyIcon, handIcon, canIcon, bookIcon, woodPanel, goldPanel, paperPanel, pageImage, logo;
        [Tooltip("Portraits, named face_ and the id.")] public Texture2D[] faces;

        FarmConfig config;
        FarmLogic farm;
        VisualElement root, badges, floats, coinChip, levelChip, levelFill, barTop, barBottom, title, storageButton, ordersDot, seeds, goalBar, goalFill, hand, tools;
        Label goalText, coins, level, ordersCount, storageCount;
        float shownCoins = -1;
        int targetCoins;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.styleSheets.Add(style);
            root.AddToClassList("root");
            root.pickingMode = PickingMode.Ignore;
            root.languageDirection = LanguageDirection.RTL;

            badges = Box(root, "badges");
            floats = Box(root, "badges");
            var top = Box(root, "top");
            coins = Chip(top, coinIcon, out coinChip);
            level = Chip(top, starIcon, out levelChip);
            levelChip.pickingMode = PickingMode.Position;
            levelChip.name = "level";
            levelChip.RegisterCallback<ClickEvent>(_ => OpenMap());
            var track = Box(levelChip, "level-track");
            levelFill = Box(track, "level-fill");

            tools = Box(top, "tools");
            ToolButton("settings", settingsIcon, OpenSettings);
            ToolButton("achievements", trophyIcon, OpenAchievements);
            ToolButton("book", bookIcon, OpenBook);
            ToolButton("album", albumIcon, OpenAlbum);
            ToolButton("decorate", decorIcon, () => DecorToggled?.Invoke());
            skyButton = ToolButton("calendar", null, OpenCalendar);
            BuildGoalBar(top);

            var bottom = Box(root, "bottom");
            BigButton(bottom, "orders", ordersIcon, "الطلبات", OpenOrders, out ordersCount);
            ordersDot = ordersCount;
            seeds = Box(bottom, "seeds");
            storageButton = BigButton(bottom, "storage", storageIcon, "المخزن", OpenStorage, out storageCount);
            hand = Icon(root, handIcon, "hand");
            BuildDecor();
            BuildOverlay();
            ClosePanel();
            Options.Changed += ApplyOptions;
            ApplyOptions();

            barTop = Box(root, "bar"); barTop.AddToClassList("bar-top");
            barBottom = Box(root, "bar"); barBottom.AddToClassList("bar-bottom");
            BuildTalk();
            title = Box(root, "title");
            Box(title, "logo").style.backgroundImage = logo;
            Text(title, "أرض جدّك بتستنّاك", "title-line");
        }

        void OnDisable() => Options.Changed -= ApplyOptions;

        /// <summary>Portrait of a customer name or a character id.</summary>
        public Texture2D Face(string who) => who == "donkey" ? donkeyIcon : Array.Find(faces, f => f.name == "face_" + (config.Customer(who)?.id ?? who));

        public void Bind(FarmConfig config, FarmLogic farm)
        {
            this.config = config;
            this.farm = farm;
            Refresh();
        }

        VisualElement BigButton(VisualElement parent, string name, Texture2D icon, string text, Action click, out Label count)
        {
            var button = new Button(click) { name = name };
            button.AddToClassList("big");
            Icon(button, icon, "big-icon");
            Text(button, text, "big-text");
            count = Text(button, "", "big-count");
            parent.Add(button);
            return button;
        }

        static VisualElement Icon(VisualElement parent, Texture2D icon, string cls)
        {
            var e = Box(parent, cls);
            e.style.backgroundImage = icon;
            return e;
        }

        static VisualElement Box(VisualElement parent, string cls)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(cls);
            parent.Add(e);
            return e;
        }

        static Label Text(VisualElement parent, string text, string cls)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(cls);
            parent.Add(label);
            return label;
        }

        Label Chip(VisualElement parent, Texture2D icon, out VisualElement chip)
        {
            chip = Box(parent, "chip");
            chip.style.backgroundImage = woodPanel;
            Box(chip, "chip-icon").style.backgroundImage = icon;
            return Text(chip, "", "chip-text");
        }

        Rect clear;
        /// <summary>Keeps the buttons away from the notch and the round corners of a phone.</summary>
        void KeepClear()
        {
            if (clear == Screen.safeArea || float.IsNaN(root.layout.width) || root.layout.width <= 0 || Screen.width <= 0) return;
            clear = Screen.safeArea;
            float unit = root.layout.width / Screen.width;
            root.Q(null, "top").style.marginLeft = root.Q(null, "bottom").style.marginLeft = clear.xMin * unit;
            root.Q(null, "top").style.marginRight = root.Q(null, "bottom").style.marginRight = (Screen.width - clear.xMax) * unit;
            root.Q(null, "bottom").style.marginBottom = clear.yMin * unit * 0.5f;
        }

        void Update()
        {
            KeepClear();
            live?.Invoke();
            if (farm != null) RefreshSky();
            AnimateHand();
            ShowNotices();
            if (shownCoins == targetCoins) return;
            shownCoins = Mathf.MoveTowards(shownCoins, targetCoins, Time.deltaTime * Mathf.Max(20, Mathf.Abs(targetCoins - shownCoins) * 5));
            coins.text = Mathf.RoundToInt(shownCoins).ToString();
        }

        /// <summary>Letterbox bars and title during the opening. progress is 0 to 1.</summary>
        public void ShowIntro(float progress)
        {
            float bars = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.86f, 1f, progress));
            barTop.style.height = barBottom.style.height = Length.Percent(11 * bars);
            title.style.opacity = Mathf.InverseLerp(0.12f, 0.3f, progress) * (1 - Mathf.InverseLerp(0.66f, 0.8f, progress));
            title.style.scale = new Scale(Vector3.one * Mathf.Lerp(0.94f, 1.04f, progress));
            root.EnableInClassList("intro", progress < 0.95f);
        }

        /// <summary>Call after anything in the farm state changes.</summary>
        public void Refresh()
        {
            var state = farm.State;
            targetCoins = state.coins;
            if (shownCoins < 0) { shownCoins = state.coins; coins.text = state.coins.ToString(); }
            level.text = $"مستوى {state.level}";
            levelFill.style.width = Length.Percent(farm.MaxLevel ? 100 : 100f * state.xp / farm.XpNeeded);
            storageCount.text = farm.TotalStock.ToString();
            storageCount.EnableInClassList("full", farm.Room == 0);
            storageCount.style.display = farm.TotalStock > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            int ready = 0;
            for (int i = 0; i < state.orders.Count; i++) if (farm.CanDeliver(i)) ready++;
            ordersCount.text = ready.ToString();
            ordersDot.style.display = ready > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshSeeds();
            RefreshGoal();
            RefreshShelf();
            RebuildPanel();
        }

        /// <summary>A bubble over a place in the world. No text and no icon hides it.</summary>
        public void Badge(int index, Vector2 screen, Texture2D icon, string text, bool ready, bool gold = false)
        {
            while (badges.childCount <= index)
            {
                var e = Box(badges, "badge");
                Box(e, "badge-icon");
                Text(e, "", "badge-text");
            }
            var badge = badges[index];
            bool show = icon || !string.IsNullOrEmpty(text);
            badge.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            var at = ToPanel(screen);
            badge.style.left = at.x - 90;
            badge.style.top = at.y - 74 - (ready && !Options.Calm ? Mathf.Abs(Mathf.Sin(Time.time * 3.2f)) * 16 : 0);
            badge.EnableInClassList("badge-ready", ready);
            badge.EnableInClassList("badge-gold", gold);
            badge[0].style.backgroundImage = icon;
            badge[0].style.display = icon ? DisplayStyle.Flex : DisplayStyle.None;
            var label = (Label)badge[1];
            if (label.text != text) label.text = text;
            label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void LevelUp(int newLevel, string news)
        {
            var banner = Box(root, "banner");
            Icon(banner, starIcon, "banner-icon");
            Text(banner, $"مستوى {newLevel}!", "banner-title");
            Text(banner, news, "banner-news");
            float born = Time.time;
            banner.schedule.Execute(() =>
            {
                float t = Time.time - born;
                banner.style.scale = new Scale(Vector3.one * (Mathf.Min(1, t / 0.25f) + Mathf.Sin(Mathf.Clamp01(t / 0.45f) * Mathf.PI) * 0.15f));
                banner.style.opacity = Mathf.Clamp01((3.4f - t) / 0.5f);
                if (t > 3.4f) banner.RemoveFromHierarchy();
            }).Every(16).Until(() => banner.parent == null);
            Pop(levelChip);
        }

        Vector2 ToPanel(Vector2 screen) =>
            RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));

        public bool IsOverUi(Vector2 screen) => root.panel.Pick(ToPanel(screen)) != null;

        public void FlyCoins(Vector2 from, int amount) => Fly(from, coinIcon, coinChip, Mathf.Clamp(amount / 3, 3, 12));
        public void FlyItem(Vector2 from, string itemId, int count) => Fly(from, config.Item(itemId).icon, storageButton, Mathf.Min(count, 5));

        void Fly(Vector2 from, Texture2D icon, VisualElement chip, int count)
        {
            var start = ToPanel(from);
            for (int i = 0; i < count; i++)
            {
                var e = Box(PanelOpen ? root : floats, "fly");
                e.style.backgroundImage = icon;
                var side = UnityEngine.Random.insideUnitCircle * (count > 1 ? 110 : 30);
                float born = Time.time + i * 0.05f;
                bool last = i == count - 1;
                e.style.opacity = 0;
                e.schedule.Execute(() =>
                {
                    float t = Mathf.Clamp01((Time.time - born) / 0.75f);
                    if (t <= 0) return;
                    var end = (Vector2)chip.worldBound.center;
                    float ease = t * t * (3 - 2 * t);
                    var p = Vector2.Lerp(Vector2.Lerp(start, start + side + Vector2.down * 60, Mathf.Sqrt(t)), end, ease * ease);
                    e.style.left = p.x - 32;
                    e.style.top = p.y - 32;
                    e.style.opacity = 1;
                    e.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.15f, 0.7f, ease));
                    if (t < 1) return;
                    e.RemoveFromHierarchy();
                    if (last) Pop(chip);
                }).Every(16).Until(() => e.parent == null);
            }
        }

        static void Pop(VisualElement e)
        {
            e.AddToClassList("pop");
            e.schedule.Execute(() => e.RemoveFromClassList("pop")).StartingIn(110);
        }

        readonly System.Collections.Generic.List<(Vector2 at, float born, string text)> said = new System.Collections.Generic.List<(Vector2, float, string)>();

        public void FloatText(Vector2 screen, string message)
        {
            var at = ToPanel(screen);
            said.RemoveAll(s => Time.time - s.born > 0.9f);
            if (said.Exists(s => s.text == message && (s.at - at).magnitude < 60)) return;
            while (said.Exists(s => Mathf.Abs(s.at.x - at.x) < 170 && Mathf.Abs(s.at.y - at.y) < 40)) at.y += 42;
            said.Add((at, Time.time, message));
            var label = Text(floats, message, "float");
            label.style.left = at.x - 150;
            const float life = 1.1f;
            float born = Time.time;
            label.schedule.Execute(() =>
            {
                float t = (Time.time - born) / life;
                label.style.top = at.y - 40 - 80 * (1 - (1 - t) * (1 - t));
                label.style.opacity = Mathf.Clamp01(2.5f - 2.5f * t);
                label.style.scale = new Scale(Vector3.one * Mathf.Min(1, 0.5f + t * 5));
                if (t >= 1f) label.RemoveFromHierarchy();
            }).Every(16).Until(() => label.parent == null);
        }
    }
}
