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
  requires. Coins are spent, so stores don't restore them: they live in the save.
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

**A report about an ad.** Apple asks every app with ads to let players report a bad one (review rule 2.5.18). «بلّغ عن إعلان» in the
settings (`Game.ShowReport`) opens the player's mail app with a ready mail to `AdReport.Address`, or copies it for a phone
without one. The mail carries the game's version, the phone's model and system, and the time, kind and Google code (ad response
ID) of the last three ads and videos, which the phone keeps for this (`Game/AdReport.cs`). To block the ad, within 30 days:
admob.google.com > Blocking controls > Ad review center > search by the ad response ID > open the ad > More > Block and report
ad. Press **Enable** in the Ad review center once, before the release.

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
