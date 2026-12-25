using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Qarya
{
    public enum Season { Spring, Summer, Autumn, Winter }
    public enum Weather { Sun, Cloud, Wind, Rain, Snow }
    public enum Feast { None, Ramadan, Eid }

    /// <summary>The year of the farm, weather, the Friday market, feasts, new areas and small games. All of it follows the clock, nothing punishes absence.</summary>
    public partial class FarmLogic
    {
        // ---------- seasons ----------

        const long DayMs = 86_400_000;
        long SeasonMs => (long)(config.seasonDays * DayMs);
        long Age => Math.Max(0, Now - State.bornMs);

        /// <summary>Every farm starts in spring.</summary>
        public Season Season => (Season)(Age / SeasonMs % 4);
        public int SeasonSecondsLeft => (int)((SeasonMs - Age % SeasonMs) / 1000);
        /// <summary>Moves the year of the farm. Only the automated playtest uses it.</summary>
        internal void Begin(Season season) => State.bornMs = Now - (long)season * SeasonMs - 1000;

        public bool Covered(int plot) => LandOf(plot) is { covered: true };
        public bool InSeason(CropDef crop) => crop.seasons.Contains(Season);
        public float GrowSeconds(int plot) => CropAt(plot).growSeconds * (State.plots[plot].quick ? config.seasonTime : 1);
        public int TreeYield(int tree) => config.trees[tree].yield + (config.trees[tree].seasons.Contains(Season) ? 1 : 0);

        // ---------- weather ----------

        /// <summary>Weather for the automated playtest, which must not depend on the hour.</summary>
        public static Weather? Fixed;
        long WeatherMs => (long)(config.weatherMinutes * 60_000);
        public Weather Weather => Fixed ?? WeatherAt(Age / WeatherMs);
        public Weather NextWeather => WeatherAt(Age / WeatherMs + 1);
        public int WeatherSecondsLeft => (int)((WeatherMs - Age % WeatherMs) / 1000);

        Weather WeatherAt(long block)
        {
            // The first minutes are always sunny.
            if (block < 2) return Weather.Sun;
            uint h = (uint)(block * 2654435761L + State.bornMs / 1000);
            h ^= h >> 15; h *= 2246822519; h ^= h >> 13;
            int roll = (int)(h % 100);
            // Percent of sun, cloud, wind and rain; the rest is snow.
            var share = (Season)(block * WeatherMs / SeasonMs % 4) switch
            {
                Season.Spring => new[] { 45, 20, 13, 22 }, Season.Summer => new[] { 74, 12, 14, 0 },
                Season.Autumn => new[] { 32, 24, 24, 20 }, _ => new[] { 22, 24, 12, 24 }
            };
            for (int i = 0; i < 4; i++) if ((roll -= share[i]) < 0) return (Weather)i;
            return (Season)(block * WeatherMs / SeasonMs % 4) == Season.Winter ? Weather.Snow : Weather.Sun;
        }

        void Rain()
        {
            if (Weather != Weather.Rain) return;
            for (int i = 0; i < State.plots.Count; i++)
            {
                if (State.plots[i].watered || Status(i) != PlotStatus.Growing || Covered(i)) continue;
                Soak(i);
                Count("rain");
                MarkChanged();
            }
        }

        void Soak(int plot)
        {
            float left = (1 - Progress(plot)) * GrowSeconds(plot);
            State.plots[plot].plantedAtMs -= (long)(left * config.waterSaves * 1000);
            State.plots[plot].watered = true;
        }

        // ---------- calendar ----------

        /// <summary>The day in Jordan, which keeps UTC+3 all year.</summary>
        public DateTime Today => DateTimeOffset.FromUnixTimeMilliseconds(Now).UtcDateTime.AddHours(3).Date;
        int DayNumber => (int)(Today - DateTime.UnixEpoch).TotalDays;

        // ---------- Friday market ----------

        public MarketData Market => State.market;
        public int AdsLeft => State.adDay == DayNumber ? Math.Max(0, config.adsPerDay - State.adsSeen) : config.adsPerDay;
        internal void AdSeen()
        {
            if (State.adDay != DayNumber) { State.adDay = DayNumber; State.adsSeen = 0; }
            State.adsSeen++;
        }

        bool Friday => State.level >= config.market.level && Today.DayOfWeek == DayOfWeek.Friday;
        /// <summary>True on Fridays, once the stand has its goods.</summary>
        public bool MarketOpen => Friday && Market.day == DayNumber;
        public int DaysToMarket => (DayOfWeek.Friday - Today.DayOfWeek + 7) % 7;
        public int WantedPrice => config.Item(Market.wanted).sellPrice * config.market.wantedFactor;
        public int CheapPrice => (int)Math.Ceiling(config.Item(Market.cheap).sellPrice * config.market.cheapFactor);

        void SetUpMarket()
        {
            if (!Friday || Market.day == DayNumber) return;
            var goods = config.items.Where(i => i.maxPerOrder > 0 && i.sellPrice >= 10 && CanMake(i.id)).ToList();
            if (goods.Count < 2) return;
            var wanted = goods[random(goods.Count)];
            goods.Remove(wanted);
            State.market = new MarketData { day = DayNumber, wanted = wanted.id, cheap = goods[random(goods.Count)].id };
            MarkChanged();
        }

        int MostOf(string item) => config.Item(item).maxPerOrder * config.market.most;
        public int WantedLeft => MostOf(Market.wanted) - Market.sold;
        public int CheapLeft => MostOf(Market.cheap) - Market.bought;

        /// <summary>Sells as much of the wanted goods as the market still takes. Returns the coins.</summary>
        public int SellAtMarket()
        {
            int amount = MarketOpen ? Math.Min(WantedLeft, StockOf(Market.wanted)) : 0;
            if (amount <= 0) return 0;
            AddStock(Market.wanted, -amount);
            Market.sold += amount;
            Earn(amount * WantedPrice);
            Count("market", amount);
            return amount * WantedPrice;
        }

        public bool BuyAtMarket()
        {
            if (!MarketOpen || CheapLeft <= 0 || Room < 1 || !Pay(CheapPrice)) return false;
            AddStock(Market.cheap, 1);
            Market.bought++;
            return true;
        }

        // ---------- feasts ----------

        static readonly UmAlQuraCalendar Hijri = new UmAlQuraCalendar();
        int feastDay = -1;
        Feast feast;

        public static Feast FeastOn(DateTime day)
        {
            if (day < Hijri.MinSupportedDateTime || day > Hijri.MaxSupportedDateTime) return Feast.None;
            int month = Hijri.GetMonth(day), date = Hijri.GetDayOfMonth(day);
            return month == 9 ? Feast.Ramadan : month == 10 && date <= 3 || month == 12 && date is >= 10 and <= 13 ? Feast.Eid : Feast.None;
        }

        /// <summary>For the automated playtest.</summary>
        public static Feast? FixedFeast;

        public Feast Feast
        {
            get
            {
                if (FixedFeast is { } set) return set;
                if (feastDay != DayNumber) { feastDay = DayNumber; feast = FeastOn(Today); }
                return feast;
            }
        }

        /// <summary>The next feast and the days until it.</summary>
        public (Feast feast, int days) NextFeast
        {
            get
            {
                var now = Feast;
                for (int d = 1; d < 370; d++) if (FeastOn(Today.AddDays(d)) is var f && f != now && f != Feast.None) return (f, d);
                return (Feast.None, 0);
            }
        }

        /// <summary>The gift of the neighbours after the cannon, once a day. Null when it was already given.</summary>
        public Stack Iftar()
        {
            if (Feast != Feast.Ramadan || State.iftarDay == DayNumber) return null;
            State.iftarDay = DayNumber;
            Earn(10 * State.level);
            if (Room > 0) Gain("qatayef", 1);
            Count("feast");
            return new Stack("qatayef", 10 * State.level);
        }

        public bool EidiyaWaits(CustomerDef from) => Feast == Feast.Eid && !(State.eid == FeastId && State.eidiya.Contains(from.id));
        /// <summary>Tells one feast from the next.</summary>
        public string FeastId => $"{Hijri.GetYear(Today)}-{Hijri.GetMonth(Today)}";

        /// <summary>Money for the feast from a neighbour, once for each neighbour and Eid. 0 when it was already given.</summary>
        public int Eidiya(CustomerDef from)
        {
            if (!EidiyaWaits(from)) return 0;
            if (State.eid != FeastId) { State.eid = FeastId; State.eidiya.Clear(); }
            State.eidiya.Add(from.id);
            int coins = 15 * State.level;
            Earn(coins);
            Count("feast");
            return coins;
        }

        // ---------- areas ----------

        public bool AreaOpen(AreaDef area) => State.level >= area.level;

        // ---------- small games ----------

        /// <summary>Seconds until a small game gives something again.</summary>
        public int GameSecondsLeft(string game)
        {
            var last = State.pets.Find(p => p.id == "game:" + game);
            double left = last == null ? 0 : config.gameSeconds - (Now - last.lastMs) / 1000.0;
            return left <= 0 || left > config.gameSeconds ? 0 : (int)Math.Ceiling(left);
        }

        /// <summary>The prize for up to three stars.</summary>
        public Stack FinishGame(string game, int stars)
        {
            if (stars <= 0 || GameSecondsLeft(game) > 0) return null;
            string id = "game:" + game;
            var last = State.pets.Find(p => p.id == id);
            if (last == null) State.pets.Add(last = new PetData { id = id });
            last.lastMs = Now;
            var prize = new Stack(game == "olives" ? "olive" : "bread", Math.Min(Room, game == "olives" ? stars * 2 : stars));
            if (prize.count > 0) Gain(prize.id, prize.count);
            Count("game");
            AddXp(stars * 2);
            return prize;
        }
    }
}
