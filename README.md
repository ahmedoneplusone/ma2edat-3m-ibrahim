# عربية عم إبراهيم

An Egyptian Arabic time-management game built with TypeScript, Capacitor 8 and local art and audio. The original Unity game stays separate. The app uses the repo's existing identifier `com.aw.ma2edat3mibrahim`; change it before signing to keep both apps on the same phone. Saves live locally in the WebView. There is no Unity save migration, account, analytics, ads or online service.

## Play

Tap **العب**. The clock starts on the first station tap. Split bread onto two free plates. Tap the aluminum edra to fill bread, or tap a fryer to start a batch. Tap the fryer again once ready for each of the two portions. Empty a burnt fryer with a tap. Tap anywhere on a dish to select it. Only the highlighted plate receives fillings. Use the green check to send the food to the least patient matching customer, or tap a particular customer. Hold a plate for 520 ms to clear it.

Day 4 introduces eggs. Tap the blue saucepan to boil two initially. When ready, tap again to transfer one to an empty plate. Day 6 adds ful with egg. Fill bread with ful first and add a boiled egg before serving. Boiled eggs hold until used.

With base equipment, tap the kettle to boil water for three seconds, then tap once per cup for up to two cups. Tap an empty ful pot (five servings) or tomato or lettuce tray (three servings) to refill in 2.5 or 2 seconds respectively. Add tomato after filling a sandwich. For a mixed order, add both beans and fries to the same piece of bread. For a bowl order, choose an empty plate and tap the pot. The picture on the ticket shows each outstanding item.

Serve the displayed smile goal before closing. Clear every ticket without burning anything for three stars. Serve within 5.5 seconds of the previous sale for extra coins, up to a 5× streak. The equipment shop has six upgrades. Each of the first two ranks adds one serving per batch. The last rank cuts cooking or refill time. The kettle, fries, eggs and falafel reach four servings, the ful pot seven and each vegetable tray five. Both vegetable trays share a rank and keep separate supplies. Existing heat ranks and timers transfer to all three cooking stations. Charm transfers to the kettle and tips to the ful pot. There are 24 shifts across الحسين, السيدة زينب and العتبة. The first day is scripted. Later days mix level-specific recipes.

Tahini unlocks on day 11, chili on day 14 and the first combined sauce ticket on day 16. Lettuce starts on day 19 and shares the three-portion, two-second refill behavior of tomatoes. Tap a customer with an unfinished order to read the recipe while the clock is paused. Guests asking for a free meal must be served for the day to count. They wait without a patience limit and pay nothing.

## Development

Use Node 22.12+ and npm. Run `npm ci`, then `npm run dev`. Use `npm test` for simulation and audio-priority tests. For touch tests start the server on port 3000, install Playwright browsers with `npx playwright install chromium webkit`, then run `npm run smoke` and `ENGINE=webkit npm run smoke`. Use BASE_URL for other ports, SHOTS for captures or CHROMIUM for a local Chrome path.

### iOS

Use `npm run ios` to build the web bundle and sync the iOS 15+ landscape project. Open `ios/App/App.xcodeproj` in Xcode 26+, resolve Swift Packages and select the App scheme. Choose a simulator, or set the appropriate signing team for your iPhone.

`npm run export:ios` creates `output/Ibrahim-Xcode.zip` with the built game and local app plugin inside. Unzip, then open App.xcodeproj on a Mac, no npm step required. Internet access is needed for Xcode to resolve the Capacitor Swift package. Run `sh build-unsigned.sh` in that folder for an unsigned IPA. Device installation requires Apple signing. No signing keys are provided.

To prepare the original repository's manual cloud workflow input locally, run `npm run ios` then `node scripts/export-ios.mjs --workflow`. This produces `output/xcode.tar.gz.part00` with the project and scheme aliases required by that workflow. Nothing is uploaded or released by these commands.

### Android later

The shared game, Capacitor Android dependency, adaptive orientation, app-state handling and Android back button support are in place. No Android native project has been generated. When ready, run `npm run build`, `npx cap add android`, and `npx cap sync android`. Set the Android activity to sensorLandscape, add native icon resources, then test with Android Studio.

## Art and sound

Original artwork with a new illustrated version of the chef sprite from Assets/_Game/Resources/Art/Characters/AmIbrahim/am_ibrahim_point.png. Voice recordings and selected kitchen effects are adapted from the user's repository ahmedoneplusone/ma2edat-3m-ibrahim at dcc36e43c8a0eed059aa08db7828e4718091536d. The triple call is extracted from madad and the second يا in ya_sater is lengthened at original pitch. The game uses AAC audio with short edge fades. There is no background music. See SOUND-CREDITS.md for recorded effects. scripts/foley.py creates the quiet synthesized cloth, egg, sip and swallow layers. Customers use visual dialogue only. The Arabic font is Baloo Bhaijaan 2. See notices for third-party licenses.

### Voice direction

| Event | Take | Playback |
|---|---|---|
| Open shift | yalla | 1.33 s |
| New customer | hader | 1.36 s, at least 16 s apart |
| Regular sale | بالهنا والشفا (bilhana) | 1.88 s, at least 10 s apart |
| Streak | يا ولي النعم (three takes) | 1.67–1.84 s, at least 8 s apart |
| Burn | يا ساتر يااا رب | 2.32 s |
| Lost customer or failed day | maalesh | 1.07 s |
| Four or more in a row | kol_elneam, two takes | 2.95–3.23 s |
| Winning any day | مدد مدد مدد يا الله | about 3.9 s |
| Customer reactions | تسلم إيدك يا عم إبراهيم and ربنا يبارك لك | synthesized, occasional |

The extra customer reactions and distant vendor and chatter layer use offline Arabic synthesis with the Piper ar_JO Kareem medium voice. These are separate from the supplied original recordings. The street mix includes the gas seller and traffic from the original street ambience. See QA.md for the test matrix.

The director measures decoded audio buffer lengths. Routine lines need a quiet gap of 2.4 s. Stale lines are dropped. Urgent events may fade out a routine line over 85 ms. An urgent line cannot interrupt another urgent line. Results take priority after a half-second beat. Pausing, leaving the screen, disabling voice, or starting a day cancels speech and stale callbacks. Speech, street ambience and effects have independent saved switches.

### Street view
A 3.1-second introduction shows the neighborhood before service. Tap a station to start immediately. Tap the neighborhood name to look outside for six seconds without spending shift time or customer patience. Tap again to return early. The street includes a bread cyclist, shoppers and a microbus. Fourteen customer portraits rotate across shifts.
