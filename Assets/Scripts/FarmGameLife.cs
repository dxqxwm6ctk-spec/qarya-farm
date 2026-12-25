using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Touches on animals, the donkey, manure, the bus and Hani's shelf.</summary>
    public partial class FarmGame
    {
        public BusView bus;

        PressView Press => (PressView)workshops.First(w => w is PressView);

        void StartLife()
        {
            hud.NameClicked += name => { Farm.NameDonkey(name); juice.Bray(); Love(Press.beast); Save(); };
            hud.DressClicked += () => { if (Farm.DressDonkey()) { Bought(Press.beast, "المعصرة صارت أسرع!"); juice.Bray(); } };
            hud.PetDonkeyClicked += () => { if (Farm.Pet("press", 0)) { Love(Press.beast); juice.Bray(); Save(); } };
            hud.PurchaseClicked += id => { if (Farm.Purchase(id)) { juice.Sold(stall.transform.position); Save(); } else juice.Deny(); };
            hud.CrateClicked += FillCrate;
            hud.BusSkipped += () => { if (Farm.SkipBus()) { hud.ClosePanel(); Save(); } };
            hud.LineShown += () => { if (hud.Line.who == "donkey") Press.rig.Say(hud.Line.text); else juice.Talk(); };
            Press.rig.viewer = rig.transform;
            Press.rig.talker.Voiced += juice.Syllable;
        }

        void UpdateLife()
        {
            bus.Refresh(Farm);
            if (Farm.State.donkeyName == "" && Farm.WorkshopOf("press").Data.owned && Farm.Once("donkey-name")) later.Enqueue(() => { juice.Bray(); DonkeySpeaks(hud.OpenDonkey); });
        }

        void LifeBadges(ref int n)
        {
            var at = OnScreen(bus.transform.position + Vector3.up * bus.spot.badgeHeight);
            var phase = Farm.Bus.phase;
            if (Farm.State.level < config.bus.level) SiteBadge(n++, bus.spot, SiteStatus.Locked, config.bus.level, 0, null, "");
            else if (phase == BusPhase.Selling) hud.Badge(n++, at, hud.busIcon, Hud.Clock(Farm.BusSecondsLeft), false);
            else if (!bus.Parked) hud.Badge(n++, at, null, "", false);
            else if (phase == BusPhase.Back) hud.Badge(n++, at, hud.coinIcon, "", true, true);
            else hud.Badge(n++, at, hud.busIcon, $"{Farm.Bus.crates.Count(c => c.full)}/{Farm.Bus.crates.Count}", Enumerable.Range(0, Farm.Bus.crates.Count).Any(Farm.CanFill));
        }

        void Love(Transform at)
        {
            juice.Love();
            hud.FloatIcon(ToScreen(at), hud.heartIcon);
        }

        /// <summary>A tap on an animal strokes it, but never stands in the way of its workshop.</summary>
        void TapAnimal(Spot spot)
        {
            var view = workshops.First(w => w.spot.index == spot.index);
            string shop = config.workshops[spot.index].id;
            int hearts = Farm.PetHearts(shop);
            if (Farm.Workshops[spot.index].Status == SiteStatus.Ready || !Farm.Pet(shop, int.Parse(spot.who))) { TapWorkshop(view.spot); return; }
            Love(spot.transform);
            if (spot.TryGetComponent<Animal>(out var animal)) animal.Hop();
            if (Farm.PetHearts(shop) > hearts) hud.Notice(hud.heartIcon, $"{config.workshops[spot.index].title}: قلب {hearts + 1}", $"حظّ {Farm.PetLuck(shop)}% تطلع حبة زيادة");
            Save();
        }

        void TapDonkey()
        {
            if (Farm.Pet("press", 0)) { Love(Press.beast); Save(); }
            DonkeySpeaks(hud.OpenDonkey);
        }

        /// <summary>The donkey stops, turns to the player and says what is on its mind.</summary>
        void DonkeySpeaks(System.Action then)
        {
            var press = Press;
            press.hold = press.rig.attentive = true;
            // At the mill it is seen from outside its ring, in the open from where the player stands anyway, but never from behind.
            var ahead = press.beast.forward;
            var from = press.Harnessed ? (press.beast.position - press.wheel.position).normalized + ahead * 0.9f : -(Quaternion.Euler(0, rig.yaw, 0) * Vector3.forward);
            float aside = Mathf.Clamp(Vector3.SignedAngle(ahead, new Vector3(from.x, 0, from.z), Vector3.up), -62, 62);
            float size = rig.GetComponent<Camera>().aspect < 1 ? 1.2f : 0.85f;
            rig.BeginMoment(press.beast.TransformPoint(0, 1.13f, 0.62f) - Vector3.up * (size * 0.42f + size * 0.16f), size, press.beast.eulerAngles.y + aside + 180, 7);
            var line = new LineDef("donkey", FarmStory.DonkeySaying(Farm, press.Harnessed, juice.day.NightAmount > 0.6f, SkyView.Raining));
            hud.Talk(new[] { line }, () =>
            {
                press.hold = press.rig.attentive = false;
                press.rig.Hush();
                rig.EndMoment();
                then();
            });
        }

        void TapBus()
        {
            var at = bus.transform;
            if (Farm.State.level < config.bus.level) Refuse(at, $"باص عمّان بيوصل بمستوى {config.bus.level}");
            else if (Farm.Bus.phase == BusPhase.Back && bus.Parked)
            {
                int coins = Farm.Bus.coins;
                var gift = Farm.GreetBus();
                Earned(coins);
                hud.Notice(gift.icon, "رجع الباص من عمّان!", $"{coins} ذهب، وهدية: {gift.title}");
            }
            else if (Farm.Bus.phase == BusPhase.Gone || !bus.Parked && Farm.Bus.phase != BusPhase.Selling) Float(at, "الباص جاي بالطريق");
            else hud.OpenBus();
        }

        void FillCrate(int crate)
        {
            if (!Farm.FillCrate(crate)) { juice.Deny(); return; }
            juice.Build(bus.bus.position + Vector3.up * 2);
            if (Farm.Bus.phase == BusPhase.Selling)
            {
                hud.ClosePanel();
                hud.Notice(hud.busIcon, "الباص طلع عمّان!", $"بيرجع بعد {Hud.Clock(Farm.BusSecondsLeft)} بالمصاري وهدية");
            }
            Save();
        }
    }
}
