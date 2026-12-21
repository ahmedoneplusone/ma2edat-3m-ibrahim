# The art pipeline

Every picture in `Assets/_Game/Resources/Art` is drawn by these scripts as SVG, rendered to PNG with `rsvg-convert`,
and placed by `Assets/_Game/Resources/Art/manifest.json`, which `ArtImport.cs` reads to set each sprite's size, pivot
and pixels-per-unit. Nothing is hand-drawn in an editor: the scripts are the source, the PNGs are the output, and the
manifest is the layout.

## What draws what

| Script | Draws |
| --- | --- |
| `gen_wide.py` | the play screen: cookers, prep plates, stations, the cart, backgrounds, the food on plates. Shared helpers (`P`, `R`, colours) and the layout the export reads (`play2_layout`) live here too |
| `cast.py` | the customer cast, one 170x330 figure per person |
| `gen_ui.py`, `gen_text.py` | the UI pieces and the pre-rendered Arabic words (`Text/*`) |
| `gen_audio.py`, `gen_cook_audio.py` | legacy prototype audio; do not replace the approved recordings with these outputs |
| `import_web_sfx.py`, `import_web_music.py`, `import_web_ambience.py` | convert the approved web effects, selected music and Cairo ambience into Unity audio; see `Docs/sound-credits.md` |
| `gen_achievements_ui.py`, `gen_ads_ui.py`, `gen_ataba_ui.py`, `gen_combo.py`, `gen_daily_ui.py`, `gen_faces.py`, `gen_front2.py`, `gen_guide.py`, `gen_icon.py`, `gen_level_titles.py`, `gen_looks.py`, `gen_map.py`, `gen_order_icons.py`, `gen_outfits.py` | one family of pictures each: the panels' cards, the combo badges, the faces, the guide bubbles, the icons, the outfits, the map |
| `export_unity_art.py` | runs `gen_wide` for the play screen and writes the whole `Assets/Art` tree plus `art-manifest.json` |
| `get_fonts.sh` | fetches the two Arabic fonts into `fonts/`, once per machine |
| `cut_uncle_voice.py` | cuts عم إبراهيم's recorded lines into the clips `Sound.cs` plays |

## Re-running it

You need, on the machine doing the drawing:

- Python 3 with `numpy` and `Pillow` (`pip install -r requirements.txt`). `Pillow` must have the `raqm` layout
  engine: Arabic joins only through it, and without it the words come out with disconnected letters
- the two fonts the Arabic is drawn with, fetched once with `sh get_fonts.sh` into `fonts/` (git-ignored): Lalezar for
  the display words and Baloo Bhaijaan 2 at weight 800 for the body. `gen_text.py` reads them from `$MAEDA_FONTS` or
  from `Tools/art/fonts`
- `rsvg-convert` (librsvg) on the `PATH`: it turns the SVG into PNG
- `ffmpeg` on the `PATH` for the audio scripts

Then, from `Tools/art`:

```sh
python3 export_unity_art.py <out_dir> <cook_png_dir> <customers_png_dir>
```

It writes `<out_dir>/Assets/Art/...` and `<out_dir>/Assets/Art/art-manifest.json`; it does not touch the project. Copy
the pictures you want over `Assets/_Game/Resources/Art`, and the manifest over `Assets/_Game/Resources/Art/manifest.json`
(the export's file name is `art-manifest.json`; the game reads `manifest.json`). Unity reimports them with `ArtImport`'s
settings, or run **Maeda → Reimport Art**.

The audio scripts write next to themselves; copy the results into `Assets/_Game/Resources/Audio`.

## Known gaps

- **`gen_wide2.py` is missing from the repository.** It was never committed, and only four pictures come from it:
  `Dishes/later_lemon_cumin`, `later_green_onion`, `later_cheese_tomato` and `later_tea`. `export_unity_art.py` now
  skips those four with a printed warning instead of failing, so the rest of the export still runs. Two of them are
  used by the game (the cheese station and the tea glass), so keep the committed PNGs for those rather than deleting
  them from `Resources/Art`. If the file turns up, put it next to this README and the four come back.
- **The three voice takes are not in the repository** (a few MB of audio each). `cut_uncle_voice.py` takes them as
  arguments, or looks for `in/uncle/short.*`, `medium.*` and `long.*`.
- The customers' and the cook's pictures are supplied art, not drawn here: `export_unity_art.py` copies them from the
  two directories given on its command line.
