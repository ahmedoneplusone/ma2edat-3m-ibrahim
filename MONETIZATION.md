# iOS build 24
The game is playable offline. All 24 levels, coins and upgrades are available through regular play. No consumable currency, paid retries, energy, subscriptions or paid boosts.

An interstitial can appear only on Next Day after the first win of day 5, 10, 15 or 20. Two per app session at most, with a ten-minute cooldown saved across restarts. No delayed placements. No ads when offline, when entitlement or price is unavailable, or while consent is required. Only non-personalized ads are requested. Players can access purchase, restore and privacy options in the home settings under من غير إعلانات.

## Testing on Mac
Open App.xcodeproj, resolve packages and select scheme App. Add Cart.storekit to the project without target membership, then select it under Edit Scheme → Run → Options → StoreKit Configuration. The $2.99 test price is illustrative. Use Apple's transaction manager to check success, pending approval, cancellation, restore and revocation. Use Google's included sample IDs during development. Verify dismissal on a signed device, then verify airplane mode. No purchase or ad is needed to advance.

## Before releasing
1. In App Store Connect for com.aw.ma2edat3mibrahim, configure the paid apps agreement and one non-consumable named com.aw.ma2edat3mibrahim.noads. Set localization, review details, price and availability. Disable local StoreKit configuration for Apple sandbox and production. The app uses StoreKit's localized price and verified current entitlements. No self-hosted purchase server is needed.
2. Configure AdMob privacy messages and review audience, age restrictions, privacy disclosures, ad rating and applicable consent requirements before enabling real ads. Configure the iOS app ID in App/Info.plist and set VITE_IOS_INTERSTITIAL to the matching iOS ad unit before npm run export:ios from the source project. Update SKAdNetwork identifiers per Google's current guidance. Never test with live inventory. Players can revisit privacy choices through the purchase panel.
3. Build a new native binary with Xcode. Older unsigned IPAs lack both new plugins. Verify on device and through TestFlight, including a fresh install with a prior purchase. Submit the non-consumable for review with the app.
