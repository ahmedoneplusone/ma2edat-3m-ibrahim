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

## Ads

One full-screen Google AdMob ad (`com.google.ads.mobile`, from OpenUPM as Google documents), by the same idea as in Save the
Dates. `Game/DayAds.cs` has the rule: after a finished day, won or lost, on the way from its result card to the next day,
home or the market. None during a day, over the result card, on an instant retry, in the challenges, or in a new player's
first three days (`DayAds.FirstDay`). With no ad waiting, play goes straight on. `Game/AdMobAds.cs` loads and shows them.
**`Game/AdIds.cs` is the only place for the AdMob ids**; while it is empty the game shows Google's own test ads, and every
build that is played by anyone who works on the game stays that way. The Editor shows none.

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

1. AdMob: this game for iPhone and for Android, one Interstitial ad unit each, and the four ids in `Game/AdIds.cs`, in the
   store build only.
2. Publish the new privacy policy with the release: the page that is online says that the game has no ad network.
3. Answer the stores' forms for Google AdMob: «contains ads» and data safety on Google Play, the privacy labels on the App Store.
4. `app-ads.txt` from AdMob, at the root of the developer website that the store pages name.

The "watch a video for more" offers in `Game/Ads.cs` (double coins, one more minute) are a different kind of ad and stay off.

## Design documents

- [Concept art canvas](https://claude.ai/artifact/4xNEMtY43Wj5jbfEypqLdy)
