# How the 56 days climb

Measured against SpongeBob: Krusty Cook-Off (seven videos, about four hours; see the project note
`krusty-cookoff-reference.md`), then set for our own menus.

## What a day asks for

`LevelDef.Days` holds one short line per day: the aim and its number, then a clock (`@60`) and a rule (`!burn`).

| | aim | counts |
|---|---|---|
| `c` | coins | what customers pay, with tips and combo money |
| `d` | dishes | every line of an order that is handed over |
| `l` | pleased customers | orders completed before half the patience bar is gone (the heart on the card) |

Most days have no clock: a set number of customers comes, and the day ends with the last one. On a clock day customers
keep coming until time runs out, even after the goal is reached. A rule ends the day when it is broken: nothing burnt,
nothing thrown away, nobody leaving angry.

Stars: 3 when nobody left angry and nothing burnt, 2 with one slip, 1 when the goal was reached all the same.

## The order things arrive in

- Day 1: two customers at a time. Days 2 to 9: three. From day 10: four.
- Days 1 to 9: coins, then dishes (day 3), then pleased customers (day 6). No clock, no rules.
- Day 10: the first rule. Day 15: the first clock, on a day that teaches nothing new.
- Day 33 onwards: a clock and a rule on the same day.
- Patience starts at 48 seconds and settles at 30. It never becomes short on its own; four people waiting is the pressure.

## The start, and the market

A new player starts small: one glass of tea a boil, and two eggs, two falafel and two portions of chips a pan. Six things
grow, five steps each, and a step gives one portion more or a quicker pan, never both (`Upgrades.cs` holds the tables):

| step | 0 | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|---|
| eggs, falafel, chips in one pan | 2 | 2, quicker | 3 | 3, quicker | 4 | 4, quickest |
| glasses in one boil | 1 | 1, quicker | 1, quicker still | 2 | 2, quicker | 2, quickest |
| portions in the ful pot | 4 | 5 | 6 | 6, quicker | 7 | 7, quickest |
| salad in a tray | 2 | 3 | 4 | 4, quicker | 5 | 5, quickest |
| price | | 60 | 150 | 290 | 500 | 800 |

Chips and ful open on day 1, tea on day 2, salad on day 3, eggs on day 4, falafel on day 7. Upgrades bought before the
five steps are kept: the old three ranks become steps 2, 4 and 5 (the kettle 2, 3 and 5), so nobody loses a portion.

Measured on 1 January 2027 with the review bot playing whole careers, four of each, buying as it goes:

| a tap every | days lost in 56 | won at the first try | market bought out |
|---|---|---|---|
| 0.9 s | 0 | all | day 42 to 43 |
| 1.1 s | 2 to 3 | 96% | day 44 to 45 |
| 1.3 s | 38 | 67% | no day needs more than about 4 tries |

Before the change the first hand had bought everything by day 19 and never lost a day.

## Coins for money, and for a video

The market costs 10,800 coins in all, and a won day pays about 110 in the first week, 200 up to day 20 and 300 after it.
Every day can be won without paying and without a video; bought coins only bring the market closer. The packs
(`CoinStore.Packs`), set on 2 January 2027:

| EGP | 10 | 20 | 30 | 50 | 100 |
|---|---|---|---|---|---|
| coins | 300 | 650 | 1,050 | 1,900 | 4,200 |
| coins for one pound | 30 | 32.5 | 35 | 38 | 42 |
| part of the whole market | 3% | 6% | 10% | 18% | 39% |

The daily video pays one won day's coins a second time, so it is worth one day's work, once a real day. Measured with the
review bot, a tap every 1.1 s, one career each, the video watched on every third day of the game and the pack bought on day 5:

| | market bought out | days lost in 56 |
|---|---|---|
| nothing | day 45 | 3 |
| the daily video | day 36 | 2 |
| the video and the 50 EGP pack | day 31 | 1 |
| the video and the 100 EGP pack | day 26 | 1 |

## Where the numbers come from

Money days without a clock: the value of the day's menu at its poorest (5th percentile over 600 random menus) plus three
coins of tips a head, and what an average hand really earned there with combos, times 0.6 on day 1 rising to 0.8 at the end.
On 1 January 2027 they were raised again against the slower market above, day by day, until the middle hand won by a
tenth or so and the slow hand needed a second try on the hard days. Dishes and pleased customers: the poorest menu's
count, less a margin. Clock days: what the review bot earns at an average hand's speed (a tap every 0.9 s), less a
margin. The bot plays a spread of days in every cloud check and writes `Logs/Review/bot.txt`; change a number there first.
