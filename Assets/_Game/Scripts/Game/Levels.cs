using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    public enum Kind { None, Half, Dish, Bread, Tea, Cheese, Special }
    public enum DishKind { None, Foul, Taameya, Eggplant, Pickle, Salad, Eggs }
    public enum Occasion { None, MorningRush, Bus, Charity, Ramadan, Workshop }
    public enum Visitor { None, Gift, Driver }
    public enum PlayVariant { Story, Endless, Rush }
    /// <summary>What a day asks for: money, dishes handed over, or customers served while they are still happy.</summary>
    public enum Aim { Coins, Dishes, Likes }
    /// <summary>What must not happen on a day; the day ends if it does.</summary>
    public enum Rule { None, NoBurn, NoBin, NoLoss }
    [System.Flags]
    public enum Topping { None = 0, Tahini = 1, Shatta = 2, Zeit = 4, Lettuce = 8, Tomato = 16 }

    /// <summary>Sandwich fillings, as bit flags: the order they went in does not matter.</summary>
    public static class Fill
    {
        public const int Foul = 1, Egg = 2, Taameya = 4, Fries = 8;
        public static readonly int[] All = { Foul, Egg, Taameya, Fries };
        public static readonly string[] Names = { "foul", "egg", "taameya", "fries" };
        public static int Count(int fills) { int n = 0; for (int i = 0; i < 4; i++) if ((fills & All[i]) != 0) n++; return n; }
    }

    public static class GameModes
    {
        public static int Stars(PlayVariant variant, int served)
        {
            if (variant == PlayVariant.Rush) return served >= 12 ? 3 : served >= 8 ? 2 : served >= 5 ? 1 : 0;
            if (variant == PlayVariant.Endless) return served >= 20 ? 3 : served >= 10 ? 2 : served >= 5 ? 1 : 0;
            return 0;
        }
        public static int Wave(float elapsed) => Mathf.Clamp(1 + Mathf.FloorToInt(elapsed / 20f), 1, 3);
        public static float RushGap(float elapsed) => Wave(elapsed) == 1 ? 1.4f : Wave(elapsed) == 2 ? .75f : .3f;
        public static bool Finished(PlayVariant variant, int missed, float remaining)
            => variant == PlayVariant.Endless ? missed >= 3 : variant == PlayVariant.Rush && remaining <= 0f;
    }

    /// <summary>The featured food rotates in the same order and on the same days as the original game.</summary>
    public static class Specials
    {
        public static readonly string[] Keys = { "aubergine", "cheese", "pickles", "mint", "oilbeans",
            "shakshuka", "stuffed", "moussaka", "alex", "sahlab" };
        public static string AtDay(int day)
        {
            if (day < 25 || day > LevelDef.Total) return null;
            return Keys[day >= 49 ? 8 + (day - 49) / 4 : (day - 25) / 3];
        }

        public static string Base(string key)
        {
            switch (key)
            {
                case "aubergine": case "cheese": return "loaf";
                case "mint": case "sahlab": return "tea";
                case "oilbeans": case "alex": return "bowl";
                case "shakshuka": return "egg";
                case "stuffed": return "falafel";
                case "pickles": case "moussaka": return "";
                default: return null;
            }
        }

        public static bool Accepts(string key, Item plate)
        {
            switch (Base(key))
            {
                case "": return plate == null;
                case "loaf": return plate != null && plate.kind == Kind.Half && plate.fills == 0;
                case "bowl": return plate != null && plate.kind == Kind.Dish && plate.dish == DishKind.Foul && plate.top == Topping.None;
                case "egg": return plate != null && plate.kind == Kind.Dish && plate.dish == DishKind.Eggs && plate.eggs == 1;
                case "falafel": return plate != null && plate.kind == Kind.Half && plate.fills == Fill.Taameya && plate.top == Topping.None;
                default: return false;
            }
        }
    }

    /// <summary>A separate kettle may finish early and transfers only when the main kettle is empty and idle.</summary>
    public sealed class ReserveKettle
    {
        public float Remaining { get; private set; }
        public bool Full { get; private set; }
        public bool Start(float seconds)
        {
            if (Full || Remaining > 0f || seconds <= 0f) return false;
            Remaining = seconds;
            return true;
        }
        public bool Tick(float dt)
        {
            if (Remaining <= 0f || dt <= 0f) return false;
            Remaining = Mathf.Max(0f, Remaining - dt);
            if (Remaining > 0f) return false;
            Full = true;
            return true;
        }
        public bool Transfer(ref int cups, float mainHeat, int capacity)
        {
            if (!Full || cups > 0 || mainHeat > 0f || capacity <= 0) return false;
            cups = capacity;
            Full = false;
            return true;
        }
    }

    /// <summary>Weekly challenge and cart finishes, matching the web game's Saturday-based rotation.</summary>
    public static class Weekly
    {
        static readonly System.DateTime Epoch = new System.DateTime(2025, 1, 4);
        internal static System.DateTime? TodayOverride;
        public static int Week => Mathf.FloorToInt((float)(((TodayOverride ?? System.DateTime.Now).Date - Epoch).TotalDays / 7d));
        public static int Challenge => (Week % 4 + 4) % 4;
        public static readonly int[] Goals = { 35, 15, 3, 9 };
        static readonly int[] StarsRequired = { 0, 0, 6, 18, 40 };
        public static int Progress => PlayerPrefs.GetInt("maeda.weekly.week", int.MinValue) == Week
            ? Mathf.Clamp(PlayerPrefs.GetInt("maeda.weekly.count", 0), 0, Goals[Challenge]) : 0;
        public static bool Prize(int id) => id >= 0 && id < 4 && PlayerPrefs.GetInt("maeda.weekly.prize." + id, 0) == 1;
        public static int Finish
        {
            get { int finish = PlayerPrefs.GetInt("maeda.cart.finish", 0); return CanWear(finish) ? finish : 0; }
        }
        public static bool CanWear(int finish)
        {
            if (finish < 0 || finish > 8) return false;
            return finish < 5 ? Save.TotalStars >= StarsRequired[finish] : Prize(finish - 5);
        }
        public static bool Wear(int finish)
        {
            if (!CanWear(finish)) return false;
            PlayerPrefs.SetInt("maeda.cart.finish", finish);
            CloudSave.Touch(); PlayerPrefs.Save();
            return true;
        }
        public static int Metric(int challenge, int served, int fast, bool won, int burnt, int stars, PlayVariant variant)
        {
            switch (challenge)
            {
                case 0: return Mathf.Max(0, served);
                case 1: return Mathf.Max(0, fast);
                case 2: return won && burnt == 0 && variant == PlayVariant.Story ? 1 : 0;
                case 3: return variant == PlayVariant.Story ? Mathf.Clamp(stars, 0, 3) : 0;
                default: return 0;
            }
        }
        public static bool Record(int amount)
        {
            if (amount <= 0) return false;
            int week = Week, id = Challenge, before = Progress;
            int after = Mathf.Min(Goals[id], before + amount);
            PlayerPrefs.SetInt("maeda.weekly.week", week);
            PlayerPrefs.SetInt("maeda.weekly.count", after);
            bool earned = before < Goals[id] && after == Goals[id];
            if (earned) PlayerPrefs.SetInt("maeda.weekly.prize." + id, 1);
            CloudSave.Touch(); PlayerPrefs.Save();
            return earned;
        }
        public static void TrackCloud()
        {
            CloudSave.Track("maeda.weekly.week", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.weekly.count", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.cart.finish", CloudSave.Rule.Latest);
            for (int i = 0; i < 4; i++) CloudSave.Track("maeda.weekly.prize." + i, CloudSave.Rule.Max);
        }
    }

    /// <summary>Customer visits and story milestones mirror the web game's local journal.</summary>
    public static class Friends
    {
        public const int Count = 14;
        public static readonly int[] Milestones = { 1, 3, 7 };
        public static int Visits(int id) => id >= 0 && id < Count ? Mathf.Max(0, PlayerPrefs.GetInt("maeda.friend." + id, 0)) : 0;
        public static int Rank(int visits) => visits >= 7 ? 3 : visits >= 3 ? 2 : visits >= 1 ? 1 : 0;
        public static bool StoryOpen(int visits, int story) => story >= 0 && story < Milestones.Length && visits >= Milestones[story];
        /// <summary>Visits still to go before the next story, 0 once all three are open: the web's friendship().left.</summary>
        public static int Left(int visits)
        {
            int rank = Rank(visits);
            return rank >= Milestones.Length ? 0 : Mathf.Max(0, Milestones[rank] - visits);
        }
        public static void RecordVisit(int id)
        {
            if (id < 0 || id >= Count) return;
            string key = "maeda.friend." + id;
            PlayerPrefs.SetInt(key, Mathf.Min(999999, Visits(id) + 1));
            CloudSave.Touch();
            PlayerPrefs.Save();
        }
    }

    /// <summary>Ordered, player-facing ingredients for an order, including its featured-dish step.</summary>
    public static class Recipes
    {
        // Same unlock order as the web recipe book, including each rotating specialty once.
        static readonly string[] BookCodes = { "foul", "fries", "tea", "foulT", "egg", "foulEgg", "bowl", "falafel", "mix", "foulA", "eggs", "eggsA", "friesH", "falafelAH", "foulL", "falafelAL", "foulLT" };
        static readonly int[] BookDays = { 1, 1, 2, 3, 4, 5, 6, 7, 9, 11, 12, 12, 14, 16, 19, 21, 22 };
        public static List<string> Book(int day)
        {
            var result = new List<string>();
            day = Mathf.Clamp(day, 1, LevelDef.Total);
            for (int i = 0; i < BookCodes.Length; i++) if (BookDays[i] <= day) result.Add(BookCodes[i]);
            for (int d = 25; d <= day; d++)
            {
                var special = Specials.AtDay(d);
                if (special != null && !result.Contains("special:" + special)) result.Add("special:" + special);
            }
            return result;
        }
        public static Item BookItem(string code) => code.StartsWith("special:") ? Item.Featured(code.Substring(8)) : LevelDef.Code(code);
        public static string BookName(string code) => code.StartsWith("special:") ? code.Substring(8) : code;
        public static string BookNote(Item item)
        {
            if (item == null) return "bread";
            if (item.kind == Kind.Special) return item.special;
            if (item.kind == Kind.Tea) return "tea";
            if (item.kind == Kind.Dish && item.dish == DishKind.Foul) return "bowl";
            if ((item.kind == Kind.Dish && item.dish == DishKind.Eggs)
                || (item.kind == Kind.Half && (item.fills & Fill.Egg) != 0)) return "egg";
            if (item.kind == Kind.Half && (item.fills & (Fill.Fries | Fill.Taameya)) != 0) return "fried";
            return "bread";
        }
        public static string BaseKey(Item item)
        {
            if (item == null) return null;
            if (item.kind == Kind.Special) return item.special;
            if (item.kind == Kind.Tea) return "tea";
            if (item.kind == Kind.Dish) return item.dish == DishKind.Foul ? "bowl" : item.dish == DishKind.Eggs ? "egg" : null;
            if (item.kind != Kind.Half) return null;
            switch (item.fills)
            {
                case Fill.Foul: return "foul";
                case Fill.Fries: return "fries";
                case Fill.Taameya: return "falafel";
                case Fill.Egg: return "eggs";
                case Fill.Foul | Fill.Taameya: return "mix";
                case Fill.Foul | Fill.Egg: return "foulEgg";
                default: return null;
            }
        }
        public static readonly string[] MasteryKeys = { "foul", "fries", "tea", "egg", "mix", "foulEgg", "eggs", "bowl", "falafel", "aubergine", "cheese", "pickles", "mint", "oilbeans", "shakshuka", "stuffed", "moussaka", "alex", "sahlab" };
        public static int Count(string key) => PlayerPrefs.GetInt("maeda.mastery." + key, 0);
        public static int Rank(int count) => count >= 50 ? 3 : count >= 20 ? 2 : count >= 5 ? 1 : 0;
        public static int Target(int count) => count >= 20 ? 50 : count >= 5 ? 20 : 5;
        // Once mastery is complete the web book shows the real lifetime count,
        // rather than clamping it to the final threshold.
        public static string Progress(int count) => Rank(count) == 3 ? count.ToString() : count + "/" + Target(count);
        public static void Record(Item item)
        {
            string key = BaseKey(item);
            if (key == null) return;
            string pref = "maeda.mastery." + key;
            PlayerPrefs.SetInt(pref, Mathf.Min(999999, PlayerPrefs.GetInt(pref, 0) + 1));
            CloudSave.Touch();
            PlayerPrefs.Save();
        }

        public static List<string> Steps(Item item)
        {
            var steps = new List<string>();
            if (item == null) return steps;
            if (item.kind == Kind.Special)
            {
                switch (Specials.Base(item.special))
                {
                    case "loaf": steps.Add("bread"); break;
                    case "tea": steps.Add("tea"); break;
                    case "bowl": steps.Add("plate"); steps.Add("foul"); break;
                    case "egg": steps.Add("plate"); steps.Add("egg"); break;
                    case "falafel": steps.Add("bread"); steps.Add("falafel"); break;
                    case "": steps.Add("plate"); break;
                }
                steps.Add("special:" + item.special);
                return steps;
            }
            if (item.kind == Kind.Tea) { steps.Add("tea"); steps.Add("pour"); return steps; }
            if (item.kind == Kind.Bread) { steps.Add("bread"); return steps; }
            if (item.kind == Kind.Cheese) { steps.Add("plate"); steps.Add("cheese"); return steps; }
            if (item.kind == Kind.Half)
            {
                steps.Add("bread");
                if ((item.fills & Fill.Foul) != 0) steps.Add("foul");
                if ((item.fills & Fill.Fries) != 0) steps.Add("fries");
                if ((item.fills & Fill.Egg) != 0) steps.Add("egg");
                if ((item.fills & Fill.Taameya) != 0) steps.Add("falafel");
            }
            else if (item.kind == Kind.Dish)
            {
                steps.Add("plate");
                switch (item.dish)
                {
                    case DishKind.Foul: steps.Add("foul"); break;
                    case DishKind.Eggs: steps.Add("egg"); break;
                    case DishKind.Taameya: steps.Add("falafel"); break;
                    case DishKind.Eggplant: steps.Add("eggplant"); break;
                    case DishKind.Pickle: steps.Add("pickle"); break;
                    case DishKind.Salad: steps.Add("salad"); break;
                }
            }
            if ((item.top & Topping.Lettuce) != 0) steps.Add("lettuce");
            if ((item.top & Topping.Tomato) != 0) steps.Add("tomato");
            if ((item.top & Topping.Tahini) != 0) steps.Add("tahini");
            if ((item.top & Topping.Shatta) != 0) steps.Add("shatta");
            if ((item.top & Topping.Zeit) != 0) steps.Add("zeit");
            return steps;
        }

        public static string Art(string step)
        {
            if (step.StartsWith("special:")) return "Special/" + step.Substring(8);
            switch (step)
            {
                case "bread": return "Web/basket";
                case "foul": return "Web/pot";
                case "fries": return "Web/friestwo";
                case "egg": return "Web/eggready";
                case "falafel": return "Web/falafelone";
                case "tomato": return "Web/tomatoes";
                case "lettuce": return "Web/greens";
                case "tahini": return "Web/tahini_art";
                case "shatta": return "Web/chili_art";
                case "tea": return "Web/kettle";
                case "pour": return "Web/tea";
                case "plate": return "Web/plate";
                case "cheese": return "Dishes/cheese";
                case "eggplant": return "Stations/station_eggplant";
                case "pickle": return "Stations/station_pickle";
                case "salad": return "Stations/station_salad";
                case "zeit": return "Stations/station_zeit_har";
                default: return null;
            }
        }
    }

    public static class ShiftEconomy
    {
        public static int Unbanked(int total, int alreadyBanked) => Mathf.Max(0, total - alreadyBanked);
        public static int Tip(float patienceRatio, bool generousRegular)
            => Mathf.CeilToInt(Mathf.Clamp01(patienceRatio) * 5f) + (generousRegular ? 3 : 0);
        // The web game pays when the customer's whole ticket is complete: food, tip, fast service and combo.
        public static int Payout(int paid, float patienceRatio, bool fastEligible, bool generousRegular, int combo)
        {
            float ratio = Mathf.Clamp01(patienceRatio);
            int tip = Tip(ratio, generousRegular);
            int fast = fastEligible && ratio > .87f ? 3 : 0;
            return Mathf.Max(0, paid) + tip + fast + (Mathf.Clamp(combo, 1, 5) - 1) * 2;
        }
    }

    /// <summary>One line of an order, or what sits on a prep plate: a base and its contents.</summary>
    public class Item
    {
        public Kind kind;
        public int fills;            // Half
        public DishKind dish;        // Dish
        public int eggs;             // Dish of whole eggs
        public Topping top;          // Dish of foul
        public int bread;            // Bread: how many whole loaves
        public int tea;              // Tea: how many glasses
        public int cheese;           // Cheese: how many plates of cheese with tomato
        public string special;       // Featured food or drink, keyed as in Specials.Keys

        public static Item Half(int fills) => new Item { kind = Kind.Half, fills = fills };
        public static Item MakeDish(DishKind d, int eggs = 0, Topping t = Topping.None) => new Item { kind = Kind.Dish, dish = d, eggs = eggs, top = t };
        public static Item Loaves(int n) => new Item { kind = Kind.Bread, bread = n };
        public static Item Teas(int n) => new Item { kind = Kind.Tea, tea = n };
        public static Item Cheeses(int n) => new Item { kind = Kind.Cheese, cheese = n };
        public static Item Featured(string key) => new Item { kind = Kind.Special, special = key };

        public bool Same(Item o)
        {
            if (o == null || kind != o.kind) return false;
            switch (kind)
            {
                case Kind.Half: return fills == o.fills && top == o.top;
                case Kind.Dish: return dish == o.dish && top == o.top && (dish != DishKind.Eggs || eggs == o.eggs);
                case Kind.Bread: return true;
                case Kind.Tea: return true;
                case Kind.Cheese: return true;
                case Kind.Special: return special == o.special;
                default: return true;
            }
        }

        public Item Clone() => new Item
        {
            kind = kind, fills = fills, dish = dish, eggs = eggs, top = top, bread = bread, tea = tea, cheese = cheese, special = special,
        };

        /// <summary>Value of one served item, matching the web shift's recipe pricing.</summary>
        public int Price()
        {
            int bits = (int)top, toppings = 0;
            while (bits > 0) { toppings++; bits &= bits - 1; }
            switch (kind)
            {
                case Kind.Half: return (fills == (Fill.Foul | Fill.Taameya) ? 14 : 9) + 2 * toppings;
                case Kind.Dish: return 9 + 2 * toppings;
                case Kind.Tea: return 4 * Mathf.Max(1, tea);
                case Kind.Special: return 9;
                // These multi-portion legacy order types do not occur in the web menu.
                case Kind.Bread: return Mathf.Max(1, bread);
                case Kind.Cheese: return 3 * Mathf.Max(1, cheese);
                default: return 0;
            }
        }

        /// <summary>The sandwich drawn on the prep plate and on order papers.</summary>
        public bool Dress(Topping add)
        {
            if (kind != Kind.Half || fills == 0 || (top & add) != 0) return false;
            if ((fills & Fill.Egg) != 0 && (add & (Topping.Lettuce | Topping.Tomato)) != 0) return false;
            if ((add & ~(Topping.Tahini | Topping.Shatta | Topping.Lettuce | Topping.Tomato)) != 0) return false;
            if (fills == Fill.Egg && add != Topping.Tahini) return false;      // an egg sandwich comes plain or with tahini
            top |= add;
            return true;
        }

        string SandwichKey()
        {
            string key = fills == 0 ? "loaf" : fills == Fill.Foul ? "foul" : fills == Fill.Fries ? "fries"
                : fills == Fill.Taameya ? "falafel" : fills == Fill.Egg ? "eggs" : fills == (Fill.Foul | Fill.Taameya) ? "mix"
                : fills == (Fill.Foul | Fill.Egg) ? "foulEgg" : null;
            if (key == null) return null;
            if ((top & Topping.Tahini) != 0) key += "A";
            if ((top & Topping.Shatta) != 0) key += "H";
            if ((top & Topping.Lettuce) != 0) key += "L";
            if ((top & Topping.Tomato) != 0) key += "T";
            return key;
        }

        public string BookCode()
        {
            if (kind == Kind.Half) return SandwichKey();
            if (kind == Kind.Tea) return "tea";
            if (kind == Kind.Special) return "special:" + special;
            if (kind == Kind.Dish && dish == DishKind.Foul) return "bowl";
            if (kind == Kind.Dish && dish == DishKind.Eggs) return "egg";
            return null;
        }

        public string HalfSprite()
        {
            string key = SandwichKey();
            if (key != null) return "Sandwich/plate_" + key;
            var parts = new List<string>();
            for (int i = 0; i < 4; i++) if ((fills & Fill.All[i]) != 0) parts.Add(Fill.Names[i]);
            return "Food/half_" + string.Join("_", parts);
        }

        /// <summary>The big order card a customer holds up: the food alone on a tinted card, no plate.</summary>
        public string OrderSprite()
        {
            switch (kind)
            {
                case Kind.Half:
                    string key = SandwichKey();
                    return key == null ? "Food/order_" + HalfSprite().Substring("Food/".Length) : "Sandwich/ticket_" + key;
                case Kind.Tea: return "Food/order_tea";
                case Kind.Cheese: return "Food/order_cheese";
                case Kind.Bread: return "Food/order_bread";
                case Kind.Special: return "Special/" + special;
                default: return DishSprite("order");
            }
        }

        // The receipt draws sauce bottles separately, just like the live ticket. Use the prepared sandwich artwork
        // there so that its sauce layers match the food the player actually assembled.
        public string ReceiptSprite() => kind == Kind.Half && (top & (Topping.Tahini | Topping.Shatta)) != 0
            ? HalfSprite() : OrderSprite();

        /// <summary>prefix "food" for food drawn over a prep plate, "dish" for food on its own small plate (papers).</summary>
        public string DishSprite(string prefix)
        {
            switch (dish)
            {
                case DishKind.Foul: return $"Food/{prefix}_foul" + (top == Topping.Tahini ? "_tahini" : top == Topping.Shatta ? "_shatta" : top == Topping.Zeit ? "_zeit" : "");
                case DishKind.Taameya: return $"Food/{prefix}_taameya";
                case DishKind.Eggplant: return $"Food/{prefix}_eggplant";
                case DishKind.Pickle: return $"Food/{prefix}_pickle";
                case DishKind.Salad: return $"Food/{prefix}_salad";
                case DishKind.Eggs: return $"Food/{prefix}_eggs_{Mathf.Clamp(eggs, 1, 4)}";
                default: return "Food/dish_empty";
            }
        }
    }

    /// <summary>
    /// The ladder of حي الحسين from Docs/gameplay-spec.md: one new thing per step, then practice. The numbers
    /// (patience, cook times, shift length) are first guesses to be tuned on the phone.
    /// </summary>
    public class LevelDef
    {
        public int n;
        public bool rush;
        public int total;             // customers on a day without a clock
        public Aim aim;
        public int target;            // how much of it
        public float clock;           // seconds on a clock day; 0 when the day ends with its last customer
        public Rule rule;
        public int slots;             // customers at the cart at once
        public float patience;        // seconds; 0 = no patience bar (level 1)
        public float spawnGap;        // seconds between one customer leaving and the next arriving
        public int plates;            // prep plates the level gives; the market adds more
        public bool eggs, taameya, bin, dishes, wholeBread, eggDish, fries, eggplantPickle, tahini, shatta, salad;
        public bool tea;              // السيدة زينب: glasses of tea from the kettle
        public bool zeit;             // السيدة زينب from its 5th level: hot chili oil on foul
        public bool cheese;           // العتبة: plates of cheese with tomato
        public string featured;
        public Occasion occasion;
        public Visitor visitor;
        public int hood;              // 0 = حي الحسين, 1 = السيدة زينب

        /// <summary>Days in one neighbourhood, as the web game has them (district = neighborhoods[(day-1)/8]).</summary>
        public const int Count = 8;
        public const int Hoods = 7;
        /// <summary>Every day in the game: 56, eight per neighbourhood. The web game's shape, not the old 72-level ladder.</summary>
        public const int Total = Count * Hoods;

        public static int HoodOf(int n) => (Mathf.Clamp(n, 1, Total) - 1) / Count;
        /// <summary>The level's number inside its neighbourhood (1-24), as the player sees it.</summary>
        public static int Local(int n) => (Mathf.Clamp(n, 1, Total) - 1) % Count + 1;

        public static Occasion OccasionFor(int n)
        {
            switch (n)
            {
                case 26: case 36: return Occasion.MorningRush;
                case 30: case 52: return Occasion.Bus;
                case 32: case 48: return Occasion.Charity;
                case 40: case 56: return Occasion.Ramadan;
                case 44: return Occasion.Workshop;
                default: return Occasion.None;
            }
        }

        /// <summary>
        /// The ladder of days: the aim (c coins, d dishes, l pleased customers) and its number, then a clock in seconds
        /// (@60) and a rule (!burn, !bin, !loss). It climbs the way cooking games do: coins alone while the hands learn
        /// the kitchen, the other two aims one at a time, a rule from day 10, a clock from day 15 on days that teach
        /// nothing new, and both together from day 33. How the numbers were set: Docs/progression.md.
        /// </summary>
        static readonly string[] Days =
        {
            "c50", "c75", "d5", "c80", "c85", "l6", "c95", "d9",
            "c110", "c115 !burn", "l6", "c135", "d13 !loss", "c160 !burn", "c100 @60", "l6",
            "c175 !bin", "d11 @60", "c185", "c195 !burn", "l5 !bin", "d17 !burn", "c120 @65", "c230 !loss",
            "c225", "d15 @70", "l9 !burn", "c270 !bin", "c150 @70", "d20 !loss", "c265", "l9",
            "c180 @60 !burn", "c265 !burn", "d12 @65", "c210 @75", "l10 !burn", "c270 !loss", "d11 @60 !bin", "c275 !burn",
            "l5 @75", "c175 @70 !burn", "d21 !loss", "c155 @70", "l10 !bin", "c280 !burn", "d12 @65 !burn", "c195 !loss",
            "l11", "c190 @75 !bin", "d21 !burn", "c185 @70 !burn", "l11 !loss", "c200 @80 !loss", "d14 @70 !burn", "c200 @90 !burn",
        };

        static void SetGoal(LevelDef d, string text)
        {
            foreach (string part in text.Split(' '))
                switch (part[0])
                {
                    case '@': d.clock = int.Parse(part.Substring(1)); break;
                    case '!': d.rule = part == "!burn" ? Rule.NoBurn : part == "!bin" ? Rule.NoBin : Rule.NoLoss; break;
                    default:
                        d.aim = part[0] == 'c' ? Aim.Coins : part[0] == 'd' ? Aim.Dishes : Aim.Likes;
                        d.target = int.Parse(part.Substring(1)); break;
                }
        }

        static bool TeachesNewThing(int n)
        {
            switch (n)
            {
                case 1: case 2: case 3: case 4: case 5: case 6: case 7: case 9: case 11: case 12:
                case 13: case 14: case 16: case 17: case 19: case 20: case 21: case 22:
                    return true;
                default: return false;
            }
        }

        internal static bool MayHaveRandomVisitor(int n) => n > 10 && !TeachesNewThing(n);
        static Visitor OrdinaryVisitorFor(int n)
            => n == 8 ? Visitor.Gift : n == 10 ? Visitor.Driver
                : MayHaveRandomVisitor(n) ? (Visitor)Random.Range(0, 3) : Visitor.None;

        // Endless suppresses festivals but retains ordinary visitors; the timed rush suppresses both.
        public static LevelDef ForVariant(int n, PlayVariant variant)
        {
            var d = Get(n);
            if (variant == PlayVariant.Story) return d;
            d.rule = Rule.None; d.clock = 0f;
            if (variant == PlayVariant.Rush) d.visitor = Visitor.None;
            else if (d.occasion != Occasion.None) d.visitor = OrdinaryVisitorFor(d.n);
            d.occasion = Occasion.None;
            return d;
        }

        public Visitor VisitorAt(int arrival)
        {
            if (occasion == Occasion.Charity && (arrival == 1 || arrival % 5 == 3)) return Visitor.Gift;
            return arrival == 1 ? visitor : Visitor.None;
        }

        public float ReturnGap(int fed)
        {
            if (occasion == Occasion.MorningRush) return .5f;
            if (occasion == Occasion.Bus && fed < 8) return .25f;
            return spawnGap;
        }

        public static LevelDef Get(int n)
        {
            n = Mathf.Clamp(n, 1, Total);
            var d = new LevelDef { n = n, hood = HoodOf(n) };
            d.featured = Specials.AtDay(n);
            d.occasion = OccasionFor(n);
            d.visitor = d.occasion == Occasion.Charity ? Visitor.Gift
                : d.occasion != Occasion.None ? Visitor.None : OrdinaryVisitorFor(n);
            // a charity order waits for ever, so it belongs to days that end with their last customer
            if (Days[n - 1].Contains("@") && d.visitor == Visitor.Gift) d.visitor = Visitor.Driver;
            d.total = 5 + Mathf.Min(28, n) / 2;
            SetGoal(d, Days[n - 1]);
            // Plenty of time at first, then less of it, never none: the pressure comes from how many wait at once.
            d.patience = Mathf.Max(30f, 48f - n * .6f);
            d.slots = n == 1 ? 2 : n < 10 ? 3 : 4;
            d.plates = 3;
            d.spawnGap = 1.4f;
            d.rush = false;

            // What the day's menu can ask for, from the web's makeMenu(day) pool and its fixed first orders:
            // fries and foul from day 1, egg from day 4, foulEgg from day 5, the foul plate from day 6,
            // falafel from day 7, ful with falafel (mix) from day 9; tahini from day 11 (foulA), chili from day 14 (friesH), tea from day 2.
            d.fries = true;
            d.eggs = n >= 4;
            d.eggDish = n >= 4;
            d.wholeBread = n >= 5;
            d.dishes = n >= 6;
            d.taameya = n >= 7;
            d.tahini = n >= 11;
            d.shatta = n >= 14;
            d.tea = n >= 2;
            d.bin = true;

            // Unity-only things the web's menu has no order for. They stay off rather than being invented into the menu.
            d.salad = false;
            d.eggplantPickle = false;
            d.zeit = false;
            d.cheese = false;
            return d;
        }

        static bool Chance(float p) => Random.value < p;

        int RandomFills()
        {
            var avail = new List<int> { Fill.Foul };
            if (eggs) avail.Add(Fill.Egg);
            if (taameya) avail.Add(Fill.Taameya);
            if (fries) avail.Add(Fill.Fries);
            int maxK = n < 4 ? 1 : n < 12 ? 2 : 3;
            int k = Random.Range(1, Mathf.Min(maxK, avail.Count) + 1);
            int fills = 0;
            for (int i = 0; i < k; i++)
            {
                int pick = avail[Random.Range(0, avail.Count)];
                avail.Remove(pick);
                fills |= pick;
            }
            // the filling a level introduces shows up more often in that level and the one after
            int fresh = (n == 3 || n == 4) ? Fill.Egg : (n == 5 || n == 6) ? Fill.Taameya : (n == 12 || n == 13) ? Fill.Fries : 0;
            if (fresh != 0 && (fills & fresh) == 0 && Chance(0.6f))
            {
                if (Fill.Count(fills) >= maxK) fills &= ~LowestBit(fills);
                fills |= fresh;
            }
            return fills;
        }

        static int LowestBit(int v) => v & -v;

        Item RandomDish()
        {
            var avail = new List<DishKind> { DishKind.Foul };
            if (taameya) avail.Add(DishKind.Taameya);
            if (eggDish) avail.Add(DishKind.Eggs);
            if (eggplantPickle) { avail.Add(DishKind.Eggplant); avail.Add(DishKind.Pickle); }
            if (salad) avail.Add(DishKind.Salad);
            DishKind fresh = n == 10 || n == 11 ? DishKind.Eggs : n == 15 ? DishKind.Eggplant : n == 16 ? DishKind.Pickle
                : n == 20 || n == 21 ? DishKind.Salad : n == 17 || n == 18 || n == 19 ? DishKind.Foul : DishKind.None;
            var kind = fresh != DishKind.None && Chance(0.55f) ? fresh : avail[Random.Range(0, avail.Count)];
            var top = Topping.None;
            if (kind == DishKind.Foul)
            {
                if (zeit && Chance(0.35f)) top = Topping.Zeit;
                else if (shatta && Chance(0.4f)) top = Topping.Shatta;
                else if (tahini && Chance(0.5f)) top = Topping.Tahini;
                if (n == 17 && Chance(0.5f)) top = Topping.Tahini;
                if (n == 18 && Chance(0.5f)) top = Topping.Shatta;
            }
            int eggCount = kind == DishKind.Eggs ? Random.Range(2, n >= 22 ? 5 : 4) : 0;
            return Item.MakeDish(kind, eggCount, top);
        }

        /// <summary>
        /// The web game's own order code: a food plus its dressing letters, e.g. foulA, friesH, falafelAH, bowl, tea.
        /// Mapping recorded in Tools/art/web-day-rules.md.
        /// </summary>
        internal static Item Code(string code)
        {
            string food = code.TrimEnd('A', 'H', 'L', 'T');
            string dress = code.Substring(food.Length);
            Item it;
            switch (food)
            {
                case "foul": it = Item.Half(Fill.Foul); break;
                case "fries": it = Item.Half(Fill.Fries); break;
                case "falafel": it = Item.Half(Fill.Taameya); break;
                case "mix": it = Item.Half(Fill.Foul | Fill.Taameya); break;      // ful and falafel; ful and fries until 0.8.2
                case "foulEgg": it = Item.Half(Fill.Foul | Fill.Egg); break;
                case "eggs": it = Item.Half(Fill.Egg); break;
                case "egg": return Item.MakeDish(DishKind.Eggs, 1);
                case "bowl": return Item.MakeDish(DishKind.Foul);
                case "tea": return Item.Teas(1);
                default: it = Item.Half(Fill.Foul); break;
            }
            if (dress.Contains("A")) it.Dress(Topping.Tahini);
            if (dress.Contains("H")) it.Dress(Topping.Shatta);
            if (dress.Contains("L")) it.Dress(Topping.Lettuce);
            if (dress.Contains("T")) it.Dress(Topping.Tomato);
            return it;
        }

        List<List<Item>> _menu;
        int _menuAt;

        List<List<Item>> Menu()
        {
            var list = new List<List<Item>>();
            void Single(string key) => list.Add(new List<Item> { Code(key) });
            if (n == 1)
            {
                foreach (var c in new[] { "foul", "fries", "foul", "fries", "foul" }) Single(c);
                return list;
            }

            // the pool grows with the day, as the web's does
            var pool = new List<string> { "foul", "fries" };
            if (n >= 4) pool.Add("egg");
            if (n >= 5) pool.Add("foulEgg");
            if (n >= 6) pool.Add("bowl");
            if (n >= 9) pool.Add("mix");
            if (n >= 7) { pool.Add("falafel"); pool.Add("falafel"); }

            if (n >= 12) pool.Add("eggs");

            string first = n == 2 ? "tea" : n == 3 ? "foulT" : n == 4 ? "egg" : n == 5 ? "foulEgg"
                : n == 6 ? "bowl" : n == 7 ? "falafel" : n == 9 ? "mix" : n == 11 ? "foulA" : n == 12 ? "eggs"
                : n == 14 ? "friesH" : n == 16 ? "falafelAH" : n == 19 ? "foulL" : n == 20 ? "friesL"
                : n == 21 ? "falafelAL" : n == 22 ? "foulLT" : n == 23 ? "friesHL" : n == 24 ? "falafelLT" : null;
            if (first != null)
            {
                Single(first);
                if (n == 12) Single("eggsA");
                if (n >= 11) { Single("foul"); Single("fries"); }
            }
            string Pick() => pool[Random.Range(0, pool.Count)];
            int lastHeavy = -3;
            while (list.Count < total)
            {
                // The featured dish leads every fifth ticket, with simple practice orders after the first one.
                if (featured != null && list.Count % 5 == 0) { list.Add(new List<Item> { Item.Featured(featured) }); continue; }
                if (featured != null && list.Count == 1) { Single("foul"); continue; }
                if (featured != null && list.Count == 2) { Single("fries"); continue; }
                string main = Pick();
                bool sandwich = main != "bowl" && main != "egg";
                bool vegAllowed = sandwich && main != "foulEgg" && main != "eggs";
                bool tomato = n >= 3 && vegAllowed && Chance(Mathf.Min(.45f, .1f + n * .016f));
                bool leaf = n >= 19 && vegAllowed && Chance(.24f);
                string veg = leaf ? (n >= 22 && tomato ? "LT" : "L") : tomato ? "T" : "";
                string sauce = "";
                if (n >= 11 && sandwich && (!leaf || n >= 21) && veg.Length < 2 && Chance(.32f))
                {
                    float roll = Random.value;
                    sauce = n >= 16 && veg == "" && roll < .2f ? "AH" : n >= 14 && roll < .55f ? "H" : "A";
                    if (main == "eggs") sauce = "A";
                }
                var order = new List<Item> { Code(main + sauce + veg) };
                int extras = sauce.Length + veg.Length;
                if (extras < 2 && !(leaf && n < 21))
                {
                    string side = n >= 13 && extras == 0 && (Chance(.28f) || list.Count == 0) ? Pick()
                        : Chance(Mathf.Min(.46f, .18f + n * .019f)) ? "tea" : null;
                    bool heavy = side != "tea" || main == "foulEgg" || main == "mix";
                    if (side != null && (!heavy || list.Count - lastHeavy >= 2))
                    {
                        order.Add(Code(side));
                        if (heavy) lastHeavy = list.Count;
                    }
                }
                list.Add(order);
            }
            return list;
        }

        /// <summary>Preview a waiting order without advancing the shift's menu.</summary>
        public Item PreviewOrder(int arrival)
        {
            if (_menu == null) { _menu = Menu(); _menuAt = 0; }
            var visitor = VisitorAt(arrival);
            if (visitor == Visitor.Gift) return Item.Half(Fill.Foul);
            if (visitor == Visitor.Driver) return Item.Half(Fill.Fries);
            int index = Mathf.Clamp(arrival, 0, _menu.Count - 1);
            return _menu[index].Count > 0 ? _menu[index][0].Clone() : null;
        }

        /// <summary>Return independent copies so serving a drink never mutates the menu.</summary>
        public List<Item> RandomOrder()
        {
            if (_menu == null || _menuAt >= _menu.Count) { _menu = Menu(); _menuAt = 0; }
            var it = _menu[_menuAt];
            _menuAt++;
            return it.ConvertAll(line => line.Clone());
        }
    }
}
