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
                case Kind.Half: return fills == o.fills;
                case Kind.Dish: return dish == o.dish && top == o.top && (dish != DishKind.Eggs || eggs == o.eggs);
                case Kind.Bread: return true;
                case Kind.Tea: return true;
                case Kind.Cheese: return true;
                default: return true;
            }
        }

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

        /// <summary>Levels in one neighbourhood.</summary>
        public const int Count = 24;
        public const int Hoods = 3;
        /// <summary>Every level in the game, over all neighbourhoods: 1-24 حي الحسين, 25-48 السيدة زينب, 49-72 العتبة.</summary>
        public const int Total = Count * Hoods;

        public static int HoodOf(int n) => (Mathf.Clamp(n, 1, Total) - 1) / Count;
        /// <summary>The level's number inside its neighbourhood (1-24), as the player sees it.</summary>
        public static int Local(int n) => (Mathf.Clamp(n, 1, Total) - 1) % Count + 1;

        public static LevelDef Get(int n)
        {
            n = Mathf.Clamp(n, 1, Total);
            if (n > Count)
            {
                // السيدة زينب: everything from al-Hussein is open from the start, tea comes in, and it gets busier.
                // n stays 23 inside the order rules (all foods, no first-time special orders).
                int hood = (n - 1) / Count;
                int m = n - hood * Count;
                var z = Get(23);
                z.hood = hood;
                z.tea = true;
                z.zeit = hood >= 2 || m >= 5;
                z.cheese = hood >= 2;
                if (hood >= 2)
                {
                    // العتبة: everything at once, busier and less patient
                    z.rush = m == 6 || m == 12 || m == 18 || m == 24;
                    z.goal = 11 + m / 2 + (z.rush ? 3 : 0);
                    z.patience = Mathf.Max(24f, 42f - m * 0.8f) * (z.rush ? 0.85f : 1f);
                    z.time = z.goal * Mathf.Max(17f, 26f - m * 0.4f) + 25f;
                    z.spawnGap = z.rush ? 0.9f : Mathf.Max(1.1f, 2.8f - m * 0.07f);
                    z.plates = 3;
                    return z;
                }
                z.rush = m == 8 || m == 16 || m == 24;
                z.goal = 9 + m / 2 + (z.rush ? 3 : 0);
                z.patience = Mathf.Max(26f, 46f - m * 0.8f) * (z.rush ? 0.85f : 1f);
                z.time = z.goal * Mathf.Max(18f, 28f - m * 0.4f) + 25f;
                z.spawnGap = z.rush ? 1.0f : Mathf.Max(1.2f, 3f - m * 0.07f);
                z.plates = 3;
                return z;
            }
            var d = new LevelDef { n = n };
            d.rush = n == 10 || n == 14 || n == 24;
            d.goal = 3 + n / 2 + (d.rush ? 3 : 0);
            d.slots = n <= 2 ? 2 : 3;
            d.patience = n == 1 ? 0f : Mathf.Max(30f, 64f - n * 1.4f) * (d.rush ? 0.85f : 1f);
            d.time = d.goal * Mathf.Max(20f, 36f - n * 0.6f) + 25f;
            d.spawnGap = d.rush ? 1.2f : Mathf.Max(1.5f, 4.5f - n * 0.12f);
            d.plates = n < 12 ? 2 : 3;   // the cart gets a third plate at level 12; the market sells more (Upgrades)
            d.eggs = n >= 3;
            d.taameya = n >= 5;
            d.bin = n >= 5;
            d.dishes = n >= 8;
            d.wholeBread = n >= 8;
            d.eggDish = n >= 10;
            d.fries = n >= 12;
            d.eggplantPickle = n >= 15;
            d.tahini = n >= 17;
            d.shatta = n >= 18;
            d.salad = n >= 20;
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

        public List<Item> RandomOrder()
        {
            var items = new List<Item>();
            if (!dishes)
            {
                items.Add(Item.Half(RandomFills()));
                if (n >= 6 && Chance(0.3f)) items.Add(Item.Half(RandomFills()));
                return items;
            }
            int lines = n >= 22 ? Random.Range(2, 4) : Random.Range(1, 3);
            bool anyDish = false;
            for (int i = 0; i < lines; i++)
            {
                bool dish = (i == 0 && (n == 8 || n == 10 || n == 15 || n == 17 || n == 18 || n == 20)) ? Chance(0.8f) : Chance(0.45f);
                if (dish) { items.Add(RandomDish()); anyDish = true; }
                else items.Add(Item.Half(RandomFills()));
            }
            if (wholeBread && anyDish && Chance(0.55f))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Loaves(Random.Range(1, n >= 22 ? 5 : 3)));
            }
            if (tea && Chance(cheese ? 0.35f : 0.45f))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Teas(Random.Range(1, 3)));
            }
            if (cheese && Chance(0.4f))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Cheeses(Random.Range(1, 3)));
            }
            return items;
        }
    }
}
