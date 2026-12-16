# The web game's day rules, as a spec for the port

Source: `src/game.ts` of the web game on `balance/skip-cost`. Everything below is copied from that file, not inferred.

## The shape of the game

- `district(day) = neighborhoods[Math.floor((day - 1) / 8)]` - seven neighbourhoods of eight days each, 56 days.
- Unity today is a different shape: `LevelDef` gives 72 levels, 24 per neighbourhood, three neighbourhoods
  (`Levels.Count = 24`, `Levels.Hoods = 3`, `Levels.Total = 72`), with a hand-written ladder and its own balance.
  The port has to become the web's 56 days and seven neighbourhoods. That is a change of model, not a rename, and it
  is the biggest single difference between the two builds.

## A day's numbers

```
total    = 5 + Math.floor(Math.min(21, day) / 3.5)      // customers to serve
goal     = total - (day < 4 ? 1 : 2)                    // customers needed to pass
seconds  = day === 1 ? 90 : Math.round(78 + Math.min(day, 56) * 1.3)
patience = Math.max(30, 38 - day * 0.3)                 // seconds a customer waits
```

## The menu

`makeMenu(day)` builds the day's order list.

- Day 1 is fixed: `foul, fries, foul, fries, foul`.
- Otherwise orders are drawn at random from a pool that grows with the day: `foul` and `fries` from the start,
  `egg` from day 4, `mix` from day 5, `foulEgg` from day 6, `bowl` from day 7, `falafel` (twice in the pool) from day 9.
- Fixed first orders on particular days: day 2 `tea`, day 11 `foulA`, day 14 `friesH`, day 16 `falafelAH`,
  day 19 `foulL`, day 20 `friesL`, day 21 `falafelAL`.

## Order vocabulary

- `Order = Exclude<Plate, '' | 'loaf'> | 'tea'`, so an order is a dish or a dressed sandwich or a glass of tea.
- A plate is `Dish | '' | 'loaf' | Meal | Sandwich + dressing letters + optional 'L' + optional 'T'`; the letters are
  toppings: `A`, `H`, `L`, `T`. `dress(item, topping)` appends the letter to the base food.
- Stations: `Sauce | Filling | 'bread' | 'lettuce' | 'tomato' | 'tea'`; cooks: `'fries' | 'falafel' | 'egg'`, each a
  stove with `state: idle | cooking | ready | burnt`, `remaining`, `duration`, `amount`.

## What batch 2 has to do about it

1. Customers, orders and the cooking loop follow the rules above, with patience from `patience` and the day's length
   from `seconds`.
2. The order sequence follows `makeMenu`, including the fixed first orders.
3. The plate vocabulary is the web's: dish, dressed sandwich with its letters, tea. Unity's own `DishKind`/`Fill`
   model is not the same vocabulary and has to be mapped onto it, item by item, not approximated.
4. The 72-level ladder is replaced by 56 days over seven neighbourhoods. Where a Unity upgrade or achievement refers
   to a level number, it has to refer to a day instead.

## The order vocabulary, item by item (from `src/recipes.ts`)

The web's orders and what they need:

| order | ingredients (stations) | Arabic name |
| --- | --- | --- |
| `foul` | bread, foul | ساندوتش فول |
| `fries` | bread, fries | ساندوتش بطاطس |
| `falafel` | bread, falafel | ساندوتش طعمية |
| `mix` | bread, foul, fries | فول وبطاطس |
| `foulEgg` | bread, foul, egg | فول بالبيض |
| `egg` | egg | بيضة مسلوقة |
| `bowl` | foul | طبق فول |
| `tea` | tea | كوباية شاي |

Dressing letters: `L` = lettuce (خس), `T` = tomato (طماطم), `A` = tahini (طحينة), `H` = chili (شطة).
An order is a base food plus any of those letters, so `foulAH` is foul with tahini and chili.

Mapping onto Unity's `Item`:

- `foul` -> `Item.Half(Fill.Foul)`; `fries` -> `Half(Fill.Fries)`; `falafel` -> `Half(Fill.Taameya)`;
  `mix` -> `Half(Fill.Foul | Fill.Fries)`; `foulEgg` -> `Half(Fill.Foul | Fill.Egg)`.
- `egg` -> `Item.MakeDish(DishKind.Eggs, eggs: 1)`; `bowl` -> `Item.MakeDish(DishKind.Foul)`; `tea` -> `Item.Teas(1)`.
- Toppings: `A` -> `Topping.Tahini`, `H` -> `Topping.Shatta`. `L` (lettuce) and `T` (tomato) have **no** equivalent in
  Unity's model today; they are the one real gap in this mapping and must be added as toppings rather than skipped.
- `Zeit` (hot chili oil) is a Unity topping the web does not have. It stays where the old ladder put it and is reported
  as a Unity-only thing, not ported in.
- `Kind.Cheese` (plates of cheese with tomato) is also Unity-only; the web's menu has no such order.
