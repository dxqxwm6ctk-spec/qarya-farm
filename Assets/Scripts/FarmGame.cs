using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Qarya
{
    /// <summary>Connects input, rules, visuals and saving.</summary>
    public partial class FarmGame : MonoBehaviour
    {
        public FarmConfig config;
        public PlotView[] plots;
        public TreeView[] trees;
        public WorkshopView[] workshops;
        public CustomerLine customers;
        public LandView[] lands;
        public Spot stall, board, well;
        [Tooltip("One more for every size of the storage.")] public GameObject[] crates;
        public Hud hud;
        public Camera cam;
        public CameraRig rig;
        public Juice juice;
        [Tooltip("Comes along in the first minutes.")] public Villager jiddo;

        /// <summary>Added to the clock. Only the automated playtest changes it.</summary>
        [NonSerialized] public long clockOffsetMs;

        public FarmLogic Farm { get; private set; }

        enum Drag { None, Plant, Harvest, Water, Feed, Pan, Decor }
        Drag drag;
        bool wasPressed, awayShown, resetting;
        Vector2 lastPos;
        float pinch;

        void Start()
        {
            Application.targetFrameRate = 60;
            // Phone screens have far more pixels than the picture needs.
            if (Application.isMobilePlatform)
            {
                float k = Mathf.Min(1, 1000f / Mathf.Min(Screen.width, Screen.height));
                Screen.SetResolution(Mathf.RoundToInt(Screen.width * k), Mathf.RoundToInt(Screen.height * k), true);
            }
            Farm = new FarmLogic(config, SaveFile.Load(), () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + clockOffsetMs);
            Farm.LeveledUp += OnLevelUp;
            Farm.GoalFinished += OnGoal;
            Farm.Achieved += (a, step) => hud.Notice(a.stamp, a.title, $"{a.text}: {a.targets[step - 1]}", true);
            hud.Stamped += juice.Stamp;
            hud.Bind(config, Farm);
            StartVillage();
            StartLife();
            StartWorld();
            hud.SellClicked += (item, amount) => Earned(Farm.Sell(item, amount));
            hud.DeliverClicked += Deliver;
            hud.StartClicked += Load;
            hud.CollectClicked += i => Collect(workshops.First(w => w.spot.index == i));
            hud.SkipClicked += slot => { if (Farm.Skip(slot)) Save(); };
            hud.GoalClicked += ShowGoal;
            hud.GuideSkipped += () => { Farm.Once("guide-off"); Save(); };
            hud.PanelOpened += juice.Click;
            hud.ResetClicked += Restart;
            hud.UpgradeClicked += Upgrade;
            hud.GrowStoreClicked += () => { if (Farm.GrowStore()) Bought(stall.transform, "المخزن صار أوسع!"); };
            hud.VisitClicked += i => { hud.ClosePanel(); rig.LookAt(workshops.First(w => w.spot.index == i).transform.position); };
        }

        void Update()
        {
            if (Farm.Tick()) Save();
            foreach (var p in plots) p.Refresh(Farm);
            foreach (var t in trees) t.Refresh(Farm);
            foreach (var w in workshops) w.Refresh(Farm);
            foreach (var l in lands) l.Refresh(Farm);
            for (int i = 0; i < crates.Length; i++) crates[i].SetActive(i < Farm.State.store);
            customers.Refresh(config, Farm);
            UpdateVillage();
            UpdateLife();
            UpdateWorld();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
            if (rig.InIntro) hud.ShowIntro(rig.IntroProgress);
            else if (!awayShown)
            {
                awayShown = true;
                hud.ShowIntro(1);
                if (Farm.Away.Any) hud.OpenAway();
            }
            HandleZoom();
            HandlePointer();
        }

        // The camera moves in LateUpdate of CameraRig, which runs first (see DefaultExecutionOrder there).
        void LateUpdate()
        {
            int n = 0;
            foreach (var t in trees)
            {
                var def = config.trees[t.spot.index];
                SiteBadge(n++, t.spot, Farm.TreeStatus(t.spot.index), def.level, def.price, config.Item(def.itemId).icon, "");
            }
            foreach (var w in workshops)
            {
                var shop = Farm.Workshops[w.spot.index];
                var status = shop.Status;
                var product = status == SiteStatus.Ready ? config.Item(shop.Data.done[0]).icon : null;
                SiteBadge(n++, w.spot, status, shop.Def.level, shop.Def.price, product, status == SiteStatus.Busy ? Hud.Clock(shop.SecondsLeft) : "");
            }
            for (int i = 0; i < Farm.State.orders.Count; i++)
            {
                var who = customers.At(i);
                bool here = who && who.Here && !Farm.State.orders[i].Waiting;
                var item = here ? config.Item(Farm.State.orders[i].lines[0].cropId).icon : null;
                hud.Badge(n++, here ? OnScreen(who.transform.position + Vector3.up * 2) : default, item, "", here && Farm.CanDeliver(i), here && Farm.State.orders[i].Gold);
            }
            foreach (var l in lands)
            {
                var def = config.lands[l.spot.index];
                SiteBadge(n++, l.spot, Farm.LandStatus(def), def.level, def.price, null, "");
            }
            bool canWater = Farm.State.level >= config.waterLevel;
            hud.Badge(n++, OnScreen(well.transform.position + Vector3.up * well.badgeHeight), canWater ? hud.canIcon : null, canWater ? $"{Farm.State.water}/{Farm.WaterMax}" : "", false);
            VillageBadges(ref n);
            LifeBadges(ref n);
            WorldBadges(ref n);
            Guide();
        }

        void VillageBadges(ref int n)
        {
            foreach (var p in places)
            {
                var def = config.places[p.spot.index];
                bool next = !Farm.Restored(def.id) && config.places.TakeWhile(d => d != def).All(d => Farm.Restored(d.id));
                var at = OnScreen(p.transform.position + Vector3.up * p.spot.badgeHeight);
                bool open = next && Farm.PlaceOpen(def);
                hud.Badge(n++, at, open ? hud.hammerIcon : null, next && !open && def.level - Farm.State.level is > 0 and <= 4 ? $"مستوى {def.level}" : "", open && Farm.CanRestore(def));
            }
            bool grow = Farm.NextHouse is { } h && h.level <= Farm.State.level && h.price <= Farm.State.coins;
            hud.Badge(n++, OnScreen(house.transform.position + Vector3.up * 4.2f), grow ? hud.hammerIcon : null, "", grow);
        }

        void SiteBadge(int index, Spot spot, SiteStatus status, int level, int price, Texture2D product, string working)
        {
            var at = OnScreen(spot.transform.position + Vector3.up * spot.badgeHeight);
            switch (status)
            {
                case SiteStatus.Locked: hud.Badge(index, at, null, level - Farm.State.level > 4 ? "" : $"مستوى {level}", false); break;
                case SiteStatus.ForSale: hud.Badge(index, at, hud.coinIcon, price.ToString(), false); break;
                case SiteStatus.Ready: hud.Badge(index, at, product, "", true); break;
                default: hud.Badge(index, at, null, working, false); break;
            }
        }

        void HandleZoom()
        {
            if (hud.PanelOpen || rig.InMoment || hud.Talking) return;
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
            // A quick tap can begin and end inside one frame.
            bool tapped = pointer != null && pointer.press.wasPressedThisFrame;
            bool pressed = tapped || pointer != null && pointer.press.isPressed;
            bool began = pressed && (tapped || !wasPressed);
            wasPressed = pressed;
            if (!pressed) { drag = Drag.None; return; }

            Vector2 pos = pointer.position.ReadValue();
            var previous = lastPos;
            lastPos = pos;
            if (rig.InIntro) { if (began) rig.SkipIntro(); return; }
            if (playing != null) { if (began && playing.lines == null) EndScene(); return; }
            if (rideShown) { rideSkipped |= began && !hud.Talking && hud.curtain == 0; return; }
            if (rig.InMoment || hud.Talking) { drag = Drag.None; return; }
            if (yard.Open) { ArrangePointer(pos, previous, began); return; }
            if (pinch > 0) { drag = Drag.None; return; }
            if (drag == Drag.Pan) { if (pos != previous) rig.Pan(previous, pos); return; }
            if (began && hud.IsOverUi(pos)) return;
            if (!began && drag == Drag.None) return;
            if (!Physics.Raycast(cam.ScreenPointToRay(pos), out var hit) || (began && !hit.collider.GetComponentInParent<Spot>() && !hit.collider.GetComponentInParent<PlotView>()))
            {
                if (began) drag = Drag.Pan;
                return;
            }

            var spot = hit.collider.GetComponentInParent<Spot>();
            // Animals live inside the box of their workshop.
            if (began && spot && spot.kind == Spot.Kind.Workshop)
                foreach (var inside in Physics.RaycastAll(cam.ScreenPointToRay(pos)))
                    if (inside.collider.TryGetComponent<Spot>(out var beast) && (beast.kind is Spot.Kind.Donkey or Spot.Kind.Pet || beast.kind == Spot.Kind.Animal && beast.index == spot.index)) { spot = beast; break; }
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
                drag = hud.Spreading && status == PlotStatus.Growing ? Drag.Feed : status == PlotStatus.Empty ? Drag.Plant : status == PlotStatus.Ripe ? Drag.Harvest : Farm.State.water > 0 && !Farm.State.plots[plot.index].watered ? Drag.Water : Drag.None;
                if (status == PlotStatus.Growing && drag == Drag.None)
                    Float(plot.transform, $"باقي {Hud.Lasting(Farm.SecondsLeft(plot.index))}");
            }

            if (drag == Drag.Feed && status == PlotStatus.Growing)
            {
                if (Farm.Enrich(plot.index))
                {
                    juice.Plant(plot.transform.position);
                    Changed(plot.transform, "غلّة مضاعفة!");
                }
                else if (began) Float(plot.transform, Farm.State.manure == 0 ? "أطعم الدجاج والغنم، وبيجيك سماد" : "عليه سماد");
                return;
            }

            if (drag == Drag.Plant && status == PlotStatus.Empty)
            {
                int cost = Farm.SeedCost(hud.Seed);
                if (Farm.Plant(plot.index, hud.Seed))
                {
                    juice.Plant(plot.transform.position);
                    Changed(plot.transform, cost > 0 ? $"-{cost} ذهب" : "بذور هدية من الجيران");
                }
                else if (began) Refuse(plot.transform, "الذهب ما بكفي");
            }
            else if (drag == Drag.Water && Farm.Water(plot.index))
            {
                juice.Water(plot.transform.position);
                Save();
            }
            else if (drag == Drag.Harvest && status == PlotStatus.Ripe && Farm.Room < (Farm.State.plots[plot.index].rich ? 2 : 1))
            {
                if (began) Full(plot.transform);
            }
            else if (drag == Drag.Harvest && Farm.Harvest(plot.index) is { } got)
            {
                juice.Harvest(plot.transform.position);
                hud.FlyItem(ToScreen(plot.transform), got.id, got.count);
                bool gold = got.id.StartsWith("gold_");
                rig.Kick(gold ? 1 : 0.5f);
                if (gold) juice.Golden(plot.transform.position);
                Changed(plot.transform, $"+{got.count} {config.Item(got.id).displayName}");
            }
        }

        void Tap(Spot spot)
        {
            switch (spot.kind)
            {
                case Spot.Kind.Stall: hud.OpenStorage(); break;
                case Spot.Kind.OrderBoard: hud.OpenOrders(); break;
                case Spot.Kind.Customer: hud.OpenOrders(new LineDef(spot.who, FarmStory.Saying(spot.who, juice.day.NightAmount, juice.day.time < 0.2f, Farm))); break;
                case Spot.Kind.Place: TapPlace(spot); break;
                case Spot.Kind.Home: TapHome(spot); break;
                case Spot.Kind.House: hud.OpenHouse(); break;
                case Spot.Kind.Person: TapPerson(spot); break;
                case Spot.Kind.Animal: TapAnimal(spot); break;
                case Spot.Kind.Donkey: TapDonkey(); break;
                case Spot.Kind.Bus: TapBus(); break;
                case Spot.Kind.Market: TapMarket(); break;
                case Spot.Kind.Cannon: TapCannon(); break;
                case Spot.Kind.Pet: TapPet(spot); break;
                case Spot.Kind.Tree: TapTree(spot); break;
                case Spot.Kind.Workshop: TapWorkshop(spot); break;
                case Spot.Kind.Well: TapWell(); break;
                case Spot.Kind.Land: TapLand(spot); break;
            }
        }

        void TapWell()
        {
            var at = well.transform;
            if (Farm.State.level < config.waterLevel) Refuse(at, $"السقاية بتفتح بمستوى {config.waterLevel}");
            else if (!Farm.FillCan()) Float(at, "المرشّة مليانة، اسحب على الزرع");
            else { juice.Water(at.position + Vector3.up); Changed(at, "تعبّت المرشّة"); }
        }

        void TapLand(Spot spot)
        {
            var land = config.lands[spot.index];
            if (Farm.LandStatus(land) == SiteStatus.Locked) Refuse(spot.transform, $"الأرض بتفتح بمستوى {land.level}");
            else if (Confirmed(spot, land.price) && Farm.BuyLand(land)) { Bought(spot.transform, "مبروك الأرض!"); Show(spot.transform.position, 5, "الأرض صارت إلك!"); }
        }

        void Full(Transform at) => Refuse(at, "المخزن مليان، بيع أو وسّعه");

        void Upgrade(int index)
        {
            var shop = Farm.Workshops[index];
            if (!shop.Upgrade()) return;
            var view = workshops.First(w => w.spot.index == index);
            Bought(view.transform, $"{shop.Def.title}: درجة {shop.Data.tier + 1}");
        }

        void TapTree(Spot spot)
        {
            var at = spot.transform;
            var def = config.trees[spot.index];
            switch (Farm.TreeStatus(spot.index))
            {
                case SiteStatus.Locked: Refuse(at, $"{def.displayName} بيفتح بمستوى {def.level}"); break;
                case SiteStatus.ForSale:
                    if (Confirmed(spot, def.price) && Farm.BuyTree(spot.index)) Bought(at, "مبروك الشجرة!");
                    break;
                case SiteStatus.Busy: Float(at, $"باقي {Hud.Lasting(Farm.TreeSecondsLeft(spot.index))}"); break;
                case SiteStatus.Ready:
                    var got = Farm.PickTree(spot.index);
                    if (got == null) { Full(at); break; }
                    trees.First(t => t.spot == spot).Shake();
                    if (def.itemId == "olive") juice.Olives(at.position + Vector3.up * 1.7f);
                    Gained(at, got.id, got.count);
                    break;
            }
        }

        void TapWorkshop(Spot spot)
        {
            var shop = Farm.Workshops[spot.index];
            var at = spot.transform;
            switch (shop.Status)
            {
                case SiteStatus.Locked: Refuse(at, $"{shop.Def.title}: مستوى {shop.Def.level}"); break;
                case SiteStatus.ForSale:
                    if (Confirmed(spot, shop.Def.price) && shop.Buy()) Bought(at, $"مبروك {shop.Def.title}!");
                    break;
                case SiteStatus.Ready: Collect(workshops.First(w => w.spot == spot)); break;
                default: hud.OpenWorkshop(spot.index); break;
            }
        }

        /// <summary>The back button of Android phones, Escape elsewhere: closes the window, then leaves the game waiting.</summary>
        void Back()
        {
            if (hud.PanelOpen) { hud.ClosePanel(); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            Save();
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call<bool>("moveTaskToBack", true);
#endif
        }

        void Load(int index, string output)
        {
            var shop = Farm.Workshops[index];
            if (!shop.Start(shop.Recipe(output))) return;
            juice.Plant(workshops.First(w => w.spot.index == index).transform.position + Vector3.up);
            Save();
        }

        void Collect(WorkshopView view)
        {
            var all = Farm.Workshops[view.spot.index].Collect();
            if (all.Count == 0) Full(view.transform);
            foreach (var got in all) Gained(view.transform, got.id, got.count);
            if (all.Count > 0) { FirstOf(view, all[0].id); if (scenes.Count > 0) hud.ClosePanel(); }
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

        void Deliver(int slot)
        {
            int pay = Farm.State.orders[slot].coins;
            if (Farm.Deliver(slot)) Earned(pay);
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
            quietUntil = Time.time + 3.6f;
            var opened = config.UnlocksAt(level);
            string news = opened.Length > 0 ? "انفتح: " + string.Join("، ", opened) : "أهل القرية فخورين فيك";
            hud.LevelUp(level, $"{news}  +{config.levelCoins * level} ذهب");
        }

        void OnGoal(GoalDef goal)
        {
            juice.Goal();
            hud.Notice(hud.Face("jiddo"), "عفارم عليك!", $"هدية جدّك: {goal.coins} ذهب");
            if (goal.guide) jiddo.Cheer();
        }

        void Restart()
        {
            resetting = true;
            SaveFile.Delete();
            SceneManager.LoadScene(0);
        }

        void Save()
        {
            if (resetting) return;
            Farm.State.lastSeenMs = Farm.Now;
            SaveFile.Write(Farm.State);
            hud.Refresh();
        }

        void OnApplicationPause(bool paused) { if (paused && Farm != null) Save(); }
        void OnApplicationQuit() { if (Farm != null) Save(); }

        void Changed(Transform at, string message)
        {
            Save();
            Float(at, message);
        }

        void Float(Transform at, string message) =>
            hud.FloatText(ToScreen(at), message);

        Vector2 OnScreen(Vector3 world) => cam.WorldToScreenPoint(world);
        Vector2 ToScreen(Transform at) => OnScreen(at.position + Vector3.up * 1.2f);
    }
}
