# مائدة عم إبراهيم (ma2edat 3m ibrahim)

An orders game set at a Cairo foul cart, built in Unity 6 with the Universal 2D template. The name is provisional.

It follows the setup of the earlier game «الحق التمر!» (Save the dates): the same Unity version, the same folder layout
under `Assets/_Game`, and the same two manual cloud builds.

## Open the project

1. Open the project in Unity 6.6.
2. Choose **Maeda → Apply Project Settings**. It sets the file-safe product name "ma2edat 3m ibrahim" (phones show
   «مائدة عم إبراهيم» under the icon), landscape only, linear colour, IL2CPP ARM64 and the provisional app id
   `com.aw.ma2edat3mibrahim`.

There is no playable scene yet. How the game plays is written in `Docs/gameplay-spec.md` (Arabic): half-loaf sandwiches
with fillings in any order, plates, whole loaves by count, and the order in which the stations open over 24 levels.

The art for the play screen is in `Assets/_Game/Resources/Art`; `manifest.json` there lists each sprite's design size,
where the stations sit on the 844x390 design screen, and where the prep plates are. `ArtImport` reads it to import every
picture as a sprite at 0.01 world units per design unit. Timer rings and ticks are not drawn into the cooker sprites:
the game draws them. The phrases painted on the cart are baked into the pictures.

## Layout

| Folder | Contents |
| --- | --- |
| `Assets/_Game/Resources/Art/Stations` | Everything on the worktop, one sprite per state: cookers, the plate each cooked food comes out on, cutting board, prep plates |
| `Assets/_Game/Resources/Art/Food` | What sits on a prep plate: the half loaf with each of its 16 filling sets, the whole loaf, and each plate food twice (`food_*` alone, to draw over a prep plate; `dish_*` on a small plate, for menus and order papers) |
| `Assets/_Game/Resources/Art/Cart` | The whole cart, its wheel and its painted signs |
| `Assets/_Game/Resources/Art/Dishes`, `UI`, `Backgrounds`, `Characters` | Later-neighbourhood items, UI pieces, the two play-screen background layers, the cook and the customers |
| `Docs` | The gameplay specification |
| `Assets/_Game/Scripts/Editor` | Menu items (`Maeda.Editor`): project settings, builds and exports, the art importer, the Arabic app name |
| `Tools/cloud` | Scripts that send an export to GitHub and re-sign the cloud-built APK |
| `.github/workflows` | Manual cloud builds: Android APK and unsigned iOS .ipa, fed from export branches |

## Cloud builds

Both run only when started by hand from the Actions tab. They compile a project that Unity exports on the Windows PC and
that is pushed to a transport branch as split archive parts:

- **Android APK (manual)** reads `android-gradle-<build>` and puts the APK on `android-apk-<build>`; the PC re-signs it.
- **iOS IPA (unsigned, manual)** reads `ios-xcode-<build>` and publishes the .ipa on the pre-release `ios-build-<build>`.

The export menu items (**Maeda → Build**) and the scripts in `Tools/cloud` are carried over from Save the Dates;
`Tools/cloud/README.md` has the steps. They need the project on GitHub and an upload key in `Tools/_signing`.

## Purchases

Two kinds of thing are sold, in Egyptian pounds (Ahmed, 2 January 2027), through Unity IAP (`com.unity.purchasing`):

| Product (the same name in both stores) | Kind | Price in Egypt | Gives |
| --- | --- | --- | --- |
| `maeda_no_ads` | non-consumable (Google Play: one-time product) | 19.99 EGP | no full-screen ad after a day, for good |
| `maeda_coins_1` | consumable | 10 EGP | 300 coins |
| `maeda_coins_2` | consumable | 20 EGP | 650 coins |
| `maeda_coins_3` | consumable | 30 EGP | 1,050 coins |
| `maeda_coins_4` | consumable | 50 EGP | 1,900 coins |
| `maeda_coins_5` | consumable | 100 EGP | 4,200 coins |

