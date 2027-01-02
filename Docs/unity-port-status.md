# Unity port status

Source: the `unity/parity` branch is the Unity game; `/workspace/game` was used only to compare behavior. The iOS simulator validation workflow compiles, runs the Unity self-tests and captures frames. It does not produce an IPA.

## Implemented or under validation

- The original web home screen and navigation, the neighborhood journey and eight-day routes, core kitchen, customers, sauces and the 56-day level structure.
- All seven neighborhood names are represented in the map and day HUD; screen layouts still need visual review.
- Rotating specialty dishes and drinks from day 25, with their original game artwork and recipe tips.
- Charity customers and special occasion rules, including rushes, bus crowds, Ramadan and workshop orders.
- Equipment improvements for the kettle, egg pot, falafel, fries, ful pot and vegetable trays follow the web game’s prices, capacities and timings. Previous extra-plate purchases carry over to kettle capacity; paid legacy egg and falafel benefits are retained, including an older pan that was faster than the web game.
- A 24-star cart expansion adds a fourth plate and lets the kettle boil one round ahead while tea still waits on the table, with a toggle to return to the three-plate layout.
- Endless shifts and one-minute rush challenges have separate scoring, saved bests and result screens. They still need gameplay and balance testing.
- Tapping a plate selects it; its green check serves a matching dish, prioritizing charity and then the least-patient customer. Tapping an order serves that customer if the matching food is ready; otherwise it opens a paused recipe view. The recipe book uses the web layout, illustrated steps and original preparation notes, unlocks dishes as the player progresses and tracks mastery. Optional first-order coaching pauses the clock and customer patience while showing the next action. General how-to-play tips, settings and the recipe book can be opened during a paused shift; leaving or restarting an active shift requires confirmation.
- Later upgrades have offline timers and a coin-based early-completion option; timer and completion state are included in cloud saves. This needs end-to-end device testing.
- The end-of-shift receipt shows sales, service time, waste, tips and earnings. Order prices, patience tips, fast-service and combo payouts follow the web shift; ready falafel and fries burn after 17.5 s (`Upgrades.BurnTime`) on every day and with every pan: the timer turns orange with a flame and red fills it, and earned coins are banked even after a loss. On-screen ingredient counters, long-press plate clearing, and voice priority for the full burn warning are implemented.
- Animated seasonal street weather uses the web game’s rain, haze and drifting leaves. Customer visit milestones and their journal stories have cloud-synced progress. The web’s weekly challenge rotation unlocks cart finishes; existing cart artwork is recolored using the web’s own filters and matching fringe and lamps.
- Daily gifts, tasks and achievements, the web game’s once-per-day fast-service bonus, and the web-style settings/pause screen with independent channel switches, right-to-left volume sliders, battery saving and optional cloud syncing. Rewarded-ad hooks remain inactive.
- The web game’s recorded footsteps, Cairo ambience and core cooking and interface effects, plus the music, are imported for Unity. Walking customers share a quiet, rotating and rate-limited footstep channel. Music and ambience alternate between shifts, pause with the game and are ducked under speech; the final mix still needs listening tests on an iPhone. Credits are in `sound-credits.md`.

- The original iOS icon and Arabic display name are restored. The prototype neighborhood entrance is skipped, the cart-finish sheet and story results/receipt use web-derived layouts, and first-visit lesson cards use the web's actual day-specific instructions. These changes need physical-device visual and accessibility checks.
- Customer atlases warm up across menu frames, and the compositor reuses clip and scanline buffers. Walking redraws target 20 Hz and speaking/eating 30 Hz; this is not a claim of 60 fps. Measure frame times and interaction latency on real iPhones before claiming smoothness or parity.

A change listed here is not a claim that it has passed phone testing. Check the latest Unity compile/self-test and iOS simulator run for the branch head, and review the frames on actual small screens before release.

Legacy LFS artwork has explicit checkout rules and a PNG signature check in both Unity jobs. Validate the latest run before assuming those assets import correctly.

## Menus (24 December 2026)

- Every menu is built from one kit, `Resources/Art/Kit`, baked by `Tools/art/gen_kit.py` from the web game's CSS and drawn by `GameMenus.cs`: the same sheet, red banner, X, buttons, tabs, switches and brown numbers. New screens should use `OpenSheet`, `KitButton`, `Word` and `SheetNumber`, not new captures.
- Settings and pause are one screen: a switch and a slider for each sound channel, then battery, vibration and iCloud.
- The notebook has four tabs: customers, challenges, achievements, recipes. The daily gift and tasks are one sheet, opened from the gift button on home and by itself once a day.
- The old map, achievements page, outfit page and their art are out of reach. Outfits took coins and changed nothing, because the pose code they need is switched off. `ShowMap` now returns home.
- The compile check photographs every screen with a software renderer (`Editor/Review.cs`, `GameReview.cs`) and saves the pictures and tap areas in the run's `frames` artifact. It costs Linux minutes only.
- The simulator flows in `StartScreenshotFlow` (settings, shop, weekly) still tap the old layouts and need updating before that workflow is used again.

