# Cart quality passes

Baseline source is commit 60c990f. Keep the read-only comparison material in /workspace/shared/downloads/baseline16. Work from the newer commits in /workspace/game, preserving user edits. The game directory is separate from the original Unity checkout. It is the TypeScript source, while the GitHub iOS build branches only carry prepared Xcode input. Use sequential new build numbers on iOS. Never build Android during these passes.

## Repeatable checks

- Run npm test, npm run build and serve dist on port 3000. The static server is usually already active.
- CHROMIUM=/usr/bin/chromium node tests/smoke.mjs runs the tutorial, settings, upgrade purchase and tea.
- CHROMIUM=/usr/bin/chromium node tests/touch.mjs checks late recipes, pause, free meals, toppings and orientation. Set SHOTS to a separate temporary folder for screenshots.
- CHROMIUM=/usr/bin/chromium SEED=7919 node tests/campaign.mjs checks the entire campaign with an accelerated frame clock. Vary SEED, WIDTH and HEIGHT.
- To run these tests under WebKit use ENGINE=webkit PLAYWRIGHT_SKIP_VALIDATE_HOST_REQUIREMENTS=1 GST_PLUGIN_PATH=/tmp/libs/usr/lib/x86_64-linux-gnu/gstreamer-1.0 in this cloud workspace.
- npx tsx scripts/balance.ts 100 .7 0 runs 100 sequential simulations per day with 700 ms per decision and no upgrades. Adjust tap speed and upgrade tier to compare play styles. These simulations do not measure real player difficulty.

## Pass log

1. Baseline captured. Fixed second bread tap taking the last empty plate. Added illustrated recipe help, four-second pan warnings, host reactions, voice lines and separate street audio. Both browser engines cleared 24 days in the campaign checks.

## Remaining session

The comparison build is 16 (47586ed). The user removed the five-hour cutoff. Continue scheduled passes until the user says stop. Work on concrete fixes in each pass. Suggested coverage includes audio timing and character reactions, touch targeting at narrow aspect ratios, cooking animations, accessible settings and feedback, progression and economy, state persistence, and final integration. Check git status and verify the server serves the current dist. Keep user changes intact. Document actual results, not just plans. Refresh the latest verified snapshot and game preview when useful. Only use a new iOS branch and release on the final pass, after verifying unpublished changes. Check that the next number is unused before using the workflow in /tmp/build16.sh as a template. Keep main intact. Do not claim on-device tests.

### 05:11 UTC • Plate gestures
Reproduced bread disappearing after sliding 30 CSS pixels during a hold on a 568×320 viewport. Movement over 16 pixels now cancels clearing, as do blur and resize. Updated Arabic help. All 20 unit tests and production build passed. tests/hold.mjs passed in Chromium and WebKit at 568×320 and 320×568 with mouse pointer drags and deliberate holds on touch-enabled pages. No device test. Include in final iOS build.

### 05:41 UTC • Speech clarity
Frying now fades under dialogue and returns smoothly. A late-decoding pan loop can start during active cooking. Chef mouth and caption wait for playback rather than appearing during pre-roll. Production build and 21 unit tests passed. Chromium and WebKit smoke tests measured pan gain below 0.10 during speech and above 0.19 afterward, plus pause/resume, victory, shop and portrait tea. No device test.

### 06:11 UTC • Portion feedback
Arabic accessibility labels distinguish cooking, idle, refill, remaining servings and burnt pans. Two ready portions bounce in sequence and the final portion settles centrally, respecting reduced motion. Production build and all 22 unit tests passed. Chromium and WebKit tests/hold.mjs verified the fries 2→1→0 sequence, labels and reduced-motion switch at 568×320. No physical VoiceOver test.

### 06:43 UTC • Protect active shifts
Home and retry now confirm before losing in-progress orders. All 23 unit tests and production build passed. Chromium and WebKit touch tests confirmed cancellation, retry, exit and frozen timers during the prompt at 568×320.

### 09:12 UTC • Audio setting accessibility
Switches expose checked state and keep keyboard focus without rebuilding the pause menu. All 23 unit tests and production build passed. A forced tap missed Home during menu animation in Chromium. Test now waits for menu controls to settle. Chromium and WebKit then passed full touch suite including keyboard and touch switch changes. Physical VoiceOver untested.

### 09:44 UTC • Topping guidance
Invalid toppings now suggest a different plate only when the addition would finish a requested item. Duplicate toppings get their own Arabic hint. The glow respects reduced motion and does not move selection or spend stock. Production build and 24 unit tests passed. Chromium and WebKit tests/hold.mjs verified the lettuce suggestion, selection and correction at 568×320.

