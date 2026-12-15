# The level ladder

`Assets/_Game/Scripts/Game/Levels.cs` holds the ladder: one row per level, 72 in all. The gameplay spec
(`Docs/gameplay-spec.md`) says what the stations do and in what order the first neighbourhood opens them; this file
says how the 72 shifts are shaped. Editing a level is editing its row.

| Levels | Neighbourhood | Light | What is new |
| --- | --- | --- | --- |
| 1-24 | حي الحسين | morning | the kitchen opens a station at a time: eggs (3), taameya and the bin (5), plates and whole loaves (8), the egg plate (10), fries (12), eggplant and pickle (15), tahini (17), shatta (18), salad (20) |
| 25-48 | السيدة زينب | dusk | the whole kitchen from level 25, plus tea from the kettle; hot chili oil from 29 |
| 49-72 | العتبة | night | tea, chili oil and plates of cheese with tomato from level 49, and the busiest shifts of the game |

Levels 1-24 keep the numbers they were tuned with. They are written out in the table now instead of being computed
from formulas, so a level can be changed without changing its neighbours.

## A row

| Field | Meaning |
| --- | --- |
| `goal` | customers to feed before the shift ends; the shift is won when the last one is served |
| `slots` | customers at the cart at once (the cart has three places) |
| `patience` | seconds a customer waits for a one-line order; each extra line on the paper adds 10 s. 0 means no patience bar (level 1 only) |
| `time` | shift length in seconds; running out loses the level |
| `spawnGap` | seconds between one customer leaving and the next arriving |
| `plates` | prep plates the level gives; the market sells more |
| `rush` | a busy shift: the row carries the bigger goal and the shorter patience itself, the flag is only for reading |
| `eggs`, `taameya`, `bin`, `dishes`, `wholeBread`, `eggDish`, `fries`, `eggplantPickle`, `tahini`, `shatta`, `salad`, `tea`, `zeit`, `cheese` | what the cart has open |
| `angryAllow` | customers who may walk off and still leave three stars (a long shift forgives one) |
| `guide` | the words عم إبراهيم says out loud on this level; `null` means he stays quiet, an empty array means every step |

## The order mix

A row with `linesMax = 0` builds its orders the way levels 1-24 were tuned: the rule lives in `RandomFills`,
`RandomDish` and `RandomOrder`, and it pushes whatever the level introduces. Levels 25-72 set their own mix instead:

| Field | Meaning |
| --- | --- |
| `linesMin`, `linesMax` | cards on the order paper, 1 to 3 (the paper holds three) |
| `maxFills` | fillings in one sandwich, 1 to 4 |
| `eggMax` | a plate of eggs is `Random.Range(2, eggMax)`: 2 to `eggMax-1` eggs |
| `dishChance`, `dishFirstChance` | how often a line is a dish rather than a sandwich, and how often the first one is |
| `breadChance` | a dish order also asks for whole loaves |
| `teaChance`, `cheeseChance` | ... or for glasses of tea, or plates of cheese |
| `topChance` | a dish of foul carries a topping (one of the unlocked ones, chosen evenly) |

The paper holds three cards, so when a fourth line would be added the oldest one goes: an order never shows more than
the bubble it is written in.

## The three arcs

- **حي الحسين, 1-24.** One new thing every few levels, then a level or two to practise it. Rush shifts at 10, 14 and
  24. Goal 3 to 18, patience 61 s down to 26 s, a customer every 4.4 s down to 1.2 s.
- **السيدة زينب, 25-48.** Eases in for the tea (goal 15, patience 46 s), then climbs to goal 26 with rush shifts at 8,
  16 and 24 of the neighbourhood (21, 25 and 29 customers). Orders grow from one or two cards to three, sandwiches
  reach three fillings, and chili oil arrives at 29.
- **العتبة, 49-72.** Starts at 22 customers, which is a breather after the 29-customer rush that closes السيدة زينب, and
  ends at 33. Four rush shifts (6, 12, 18, 24), patience down to 22 s, and cheese with tomato from the first level.

A shift should be long enough that a good player finishes early: `time` is roughly `goal` x the seconds a customer
should take, plus 25 s of slack. The old ladder made the last two neighbourhoods by copying level 23 and swapping the
numbers, so all 48 of them drew the same orders and the seam dropped from 18 customers to 9; the table replaces that.

## Rules the rows have to keep

`Maeda → Debug → Validate Levels` checks these and writes `Logs/levels.csv` to read the ladder at once:

- `goal` at least 1; `time` at least 60 s; `spawnGap` at least 0.9 s; `patience` 0 or at least 19 s; 2 to 4 plates;
  1 to 3 customer slots.
- The first neighbourhood opens stations one at a time and never sells tea, chili oil or cheese. The later ones open
  with the whole kitchen and sell tea (and العتبة sells chili oil and cheese too).
- A long shift (`goal` 20 or more) forgives one walk-off, or three stars become unreachable.
- `linesMin` to `linesMax` inside 1 to 3, `maxFills` 1 to 4, `eggMax` 3 to 5 or 0.
- The first level of a neighbourhood may ease in, but not by more than 8 customers below the level before it.
- Every word in `guide` has a picture (`Resources/Art/Text/guide_<word>`).

## Adding a level

Rows are read by index, so a level's `n` must match its place in the table, and `LevelDef.Total` is three
neighbourhoods of `Count` (24) levels. Adding a level means adding a row in the right place and renumbering the ones
after it; adding a neighbourhood means raising `Hoods`, adding its rows, and giving it a wall (`Backgrounds/play_wall_*`)
and a nameplate (`Text/map_note_*`).
