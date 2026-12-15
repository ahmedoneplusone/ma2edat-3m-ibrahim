# 0.5.0: what changed and why

Eight commits, applied with `git am` (commands at the bottom). Nothing here changes the on-disk contract: same
`PlayerPrefs` keys, same sprite paths, same manifest keys, same bundle id, same level numbering for 1-24.

## 1. The level ladder is data now, and levels 25-72 exist

`Levels.cs`. `LevelDef.Get(n)` used to build levels from formulas, and for anything past 24 it did
`var z = Get(23); z.hood = hood;` and changed only the goal, patience, time and spawn gap. So all 48 later levels drew
their orders from level 23's generator (every station open, 2-3 lines, up to 4 eggs), and the seam fell from 18
customers at level 24 to 9 at level 25.

Now there is one row per level, 72 of them, read by index:

- Levels 1-24 are the numbers they were tuned with, written out as literals instead of recomputed, so a change to one
  level no longer moves its neighbours. Their order generation is untouched: a row with `linesMax = 0` runs the same
  rule as before (same `Random` calls, in the same order, so a seed still reproduces a shift).
- Levels 25-48 (السيدة زينب) and 49-72 (العتبة) are designed: their own goal, patience, shift length, spawn gap, and
  their own order mix (`linesMin/linesMax`, `maxFills`, `eggMax`, `dishChance`, `dishFirstChance`, `breadChance`,
  `teaChance`, `cheeseChance`, `topChance`).
- The seam eases in instead of collapsing: 18 to 15 at level 25 (the tea arrives), 29 to 22 at level 49 (the cheese
  arrives). `Docs/levels.md` describes the three arcs level by level.
- `angryAllow` lets a long shift (goal 20 or more) forgive one customer walking off and still award three stars. It is
  0 for all of levels 1-24, so no existing star outcome changes.

## 2. The game reads the ladder

`Game.cs`. `GuideKeys` was a hardcoded `switch` of level numbers; it now returns the level's own `guide` row, so a
level that introduces something says so itself and the switch can't drift from the ladder. Three taps that used to
quietly ruin a finished plate now refuse: a plate that already matches an order can't take another filling, another
egg or a topping (`TapHold`, `TapFoul`, `PutTopping`). `TapHold` also lost its duplicated copy of `NextFromHold`'s
rules. And `OnApplicationFocus(false)` now saves and pauses, because Android does not always send a pause.

## 3. Cloud save stops asking on every frame

`CloudSave.cs`. `Tick` asked iCloud "did anything change elsewhere?" on every frame. It now asks twice a minute.
Pushing is unchanged.

## 4. One place for the version

`Version.cs` (new), `ProjectSetup.cs`, `ProjectSettings/ProjectSettings.asset`. The code said 0.4.0 / build 4 while the
committed settings said 0.3.0 / 3, so a build made without running `Maeda → Apply Project Settings` first shipped the
old number, and the store refuses a build number it has already seen. `Version.Number` and `Version.Build` are now the
only place the version is written; `ApplyProjectSettings` copies them, the committed asset matches them (0.5.0, 5), and
an editor check warns the moment they disagree.

## 5. A check for the ladder

`LevelCheck.cs` (new, editor only) and `Docs/levels.md` (new). **Maeda → Debug → Validate Levels** checks all 72 rows
against the rules the game assumes (shift long enough for its goal, no more cards than the paper holds, the later
neighbourhoods open with the whole kitchen, the seam rule, a picture for every guide word) and writes `Logs/levels.csv`
so the whole ladder can be read at once.

## 6. The art pipeline can be re-run

`Tools/art/export_unity_art.py` imported `gen_wide2`, which is not in the repository, so it failed on the first import
and the whole art pipeline was dead. It now skips the four `later_*` pictures with a printed warning and exports
everything else. `Tools/art/cut_uncle_voice.py` read its source takes from `/mnt/user-data/uploads/`, a path that
exists nowhere but the sandbox it was written in; it now takes them as arguments or from `Tools/art/in/uncle/`.
`Tools/art/README.md` and `requirements.txt` say what draws what, what to install (`rsvg-convert`, `ffmpeg`, numpy,
Pillow) and the two things still missing (the `gen_wide2.py` file, and the three voice takes). `.gitignore` now ignores
`__pycache__/` and `*.pyc`, which the Python tooling leaves behind.

