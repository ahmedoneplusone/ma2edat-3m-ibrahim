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

## Where the numbers come from

Money days without a clock: the value of the day's menu at its poorest (5th percentile over 600 random menus) plus three
coins of tips a head, and what an average hand really earned there with combos, times 0.6 on day 1 rising to 0.8 at the end. Dishes and pleased customers: the poorest menu's
count, less a margin. Clock days: what the review bot earns at an average hand's speed (a tap every 0.9 s), less a
margin. The bot plays a spread of days in every cloud check and writes `Logs/Review/bot.txt`; change a number there first.
