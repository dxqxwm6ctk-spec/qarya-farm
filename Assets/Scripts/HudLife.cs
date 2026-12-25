using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Windows of the donkey, the bus and the map of levels.</summary>
    public partial class Hud
    {
        public event Action<string> NameClicked, PurchaseClicked;
        public event Action DressClicked, PetDonkeyClicked, BusSkipped, RideClicked;
        /// <summary>Why grandpa cannot ride the donkey now, or null. Not set while he cannot ride at all.</summary>
        [NonSerialized] public Func<string> rideRefused;
        public event Action<int> CrateClicked;
        public Texture2D manureIcon, busIcon, donkeyIcon;

        /// <summary>A waiting time in few characters.</summary>
        public static string Clock(int seconds) => seconds < 60 ? $"{seconds} ث" : seconds < 3600 ? $"{seconds / 60}:{seconds % 60:00}" : $"{seconds / 3600} س {seconds % 3600 / 60} د";
        /// <summary>A waiting time in words.</summary>
        public static string Lasting(int seconds) => seconds < 60 ? $"{seconds} ثانية" : seconds % 60 == 0 || seconds > 600 ? Counted((seconds + 30) / 60, "دقيقة", "دقيقتين", "دقايق", "دقيقة") : $"{seconds / 60}:{seconds % 60:00} دقيقة";

        void Hearts(VisualElement parent, int have, int of)
        {
            for (int i = 0; i < of; i++) Icon(parent, heartIcon, "heart").style.opacity = i < have ? 1 : 0.22f;
        }

        // ---------- donkey ----------

        public void OpenDonkey() => Open("حمار المعصرة", BuildDonkey);

        void BuildDonkey()
        {
            var head = Box(window, "talk");
            Icon(head, donkeyIcon, "talk-face");
            var side = Box(head, "badge-side");
            Text(side, farm.DonkeyName, "card-name");
            var row = Box(side, "stars");
            Hearts(row, farm.PetHearts("press"), config.petSteps.Length);
            Text(side, farm.PetHearts("press") > 0 ? $"بيحبك، فبيعطي حظ {farm.PetLuck("press")}% لجرّة زيت زيادة" : "ربّت عليه كل ما تمرّ، بيرجعلك إياها زيت", "badge-line");
            if (rideRefused != null)
            {
                var ride = TextButton(Box(window, "buttons"), "خلّي جدّي يركب ويلفّ البلد", "action", () => RideClicked?.Invoke());
                ride.name = "ride";
                ride.AddToClassList("wide");
                live += () => { var why = rideRefused(); ride.text = why ?? "خلّي جدّي يركب ويلفّ البلد"; ride.SetEnabled(why == null); };
            }
            Text(window, "شو اسمه؟", "tile-name").AddToClassList("centred");
            var names = Box(window, "tabs");
            for (int i = 0; i < config.donkeyNames.Length; i++)
            {
                string name = config.donkeyNames[i];
                var tab = new Button(() => NameClicked?.Invoke(name)) { name = $"name-{i}" };
                tab.AddToClassList("tab");
                tab.AddToClassList("tab-word");
                tab.EnableInClassList("tab-on", farm.State.donkeyName == name);
                Text(tab, name, "tab-text");
                names.Add(tab);
            }
            var slots = Box(window, "slots");
            for (int i = 0; i < config.donkey.Length; i++)
            {
                var slot = Box(slots, "slot");
                slot.EnableInClassList("slot-done", i < farm.State.donkey);
                slot.EnableInClassList("slot-current", i == farm.State.donkey);
                Icon(slot, i < farm.State.donkey ? starIcon : donkeyIcon, "slot-icon").style.opacity = i <= farm.State.donkey ? 1 : 0.3f;
                Text(slot, config.donkey[i].title, "slot-small");
            }
            if (farm.NextDonkey is not { } next) { Text(window, "أشيك حمار بالبلد", "hint"); return; }
            bool open = farm.State.level >= next.level;
            var dress = TextButton(Box(window, "buttons"), open ? $"{next.title}: {next.price} ذهب" : $"{next.title}: مستوى {next.level}", "action", () => DressClicked?.Invoke());
            dress.name = "dress";
            dress.AddToClassList("wide");
            dress.SetEnabled(open && farm.State.coins >= next.price);
            Text(window, $"كل قطعة بتسرّع المعصرة {Mathf.RoundToInt(100 - config.donkeyTime * 100)}%", "hint");
        }

        // ---------- bus ----------

        public void OpenBus() => Open("باص عمّان", BuildBus);

        void BuildBus()
        {
            var load = farm.Bus;
            if (load.phase == BusPhase.Selling)
            {
                var say = Box(window, "talk");
                Icon(say, busIcon, "talk-face");
                var text = Text(say, "", "talk-text");
                live += () => text.text = $"غراضك بسوق عمّان. الباص راجع بعد {Clock(farm.BusSecondsLeft)}.";
                return;
            }
            if (load.phase != BusPhase.Loading) { Text(window, "الباص جاي بالطريق", "hint"); return; }
            Text(window, "عبّي على مهلك، الشوفير بيشرب شاي", "hint");
            var row = Box(window, "cards");
            for (int i = 0; i < load.crates.Count; i++)
            {
                int index = i;
                var crate = load.crates[i];
                var card = Box(row, "card");
                card.AddToClassList("card-crate");
                card.EnableInClassList("card-full", crate.full);
                Icon(card, config.Item(crate.item).icon, "crate-icon");
                Text(card, config.Item(crate.item).displayName, "card-name");
                int have = farm.StockOf(crate.item);
                if (crate.full) Text(card, "تعبّى", "need-text").AddToClassList("enough");
                else Text(card, $"{Math.Min(have, 99)}/{crate.count}", "need-text").AddToClassList(have >= crate.count ? "enough" : "missing");
                Box(card, "spacer");
                if (crate.full) continue;
                var fill = TextButton(card, "عبّي", "action", () => CrateClicked?.Invoke(index));
                fill.name = $"crate-{i}";
                fill.SetEnabled(farm.CanFill(i));
            }
            var reward = Box(window, "reward");
            reward.AddToClassList("centred");
            Icon(reward, coinIcon, "reward-icon");
            Text(reward, load.coins.ToString(), "reward-text");
            Icon(reward, starIcon, "reward-icon");
            Text(reward, load.xp.ToString(), "reward-text");
            Text(reward, "+ هدية من عمّان", "reward-text");
            if (load.crates.All(c => !c.full)) TextButton(window, "بدّل الحمولة", "link", () => BusSkipped?.Invoke()).name = "bus-skip";
        }

        // ---------- map of levels ----------

        public void OpenMap() => Open("طريق المزرعة", BuildMap);

        void BuildMap()
        {
            int now = farm.State.level, top = config.xpPerLevel.Length + 1;
            Text(window, farm.MaxLevel ? "وصلت آخر الطريق، والأرض لسا بتعطي" : $"باقي {farm.XpNeeded - farm.State.xp} نجمة للمستوى {now + 1}", "hint");
            BuildAreas();
            var list = Scroll("map");
            for (int level = 1; level <= top; level++)
            {
                var opens = level == 1 ? new[] { "القمح والطلبات" } : config.UnlocksAt(level);
                var row = Box(list, "map-row");
                row.name = $"map-{level}";
                row.EnableInClassList("map-now", level == now);
                row.EnableInClassList("map-later", level > now);
                var medal = Box(row, "map-medal");
                medal.style.backgroundImage = starIcon;
                Text(medal, level.ToString(), "map-number");
                Text(row, opens.Length > 0 ? string.Join("، ", opens) : "هدية ذهب", "map-text");
            }
            var view = scroll;
            var here = list.Q($"map-{Mathf.Max(1, now - 1)}");
            view.schedule.Execute(() => view.scrollOffset = new Vector2(0, here.layout.y)).StartingIn(50);
        }

        public void FloatIcon(Vector2 screen, Texture2D icon)
        {
            var at = ToPanel(screen);
            var e = Icon(floats, icon, "fly");
            float born = Time.time;
            e.schedule.Execute(() =>
            {
                float t = (Time.time - born) / 1.2f;
                e.style.left = at.x - 32 + Mathf.Sin(t * 7) * 10;
                e.style.top = at.y - 30 - 100 * (1 - (1 - t) * (1 - t));
                e.style.opacity = Mathf.Clamp01(2.5f - 2.5f * t);
                e.style.scale = new Scale(Vector3.one * Mathf.Min(1.1f, 0.4f + t * 5));
                if (t >= 1) e.RemoveFromHierarchy();
            }).Every(16).Until(() => e.parent == null);
        }
    }
}