## Full review (24 December 2026, evening)

- `GameReview.cs` now opens every state the game has: all seven districts, kitchen stages, every lesson, both result kinds with and without a video offer, tablets and wide phones, plus motions as rows of frames (`ReviewMotions`). Motion runs on `Game.Now`, which the review can drive.
- Lessons, the order card, the recipe book, help, the receipt, the expansion and the shop are drawn by `GameScreens.cs` on the kit. Their old captures under `Resources/Art/Web` are only still loaded by the self tests.
- Sheets open with `SheetIn` and close with `SheetOut`. Food flies to plates with `Toss`: the order counts from the tap and only the picture waits.
- Notices (tasks, achievements) belong on the cart's front board, never over the customers' orders.

## Remaining work

- Validate the new seven-neighborhood journey and eight-day route on phones, including locked levels, saved stars and the link to the existing map’s tasks, achievements and recipe book. Its artwork and round day buttons follow the web route; locked days use a smaller, legible lock icon.
- Validate the web-style two-tab upgrade shop and its day-one availability, including insufficient funds, offline timers, time skips, expansion and the link to the port’s cosmetic market. The expansion and time-skip sheets now follow the web layout.
- Verify the home screen and navigation, both challenge modes, the cart expansion and boiling tea ahead on actual phone screens.
- Verify the settings and pause screen, all four volume sliders, guided lessons, general help and the recipe book on devices, including layout, artwork, unlock order and saved mastery.
- Android's progress backup (README, «Progress backup on Android») works with the whole game on a virtual Android 15 phone. Still to try on a real one: Google Play Games once its number is in `GoogleIds.cs`, a real purchase, and a second phone.
- Verify legacy upgrade migration, timed upgrades and coin-based time skips across app restarts and cloud-save merges on devices. The iOS iCloud entitlement is currently disabled in `IosCloudCapability`; cross-device syncing requires an appropriately configured Apple app identifier and signed build, and is not yet verified.
- Verify customer friendship stories, weekly challenges and cart finishes on devices, including their artwork, saved progress and cloud merges. Verify weather effects and the cart-finish fringe and lamps.
- Verify the shift receipt, order payouts, fast-service daily rewards, failed-shift banking and the complete level economy against the web game. Complete a screen-by-screen, animation, sound and gameplay comparison, including every specialty and occasion.
- Run physical iPhone usability, performance, audio and save-migration tests. Android support remains a later task; no Android build is requested.
- The coin store stays closed until the stores are connected. Ads (Ahmed, 1 Jan 2027: as in Save the Dates) run on Google's test ads in every build but the store one: README, «Ads». Build an IPA only when requested.

## The kitchen (Ahmed's pick, 26 Dec 2026)

It no longer follows the web's play screen. All positions are constants in `Game.cs` near `PlateSpot` and `HobBack`; the table is one picture, `Kit/counter` (`Tools/art/gen_counter.py`), so the board, the steel tray and the hob in it must move together with the code. The table is one level top seen a little from above; its lines run to one point.

- **From the left:** the ful pot on its own stool in front of the cart (no burner, only the round refill dial), bread and two places for tea glasses; behind them lettuce, tahini, tomatoes and shatta, with the dish of the day over the glasses; the plates two by two on the wooden board; in front of it one steel tray with the three big dishes, falafel, fries and boiled eggs; the gas hob at the right. Nothing may overlap.
- **The hob** (`GameStove.cs`, burners from `Tools/art/gen_stove.py`): four burners, there on every day. Fries and falafel at the back (drawn at `HobBackK`), eggs and the kettle in front (`HobFrontK`); a run of gas pipe joins each pair. The fire is lit exactly while the timer runs, and while ready food can still burn.
- **عم إبراهيم** stands in the same place; his robe (`Kit/host_robe`, `Tools/art/gen_robe.py`) goes on down out of the screen, so he leans from his feet, not from his chest. The original pictures of pans, pot, kettle, bread, plates and dishes are untouched.
- **The street** is out of focus (2 design units, `ArtImport`) and keeps its own shape; on a tablet it fills the picture to the top.
- **The boiled egg** on a plate is its own picture (`Food/plate_egg`, `Tools/art/gen_egg_plate.py`). It used to be the order's icon, which hangs from its corner and so landed at the plate's top right.
- **The sauces** (Ahmed, 2 Jan 2027; `GameSauce.cs`, pictures from `Tools/art/gen_sauces.py`): a bottle stands after each tray, so the two are 105 units apart and every tap area is at least 43 wide (44 points on a phone). One tap does it all, in sight: the bottle lights up in the chosen plate's yellow and leaves its place, turns over the sandwich, draws its line from end to end and goes back, in 0.65 s; a ring and a pale bottle keep its place until then. Tahini comes over from the left and draws the upper, cream line, shatta from the right the lower, red one, so both can pour at once. The order counts from the tap. When nothing on the plates takes the sauce, the tapped bottle shakes in a red light. The line is part of every `Sandwich/plate_*A*` and `*H*` picture, so plates, order cards, recipes and the receipt agree.
- **Big dishes:** falafel, fries and boiled eggs (`Kit/heap_*`, eggs from `Tools/art/gen_egg_heaps.py`). A ready pan or pot is emptied into its dish by a tap (`Collect`); the dish holds 8 portions, does not burn, and shows its count. A tap on the dish gives one portion to a plate (`Portion`). A pan that does not fit stays in the pan and can still burn.
- **Ful and falafel** took the place of ful and fries (Ahmed, 26 Dec 2026). Its key in the code is still `mix`, so saved progress carries over; the pictures come from `Tools/art/gen_foul_falafel.py`. The second filling may go in before or after tomato, lettuce and sauces, as long as somebody ordered exactly that (`MixFits`). New dishes now arrive: ful with egg on day 5, bowl of ful 6, falafel 7, ful with falafel 9.
- **Eggs** go into empty bread; ful and egg mix in either order. New sandwiches `eggs` and `eggsA` (tahini) from day 12. An egg tap looks at the orders to choose bread or an empty plate.
- **Tea** (`GameTea.cs`): the kettle boils, whistles (`whistle.ogg`, `Tools/art/gen_whistle.py`) and is poured: glasses fly over and land on their places on the table. A tap on a glass serves the first customer who asked for tea; with only tea left on an order, a tap on the customer does it too. 1 glass a boil; upgrade 1 boils faster, 2 is the bigger kettle with 2 glasses, 3 boils faster again. While a glass waits the kettle does not boil, except on the bigger cart, which boils one round ahead (`ReserveKettle`). A mint tea or sahlab is made from a glass on the table.
- **Station names** are gone; a note appears only when something is empty, filling or must be cleaned.
- **Coin store:** `ShowCoins`, opened from the coin counter on the home screen and in the market. `CoinStore.Provider` is null in test builds, so the buttons only say that buying is closed.
- The review also writes `bot.txt`: a bot plays 13 days at two speeds with no upgrades, and `TeaCheck` boils, pours, serves and boils ahead by tapping only.

