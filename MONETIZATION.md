# iOS build 26
The game is playable offline. All 24 levels, coins and upgrades are available through regular play. Coins earned in play and optional consumable coin packs share the same balance. No energy system or subscriptions.

An interstitial can appear only on Next Day after the first win of day 5, 10, 15 or 20. Two per app session at most, with a ten-minute cooldown saved across restarts. No delayed placements. No ads when offline, when entitlement or price is unavailable, or while consent is required. Only non-personalized ads are requested. Players can access purchase, restore and privacy options in the home settings under من غير إعلانات.

## Testing on Mac
Open App.xcodeproj, resolve packages and select scheme App. Add Cart.storekit to the project without target membership, then select it under Edit Scheme → Run → Options → StoreKit Configuration. The $2.99 test price is illustrative. Use Apple's transaction manager to check success, pending approval, cancellation, restore and revocation. Use Google's included sample IDs during development. Verify dismissal on a signed device, then verify airplane mode. No purchase or ad is needed to advance.

## Before releasing
1. In App Store Connect for com.aw.ma2edat3mibrahim, configure the paid apps agreement and one non-consumable named com.aw.ma2edat3mibrahim.noads. Set localization, review details, price and availability. Disable local StoreKit configuration for Apple sandbox and production. The app uses StoreKit's localized price and verified current entitlements. No self-hosted purchase server is needed.
2. Configure AdMob privacy messages and review audience, age restrictions, privacy disclosures, ad rating and applicable consent requirements before enabling real ads. Configure the iOS app ID in App/Info.plist and set VITE_IOS_INTERSTITIAL to the matching iOS ad unit before npm run export:ios from the source project. Update SKAdNetwork identifiers per Google's current guidance. Never test with live inventory. Players can revisit privacy choices through the purchase panel.
3. Build a new native binary with Xcode. Older unsigned IPAs lack both new plugins. Verify on device and through TestFlight, including a fresh install with a prior purchase. Submit the non-consumable for review with the app.


## Upgrade timers and coins
The first upgrade in each category is immediate. Ranks two and three take 90 and 300 seconds. Each runs independently on local time, including offline. Stats apply at shift start. Finish early with ordinary coins at one coin per started ten seconds beyond the free final 15 seconds. A player can always wait and keep playing.

Create three consumables in App Store Connect and submit them alongside the non-consumable. Use the following identifiers and choose prices there. Cart.storekit uses illustrative US prices only.

| Product | Coins | Test price |
| --- | ---: | ---: |
| com.aw.ma2edat3mibrahim.coins150 | 150 | $0.99 |
| com.aw.ma2edat3mibrahim.coins400 | 400 | $1.99 |
| com.aw.ma2edat3mibrahim.coins900 | 900 | $3.99 |

Keep NativePurchases.autoFinishTransactions false. Verified transaction IDs are saved together with the local balance before finishing. Unfinished purchases are checked on launch and resume. Test interruption, Ask to Buy, repeated callbacks, cancellation and failed persistence in sandbox. The wallet is device-local and susceptible to local editing. Finished packs cannot be restored through Restore Purchases. Deleting app data can erase the balance. No cross-device sync or automated refund reconciliation is included.
