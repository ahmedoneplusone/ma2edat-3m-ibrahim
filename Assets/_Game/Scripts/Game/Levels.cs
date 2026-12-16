using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    public enum Kind { None, Half, Dish, Bread, Tea, Cheese }
    public enum DishKind { None, Foul, Taameya, Eggplant, Pickle, Salad, Eggs }
    public enum Topping { None, Tahini, Shatta, Zeit }

    /// <summary>Sandwich fillings, as bit flags: the order they went in does not matter.</summary>
    public static class Fill
    {
        public const int Foul = 1, Egg = 2, Taameya = 4, Fries = 8;
        public static readonly int[] All = { Foul, Egg, Taameya, Fries };
        public static readonly string[] Names = { "foul", "egg", "taameya", "fries" };
        public static int Count(int fills) { int n = 0; for (int i = 0; i < 4; i++) if ((fills & All[i]) != 0) n++; return n; }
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

        public static Item Half(int fills) => new Item { kind = Kind.Half, fills = fills };
        public static Item MakeDish(DishKind d, int eggs = 0, Topping t = Topping.None) => new Item { kind = Kind.Dish, dish = d, eggs = eggs, top = t };
        public static Item Loaves(int n) => new Item { kind = Kind.Bread, bread = n };
        public static Item Teas(int n) => new Item { kind = Kind.Tea, tea = n };
        public static Item Cheeses(int n) => new Item { kind = Kind.Cheese, cheese = n };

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
                default: return true;
            }
        }

        public Item Clone() => new Item
        {
            kind = kind, fills = fills, dish = dish, eggs = eggs, top = top, bread = bread, tea = tea, cheese = cheese,
        };

        public int Price()
        {
            switch (kind)
            {
                case Kind.Half: return 3 + Fill.Count(fills);
                case Kind.Dish: return dish == DishKind.Eggs ? 2 * eggs : 4 + (top != Topping.None ? 1 : 0);
                case Kind.Bread: return bread;
                case Kind.Tea: return 2 * tea;
                case Kind.Cheese: return 3 * cheese;
                default: return 0;
            }
        }

        /// <summary>The sandwich drawn on the prep plate and on order papers.</summary>
        public string HalfSprite()
        {
            if (fills == 0) return "Food/half_plain";
            var parts = new List<string>();
            for (int i = 0; i < 4; i++) if ((fills & Fill.All[i]) != 0) parts.Add(Fill.Names[i]);
            return "Food/half_" + string.Join("_", parts);
        }

        /// <summary>The big order card a customer holds up: the food alone on a tinted card, no plate.</summary>
        public string OrderSprite()
        {
            switch (kind)
            {
                case Kind.Half: return "Food/order_" + HalfSprite().Substring("Food/".Length);
                case Kind.Tea: return "Food/order_tea";
                case Kind.Cheese: return "Food/order_cheese";
                case Kind.Bread: return "Food/order_bread";
                default: return DishSprite("order");
            }
        }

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
        public int goal;              // customers to feed before the shift ends
        public int slots;             // customers at the cart at once
        public float patience;        // seconds; 0 = no patience bar (level 1)
        public float time;            // shift length in seconds
        public float spawnGap;        // seconds between one customer leaving and the next arriving
        public int plates;            // prep plates the level gives; the market adds more
        public bool eggs, taameya, bin, dishes, wholeBread, eggDish, fries, eggplantPickle, tahini, shatta, salad;
        public bool tea;              // السيدة زينب: glasses of tea from the kettle
        public bool zeit;             // السيدة زينب from its 5th level: hot chili oil on foul
        public bool cheese;           // العتبة: plates of cheese with tomato
        public int hood;              // 0 = حي الحسين, 1 = السيدة زينب

        /// <summary>Days in one neighbourhood, as the web game has them (district = neighborhoods[(day-1)/8]).</summary>
        public const int Count = 8;
        public const int Hoods = 7;
        /// <summary>Every day in the game: 56, eight per neighbourhood. The web game's shape, not the old 72-level ladder.</summary>
        public const int Total = Count * Hoods;

        public static int HoodOf(int n) => (Mathf.Clamp(n, 1, Total) - 1) / Count;
        /// <summary>The level's number inside its neighbourhood (1-24), as the player sees it.</summary>
        public static int Local(int n) => (Mathf.Clamp(n, 1, Total) - 1) % Count + 1;

        public static LevelDef Get(int n)
        {
            // The web game's own day numbers, from src/game.ts rules(day), recorded in Tools/art/web-day-rules.md:
            //   total = 5 + floor(min(21, day) / 3.5); goal = total - (day < 4 ? 1 : 2)
            //   seconds = day 1 ? 90 : round(78 + min(day, 56) * 1.3); patience = max(30, 38 - day * 0.3)
            n = Mathf.Clamp(n, 1, Total);
            int total = 5 + Mathf.FloorToInt(Mathf.Min(21, n) / 3.5f);
            var d = new LevelDef { n = n, hood = HoodOf(n) };
            d.goal = total - (n < 4 ? 1 : 2);
            d.time = n == 1 ? 90f : Mathf.Round(78f + Mathf.Min(n, 56) * 1.3f);
            d.patience = Mathf.Max(30f, 38f - n * 0.3f);
            d.slots = n <= 2 ? 2 : 3;
            d.plates = 3;
            d.spawnGap = Mathf.Max(1.2f, 3.2f - n * 0.04f);
            d.rush = false;

            // What the day's menu can ask for, from the web's makeMenu(day) pool and its fixed first orders:
            // fries and foul from day 1, egg from day 4, mix from day 5, foulEgg from day 6, the foul plate from day 7,
            // falafel from day 9; tahini from day 11 (foulA), chili from day 14 (friesH), tea from day 2.
            d.fries = true;
            d.eggs = n >= 4;
            d.eggDish = n >= 4;
            d.wholeBread = n >= 5;
            d.dishes = n >= 7;
            d.taameya = n >= 9;
            d.tahini = n >= 11;
            d.shatta = n >= 14;
            d.tea = n >= 2;
            d.bin = true;

            // Unity-only things the web's menu has no order for. They stay off rather than being invented into the menu.
            d.salad = false;             // the web's lettuce and tomato dressings have no station in this build yet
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
        static Item Code(string code)
        {
            string food = code.TrimEnd('A', 'H', 'L', 'T');
            string dress = code.Substring(food.Length);
            Item it;
            switch (food)
            {
                case "foul": it = Item.Half(Fill.Foul); break;
                case "fries": it = Item.Half(Fill.Fries); break;
                case "falafel": it = Item.Half(Fill.Taameya); break;
                case "mix": it = Item.Half(Fill.Foul | Fill.Fries); break;
                case "foulEgg": it = Item.Half(Fill.Foul | Fill.Egg); break;
                case "egg": return Item.MakeDish(DishKind.Eggs, 1);
                case "bowl": return Item.MakeDish(DishKind.Foul);
                case "tea": return Item.Teas(1);
                default: it = Item.Half(Fill.Foul); break;
            }
            // A = tahini, H = chili. L (lettuce) and T (tomato) have no station in this build yet, so an order that
            // asks for them still asks, and the station is reported missing rather than the dressing being dropped.
            if (dress.IndexOf('A') >= 0) it.top = Topping.Tahini;
            else if (dress.IndexOf('H') >= 0) it.top = Topping.Shatta;
            return it;
        }

        List<Item> _menu;
        int _menuAt;

        /// <summary>The day's order list, built the way the web's makeMenu(day) builds it.</summary>
        public List<Item> Menu()
        {
            var list = new List<Item>();
            if (n == 1)
            {
                foreach (var c in new[] { "foul", "fries", "foul", "fries", "foul" }) list.Add(Code(c));
                return list;
            }

            // the pool grows with the day, as the web's does
            var pool = new List<string> { "foul", "fries" };
            if (n >= 4) pool.Add("egg");
            if (n >= 5) pool.Add("mix");
            if (n >= 6) pool.Add("foulEgg");
            if (n >= 7) pool.Add("bowl");
            if (n >= 9) { pool.Add("falafel"); pool.Add("falafel"); }

            // the fixed first order on particular days
            string first = n == 2 ? "tea" : n == 11 ? "foulA" : n == 14 ? "friesH" : n == 16 ? "falafelAH"
                : n == 19 ? "foulL" : n == 20 ? "friesL" : n == 21 ? "falafelAL" : null;
            if (first != null) list.Add(Code(first));

            int want = 5 + Mathf.FloorToInt(Mathf.Min(21, n) / 3.5f);   // the web's rules(day).total
            while (list.Count < want) list.Add(Code(pool[Random.Range(0, pool.Count)]));
            return list;
        }

        /// <summary>One customer's order: the web gives each customer a single order, taken in the day's own sequence.</summary>
        public List<Item> RandomOrder()
        {
            if (_menu == null) _menu = Menu();
            var it = _menu[_menuAt % _menu.Count];
            _menuAt++;
            return new List<Item> { it.Clone() };
        }
    }
}
