using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Qarya
{
    /// <summary>Connects input, rules, visuals and saving.</summary>
    public class FarmGame : MonoBehaviour
    {
        public FarmConfig config;
        public PlotView[] plots;
        public TreeView[] trees;
        public PressView press;
        public Spot stall;
        public Hud hud;
        public Camera cam;
        public CameraRig rig;
        public Juice juice;

        /// <summary>Added to the clock. Only the automated playtest changes it.</summary>
        [NonSerialized] public long clockOffsetMs;

        public FarmLogic Farm { get; private set; }
        CropDef Crop => config.crops[0];

        enum Drag { None, Plant, Harvest, Pan }
        Drag drag;
        bool wasPressed;
        Vector2 lastPos;
        float pinch;

        void Start()
        {
            Application.targetFrameRate = 60;
            Farm = new FarmLogic(config, SaveFile.Load(), () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + clockOffsetMs);
            Farm.LeveledUp += OnLevelUp;
            hud.Bind(config, Farm);
            hud.SellClicked += Sell;
            hud.DeliverClicked += Deliver;
            hud.PressStartClicked += LoadPress;
            hud.PressCollectClicked += CollectPress;
            hud.SkipClicked += slot => { if (Farm.Skip(slot)) Save(); };
        }

        void Update()
        {
            if (Farm.Tick()) Save();
            foreach (var p in plots) p.Refresh(Farm);
            foreach (var t in trees) t.Refresh(Farm);
            press.Refresh(Farm);
            if (rig.InIntro) hud.ShowIntro(rig.IntroProgress);
            HandleZoom();
            HandlePointer();
        }

        // The camera moves in LateUpdate of CameraRig, which runs first (see DefaultExecutionOrder there).
        void LateUpdate()
        {
            for (int i = 0; i < trees.Length; i++)
                SiteBadge(i, trees[i].spot, Farm.TreeStatus(i), config.grove.level, config.grove.price, config.Item(config.grove.itemId).icon, "");
            string working = Farm.PressStatus == SiteStatus.Busy ? $"{Farm.PressSecondsLeft} ث" : "";
            SiteBadge(trees.Length, press.spot, Farm.PressStatus, config.press.level, config.press.price, config.Item(config.press.outputId).icon, working);
        }

        void SiteBadge(int index, Spot spot, SiteStatus status, int level, int price, Texture2D product, string working)
        {
            var at = (Vector2)cam.WorldToScreenPoint(spot.transform.position + Vector3.up * spot.badgeHeight);
            switch (status)
            {
                case SiteStatus.Locked: hud.Badge(index, at, null, $"مستوى {level}", false); break;
                case SiteStatus.ForSale: hud.Badge(index, at, hud.coinIcon, price.ToString(), false); break;
                case SiteStatus.Ready: hud.Badge(index, at, product, "", true); break;
                default: hud.Badge(index, at, null, working, false); break;
            }
        }

        void HandleZoom()
        {
            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (scroll != 0) rig.Zoom(scroll > 0 ? 0.9f : 1.1f);

            var touches = Touchscreen.current?.touches;
            float spread = touches is { Count: > 1 } t && t[0].press.isPressed && t[1].press.isPressed
                ? Vector2.Distance(t[0].position.ReadValue(), t[1].position.ReadValue()) : 0;
            if (spread > 0 && pinch > 0) rig.Zoom(pinch / spread);
            pinch = spread;
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            bool began = pressed && !wasPressed;
            wasPressed = pressed;
            if (!pressed) { drag = Drag.None; return; }

            Vector2 pos = pointer.position.ReadValue();
            var previous = lastPos;
            lastPos = pos;
            if (rig.InIntro) { if (began) rig.SkipIntro(); return; }
            if (pinch > 0) { drag = Drag.None; return; }
            if (drag == Drag.Pan) { if (pos != previous) rig.Pan(previous, pos); return; }
            if (began && hud.IsOverUi(pos)) return;
            if (!began && drag == Drag.None) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(pos), out var hit))
            {
                if (began) drag = Drag.Pan;
                return;
            }

            var spot = hit.collider.GetComponentInParent<Spot>();
            if (spot) { if (began) Tap(spot); return; }
            var plot = hit.collider.GetComponentInParent<PlotView>();
            if (plot) TouchPlot(plot, began);
        }

        /// <summary>The first plot touched picks the action; dragging repeats that action on other plots.</summary>
        void TouchPlot(PlotView plot, bool began)
        {
            var status = Farm.Status(plot.index);
            if (began)
            {
                drag = status == PlotStatus.Empty ? Drag.Plant : status == PlotStatus.Ripe ? Drag.Harvest : Drag.None;
                if (status == PlotStatus.Growing)
                    Float(plot.transform, $"باقي {Farm.SecondsLeft(plot.index)} ثانية");
            }

            if (drag == Drag.Plant && status == PlotStatus.Empty)
            {
                int cost = Farm.SeedCost(Crop.id);
                if (Farm.Plant(plot.index, Crop.id))
                {
                    juice.Plant(plot.transform.position);
                    Changed(plot.transform, cost > 0 ? $"-{cost} ذهب" : "بذور هدية من الجيران");
                }
                else if (began)
                {
                    juice.Deny();
                    Float(plot.transform, "الذهب ما بكفي");
                }
            }
            else if (drag == Drag.Harvest && Farm.Harvest(plot.index))
            {
                juice.Harvest(plot.transform.position);
                hud.FlyItem(ToScreen(plot.transform), Crop.id, 1);
                rig.Kick(0.5f);
                Changed(plot.transform, $"+1 {Crop.displayName}");
            }
        }

        void Tap(Spot spot)
        {
            switch (spot.kind)
            {
                case Spot.Kind.Stall: hud.OpenStorage(); break;
                case Spot.Kind.OrderBoard: hud.OpenOrders(); break;
                case Spot.Kind.Tree: TapTree(spot); break;
                case Spot.Kind.Press: TapPress(spot.transform); break;
            }
        }

        void TapTree(Spot spot)
        {
            var at = spot.transform;
            var grove = config.grove;
            switch (Farm.TreeStatus(spot.index))
            {
                case SiteStatus.Locked: Refuse(at, $"الزيتون بيفتح بمستوى {grove.level}"); break;
                case SiteStatus.ForSale:
                    if (Confirmed(spot, grove.price) && Farm.BuyTree(spot.index)) Bought(at, "مبروك الزيتونة!");
                    break;
                case SiteStatus.Busy: Float(at, $"باقي {Farm.TreeSecondsLeft(spot.index)} ثانية"); break;
                case SiteStatus.Ready:
                    Farm.PickTree(spot.index);
                    trees[spot.index].Shake();
                    juice.Olives(at.position + Vector3.up * 1.7f);
                    Gained(at, grove.itemId, grove.yield);
                    break;
            }
        }

        void TapPress(Transform at)
        {
            var def = config.press;
            switch (Farm.PressStatus)
            {
                case SiteStatus.Locked: Refuse(at, $"المعصرة بتفتح بمستوى {def.level}"); break;
                case SiteStatus.ForSale:
                    if (Confirmed(press.spot, def.price) && Farm.BuyPress()) Bought(at, "مبروك المعصرة!");
                    break;
                case SiteStatus.Ready: CollectPress(); break;
                default: hud.OpenPress(); break;
            }
        }

        void LoadPress()
        {
            if (!Farm.StartPress()) return;
            juice.Plant(press.transform.position + Vector3.up);
            Save();
        }

        void CollectPress()
        {
            int items = Farm.CollectPress();
            if (items > 0) Gained(press.transform, config.press.outputId, items);
        }

        Spot asked;
        float askedAt;

        /// <summary>Spending a lot takes two taps, so a stray touch never buys anything.</summary>
        bool Confirmed(Spot spot, int price)
        {
            if (Farm.State.coins < price) { Refuse(spot.transform, $"بدك {price} ذهب"); return false; }
            bool yes = asked == spot && Time.time - askedAt < 4;
            asked = yes ? null : spot;
            askedAt = Time.time;
            if (!yes) Float(spot.transform, $"اكبس كمان مرة للشراء بـ {price}");
            return yes;
        }

        void Refuse(Transform at, string why)
        {
            juice.Deny();
            Float(at, why);
        }

        void Bought(Transform at, string message)
        {
            juice.Sold(at.position);
            rig.Kick(1);
            Changed(at, message);
        }

        void Gained(Transform at, string item, int count)
        {
            juice.Harvest(at.position + Vector3.up);
            hud.FlyItem(ToScreen(at), item, count);
            rig.Kick(0.5f);
            Changed(at, $"+{count} {config.Item(item).displayName}");
        }

        void Sell(string item, int amount) => Earned(Farm.Sell(item, amount));

        void Deliver(int slot)
        {
            int before = Farm.State.coins;
            if (Farm.Deliver(slot)) Earned(Farm.State.coins - before);
        }

        void Earned(int coins)
        {
            if (coins <= 0) return;
            juice.Sold(stall.transform.position);
            hud.FlyCoins(new Vector2(Screen.width, Screen.height) / 2, coins);
            Save();
        }

        void OnLevelUp(int level)
        {
            juice.LevelUp();
            string news = level == config.grove.level ? "صار فيك تشتري شجر زيتون" : level == config.press.level ? "صار فيك تبني المعصرة" : "أهل القرية فخورين فيك";
            hud.LevelUp(level, $"{news}  +{config.levelCoins * level} ذهب");
        }

        void Save()
        {
            SaveFile.Write(Farm.State);
            hud.Refresh();
        }

        void Changed(Transform at, string message)
        {
            Save();
            Float(at, message);
        }

        void Float(Transform at, string message) =>
            hud.FloatText(ToScreen(at), message);

        Vector2 ToScreen(Transform at) => cam.WorldToScreenPoint(at.position + Vector3.up * 1.2f);
    }
}