### 10:14 UTC • Serving preview
Selected ready plates mark the recipient with a green check and Arabic accessibility label using the same priority as serving. Production build and 25 unit tests passed, including duplicate requests, urgency, charity and direct taps. Chromium and WebKit tests/hold.mjs confirmed selection changes and clearing after service at 568×320. Inspected the Chromium preview.

### 10:43 UTC • Results guidance
Failed shifts show the passing target and Egyptian Arabic guidance for lost customers, timeouts and unserved charity orders. Winning tips distinguish missed orders from burns. Ratings expose accessible star counts. Production build and 26 unit tests passed. Accelerated Chromium (568×320) and WebKit campaign tests confirmed a deliberate day-one loss and all 24 wins with upgraded equipment.

### 11:11 UTC • Direct tea service
A customer waiting only for tea gets a ready check and can be tapped to pour one cup. Mixed orders retain recipe help and kettle taps retain automatic routing. Arabic tea help describes the current kettle state. Production build and 27 unit tests passed. Chromium and WebKit smoke tests verified portrait direct service and one cup left.

### Build 18 • Customer motion and vocals
The counter hides the lower body. Alternating upper-body steps enter from the sides, then the tickets appear. Per-portrait bite anchors, cup tilts, heart and disappointed poses lead into opposite-side exits. New 32-bar synthetic voice-only music and vocal stings, updated kitchen effects. tests/visitors.mjs passed in Chromium landscape and WebKit portrait. All 27 unit tests passed. Repacked the unchanged Build 17 shell with 115 verified dist files, tested the extracted IPA in the WebKit campaign (24 wins, accelerated, upgraded) and Chromium smoke suite. GitHub token invalid. No physical iPhone test.

### Build 19 • Full walking and dining sequence
Four new art sheets cover all 14 visitors. Side views use jointed arms, two-link leg motion and ground contact based on travel distance. A three-quarter pose links the side view to the original portrait. Ticket and patience activation wait for arrival. Food-specific animations cover drinking, eggs, spoonfuls and sandwiches. Reactions precede a full walk out in the same travel direction.

The production build and 28 unit tests passed. Both engines exercised the visit animation. Chromium smoke and hold checks and WebKit touch checks passed. The extracted unsigned IPA matched all 119 dist files. The extracted WebKit visitor test timed out waiting for a lost order while recording in parallel. It passed with a 30-second allowance and stronger checks for the walk, ticket reveal and mouth movement. WebKit completed all 24 accelerated levels from the package. The previews are gameplay excerpts with the vocal loop mixed continuously across edits. The close-up plays at about 78% speed. GitHub token invalid. Reused the unchanged iOS executable. No physical iPhone test.

## Build 22 — cart, customers and recorded audio
Restored full-width steel counter, floral front and foreground pot. Waist-up customers keep one canvas through approach, turn, order, food-specific grips, bites, reaction and departure. Removed generated music and customer dialogue. Added recorded market and cart effects with a shared step cooldown. See SOUND-CREDITS.md.
29 unit checks passed. Tested extracted IPA assets in Chromium (24 shifts, visitors, smoke, plate holds, four cart sizes including reduced motion) and WebKit (portrait touch and visitors). Verified 129 built files, unsigned archive and ZIP wrapper. Reused the existing iOS executable because GitHub authentication failed. No physical iPhone test.

## Build 23 — customer turns
Changed torso profiles, waist taper and arm depth ordering. Reviewed six turn angles on three customers with tests/turn.mjs against Vite and recorded level 22 from the unpacked IPA. All 29 unit tests and Chromium visitor and cart checks passed at four cart sizes. Verified unsigned package using the existing native shell. No physical device test.

## Build 24 — optional permanent ad removal
Added iOS StoreKit and AdMob plugins, a local StoreKit catalog and a first-win-only ad policy. All 32 unit checks, 24 Chromium campaign days, smoke checks and simulated iOS cancellation, purchase, restoration, dismissal and suppression passed. Verified exported Swift package paths and plugin registration. No Xcode or authenticated GitHub runner available. Native SDK behavior, sandbox purchases and ad presentation still require iOS testing. Test IDs only.

## Build 25 — consumable packs and upgrade timers
35 unit tests passed. Chromium simulated StoreKit checkout, duplicate delivery, recovery on reload, timed upgrade and skip, purchase cancellation, restore and ad suppression passed. Production web smoke passed including shop persistence and tea service. Validated four catalog products, manual transaction finishing and ZIP integrity in the standalone Xcode export. No live purchases, native compilation or device testing. Balances and timers use local storage.

