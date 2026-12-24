using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The shelf of decorations and the buttons beside the piece in the hand.</summary>
    public partial class Hud
    {
        public event Action DecorToggled, DecorTurned, DecorPut, DecorStored;
        public event Action<DecorDef> DecorTaken;

        ScrollView strip;
        VisualElement shelf, shelfItems, pieceTools;
        Label shelfHint;
        Button putButton, storeButton;
        bool decorating;

        void BuildDecor()
        {
            shelf = new VisualElement { name = "shelf" };
            shelf.AddToClassList("shelf");
            var head = Box(shelf, "shelf-head");
            shelfHint = Text(head, "", "shelf-hint");
            var done = TextButton(head, "خلصت", "action", () => DecorToggled?.Invoke());
            done.AddToClassList("small");
            done.name = "decor-done";
            strip = new ScrollView(ScrollViewMode.Horizontal) { touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 60 };
            strip.AddToClassList("shelf-strip");
            shelfItems = strip.contentContainer;
            shelfItems.AddToClassList("shelf-items");
            shelf.Add(strip);
            root.Add(shelf);

            pieceTools = Box(root, "piece-tools");
            putButton = TextButton(pieceTools, "ثبّت", "piece", () => DecorPut?.Invoke());
            putButton.name = "decor-put";
            TextButton(pieceTools, "لفّ", "piece", () => DecorTurned?.Invoke()).name = "decor-turn";
            storeButton = TextButton(pieceTools, "رجّع", "piece", () => DecorStored?.Invoke());
            storeButton.name = "decor-store";
            shelf.style.display = pieceTools.style.display = DisplayStyle.None;
        }

        void RefreshShelf()
        {
            if (!decorating) return;
            shelfHint.text = $"جمال المزرعة {farm.Beauty}: الطلبات بتدفع أكثر {farm.BeautyBonus}%";
            shelfItems.Clear();
            bool nextShown = false;
            // What the player already has comes first.
            foreach (var def in System.Linq.Enumerable.OrderByDescending(config.decor, d => farm.Stored(d.id) > 0 || d.item != "" && farm.StockOf(d.item) > 0))
            {
                int stored = farm.Stored(def.id);
                bool open = farm.State.level >= def.level || stored > 0;
                if (!open && nextShown) continue;
                nextShown |= !open;
                var button = new Button(() => DecorTaken?.Invoke(def)) { name = $"decor-{def.id}" };
                button.AddToClassList("shelf-item");
                button.SetEnabled(farm.CanTake(def));
                bool woven = def.item != "";
                Icon(button, def.icon, "shelf-icon");
                Text(button, def.title, "shelf-name");
                var cost = Box(button, "seed-cost");
                if (open && stored == 0) Icon(cost, woven ? config.Item(def.item).icon : coinIcon, "seed-coin");
                Text(cost, stored > 0 ? $"عندك {stored}" : open ? woven ? $"{farm.StockOf(def.item)}/1" : def.price.ToString() : $"مستوى {def.level}", "seed-text");
                shelfItems.Add(button);
            }
        }

        /// <summary>Called every frame with the state of the yard and where the held piece is on the screen.</summary>
        public void ShowDecor(DecorYard yard, Vector2 screen)
        {
            if (decorating != yard.Open)
            {
                decorating = yard.Open;
                root.EnableInClassList("decorating", decorating);
                shelf.style.display = decorating ? DisplayStyle.Flex : DisplayStyle.None;
                RefreshShelf();
                // Arabic reads from the right, so the shelf starts there.
                if (decorating) strip.schedule.Execute(() => strip.scrollOffset = new Vector2(strip.horizontalScroller.highValue, 0)).StartingIn(60);
            }
            bool held = yard.Held != null;
            pieceTools.style.display = held ? DisplayStyle.Flex : DisplayStyle.None;
            if (!held) return;
            var at = ToPanel(screen);
            var size = root.worldBound.size;
            pieceTools.style.left = Mathf.Clamp(at.x - 195, 10, size.x - 400);
            pieceTools.style.top = Mathf.Clamp(at.y + 95, 10, size.y - 350);
            putButton.SetEnabled(yard.Fits);
            storeButton.text = yard.Moved != null ? "خزّن" : "رجّع";
        }
    }
}
