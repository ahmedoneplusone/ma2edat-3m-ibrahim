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
    /// The ladder of the three neighbourhoods: one row per level, 72 in all. Levels 1-24 are حي الحسين and carry the
    /// numbers they were tuned with. 25-48 are السيدة زينب: dusk, tea from the kettle, and hot chili oil from its fifth
    /// level. 49-72 are العتبة: night, plates of cheese with tomato, and the busiest shifts of the game.
    ///
    /// Editing a level is editing its row; the numbers are data, not formulas. Docs/levels.md describes the three arcs
    /// and the rules a row has to keep, and Maeda → Debug → Validate Levels checks them and writes Logs/levels.csv.
    ///
    /// Order mix: a row with linesMax = 0 builds its orders the way the first 24 levels were tuned (that rule lives in
    /// RandomFills, RandomDish and RandomOrder below). A row with linesMin/linesMax set uses its own mix instead.
    /// </summary>
    public class LevelDef
    {
        public int n;
        public bool rush;               // a busy shift: more customers, less patience
        public int goal;                // customers to feed before the shift ends
        public int slots = 3;           // customers at the cart at once
        public float patience;          // seconds; 0 = no patience bar (level 1)
        public float time;              // shift length in seconds
        public float spawnGap;          // seconds between one customer leaving and the next arriving
        public int plates = 3;          // prep plates the level gives; the market adds more
        public bool eggs, taameya, bin, dishes, wholeBread, eggDish, fries, eggplantPickle, tahini, shatta, salad;
        public bool tea;                // السيدة زينب: glasses of tea from the kettle
        public bool zeit;               // السيدة زينب from its fifth level: hot chili oil on foul
        public bool cheese;             // العتبة: plates of cheese with tomato
        public int hood;                // 0 = حي الحسين, 1 = السيدة زينب, 2 = العتبة
        public int angryAllow;          // customers who may walk off and still leave three stars

        // the order mix, read when linesMax > 0
        public int linesMin, linesMax;  // cards on the order paper
        public int maxFills;            // fillings in one sandwich
        public int eggMax;              // a plate of eggs is Random.Range(2, eggMax): 2 to eggMax-1 eggs
        public float dishChance;        // a line is a dish rather than a sandwich
        public float dishFirstChance;   // ... and for the first line
        public float breadChance;       // a dish order also asks for whole loaves
        public float teaChance;         // ... or for glasses of tea
        public float cheeseChance;      // ... or for plates of cheese
        public float topChance;         // a dish of foul carries a topping

        /// <summary>What عم إبراهيم says on this level: null, he stays quiet; empty, every step.</summary>
        public string[] guide;

        /// <summary>Levels in one neighbourhood.</summary>
        public const int Count = 24;
        public const int Hoods = 3;
        /// <summary>Every level in the game: 1-24 حي الحسين, 25-48 السيدة زينب, 49-72 العتبة.</summary>
        public const int Total = Count * Hoods;

        public static int HoodOf(int n) => (Mathf.Clamp(n, 1, Total) - 1) / Count;
        /// <summary>The level's number inside its neighbourhood (1-24), as the player sees it.</summary>
        public static int Local(int n) => (Mathf.Clamp(n, 1, Total) - 1) % Count + 1;

        // ---------------------------------------------------------------- the ladder

        // One line per level: what the cart has open, how long the shift is, how patient the customers are, and (from
        // level 25) how their orders are built. Times are seconds; the chances are probabilities, 0 meaning "never".
        static readonly LevelDef[] Rows =
        {
            new LevelDef { n = 1, slots = 2, goal = 3, patience = 0.0f, time = 131.2f, spawnGap = 4.38f, plates = 2, guide = new string[0] },
            new LevelDef { n = 2, slots = 2, goal = 4, patience = 61.2f, time = 164.2f, spawnGap = 4.26f, plates = 2, guide = new string[0] },
            new LevelDef { n = 3, goal = 4, patience = 59.8f, time = 161.8f, spawnGap = 4.14f, plates = 2, eggs = true, guide = new[] { "egg", "take", "wait" } },
            new LevelDef { n = 4, goal = 5, patience = 58.4f, time = 193.0f, spawnGap = 4.02f, plates = 2, eggs = true, guide = new[] { "egg", "take", "wait" } },
            new LevelDef { n = 5, goal = 5, patience = 57.0f, time = 190.0f, spawnGap = 3.9f, plates = 2, eggs = true, taameya = true, bin = true, guide = new[] { "taameya", "take", "wait", "bin" } },
            new LevelDef { n = 6, goal = 6, patience = 55.6f, time = 219.4f, spawnGap = 3.78f, plates = 2, eggs = true, taameya = true, bin = true, guide = new[] { "taameya", "take", "wait", "bin" } },
            new LevelDef { n = 7, goal = 6, patience = 54.2f, time = 215.8f, spawnGap = 3.66f, plates = 2, eggs = true, taameya = true, bin = true },
            new LevelDef { n = 8, goal = 7, patience = 52.8f, time = 243.4f, spawnGap = 3.54f, plates = 2, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, guide = new[] { "loaf" } },
            new LevelDef { n = 9, goal = 7, patience = 51.4f, time = 239.2f, spawnGap = 3.42f, plates = 2, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true },
            new LevelDef { n = 10, goal = 11, patience = 42.5f, time = 355.0f, spawnGap = 1.2f, plates = 2, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, guide = new[] { "egg", "take", "wait" } },
            new LevelDef { n = 11, goal = 8, patience = 48.6f, time = 260.2f, spawnGap = 3.18f, plates = 2, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, guide = new[] { "egg", "take", "wait" } },
            new LevelDef { n = 12, goal = 9, patience = 47.2f, time = 284.2f, spawnGap = 3.06f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, guide = new[] { "fries", "take", "wait" } },
            new LevelDef { n = 13, goal = 9, patience = 45.8f, time = 278.8f, spawnGap = 2.94f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, guide = new[] { "fries", "take", "wait" } },
            new LevelDef { n = 14, goal = 13, patience = 37.74f, time = 383.8f, spawnGap = 1.2f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true },
            new LevelDef { n = 15, goal = 10, patience = 43.0f, time = 295.0f, spawnGap = 2.7f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, guide = new[] { "eggplant", "pickle" } },
            new LevelDef { n = 16, goal = 11, patience = 41.6f, time = 315.4f, spawnGap = 2.58f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, guide = new[] { "eggplant", "pickle" } },
            new LevelDef { n = 17, goal = 11, patience = 40.2f, time = 308.8f, spawnGap = 2.46f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, guide = new[] { "tahini" } },
            new LevelDef { n = 18, goal = 12, patience = 38.8f, time = 327.4f, spawnGap = 2.34f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, guide = new[] { "shatta" } },
            new LevelDef { n = 19, goal = 12, patience = 37.4f, time = 320.2f, spawnGap = 2.22f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true },
            new LevelDef { n = 20, goal = 13, patience = 36.0f, time = 337.0f, spawnGap = 2.1f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, guide = new[] { "salad" } },
            new LevelDef { n = 21, goal = 13, patience = 34.6f, time = 329.2f, spawnGap = 1.98f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, guide = new[] { "salad" } },
            new LevelDef { n = 22, goal = 14, patience = 33.2f, time = 344.2f, spawnGap = 1.86f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true },
            new LevelDef { n = 23, goal = 14, patience = 31.8f, time = 335.8f, spawnGap = 1.74f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true },
            new LevelDef { n = 24, goal = 18, patience = 25.84f, time = 413.8f, spawnGap = 1.2f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true },
            new LevelDef { n = 25, goal = 15, patience = 46.0f, time = 430.0f, spawnGap = 2.6f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, linesMin = 1, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.25f, dishFirstChance = 0.4f, breadChance = 0.5f, teaChance = 0.5f, topChance = 0.35f, guide = new[] { "tea", "take", "wait" } },
            new LevelDef { n = 26, goal = 15, patience = 45.3f, time = 424.75f, spawnGap = 2.54f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, linesMin = 1, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.25f, dishFirstChance = 0.4f, breadChance = 0.5f, teaChance = 0.5f, topChance = 0.35f, guide = new[] { "tea", "take", "wait" } },
            new LevelDef { n = 27, goal = 16, patience = 44.6f, time = 445.8f, spawnGap = 2.48f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, linesMin = 1, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.25f, dishFirstChance = 0.4f, breadChance = 0.5f, teaChance = 0.5f, topChance = 0.35f },
            new LevelDef { n = 28, goal = 16, patience = 43.9f, time = 440.2f, spawnGap = 2.42f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, linesMin = 1, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.25f, dishFirstChance = 0.4f, breadChance = 0.5f, teaChance = 0.5f, topChance = 0.35f },
            new LevelDef { n = 29, goal = 17, patience = 43.2f, time = 460.2f, spawnGap = 2.36f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.35f, dishFirstChance = 0.5f, breadChance = 0.5f, teaChance = 0.55f, topChance = 0.4f, guide = new[] { "zeit" } },
            new LevelDef { n = 30, goal = 17, patience = 42.5f, time = 454.25f, spawnGap = 2.3f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.35f, dishFirstChance = 0.5f, breadChance = 0.5f, teaChance = 0.55f, topChance = 0.4f, guide = new[] { "zeit" } },
            new LevelDef { n = 31, goal = 18, patience = 41.8f, time = 473.2f, spawnGap = 2.24f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.35f, dishFirstChance = 0.5f, breadChance = 0.5f, teaChance = 0.55f, topChance = 0.4f },
            new LevelDef { n = 32, goal = 21, patience = 34.94f, time = 540.55f, spawnGap = 1.0f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 2, maxFills = 2, eggMax = 4, dishChance = 0.35f, dishFirstChance = 0.5f, breadChance = 0.5f, teaChance = 0.55f, topChance = 0.4f, angryAllow = 1 },
            new LevelDef { n = 33, goal = 19, patience = 40.4f, time = 484.8f, spawnGap = 2.12f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f },
            new LevelDef { n = 34, goal = 19, patience = 39.7f, time = 478.15f, spawnGap = 2.06f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f },
            new LevelDef { n = 35, goal = 20, patience = 39.0f, time = 495.0f, spawnGap = 2.0f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 36, goal = 20, patience = 38.3f, time = 488.0f, spawnGap = 1.94f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 37, goal = 21, patience = 37.6f, time = 503.8f, spawnGap = 1.88f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 38, goal = 21, patience = 36.9f, time = 496.45f, spawnGap = 1.82f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 39, goal = 22, patience = 36.2f, time = 511.2f, spawnGap = 1.76f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 40, goal = 25, patience = 30.18f, time = 568.75f, spawnGap = 1.0f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 4, dishChance = 0.45f, dishFirstChance = 0.55f, breadChance = 0.55f, teaChance = 0.5f, topChance = 0.45f, angryAllow = 1 },
            new LevelDef { n = 41, goal = 23, patience = 34.8f, time = 517.2f, spawnGap = 1.64f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 42, goal = 23, patience = 34.1f, time = 509.15f, spawnGap = 1.58f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 43, goal = 24, patience = 33.4f, time = 521.8f, spawnGap = 1.52f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 44, goal = 24, patience = 32.7f, time = 513.4f, spawnGap = 1.46f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 45, goal = 25, patience = 32.0f, time = 525.0f, spawnGap = 1.4f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 46, goal = 25, patience = 31.3f, time = 516.25f, spawnGap = 1.34f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 47, goal = 26, patience = 30.6f, time = 526.8f, spawnGap = 1.28f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 48, goal = 29, patience = 25.5f, time = 576.0f, spawnGap = 1.0f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.55f, dishFirstChance = 0.6f, breadChance = 0.6f, teaChance = 0.55f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 49, goal = 22, patience = 40.0f, time = 597.0f, spawnGap = 2.2f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1, guide = new[] { "cheese" } },
            new LevelDef { n = 50, goal = 22, patience = 39.4f, time = 589.74f, spawnGap = 2.15f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1, guide = new[] { "cheese" } },
            new LevelDef { n = 51, goal = 22, patience = 38.8f, time = 582.48f, spawnGap = 2.1f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 52, goal = 23, patience = 38.2f, time = 600.23f, spawnGap = 2.05f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 53, goal = 23, patience = 37.6f, time = 592.64f, spawnGap = 2.0f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 54, goal = 26, patience = 31.45f, time = 658.1f, spawnGap = 0.9f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 55, goal = 24, patience = 36.4f, time = 601.48f, spawnGap = 1.9f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 56, goal = 24, patience = 35.8f, time = 593.56f, spawnGap = 1.85f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 57, goal = 24, patience = 35.2f, time = 585.64f, spawnGap = 1.8f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 58, goal = 25, patience = 34.6f, time = 600.75f, spawnGap = 1.75f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 59, goal = 25, patience = 34.0f, time = 592.5f, spawnGap = 1.7f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 60, goal = 28, patience = 28.39f, time = 651.36f, spawnGap = 0.9f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.5f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 61, goal = 26, patience = 32.8f, time = 598.04f, spawnGap = 1.6f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 62, goal = 26, patience = 32.2f, time = 589.46f, spawnGap = 1.55f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 63, goal = 26, patience = 31.6f, time = 580.88f, spawnGap = 1.5f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 64, goal = 27, patience = 31.0f, time = 593.35f, spawnGap = 1.45f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 65, goal = 27, patience = 30.4f, time = 584.44f, spawnGap = 1.4f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 66, goal = 30, patience = 25.33f, time = 636.7f, spawnGap = 0.9f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 67, goal = 28, patience = 29.2f, time = 586.68f, spawnGap = 1.3f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 68, goal = 28, patience = 28.6f, time = 577.44f, spawnGap = 1.25f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 69, goal = 29, patience = 28.0f, time = 587.6f, spawnGap = 1.2f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 70, goal = 29, patience = 27.4f, time = 578.03f, spawnGap = 1.15f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 71, goal = 29, patience = 26.8f, time = 568.46f, spawnGap = 1.1f, plates = 3, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
            new LevelDef { n = 72, goal = 33, patience = 22.27f, time = 632.53f, spawnGap = 0.9f, plates = 3, rush = true, eggs = true, taameya = true, bin = true, dishes = true, wholeBread = true, eggDish = true, fries = true, eggplantPickle = true, tahini = true, shatta = true, salad = true, tea = true, zeit = true, cheese = true, linesMin = 2, linesMax = 3, maxFills = 3, eggMax = 5, dishChance = 0.6f, dishFirstChance = 0.65f, breadChance = 0.55f, teaChance = 0.5f, cheeseChance = 0.4f, topChance = 0.5f, angryAllow = 1 },
        };

        static readonly LevelDef[] Table = BuildTable();

        static LevelDef[] BuildTable()
        {
            var t = new LevelDef[Total + 1];
            foreach (var row in Rows)
            {
                row.hood = HoodOf(row.n);
                if (row.angryAllow <= 0) row.angryAllow = row.goal >= 20 ? 1 : 0;   // a long shift forgives one walk-off
                t[row.n] = row;
            }
            return t;
        }

        /// <summary>The level, from the table. The same object on every call, so nothing may write to it.</summary>
        public static LevelDef Get(int n) => Table[Mathf.Clamp(n, 1, Total)];

        // ---------------------------------------------------------------- the order on the paper

        static bool Chance(float p) => Random.value < p;

        static int LowestBit(int v) => v & -v;

        int RandomFills()
        {
            var avail = new List<int> { Fill.Foul };
            if (eggs) avail.Add(Fill.Egg);
            if (taameya) avail.Add(Fill.Taameya);
            if (fries) avail.Add(Fill.Fries);
            int maxK = maxFills > 0 ? maxFills : (n < 4 ? 1 : n < 12 ? 2 : 3);
            int k = Random.Range(1, Mathf.Min(maxK, avail.Count) + 1);
            int fills = 0;
            for (int i = 0; i < k; i++)
            {
                int pick = avail[Random.Range(0, avail.Count)];
                avail.Remove(pick);
                fills |= pick;
            }
            if (linesMax == 0)
            {
                // the filling a level introduces shows up more often in that level and the one after
                int fresh = (n == 3 || n == 4) ? Fill.Egg : (n == 5 || n == 6) ? Fill.Taameya : (n == 12 || n == 13) ? Fill.Fries : 0;
                if (fresh != 0 && (fills & fresh) == 0 && Chance(0.6f))
                {
                    if (Fill.Count(fills) >= maxK) fills &= ~LowestBit(fills);
                    fills |= fresh;
                }
            }
            return fills;
        }

        Item RandomDish()
        {
            var avail = new List<DishKind> { DishKind.Foul };
            if (taameya) avail.Add(DishKind.Taameya);
            if (eggDish) avail.Add(DishKind.Eggs);
            if (eggplantPickle) { avail.Add(DishKind.Eggplant); avail.Add(DishKind.Pickle); }
            if (salad) avail.Add(DishKind.Salad);
            // the first 24 levels push the dish they introduce
            DishKind fresh = linesMax == 0
                ? (n == 10 || n == 11 ? DishKind.Eggs : n == 15 ? DishKind.Eggplant : n == 16 ? DishKind.Pickle
                   : n == 20 || n == 21 ? DishKind.Salad : n == 17 || n == 18 || n == 19 ? DishKind.Foul : DishKind.None)
                : DishKind.None;
            var kind = fresh != DishKind.None && Chance(0.55f) ? fresh : avail[Random.Range(0, avail.Count)];
            var top = Topping.None;
            if (kind == DishKind.Foul)
            {
                if (topChance > 0f)
                {
                    if (Chance(topChance))
                    {
                        var tops = new List<Topping>();
                        if (tahini) tops.Add(Topping.Tahini);
                        if (shatta) tops.Add(Topping.Shatta);
                        if (zeit) tops.Add(Topping.Zeit);
                        if (tops.Count > 0) top = tops[Random.Range(0, tops.Count)];
                    }
                }
                else
                {
                    if (zeit && Chance(0.35f)) top = Topping.Zeit;
                    else if (shatta && Chance(0.4f)) top = Topping.Shatta;
                    else if (tahini && Chance(0.5f)) top = Topping.Tahini;
                    if (n == 17 && Chance(0.5f)) top = Topping.Tahini;
                    if (n == 18 && Chance(0.5f)) top = Topping.Shatta;
                }
            }
            int eggCount = kind == DishKind.Eggs ? Random.Range(2, eggMax > 0 ? eggMax : (n >= 22 ? 5 : 4)) : 0;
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
            if (linesMax == 0)
            {
                int lines = n >= 22 ? Random.Range(2, 4) : Random.Range(1, 3);
                bool anyDish = false;
                for (int i = 0; i < lines; i++)
                {
                    bool dish = (i == 0 && (n == 8 || n == 10 || n == 15 || n == 17 || n == 18 || n == 20)) ? Chance(0.8f) : Chance(0.45f);
                    if (dish) { items.Add(RandomDish()); anyDish = true; }
                    else items.Add(Item.Half(RandomFills()));
                }
                return WithExtras(items, anyDish);
            }
            int count = Random.Range(linesMin, linesMax + 1);
            bool sawDish = false;
            for (int i = 0; i < count; i++)
            {
                if (Chance(i == 0 ? dishFirstChance : dishChance)) { items.Add(RandomDish()); sawDish = true; }
                else items.Add(Item.Half(RandomFills()));
            }
            return WithExtras(items, sawDish);
        }

        /// <summary>Whole loaves, tea and cheese on a dish order. The paper holds three cards, so the oldest one goes.</summary>
        List<Item> WithExtras(List<Item> items, bool anyDish)
        {
            if (wholeBread && anyDish && Chance(breadChance > 0f ? breadChance : 0.55f))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Loaves(Random.Range(1, n >= 22 ? 5 : 3)));
            }
            if (tea && Chance(teaChance > 0f ? teaChance : (cheese ? 0.35f : 0.45f)))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Teas(Random.Range(1, 3)));
            }
            if (cheese && Chance(cheeseChance > 0f ? cheeseChance : 0.4f))
            {
                if (items.Count >= 3) items.RemoveAt(items.Count - 1);
                items.Add(Item.Cheeses(Random.Range(1, 3)));
            }
            return items;
        }
    }
}