## Lessons, taps and music (25 Dec 2026)

- **Lessons** (`GameCoach.cs`): the screen goes dark except the thing to tap and the order it is for; a hand taps on it; one sentence (`Kit/w_ls_*`) says what to do. Only the lit thing, pause and «تخطّي الشرح» answer. A lesson stops the clock, patience and burning, **never the cooking**. `LessonCheck` in the review plays every lesson out of order. Day 2 teaches tea: boil, wait for the whistle, tap the glass. Whoever is past day 2 sees the glass step once (`BeginTeaCoach`).
- **Taps:** every finger counts, and a near miss goes to the nearest target. A refused tap says why (`Say`).
- **Refills:** ful, tomatoes and lettuce refill by themselves when they run out. The kettle does not (Ahmed's rule): the player boils every round.
- After a pause a running shift counts 3, 2, 1. The market can be opened from the result when an upgrade is affordable. The screen stays awake during a shift.
- **Music:** two hummed takes take turns on the menus (`menu`, `menu2`) and two livelier ones in the kitchen (`day1`, `day2`). Where they come from, how they were cleaned and altered, and the rights still to confirm: `sound-credits.md`. It plays 8% faster in the last 15 seconds.

## Size of the app

0.7.0 was a 243 MB download and 1.48 GB on the phone. Measured from that ipa: 1.42 GB was pictures stored as raw RGBA, half of them pictures no screen asks for any more, and 43 MB was private symbols.

- **Mipmaps keep a picture raw.** Unity compresses a picture with mipmaps only when both sides are powers of two, and it says nothing otherwise; `GetPlatformTextureSettings` still reports ASTC. That is why every build up to 0.8.0 carried about 730 MB of raw pictures. Only pictures drawn at about a third of their size keep mipmaps now (`ArtImport.Shrunk`); the review writes how small each one is drawn into `scale.txt`, and the build log says how much is still raw.
- **Old art is gone from `Resources`.** Everything under `Resources` ships whether it is used or not, so 779 pictures that no code names (the web lesson cards, the old shop, skip and expansion sheets, the old customers...), a second copy of the sounds and five design pages were removed. They are in the history before this change. When a screen is replaced, take its old pictures out too.
- **The phone gets ASTC 4x4** (`ArtImport`), a quarter of the memory. 46 dB on average against the original; 18 small detailed pictures stay raw (`KeepRaw`).
- **Private symbols are stripped** while packaging the ipa. The full file is kept with the run as `unity-ios-symbols-*`, for reading crash reports.
- The cloud check fails if a screen, the bot or a lesson asks for a picture that is not in the project (`Logs/Review/missing_art.txt`).

## Orders must not look alike

The bowl of ful (from day 7) had no art of its own in `ArtAlias` and borrowed the ful sandwich, on the order card and on the plate, so a customer refused food that looked exactly like the card. It uses `Web/bowl` now, and a self test fails if two orders, or two plated foods, share a picture. The ful pot fills a bowl first when a bowl is owed and no ful sandwich is, or when an empty plate is selected (`BowlFirst`).
