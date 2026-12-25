using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Achievements, settings and the welcome back.</summary>
    public partial class Hud
    {
        public event Action ResetClicked;
        bool resetAsked;

        public void OpenAchievements() => Open("الإنجازات", BuildAchievements);
        public void OpenSettings() { resetAsked = false; Open("الإعدادات", BuildSettings); }
        public void OpenAway() => Open("نوّرت بيتك!", BuildAway);

        void BuildAchievements()
        {
            int total = config.achievements.Sum(a => a.targets.Length), got = config.achievements.Sum(farm.AchievementStep);
            Text(window, $"دفتر الأختام: {got} من {total}", "hint");
            var list = Notebook();
            foreach (var a in config.achievements)
            {
                int step = farm.AchievementStep(a), goal = a.targets[Mathf.Min(step, a.targets.Length - 1)], now = Mathf.Min(farm.CounterOf(a.counter), goal);
                var tile = Box(list, "badge-tile");
                tile.AddToClassList("note");
                Icon(tile, a.stamp, "stamp").EnableInClassList("stamp-wait", step == 0);
                var side = Box(tile, "badge-side");
                Text(side, a.title, "tile-name");
                Text(side, step == a.targets.Length ? $"{a.text}: كامل" : $"{a.text}: {now}/{goal}", "badge-line");
                var track = Box(side, "slot-track");
                Box(track, "slot-fill").style.width = Length.Percent(100f * now / goal);
                var stars = Box(side, "stars");
                for (int i = 0; i < a.targets.Length; i++) Icon(stars, starIcon, "star").style.opacity = i < step ? 1 : 0.25f;
            }
        }

        void BuildSettings()
        {
            var list = Box(window, "options");
            Slide(list, "الأصوات", "option-sound", Options.Sound, v => Options.Sound = v);
            Slide(list, "الموسيقى", "option-music", Options.Music, v => Options.Music = v);
            Switch(list, "خط أكبر", "option-large", () => Options.LargeText, v => Options.LargeText = v);
            Switch(list, "حركة أهدى", "option-calm", () => Options.Calm, v => Options.Calm = v);
            Switch(list, "ألوان أوضح", "option-clear", () => Options.ClearColors, v => Options.ClearColors = v);
            TextButton(window, "سياسة الخصوصية", "link", () => Application.OpenURL("https://dxqxwm6ctk-spec.github.io/qarya-farm/privacy.html")).name = "privacy";
            var reset = TextButton(window, resetAsked ? "متأكد؟ رح تنمسح المزرعة كلها" : "ابدأ من جديد", "link", () =>
            {
                if (resetAsked) ResetClicked?.Invoke();
                else { resetAsked = true; RebuildPanel(); }
            });
            reset.name = "reset";
            reset.EnableInClassList("danger", resetAsked);
        }

        void Slide(VisualElement parent, string text, string name, float value, Action<float> set)
        {
            var row = Box(parent, "option");
            Text(row, text, "tile-name");
            var slider = new Slider(0, 1) { value = value, name = name };
            slider.AddToClassList("slider");
            slider.RegisterValueChangedCallback(e => set(e.newValue));
            row.Add(slider);
        }

        void Switch(VisualElement parent, string text, string name, Func<bool> get, Action<bool> set)
        {
            var row = Box(parent, "option");
            Text(row, text, "tile-name");
            var button = new Button(() => { set(!get()); RebuildPanel(); }) { name = name, text = get() ? "شغّال" : "مطفي" };
            button.AddToClassList("switch");
            button.EnableInClassList("switch-on", get());
            row.Add(button);
        }

        /// <summary>Applies the settings that change how the interface looks.</summary>
        void ApplyOptions()
        {
            root.EnableInClassList("large", Options.LargeText);
            root.EnableInClassList("clear", Options.ClearColors);
        }

        void BuildAway()
        {
            var away = farm.Away;
            var head = Box(window, "talk");
            Icon(head, Face("jiddo"), "talk-face");
            string time = away.minutes < 60 ? Counted(away.minutes, "دقيقة", "دقيقتين", "دقايق", "دقيقة")
                : away.minutes < 1440 ? Counted(away.minutes / 60, "ساعة", "ساعتين", "ساعات", "ساعة") : Counted(away.minutes / 1440, "يوم", "يومين", "أيام", "يوم");
            Text(head, $"غبت {time} يا جدّي، والأرض ما نامت. شوف شو صار:", "talk-text");
            var list = Box(window, "news");
            if (away.plots > 0) News(list, config.crops[0].id, Counted(away.plots, "حوض", "حوضين", "أحواض", "حوض") + " للحصاد");
            if (away.trees > 0) News(list, "olive", Counted(away.trees, "شجرة", "شجرتين", "شجرات", "شجرة") + " للقطاف");
            foreach (var made in away.made) News(list, made.id, $"{config.Item(made.id).displayName} ×{made.count}");
            if (away.bus) News(list, null, "رجع الباص من عمّان بهدية", busIcon);
            foreach (var who in away.came.Where(i => !farm.State.orders[i].Waiting).Select(i => System.Array.Find(config.customers, c => c.name == farm.State.orders[i].customer)))
                if (who != null) News(list, null, $"طلب جديد من {who.name}", Face(who.id));
            var row = Box(window, "buttons");
            TextButton(row, "يلا نشتغل", "action", ClosePanel).name = "away-ok";
        }

        void News(VisualElement list, string item, string text, Texture2D icon = null)
        {
            var row = Box(list, "news-row");
            Icon(row, icon ? icon : item == null ? ordersIcon : config.Item(item).icon, "need-icon");
            Text(row, text, "news-text");
        }
    }
}
