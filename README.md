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

## Design documents

- [Concept art canvas](https://claude.ai/artifact/4xNEMtY43Wj5jbfEypqLdy)