The names start with the game because App Store Connect can refuse one that another game of the same account already has, and a
name can never be changed or used again. `Game/CoinStore.cs` holds this list, and how the coins were set is in
`Docs/progression.md`. To leave the biggest pack out, take its line out there, or never make it in the stores: the page shows
only what the store has. The price on a button is always the store's own, in the player's currency. The pounds in the code show
only in a build on Google's test ads.

- `Game/Purchases.cs` is the one door to the stores. Something paid is saved first and closed at the store after, so a
  purchase cut off by a crash or a lost connection comes back at the next start.
- `Game/Paid.cs` writes every paid purchase down under its own number, in the same save as its coins: it pays once however
  often the store hands it over, also when two phones share a cloud save.
- "No ads" belongs to the store account. It is read at every start, and «رجّع مشترياتي» on the coin page restores it, as Apple
  requires. Coins are spent, so stores don't restore them: they live in the save, and «Progress backup on Android» below is
  what brings them back there.
- The page (`ShowCoins` in `Game/GameScreens.cs`) opens from every coin counter in the menus, and from the settings until
  "no ads" is bought. In the Editor Unity's pretend store answers.

**Before the public release**

1. App Store Connect: sign the Paid Apps agreement with the bank and tax forms, then make the six products above. Choose
   Egypt as each product's base country and check that the price is offered as it stands here; if only .99 endings are
   offered, take 9.99, 19.99, 29.99, 49.99 and 99.99. Apple reviews the products together with the first version that has them.
2. Google Play Console: a payments profile, then the same six as one-time products with the price set for Egypt. Upload
   a build with the billing library to a test track first. Leave "multi-quantity" off: the game gives one pack a purchase.
3. Sell in Egypt only, or set the other countries' prices by hand. Converted, the smallest pack would be about 0.19 US
   dollars.
4. Buy, cancel, restore and reinstall once on a real iPhone and a real Android phone with the stores' test accounts.

## Progress backup on Android

Days, stars, upgrades, looks, coins (earned and bought) and "no ads" come back after a reinstall or on a new phone. Three backups
carry the same save, because none of them reaches every player:

| Backup | Brings it back | Needs |
| --- | --- | --- |
| Google Play Games saved games | on any phone with the same Play Games account, and keeps two phones together | the player signed in; our number from Play Console |
| Block Store, part of Google's services on the phone | on the same phone, seconds after the change; on a new phone that is set up from the old one | the phone's own backup switched on. No sign-in, no account of ours |
| Android's own daily backup | on the same phone, or a new one set up from it, as the save was at the last backup (about once a day, on Wi-Fi) | the phone's own backup switched on |

- `Game/GoogleSave.cs` decides when a copy goes out and comes in, `Plugins/Android/MaedaBackup.java` carries it to Google and back,
  and `Editor/AndroidBackup.cs` writes what both need into the built app. The libraries are in `Editor/MaedaDependencies.xml`.
- A copy is always read and joined before it is written over (`CloudSave.Merge`). What only grows takes the larger. Coins are
  added up by install (`Game/Wallet.cs`): every install keeps its own count of what it earned and spent, and every paid pack counts
  once. So the order in which copies arrive doesn't matter, nothing is lost and nothing is paid twice.
- A purchase is closed at the store only when a copy with its coins is kept, or after half a minute without one. If the game is
  deleted in between, the store hands the purchase to the next install.
- The switch «حفظ Google» in the settings is on while the player is signed in, and a tap on it signs him in or turns it off. Until
  he is signed in, the coin page offers it too.
- The iPhone's save is not part of this and works as before. Its iCloud copy is still switched off: `Editor/IosCloudCapability.cs`.

**Before the Android test**, once the game is in Play Console under its final app id (`ProjectSetup.AppId`; the keys below belong to
that id, so nothing of this can be done earlier):

