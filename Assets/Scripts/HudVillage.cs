using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Windows of the village: repairs, friends, the house and the album.</summary>
    public partial class Hud
    {
        public event Action GoHomeClicked;
        /// <summary>Why grandpa cannot go home now, or null.</summary>
        [NonSerialized] public Func<string> visitRefused;
        public event Action<int> RestoreClicked, PaintClicked;
        public event Action GrowHouseClicked;
        public Texture2D heartIcon, hammerIcon, albumIcon, decorIcon;
        int openPlace, openFriend;

        // ---------- repairs ----------

        public void OpenPlace(int index) { openPlace = index; Open(config.places[index].title, BuildPlace); }

        void BuildPlace()
        {
            var place = config.places[openPlace];
            int step = farm.PlaceStep(place);
            var chapter = Array.Find(config.chapters, c => c.about == place.id);
            Text(window, step < place.steps.Length ? $"{(place.id == "wedding" ? "التحضير" : "الترميم")}: خطوة {step + 1} من {place.steps.Length}" : place.id == "wedding" ? "مبروك للعروسين!" : "رجع زي زمان وأحلى", "hint");
            var row = Box(window, "slots");
            for (int i = 0; i < place.steps.Length; i++)
            {
                var slot = Box(row, "slot");
                bool done = i < step;
                slot.EnableInClassList("slot-done", done);
                slot.EnableInClassList("slot-current", i == step);
                Icon(slot, done ? starIcon : hammerIcon, "slot-icon").style.opacity = i <= step ? 1 : 0.3f;
                Text(slot, done ? "خلصت" : place.stepNames[Mathf.Min(i, place.stepNames.Length - 1)], "slot-text");
            }
            if (step < place.steps.Length)
            {
                var need = Box(window, "recipe");
                var coin = Box(need, "recipe-part");
                Icon(coin, coinIcon, "recipe-icon");
                Text(coin, place.steps[step].coins.ToString(), "need-text").AddToClassList(farm.State.coins >= place.steps[step].coins ? "enough" : "missing");
                foreach (var item in place.steps[step].items)
                {
                    int have = farm.StockOf(item.id);
                    var part = Box(need, "recipe-part");
                    Icon(part, config.Item(item.id).icon, "recipe-icon");
                    Text(part, $"{Math.Min(have, 99)}/{item.count}", "need-text").AddToClassList(have >= item.count ? "enough" : "missing");
                }
                var buttons = Box(window, "buttons");
                var go = TextButton(buttons, place.verb, "action", () => RestoreClicked?.Invoke(openPlace));
                go.name = "restore";
                go.SetEnabled(farm.CanRestore(place));
            }
            else if (chapter != null)
            {
                var say = Box(window, "talk");
                Icon(say, Face(chapter.ending[^1].who), "talk-face");
                Text(say, chapter.ending[^1].text, "talk-text");
            }
            if (step == place.steps.Length && place.id == "shop")
                foreach (var item in config.items.Where(farm.HaniSells))
                {
                    var buy = TextButton(Box(window, "buttons"), $"اشتري {item.displayName}: {item.buyPrice} ذهب (عندك {farm.StockOf(item.id)})", "action", () => PurchaseClicked?.Invoke(item.id));
                    buy.name = $"buy-{item.id}";
                    buy.AddToClassList("wide");
                    buy.SetEnabled(farm.State.coins >= item.buyPrice && farm.Room > 0);
                }
            Text(window, step < place.steps.Length ? $"لما يكمل: {place.perk}" : place.perk, "hint");
        }

        // ---------- friends ----------

        public void OpenFriend(int index) { openFriend = index; Open("أهل القرية", BuildFriend); }

        void BuildFriend()
        {
            var tabs = Box(window, "tabs");
            for (int i = 0; i < config.customers.Length; i++)
            {
                int index = i;
                var tab = new Button(() => { openFriend = index; scroll = null; RebuildPanel(); }) { name = $"friend-{config.customers[i].id}" };
                tab.AddToClassList("tab");
                tab.EnableInClassList("tab-on", i == openFriend);
                Icon(tab, Face(config.customers[i].id), "tab-icon");
                tabs.Add(tab);
            }
            var who = config.customers[openFriend];
            int hearts = farm.Hearts(who), points = farm.FriendPoints(who);
            var head = Box(window, "talk");
            Icon(head, Face(who.id), "talk-face");
            var side = Box(head, "badge-side");
            Text(side, who.name, "card-name");
            Text(side, who.job, "badge-line");
            var row = Box(side, "stars");
            for (int i = 0; i < config.friendSteps.Length; i++) Icon(row, heartIcon, "heart").style.opacity = i < hearts ? 1 : 0.22f;
            var likes = Box(row, "likes");
            Text(likes, "بيحب:", "badge-line");
            Icon(likes, config.Item(who.likes).icon, "book-icon");
            if (hearts < config.friendSteps.Length)
            {
                int from = hearts == 0 ? 0 : config.friendSteps[hearts - 1], to = config.friendSteps[hearts];
                var fill = Box(Box(window, "heart-track"), "slot-fill");
                fill.style.width = Length.Percent(100f * (points - from) / (to - from));
                Text(window, $"القلب الجاي بعد {Counted(to - points, "طلب واحد", "طلبين", "طلبات", "طلب")}", "hint");
            }
            var list = Scroll("tales");
            if (hearts == 0) Text(list, "سلّمه طلبات أكثر، وبيصير يحكيلك.", "tale");
            for (int i = 0; i < hearts; i++) Text(list, who.tales[i], "tale");
        }

        // ---------- house ----------

        public static readonly Color[] DoorColours = { new Color(0.11f, 0.44f, 0.5f), new Color(0.24f, 0.38f, 0.66f), new Color(0.37f, 0.55f, 0.29f), new Color(0.71f, 0.33f, 0.18f), new Color(0.56f, 0.36f, 0.71f) };

        public void OpenHouse() => Open("بيت جدّك", BuildHouse);

        void BuildHouse()
        {
            if (visitRefused != null)
            {
                const string Go = "خلّي جدّي يفوت عالبيت";
                var visit = TextButton(Box(window, "buttons"), Go, "action", () => GoHomeClicked?.Invoke());
                visit.name = "visit";
                visit.AddToClassList("wide");
                live += () => { var why = visitRefused(); visit.text = why ?? Go; visit.SetEnabled(why == null); };
            }
            var row = Box(window, "slots");
            row.EnableInClassList("many", true);
            for (int i = 0; i < config.house.Length; i++)
            {
                var slot = Box(row, "slot");
                slot.EnableInClassList("slot-done", i <= farm.State.house);
                slot.EnableInClassList("slot-current", i == farm.State.house + 1);
                Icon(slot, i <= farm.State.house ? starIcon : hammerIcon, "slot-icon").style.opacity = i <= farm.State.house + 1 ? 1 : 0.3f;
                Text(slot, config.house[i].title, "slot-small");
            }
            if (farm.NextHouse is { } next)
            {
                bool open = farm.State.level >= next.level;
                var grow = TextButton(Box(window, "buttons"), open ? $"كبّره: {next.price} ذهب" : $"بمستوى {next.level}", "action", () => GrowHouseClicked?.Invoke());
                grow.name = "grow-house";
                grow.SetEnabled(open && farm.State.coins >= next.price);
            }
            Text(window, "لون الباب والشبابيك", "tile-name").AddToClassList("centred");
            var colours = Box(window, "tabs");
            for (int i = 0; i < DoorColours.Length; i++)
            {
                int index = i;
                var b = new Button(() => PaintClicked?.Invoke(index)) { name = $"doors-{i}" };
                b.AddToClassList("tab");
                b.EnableInClassList("tab-on", farm.State.doors == i);
                Box(b, "swatch").style.backgroundColor = DoorColours[i];
                colours.Add(b);
            }
            Text(window, $"جمال المزرعة {farm.Beauty}: الطلبات بتدفع أكثر {farm.BeautyBonus}%", "hint");
        }

        // ---------- album ----------

        public void OpenAlbum() => Open("ألبوم العيلة", BuildAlbum);

        void BuildAlbum()
        {
            Text(window, $"{config.photos.Count(farm.Found)} من {config.photos.Length} صور", "hint");
            var grid = Scroll("grid");
            foreach (var photo in config.photos)
            {
                bool have = farm.Found(photo);
                var tile = new Button(() => { if (have) { ClosePanel(); Talk(new[] { new LineDef("jiddo", photo.text) }, OpenAlbum, photo); } }) { name = $"photo-{photo.id}" };
                tile.AddToClassList("photo-tile");
                tile.EnableInClassList("tile-locked", !have);
                var picture = Box(tile, "photo");
                if (have) picture.style.backgroundImage = photo.picture; else Text(picture, "؟", "photo-missing");
                Text(tile, have ? photo.title : photo.hint, "photo-title");
                grid.Add(tile);
            }
        }
    }
}
