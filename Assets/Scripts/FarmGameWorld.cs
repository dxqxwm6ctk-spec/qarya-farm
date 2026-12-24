using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Seasons, weather, the Friday market, feasts, the dog and the cat, far areas, the wedding and small games.</summary>
    public partial class FarmGame
    {
        public SkyView sky;
        public MarketView market;
        public FeastView feast;
        public YardPet dog;
        public WeddingParty party;

        int areasAt = -1;

        void StartWorld()
        {
            hud.MarketSold += () => Earned(Farm.SellAtMarket());
            hud.MarketBought += () => { if (Farm.BuyAtMarket()) { juice.Sold(market.spot.transform.position); Save(); } else juice.Deny(); };
            hud.AreaClicked += area => { hud.ClosePanel(); rig.LookAt(Ground(area)); };
            hud.GamePlayed += quality => { if (quality > 1) juice.Goal(); else if (quality > 0) juice.Click(); else juice.Deny(); };
            hud.GameFinished += (game, stars) =>
            {
                var prize = Farm.FinishGame(game, stars);
                if (prize != null) { juice.Feast(); Save(); }
                return prize;
            };
        }

        static Vector3 Ground(AreaDef area) => new Vector3(area.ground.x, 0, area.ground.y);

        void UpdateWorld()
        {
            sky.Refresh(Farm);
            market.Refresh(Farm);
            dog.Refresh(Farm);
            juice.quiet = party.On;
            foreach (var p in places) p.busy = party.On;
            if (areasAt != Farm.State.level)
            {
                areasAt = Farm.State.level;
                rig.opened = config.areas.Where(a => a.level > 1 && Farm.AreaOpen(a)).Select(a => a.ground).ToArray();
            }
            if (feast.Refresh(Farm, juice.day) && !rig.InIntro) FireCannon();
            if (rig.InIntro || InScene) return;
            foreach (var a in config.areas)
                if (a.opening.Length > 0 && Farm.AreaOpen(a) && Farm.Once($"area:{a.id}")) { Show(Ground(a), 6, a.title, a.opening); Save(); return; }
            if (Farm.Feast != Feast.None && Farm.Once($"feast:{Farm.FeastId}"))
            {
                later.Enqueue(() => { juice.Feast(); hud.Talk(Farm.Feast == Feast.Ramadan ? FarmStory.Ramadan : FarmStory.Eid); });
                Save();
            }
            else if (Farm.MarketOpen && Farm.Market.wanted != "" && Farm.Once($"market:{Farm.Market.day}"))
            {
                hud.Notice(hud.marketIcon, "اليوم سوق الجمعة!", $"بدهم {config.Item(Farm.Market.wanted).displayName}، وبيدفعوا الضعف");
                Save();
            }
        }

        void WorldBadges(ref int n)
        {
            var at = OnScreen(market.spot.transform.position + Vector3.up * market.spot.badgeHeight);
            if (Farm.State.level < config.market.level) SiteBadge(n++, market.spot, SiteStatus.Locked, config.market.level, 0, null, "");
            else hud.Badge(n++, at, Farm.MarketOpen ? hud.marketIcon : null, "", Farm.MarketOpen && Farm.WantedLeft > 0 && Farm.StockOf(Farm.Market.wanted) > 0);
            for (int i = 0; i < homes.Length; i++)
            {
                bool gift = Farm.EidiyaWaits(config.customers[i]);
                hud.Badge(n++, OnScreen(homes[i].position + Vector3.up * 3.4f), gift ? hud.coinIcon : null, "", gift);
            }
        }

        void TapMarket()
        {
            if (Farm.State.level < config.market.level) Refuse(market.spot.transform, $"سوق الجمعة بيفتح بمستوى {config.market.level}");
            else hud.OpenMarket();
        }

        void FireCannon()
        {
            feast.Fire();
            rig.Kick(1);
            if (Farm.Iftar() is not { } gift) return;
            hud.Notice(config.Item(gift.id).icon, "مدفع الإفطار! صحّة وعافية", $"الجيران بعتوا قطايف و{gift.count} ذهب");
            Save();
        }

        void TapCannon()
        {
            juice.Click();
            Float(feast.cannon.transform, "بيضرب مع المغرب، استنّاه");
        }

        void TapHome(Spot spot)
        {
            var who = config.customers[spot.index];
            int coins = Farm.Eidiya(who);
            if (coins == 0) { hud.OpenFriend(spot.index); return; }
            juice.Feast();
            hud.FlyCoins(ToScreen(spot.transform), coins);
            hud.Talk(new[] { new LineDef(who.id, $"كل عام وإنت بخير! خذ، هاي عيديتك: {coins} ذهب.") });
            Save();
        }

        void TapPet(Spot spot)
        {
            bool cat = spot.who == "cat";
            var oven = cat ? workshops.First(w => w is OvenView) : null;
            int hearts = Farm.PetHearts(spot.who);
            if (cat && Farm.WorkshopOf("oven").Status == SiteStatus.Ready || !Farm.Pet(spot.who, 0))
            {
                if (cat) TapWorkshop(oven.spot); else dog.Bark();
                return;
            }
            Love(spot.transform);
            if (cat) juice.Meow(); else dog.Bark();
            if (Farm.PetHearts(spot.who) > hearts)
                hud.Notice(hud.heartIcon, cat ? $"بسّة الطابون: قلب {hearts + 1}" : $"كلب المزرعة: قلب {hearts + 1}", cat ? $"حظّ {Farm.PetLuck("cat")}% لرغيف زيادة" : "بينادي الزباين أسرع");
            Save();
        }

        /// <summary>Everybody takes hands in the square.</summary>
        void Dance(float seconds)
        {
            party.Begin(seconds);
            Show(party.transform.position, 4.6f, "دبكة القرية");
        }
    }
}
