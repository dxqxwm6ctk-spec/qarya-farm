using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The calendar, the Friday market and the way to far areas.</summary>
    public partial class Hud
    {
        public event Action MarketSold, MarketBought;
        public event Action<AreaDef> AreaClicked;
        [Tooltip("Named icon_sky_ and what they show.")] public Texture2D[] skyIcons;
        public Texture2D marketIcon;
        VisualElement skyButton;
        string skyShown;

        Texture2D Sky(string name) => Array.Find(skyIcons, i => i.name == "icon_sky_" + name);
        Texture2D SeasonIcon(Season s) => Sky(s switch { Season.Spring => "spring", Season.Summer => "sun", Season.Autumn => "autumn", _ => "winter" });
        Texture2D WeatherIcon(Weather w) => Sky(w.ToString().ToLowerInvariant());
        static readonly string[] SeasonNames = { "الربيع", "الصيف", "الخريف", "الشتا" }, WeatherNames = { "شمس", "غيوم", "هوا", "مطر", "ثلج" };

        static string Span(int seconds) => seconds >= 86400 ? Counted((seconds + 43200) / 86400, "يوم", "يومين", "أيام", "يوم") : seconds >= 3600 ? Counted((seconds + 1800) / 3600, "ساعة", "ساعتين", "ساعات", "ساعة") : Lasting(seconds);

        /// <summary>The button of the calendar shows the weather.</summary>
        void RefreshSky()
        {
            string now = farm.Weather == Weather.Sun ? farm.Season.ToString() : farm.Weather.ToString();
            if (now == skyShown) return;
            skyShown = now;
            skyButton.style.backgroundImage = farm.Weather == Weather.Sun ? SeasonIcon(farm.Season) : WeatherIcon(farm.Weather);
        }

        public void OpenCalendar() => Open("تقويم القرية", BuildCalendar);

        VisualElement Tile(VisualElement grid, Texture2D icon, string title, string text)
        {
            var tile = Box(grid, "badge-tile");
            Icon(tile, icon, "badge-cup");
            var side = Box(tile, "badge-side");
            Text(side, title, "tile-name");
            Text(side, text, "badge-line").AddToClassList("wrap");
            return side;
        }

        void BuildCalendar()
        {
            var row = Box(window, "slots");
            row.EnableInClassList("many", true);
            for (int i = 0; i < 4; i++)
            {
                var slot = Box(row, "slot");
                bool now = (int)farm.Season == i;
                slot.EnableInClassList("slot-current", now);
                Icon(slot, SeasonIcon((Season)i), "slot-icon").style.opacity = now ? 1 : 0.45f;
                Text(slot, SeasonNames[i], "slot-text");
                if (now) Text(slot, $"باقي {Span(farm.SeasonSecondsLeft)}", "slot-small");
            }
            var grid = Box(window, "grid");
            grid.AddToClassList("centred-grid");
            var goods = Tile(grid, SeasonIcon(farm.Season), "محاصيل الموسم", $"بتنضج أسرع {Mathf.RoundToInt(100 - config.seasonTime * 100)}%، وسعرها أعلى {Mathf.RoundToInt(config.seasonPrice * 100 - 100)}%");
            var icons = Box(goods, "stars");
            foreach (var id in config.crops.Where(farm.InSeason).Select(c => c.id).Concat(config.trees.Where(t => t.seasons.Contains(farm.Season)).Select(t => t.itemId)).Distinct())
                Icon(icons, config.Item(id).icon, "book-icon");
            string news = farm.Weather switch { Weather.Rain => "المطر بيسقي الزرع عنّك", Weather.Snow => "ثلج خفيف، والزرع متدفّي", Weather.Wind => "هوا بيلعب بالشجر", Weather.Cloud => "الشمس بتتخبّى شوي", _ => "نهار مشمس وحلو" };
            Tile(grid, WeatherIcon(farm.Weather), $"الجو: {WeatherNames[(int)farm.Weather]}", $"{news}\nبعد {Span(farm.WeatherSecondsLeft)}: {WeatherNames[(int)farm.NextWeather]}");
            bool known = farm.State.level >= config.market.level;
            Tile(grid, marketIcon, "سوق الجمعة", !known ? $"بيفتح بمستوى {config.market.level}" : farm.MarketOpen ? "مفتوح اليوم! جنب طريق القرية" : $"باقي {Counted(farm.DaysToMarket, "يوم", "يومين", "أيام", "يوم")}");
            var (next, days) = farm.NextFeast;
            string feast = farm.Feast switch { Feast.Ramadan => "رمضان كريم! قطايف بالفرن، والمدفع عالمغرب", Feast.Eid => "كل عام وإنتو بخير! الجيران مجهّزين عيديتك", _ => $"باقي {Counted(days, "يوم", "يومين", "أيام", "يوم")}" };
            Tile(grid, Sky("feast"), farm.Feast != Feast.None ? "أيام مباركة" : next == Feast.Ramadan ? "رمضان" : "العيد", feast);
        }

        // ---------- market ----------

        public void OpenMarket() => Open("سوق الجمعة", BuildMarket);

        void BuildMarket()
        {
            if (!farm.MarketOpen || farm.Market.wanted == "")
            {
                var say = Box(window, "talk");
                Icon(say, marketIcon, "talk-face");
                Text(say, $"السوق بيفتح يوم الجمعة. باقي {Counted(Math.Max(1, farm.DaysToMarket), "يوم", "يومين", "أيام", "يوم")}، حضّر بضاعتك.", "talk-text");
                return;
            }
            Text(window, "يوم واحد بالأسبوع، والأسعار بتستاهل", "hint");
            var row = Box(window, "cards");
            row.AddToClassList("two");
            VisualElement Card(string title, string item, int price, int left)
            {
                var card = Box(row, "card");
                Text(card, title, "card-name");
                Icon(card, config.Item(item).icon, "crate-icon");
                Text(card, config.Item(item).displayName, "tile-name");
                var cost = Box(card, "reward");
                Icon(cost, coinIcon, "reward-icon");
                Text(cost, $"{price} للحبة", "reward-text");
                Text(card, left > 0 ? $"باقي {left}، وعندك {farm.StockOf(item)}" : "خلصت الكمية", "badge-line");
                Box(card, "spacer");
                return card;
            }
            var wanted = Card("مطلوب بالضعف", farm.Market.wanted, farm.WantedPrice, farm.WantedLeft);
            int amount = Math.Min(farm.WantedLeft, farm.StockOf(farm.Market.wanted));
            var sell = TextButton(wanted, amount > 0 ? $"بيع {amount}" : "بيع", "action", () => MarketSold?.Invoke());
            sell.name = "market-sell";
            sell.SetEnabled(amount > 0);
            var cheap = Card("رخيص اليوم", farm.Market.cheap, farm.CheapPrice, farm.CheapLeft);
            var buy = TextButton(cheap, "اشتري", "action", () => MarketBought?.Invoke());
            buy.name = "market-buy";
            buy.SetEnabled(farm.CheapLeft > 0 && farm.Room > 0 && farm.State.coins >= farm.CheapPrice);
        }

        // ---------- areas ----------

        void BuildAreas()
        {
            var tabs = Box(window, "tabs");
            foreach (var area in config.areas)
            {
                bool open = farm.AreaOpen(area);
                var tab = new Button(() => AreaClicked?.Invoke(area)) { name = $"area-{area.id}" };
                tab.AddToClassList("tab");
                tab.AddToClassList("tab-word");
                tab.SetEnabled(open);
                Text(tab, open ? area.title : $"{area.title}: مستوى {area.level}", "tab-text");
                tabs.Add(tab);
            }
        }
    }
}