## Build 26 — equipment upgrades
Six equipment tracks replace the generic perks. Legacy cooking ranks and timers transfer to all three pans, charm to tea and tips to ful. 39 unit tests passed. Chromium passed all 24 levels, smoke, plate holds and simulated shop purchases. Chromium and WebKit verified upgraded stock and transfers from four to three portions. WebKit passed portrait touch checks. Rechecked Chromium transfers after timer spacing adjustments. The offline unsigned preview uses build 23's executable with 131 verified updated web files. The native project includes purchase and ad plugins but no Mac or physical device was available to test them.

## Cart audio and order readability
40 unit tests, production web build, Chromium smoke and WebKit visitor sequence passed. Compared plain, tomato, lettuce and double-topped falafel at ticket scale. Two preview greetings for face 7 only. Remaining cast needs generation, review and device listening. No new IPA.

## Falafel variants
Three dedicated tomato, lettuce and combined sprites share the plain sandwich's proportions. Chromium and WebKit rendered all eight plain/topped and sauced combinations without duplicate vegetable overlays. Web build and 40 unit tests passed.

## Gemini customer voices
54 local AAC clips for 14 portraits. Driver phrases share one take. Serving fades the correct greeting, with reactions timed to line duration. 42 tests, production web build, Chromium smoke and WebKit visitors passed. Private listening page checked at 375 px for playback, continuous advance and individual selection in Chromium. No iPhone hardware or IPA test.

## Customer delivery
Four new Gemini takes for face 2, 48 existing clips reworked for cadence and emphasis, two gift requests unchanged. Chromium gameplay smoke, mobile A/B player, production build and 42 unit tests passed.

## Build 28 — private soundtrack preview
Captured both Maqam Bayati Morning player streams. Chromium and WebKit verified toggle, pause position and alternating tracks. 42 unit tests passed. Offline IPA uses Build 23 native executable and 196 verified web files. No physical device testing. Confirm Suno licensing before release.

### 35 — expanded campaign
45 unit tests passed. Chromium completed all 56 days, smoke and music checks. WebKit passed portrait touch service and free meals. Reviewed 720×360 menus and day 56, corrected settings overflow and special placement. Verified 212 bundled files against dist and byte-compared all three local WebKit downloads. Unsigned offline package reuses the build 23 executable. New native iCloud and haptic code requires Xcode compilation, signing and device QA.

### 36 — guided orders
First visits offer guided practice or skip. Only the demonstrated station runs during practice. Pause → الوصفات opens the book. Real commerce requires an explicit VITE_ENABLE_COMMERCE=true build. New narration scripts and mixer hooks are present but no Gemini recordings were generated for this build.
48 unit tests passed including all lesson orders across three menu seeds. Cleared 56 days in Chromium with practice skipped. Guided day one passed in Chromium and WebKit. Production smoke and WebKit portrait touch passed after rerunning outside hot reload. Verified 212 public files in the offline unsigned Build 23 shell and byte-compared three local mobile WebKit downloads. No physical device or new native compile.
Build 37 — Preview and unlock cart paint, awnings and lanterns with stars. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 38 — Illustrated seven district journey and selectable day paths. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 39 — Add three friendship chapters for each of fourteen neighbors. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 40 — Track servings and award three mastery medals per recipe family. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 41 — Rotate Saturday challenges with persistent cart prizes. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 42 — Launch sixty second rush with three waves and a final Bayati transition. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 43 — Layer rain, wind, mist and seasonal light behind the counter. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 44 — Reserve the front rail for tips and separate plate, bread and prep rows. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 45 — Unlock an optional fourth prep plate and independent spare kettle at 24 stars. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 46 — Show accurate end of shift sales, tips, average wait and discarded portions. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 47 — Composite the original ladle in front of the pot through all chef poses. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 48 — Keep fast order bonuses and payment amounts beneath the coin counter. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 49 — Discover street reactions from Semsem, the bread rider, the microbus and Ibrahim. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.

Build 49 final regression — 54 unit tests, Chromium 56/56 campaign and smoke passed. WebKit guided shift, recipes and idle hint passed on isolated rerun after one concurrent timeout. Mobile WebKit downloaded and byte-compared all 14 IPAs (36–49) and the latest ZIP locally. Physical iOS installation and native recompilation remain untested. Tap the district name while not in a lesson to explore street reactions. No live commerce.
Build 50 — Lead turns with the head and track plates with individual blinks. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
Build 51 — Animate ladle scoops, individual fried portions and squeeze bottle ribbons. Unit and Chromium feature checks passed. Verified unsigned offline package using Build 23 native shell.
