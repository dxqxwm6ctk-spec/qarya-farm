using System.Collections;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Touches on animals, the donkey, manure, the bus and Hani's shelf.</summary>
    public partial class FarmGame
    {
        public BusView bus;
        public DonkeyRide ride;

        /// <summary>The view is busy with grandpa and his donkey.</summary>
        bool rideShown, rideSkipped, rideFollowed;
        Vector3 rideSeen;
        float nextRide;

        PressView Press => (PressView)workshops.First(w => w is PressView);

        HumanRig Teta => juice.villagers[1].human;

        void StartLife()
        {
            hud.NameClicked += name => { Farm.NameDonkey(name); juice.Bray(); Love(Press.beast); Save(); };
            hud.DressClicked += () => { if (Farm.DressDonkey()) { Bought(Press.beast, "المعصرة صارت أسرع!"); juice.Bray(); } };
            hud.PetDonkeyClicked += () => { if (Farm.Pet("press", 0)) { Love(Press.beast); juice.Bray(); Save(); } };
            hud.PurchaseClicked += id => { if (Farm.Purchase(id)) { juice.Sold(stall.transform.position); Save(); } else juice.Deny(); };
            hud.CrateClicked += FillCrate;
            hud.BusSkipped += () => { if (Farm.SkipBus()) { hud.ClosePanel(); Save(); } };
            hud.LineShown += () =>
            {
                HumanRig man = jiddo.human, her = Teta;
                Press.rig.Hush();
                if (man) man.talker.Hush();
                if (her) her.talker.Hush();
                var voice = juice.Speak(hud.Line.who, hud.Line.text);
                if (hud.Line.who == "donkey") Press.rig.Say(hud.Line.text, voice);
                else if (hud.Line.who == "jiddo" && man) man.talker.Say(hud.Line.text, 1.12f, voice);
                else if (hud.Line.who == "teta" && her) her.talker.Say(hud.Line.text, 1.06f, voice);
                else juice.Talk();
            };
            Press.rig.viewer = rig.transform;
            Press.rig.talker.Voiced += s => juice.Syllable(juice.donkey, s);
            if (Teta)
            {
                Teta.viewer = rig.transform;
                Teta.talker.Voiced += s => juice.Syllable(juice.teta, s);
            }
            if (!jiddo.human) return;
            jiddo.human.viewer = rig.transform;
            jiddo.human.talker.Voiced += s => juice.Syllable(juice.jiddo, s);
            hud.rideRefused = () => ride.part != DonkeyRide.Part.None ? "جدّي طالع عليه هسا" : jiddo.Asked ? "جدّي بالبيت هسا" : Press.Busy ? "مشغول بالمعصرة" : null;
            hud.RideClicked += () => { if (ride.Possible) StartCoroutine(ShowRide()); else juice.Deny(); };
            nextRide = Time.time + Random.Range(200f, 320f);
            StartHome();
        }

        void UpdateLife()
        {
            bus.Refresh(Farm);
            UpdateRide();
            UpdateHome();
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

        // ---------- grandpa rides ----------

        /// <summary>Now and then he takes the donkey out by himself. After the player sent them off the view goes with them until it is moved.</summary>
        void UpdateRide()
        {
            if (Time.time > nextRide && jiddo.human)
            {
                nextRide = Time.time + Random.Range(240f, 420f);
                if (ride.Possible && !InScene && !rig.InIntro && !SkyView.Raining && juice.day.NightAmount < 0.4f && Farm.WorkshopOf("press").Data.owned) ride.Begin(false);
            }
            if (rideShown || !rideFollowed) return;
            if (drag != Drag.None || hud.PanelOpen || yard.Open || ride.part != DonkeyRide.Part.Ride) { rideFollowed = false; return; }
            rideSeen = Vector3.MoveTowards(rideSeen, Press.beast.TransformPoint(0, 0, 0.7f), 2.2f * Time.deltaTime);
            rig.LookAt(rideSeen);
        }

        /// <summary>He comes and gets on, the two have a word, they set off, and the view goes along for a while.</summary>
        IEnumerator ShowRide()
        {
            rideShown = true;
            rideSkipped = false;
            hud.ClosePanel();
            juice.Moment();
            var beast = Press.beast;
            bool tall = cam.aspect < 1;
            // The eye closes, and when it opens we are at the meadow.
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f) { hud.curtain = Mathf.SmoothStep(0, 1, t); yield return null; }
            hud.curtain = 1;
            ride.wait = true;
            ride.Begin(true);
            Vector3 At() => beast.position + beast.rotation * new Vector3(0, 0, tall ? 0.1f : 0.25f);
            float from = -25;
            rig.BeginMoment(At(), tall ? 3.3f : 2.25f, from, 9);
            rig.CutToMoment();
            for (int i = 0; i < 3; i++) yield return null;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.5f) { hud.curtain = 1 - Mathf.SmoothStep(0, 1, t); yield return null; }
            hud.curtain = 0;
            while (!ride.Man.Seated && !rideSkipped) yield return null;
            if (!rideSkipped)
            {
                yield return new WaitForSeconds(0.3f);
                bool talked = false;
                hud.Talk(FarmStory.RideTalk(Farm), () => talked = true);
                while (!talked) yield return null;
                ride.Man.talker.Hush();
                Press.rig.Hush();
                juice.Hush();
            }
            ride.wait = false;
            for (float t = 0; t < 8.6f && !rideSkipped; t += Time.deltaTime)
            {
                // They go round the shed of the press and off to the village, and the eye stays on the open side of it.
                from = Mathf.MoveTowards(from, -70, 8 * Mathf.Clamp01(t) * Time.deltaTime);
                rig.ShiftMoment(At(), from);
                yield return null;
            }
            rideSeen = beast.position;
            rig.LookAt(rideSeen);
            rig.EndMoment();
            rideFollowed = true;
            rideShown = false;
        }

        void TapDonkey()
        {
            if (Farm.Pet("press", 0)) { Love(Press.beast); Save(); }
            if (ride.part == DonkeyRide.Part.Ride) DonkeySpeaks(null);
            else if (ride.Together) return;
            else DonkeySpeaks(hud.OpenDonkey);
        }

        /// <summary>The donkey stops, turns to the player and says what is on its mind.</summary>
        void DonkeySpeaks(System.Action then)
        {
            var press = Press;
            press.hold = press.rig.attentive = true;
            // At the mill it is seen from outside its ring, in the open from where the player stands anyway, but never from behind.
            var ahead = press.beast.forward;
            var from = press.Harnessed ? (press.beast.position - press.wheel.position).normalized + ahead * 0.9f : -(Quaternion.Euler(0, rig.yaw, 0) * Vector3.forward);
            float aside = Mathf.Clamp(Vector3.SignedAngle(ahead, new Vector3(from.x, 0, from.z), Vector3.up), -62, 62), behind = press.beast.eulerAngles.y + 180;
            float size = rig.GetComponent<Camera>().aspect < 1 ? 1.2f : 0.85f;
            var at = press.beast.TransformPoint(0, 1.13f, 0.62f) - Vector3.up * (size * 0.42f + size * 0.16f);
            rig.BeginMoment(at, size, press.Harnessed ? behind + aside : CameraRig.Open(at, size, behind + aside, 7, behind, 62), 7);
            var line = new LineDef("donkey", ride.part == DonkeyRide.Part.Ride ? FarmStory.RiddenSaying() : FarmStory.DonkeySaying(Farm, press.Harnessed, juice.day.NightAmount > 0.6f, SkyView.Raining));
            hud.Talk(new[] { line }, () =>
            {
                press.hold = press.rig.attentive = false;
                press.rig.Hush();
                juice.Hush();
                rig.EndMoment();
                then?.Invoke();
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
