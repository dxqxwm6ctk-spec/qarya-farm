using System;
using System.Linq;

namespace Qarya
{
    /// <summary>The village: ruins, story, friends, old photos, the family house and decorations.</summary>
    public partial class FarmLogic
    {
        /// <summary>A customer reached a new heart: who, and the heart from 1.</summary>
        public event Action<CustomerDef, int> Befriended;
        public event Action<PhotoDef> PhotoFound;

        // ---------- ruins ----------

        public int PlaceStep(PlaceDef place) => CounterOf($"place:{place.id}");
        public bool Restored(string id) => config.Place(id) is { } p && PlaceStep(p) >= p.steps.Length;

        /// <summary>Ruins are repaired one after the other, as the story tells it.</summary>
        public bool PlaceOpen(PlaceDef place) =>
            State.level >= place.level && config.places.TakeWhile(p => p != place).All(p => Restored(p.id));

        public bool CanRestore(PlaceDef place) => PlaceOpen(place) && !Restored(place.id) && Has(place.steps[PlaceStep(place)]);
        bool Has(StepDef step) => State.coins >= step.coins && step.items.All(i => StockOf(i.id) >= i.count);

        /// <summary>Does the next step of the repair.</summary>
        public bool Restore(PlaceDef place)
        {
            if (!CanRestore(place)) return false;
            var step = place.steps[PlaceStep(place)];
            Pay(step.coins);
            foreach (var i in step.items) AddStock(i.id, -i.count);
            Count($"place:{place.id}");
            Count("repair");
            if (Restored(place.id)) Count("restored");
            return true;
        }

        public int WaterMax => config.waterPerFill + (Restored("spring") ? 4 : 0);
        public int PriceOf(ItemDef item) => (int)Math.Ceiling(Math.Round(item.sellPrice * (Restored("shop") ? 1.1 : 1) * (config.Crop(item.id) is { } crop && InSeason(crop) ? config.seasonPrice : 1), 3));

        // ---------- story ----------

        /// <summary>The first chapter that has not ended, once its level is reached.</summary>
        public ChapterDef Chapter => config.chapters.FirstOrDefault(c => !Did($"chapter:{c.id}")) is { } c && c.level <= State.level ? c : null;
        public bool ChapterReady(ChapterDef c) => c.about == "house" ? NextHouse == null : Restored(c.about);

        public void EndChapter(ChapterDef c)
        {
            if (!Once($"chapter:{c.id}")) return;
            Count("chapter");
            Earn(c.coins);
        }

        // ---------- friends ----------

        public int FriendPoints(CustomerDef who) => CounterOf($"friend:{who.id}");
        public int Hearts(CustomerDef who) => config.friendSteps.Count(s => FriendPoints(who) >= s);
        public bool Knows(RecipeDef recipe) => recipe.level <= State.level && (recipe.feast == Feast.None || recipe.feast == Feast) && (recipe.friend == "" || Did($"recipe:{recipe.output}"));

        void Befriend(CustomerDef who, int points)
        {
            int before = Hearts(who);
            Count($"friend:{who.id}", points);
            for (int heart = before + 1; heart <= Hearts(who); heart++)
            {
                Count("heart");
                var gift = who.gifts[heart - 1].Split(':');
                switch (gift[0])
                {
                    case "coins": Earn(int.Parse(gift[1])); break;
                    case "decor": State.decor.Add(new DecorData { id = gift[1], stored = true }); break;
                    case "recipe": Once($"recipe:{gift[1]}"); break;
                }
                Befriended?.Invoke(who, heart);
            }
        }

        // ---------- old photos ----------

        public bool Found(PhotoDef photo) => Did($"photo:{photo.id}");

        void FindPhotos()
        {
            // One at a time, so every picture gets its moment.
            var photo = config.photos.FirstOrDefault(p => !Found(p) && CounterOf(p.counter) >= p.target);
            if (photo == null) return;
            Once($"photo:{photo.id}");
            Count("photo");
            PhotoFound?.Invoke(photo);
        }

        // ---------- house ----------

        public HouseDef NextHouse => State.house + 1 < config.house.Length ? config.house[State.house + 1] : null;

        public bool GrowHouse()
        {
            if (NextHouse == null || State.level < NextHouse.level || !Pay(NextHouse.price)) return false;
            State.house++;
            Count("house");
            return true;
        }

        public void PaintDoors(int colour) { State.doors = colour; MarkChanged(); }

        // ---------- decorations ----------

        /// <summary>What the house and everything on the ground add up to.</summary>
        public int Beauty => (config.house.Length > 0 ? config.house[State.house].beauty : 0) + State.decor.Where(d => !d.stored).Sum(d => config.Decor(d.id).beauty);
        /// <summary>Percent that orders pay more. A pretty farm draws generous people.</summary>
        public int BeautyBonus => Math.Min(20, Beauty / 8);

        public int Stored(string id) => State.decor.Count(d => d.stored && d.id == id);

        /// <summary>True when a piece can be put down: stored, paid for, or made from goods.</summary>
        public bool CanTake(DecorDef def) => Stored(def.id) > 0 || State.level >= def.level && (def.item != "" ? StockOf(def.item) > 0 : State.coins >= def.price);

        /// <summary>Puts a piece down: a stored one if there is any, else a new one is bought.</summary>
        public DecorData PlaceDecor(DecorDef def, float x, float z, int turn)
        {
            var piece = State.decor.Find(d => d.stored && d.id == def.id);
            if (piece == null)
            {
                if (!CanTake(def) || def.item == "" && !Pay(def.price)) return null;
                if (def.item != "") AddStock(def.item, -1);
                State.decor.Add(piece = new DecorData { id = def.id });
                Count("decor");
            }
            piece.stored = false;
            MoveDecor(piece, x, z, turn);
            return piece;
        }

        public void MoveDecor(DecorData piece, float x, float z, int turn)
        {
            piece.x = x; piece.z = z; piece.turn = turn;
            MarkChanged();
        }

        public void StoreDecor(DecorData piece) { piece.stored = true; MarkChanged(); }

        /// <summary>True when no other piece stands there. The ground itself is judged by the scene.</summary>
        public bool DecorFits(DecorDef def, float x, float z, DecorData except = null) => State.decor.All(d =>
        {
            if (d.stored || d == except) return true;
            float room = (def.radius + config.Decor(d.id).radius) * 0.85f, dx = d.x - x, dz = d.z - z;
            return dx * dx + dz * dz >= room * room;
        });
    }
}