1. Play Console > Grow users > Play Games Services > Setup and management > Configuration: create the project ("No, my game doesn't use
   Google APIs"). Under Edit properties, turn **Saved Games** on. Google may take a day to start it.
2. Credentials > Configure: the OAuth consent screen in Google Cloud, with the scopes `games` and `games_lite`. Publish it.
3. Credentials > Add credential > Android, twice, both with the app id: once with the SHA-1 of the **app signing key** (Test and
   release > Setup > App signing), which every phone that installs from Google Play needs, and once with the upload key's.
4. Put the **Project ID** (digits, under the game's name on the Configuration page) into `Game/GoogleIds.cs`.
5. Testers: add the test's track under Release tracks, and Ahmed's own address. Before the release, publish the Play Games Services
   project **before** the game.
6. Data safety form: saved game progress goes to Google Play Games (and Google's gamer name, analytics and diagnostics with it).
   The new privacy policy names the backups.
7. On a real phone: buy a pack with a test card, delete the game at once, install it again. Then the same save on a second phone.

Without the number, the two backups of the phone itself work, and nobody is asked to sign in.

Tried on a virtual Android 15 phone with the whole game (2 January 2027): with the phone's backup on and nobody signed in, the day,
coins, packs, "no ads" and the outfit were back seconds after the game was deleted and installed again, and a purchase that the
store handed over twice counted once. With the phone's backup off, the game came back empty: only signing in helps that player,
which is why the coin page offers it. Google's own sign-in, the real store and a second phone are still to be tried (step 7).

## Ads

Google AdMob (`com.google.ads.mobile`, from OpenUPM as Google documents), by the same idea as in Save the Dates.
**`Game/AdIds.cs` is the only place for the AdMob ids**; while one is missing the game shows Google's own test ads, and every
build that is played by anyone who works on the game stays that way. The Editor shows none.

**The full-screen ad.** `Game/DayAds.cs` has the rule: one after a finished day, won or lost, on the way from its result card to
the next day, home or the market. None during a day, over the result card, on an instant retry, in the challenges, in a new
player's first three days (`DayAds.FirstDay`), after a day in which the player watched a video, or ever again for a player
with `maeda_no_ads`. With no ad waiting, play goes straight on.

**The two videos** a player may choose (`Game/Ads.cs`, and `ResultReward` in `Game/GameScreens.cs`), on the result card from the
same day on: one more minute for a day that was lost, once in that day, and a won day's coins a second time, once a day. The
button says what the video gives before it starts and is only there while one is waiting. The reward is saved the moment
Google says it is earned. They stay for a player who bought `maeda_no_ads`, since he is the one who asks for them.

`Game/AdMobAds.cs` loads and shows both kinds.

| Limit on the ads | Where |
| --- | --- |
| Rating G (all ages) at most | in the code, `AdMobAds.Init` |
| Every request marked as for a child: no ads chosen from interests, no advertising id, no tracking question on iPhone | in the code, `AdMobAds.Init` |
| Android's advertising id permission taken out of the app | in the code, `Editor/AdSetup.cs` |
| The topics that are blocked, the same as for Save the Dates | on AdMob's website: the app > Blocking controls > Sensitive categories |

The game is silent under an ad and takes its sound back after it (`Sound.Hush`): Google's ads leave the iPhone's audio
session in a category that the ring switch silences.

The Xcode project brings Google's ads in as Swift packages, which `xcodebuild -project` fetches by itself. CocoaPods is
switched off in `ProjectSettings/GvhProjectSettings.xml`: the cloud Mac has it, and would otherwise run it on an empty Podfile.

**Before the public release**

1. AdMob: this game for iPhone and for Android, and for each one Interstitial and one Rewarded ad unit. The six ids go in
   `Game/AdIds.cs`, in the store build only.
2. Google Play, target audience: 13 and over. Its families policy does not allow videos that cannot be closed after five
   seconds, rewarded ones included, for children or for players of unknown age (support.google.com/googleplay/android-developer/answer/9893335).
3. Publish the new privacy policy with the release: the page that is online says that the game has no ad network. It has to
   name the ads, the videos and the purchases.
4. Answer the stores' forms for Google AdMob and Unity IAP: «contains ads», «in-app purchases» and data safety on Google Play, the
   privacy labels on the App Store.
5. `app-ads.txt` from AdMob, at the root of the developer website that the store pages name.

## Design documents

- [Concept art canvas](https://claude.ai/artifact/4xNEMtY43Wj5jbfEypqLdy)
