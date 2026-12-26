using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Story scenes, special views, the village and arranging decorations.</summary>
    public partial class FarmGame
    {
        public PlaceView[] places;
        public HouseView house;
        public DecorYard yard;
        public Transform[] homes;

        class Scene { public Vector3 at; public float size; public string title; public LineDef[] lines; }

        readonly Queue<Scene> scenes = new Queue<Scene>();
        readonly Queue<Action> later = new Queue<Action>();
        Scene playing;
        float sceneEnds, quietUntil;
        bool linesShown;

        /// <summary>True while a special view plays or waits.</summary>
        public bool InScene => rideShown || playing != null || scenes.Count > 0 || later.Count > 0 || rig.InMoment || hud.Talking;

        void StartVillage()
        {
            Farm.Befriended += OnHeart;
            Farm.PhotoFound += OnPhoto;
            hud.RestoreClicked += Restore;
            hud.GrowHouseClicked += GrowHouse;
            hud.PaintClicked += c => { Farm.PaintDoors(c); juice.Plant(house.transform.position); Save(); };
            hud.DecorToggled += ToggleDecor;
            hud.DecorTaken += def => yard.Take(def, rig.Centre, p =>
            {
                // The shelf covers the lower part of the screen.
                var at = OnScreen(p);
                return at.x > Screen.width * 0.12f && at.x < Screen.width * 0.88f && at.y > Screen.height * 0.4f && at.y < Screen.height * 0.88f;
            });
            hud.DecorTurned += () => { yard.Rotate(); juice.Click(); };
            hud.DecorPut += PutDecor;
            hud.DecorStored += StoreDecor;
        }

        void UpdateVillage()
        {
            foreach (var p in places) p.Refresh(Farm);
            house.Refresh(Farm);
            yard.Refresh(Farm);
            hud.ShowDecor(yard, yard.Held != null ? OnScreen(yard.At + Vector3.up * 0.3f) : default);
            if (!rig.InIntro) { TellStory(); RunScenes(); }
        }

        // ---------- special views ----------

        void Show(Vector3 at, float size, string title, LineDef[] lines = null) =>
            scenes.Enqueue(new Scene { at = at, size = size, title = title, lines = lines });

        void RunScenes()
        {
            bool busy = rideShown || hud.PanelOpen || hud.Talking || drag != Drag.None || yard.Open || !awayShown || Time.time < quietUntil;
            if (playing == null)
            {
                hud.ShowMoment(rig.MomentShare, null);
                if (busy || rig.InMoment) return;
                if (scenes.Count > 0)
                {
                    playing = scenes.Dequeue();
                    sceneEnds = Time.time + (playing.lines == null ? 3 : 1);
                    linesShown = false;
                    rig.BeginMoment(playing.at, playing.size);
                    juice.Moment();
                }
                else if (later.Count > 0) later.Dequeue()();
                return;
            }
            hud.ShowMoment(rig.MomentShare, playing.title);
            if (Time.time < sceneEnds || linesShown) return;
            if (playing.lines == null) { EndScene(); return; }
            linesShown = true;
            hud.Talk(playing.lines, EndScene);
        }

        void EndScene()
        {
            playing = null;
            rig.EndMoment();
        }

        static readonly string[] Order = { "الأول", "الثاني", "الثالث", "الرابع", "الخامس", "السادس", "السابع" };

        void TellStory()
        {
            if (scenes.Count > 0 || playing != null || Farm.Chapter is not { } c) return;
            var at = c.about == "house" ? house.transform.position : places.First(p => config.places[p.spot.index].id == c.about).transform.position;
            float size = c.about == "house" ? 5 : 4;
            if (Farm.Once($"scene:{c.id}")) Show(at, size, $"الفصل {Order[Mathf.Min(Array.IndexOf(config.chapters, c), 6)]}: {c.title}", c.opening);
            else if (Farm.ChapterReady(c))
            {
                Farm.EndChapter(c);
                Show(at, size, c.title, c.ending);
                foreach (var v in juice.villagers) v.Cheer();
            }
            else return;
            Save();
        }

        /// <summary>The first product of a workshop deserves a closer look.</summary>
        void FirstOf(WorkshopView view, string item)
        {
            var shop = Farm.Workshops[view.spot.index];
            if (Farm.Once($"moment:{shop.Def.id}")) Show(view.transform.position, 3.4f, $"أول {config.Item(item).displayName} من {shop.Def.title}!");
        }

        // ---------- friends and photos ----------

        void OnHeart(CustomerDef who, int heart)
        {
            var gift = who.gifts[heart - 1].Split(':');
            string news = gift[0] switch
            {
                "coins" => $"هدية: {gift[1]} ذهب",
                "decor" => $"هدية: {config.Decor(gift[1]).title}، بتلاقيها بالتزيين",
                "recipe" => $"علّمك وصفة: {config.Item(gift[1]).displayName}",
                _ => "حكالك حكاية جديدة"
            };
            hud.Notice(hud.heartIcon, $"{who.name}: قلب {heart} من {config.friendSteps.Length}", news);
            later.Enqueue(() => { juice.Goal(); hud.Talk(new[] { new LineDef(who.id, who.tales[heart - 1]) }); });
        }

        void OnPhoto(PhotoDef photo) => later.Enqueue(() =>
        {
            juice.Photo();
            hud.Talk(new[] { new LineDef("jiddo", photo.text) }, null, photo);
        });

        void TapPerson(Spot spot)
        {
            var who = spot.GetComponent<Person>();
            if (who.human) { Speaks(who, spot.who); return; }
            who.Cheer();
            hud.Talk(new[] { new LineDef(spot.who, FarmStory.Saying(spot.who, juice.day.NightAmount, juice.day.time < 0.2f, Farm)) });
        }

        /// <summary>Somebody with a real face stops, turns to the player and says something, seen from close by.</summary>
        void Speaks(Person who, string name)
        {
            var man = who.human;
            bool rides = man.Seated;
            if (ride.Together && !rides) return;
            var press = Press;
            man.attentive = true;
            // From the side where the player looks from. In the saddle he can only turn his head.
            float behind = press.beast.eulerAngles.y + 180, size = cam.aspect < 1 ? 1.15f : 0.8f;
            var at = man.HeadPosition - Vector3.up * (size * 0.42f + size * 0.13f);
            float yaw = CameraRig.Open(at, size, rides ? behind + Mathf.Clamp(Mathf.DeltaAngle(behind, rig.yaw), -58, 58) : rig.yaw, 6, behind, rides ? 62 : 180);
            if (rides) press.hold = true;
            else who.listen = yaw + 180 - 14;
            rig.BeginMoment(at, size, yaw, 6);
            string line = rides ? FarmStory.RiderSaying() : FarmStory.Saying(name, juice.day.NightAmount, juice.day.time < 0.2f, Farm);
            hud.Talk(new[] { new LineDef(name, line) }, () =>
            {
                man.attentive = false;
                man.talker.Hush();
                juice.Hush();
                who.listen = null;
                if (rides) press.hold = false;
                rig.EndMoment();
            });
        }

        // ---------- repairs ----------

        void TapPlace(Spot spot)
        {
            var place = config.places[spot.index];
            if (place.id == "square" && Farm.Restored("square"))
            {
                // The square belongs to the wedding from then on.
                int feast = Array.FindIndex(config.places, p => p.id == "wedding");
                if (Farm.Restored("wedding")) { Dance(24); return; }
                if (Farm.PlaceOpen(config.places[feast])) { hud.OpenPlace(feast); return; }
            }
            if (Farm.PlaceOpen(place)) hud.OpenPlace(spot.index);
            else Refuse(spot.transform, Farm.State.level < place.level ? $"{place.title}: مستوى {place.level}" : "كمّل الترميم اللي قبله أول");
        }

        void Restore(int index)
        {
            var place = config.places[index];
            if (!Farm.Restore(place)) return;
            var at = places.First(p => p.spot.index == index).transform;
            juice.Build(at.position);
            if (Farm.Restored(place.id)) hud.ClosePanel();
            if (place.id == "wedding" && Farm.Restored(place.id)) party.Begin(45);
            rig.Kick(1);
            Save();
        }

        void GrowHouse()
        {
            if (!Farm.GrowHouse()) return;
            hud.ClosePanel();
            juice.Build(house.transform.position + Vector3.up * 2);
            if (Farm.NextHouse != null) Show(house.transform.position, 5, config.house[Farm.State.house].title);
            Save();
        }

        // ---------- decorations ----------

        bool holdingPiece;

        void ToggleDecor()
        {
            hud.ClosePanel();
            juice.Click();
            if (yard.Open) yard.End(); else yard.Begin();
            Save();
        }

        void PutDecor()
        {
            if (yard.Held == null) return;
            if (!yard.Fits) { juice.Deny(); return; }
            var (def, at) = (yard.Held, yard.At);
            if (yard.Moved != null) Farm.MoveDecor(yard.Moved, at.x, at.z, yard.Turn);
            else if (Farm.PlaceDecor(def, at.x, at.z, yard.Turn) == null) { juice.Deny(); hud.FloatText(OnScreen(at), def.item != "" ? $"بدك {config.Item(def.item).displayName} من النول" : $"بدك {def.price} ذهب"); return; }
            yard.Drop();
            juice.Build(at);
            Save();
        }

        void StoreDecor()
        {
            if (yard.Moved != null) Farm.StoreDecor(yard.Moved);
            yard.Drop();
            juice.Click();
            Save();
        }

        /// <summary>Touches while arranging: drag the piece in the hand, pick up another, or move the view.</summary>
        void ArrangePointer(Vector2 pos, Vector2 previous, bool began)
        {
            var ray = cam.ScreenPointToRay(pos);
            var ground = ray.GetPoint(-ray.origin.y / Mathf.Min(ray.direction.y, -0.05f));
            if (began)
            {
                if (hud.IsOverUi(pos)) { drag = Drag.None; return; }
                holdingPiece = yard.Held != null && Vector3.Distance(ground, yard.At) < yard.Held.radius + 0.9f;
                if (!holdingPiece && yard.Held == null && Physics.Raycast(ray, out var hit) && yard.Under(hit.collider) is { } piece)
                {
                    yard.PickUp(piece);
                    juice.Click();
                    holdingPiece = true;
                }
                drag = holdingPiece ? Drag.Decor : Drag.Pan;
            }
            else if (drag == Drag.Decor && pos != previous) yard.Drag(ground);
            else if (drag == Drag.Pan && pos != previous) rig.Pan(previous, pos);
        }
    }
}