## 7. A cloud build that hands back an unsigned .ipa

`.github/workflows/ios-cloud-build.yml` (new). Runs Unity on a GitHub-hosted Mac with `game-ci/unity-builder@v6`,
compiles the Xcode project unsigned and zips it into `Ma2edat3mIbrahim-<version>-<build>-unsigned.ipa` as a run
artifact. No Unity and no Mac are needed on his side, only the Unity account that holds the free Personal licence: two
repository secrets, `UNITY_EMAIL` and `UNITY_PASSWORD`. There is no licence file to paste, because a Unity 6 Personal
seat has none: Unity closed manual (.alf to .ulf) activation to free seats, and the Hub writes
`UnityEntitlementLicense.xml` instead, which is not something GameCI can load. GameCI asks Unity's licensing client for
a Personal seat with the account credentials instead. `UNITY_LICENSE` is still read if a .ulf exists, for a Pro or
legacy serial seat. The workflow starts on a push to its own branch, because "Run workflow" needs the file on the
default branch and a token that dispatches it needs Actions: write. It also publishes the .ipa on a pre-release
(`ios-cloud-<run>`) so the file outlives the 14-day artifact, the same habit as the manual workflow, on its own tag. A
run costs roughly $2 of the $12 of compute a GitHub Free account includes each month. It has been run once, on
15 Dec 2026, and failed at the licence check because no secrets were set yet; nothing past that step has run.

## What I could not verify

- **No compiler ran over any of this.** There is no Unity, no Xcode and no Android SDK on my side. What I did instead:
  parsed every C# file with a C# grammar (tree-sitter), which catches syntax but not type errors; checked that every
  field named in the 72 rows is a real field of `LevelDef`; checked the table against the same rules `LevelCheck`
  enforces, with a script; and kept every API call to something the repository already uses.
- The balance bot has not been run. `Maeda → Debug → Balance Check` plays all 72 levels headlessly and writes
  `Logs/balance.csv`; that is the first thing to run after applying this, because it is the only measurement of
  whether the new numbers are winnable.
- The cloud build has not been run, and neither has anything on a phone. Its tightest constraint is the runner itself:
  a standard macOS runner has 7 GB of RAM and about 14 GB of free disk, and a Unity 6 editor with the iOS module is
  most of that, so the workflow frees space first and caches the editor between runs. If it still runs out, the next
  step is a larger runner.

## What I deliberately did not do

No new art and no new UI elements. Anything I add to a panel or the HUD is layout I cannot see, and a misplaced button
is worse than no button. The quality-of-life work that survives that limit is the tap protection, the focus pause, the
guide keys following the ladder, and the star rule for long shifts. The bigger quality-of-life ideas that need art
(a mute button in the pause panel, a level goal on the intro card, a combo counter) are listed here so they can be
designed properly instead of guessed at.

## Apply it

```sh
cd <your ma2edat-3m-ibrahim checkout>
git checkout -b feature/levels-and-qol
git am /path/to/ma2edat-0.5.0.patch      # the eight commits, in order
```

If `git am` stops, `git am --show-current-patch` shows the commit it choked on; `git am --abort` puts the branch back.
It was verified against `main` as it stood on 20 Nov 2026 (`dcc36e4`), where all eight commits apply without a
conflict, so it is only needed for a fresh local copy: the branch `feature/levels-and-qol` already holds them.

Two files are new inside `Assets/`, so Unity writes `Version.cs.meta` and `LevelCheck.cs.meta` the first time it
imports them. Commit those two afterwards, like every other asset in the project.

`git log --oneline -8` should then read:

```
Levels: an editor check for the ladder
Version: one place for the version, and ProjectSettings that match
...
```

Then open the project in Unity 6.6, let it import, and run **Maeda → Debug → Validate Levels**, then
**Maeda → Debug → Balance Check**, then **Maeda → Debug → Render Screenshots** to look at the new levels before
building anything.
