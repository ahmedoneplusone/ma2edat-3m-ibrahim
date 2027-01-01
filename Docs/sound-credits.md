# Cart recordings

Freesound CC0 1.0 recordings, trimmed, filtered, mixed and converted to AAC. The street bed is a Palestinian market recording.

- step0 — https://freesound.org/people/BenDrain/sounds/488078/
- step1 — https://freesound.org/people/BenDrain/sounds/488081/
- step2 — https://freesound.org/people/BenDrain/sounds/488080/
- fry_loop — https://freesound.org/people/beehawk5/sounds/620441/
- lane — https://freesound.org/people/kyles/sounds/406381/
- pour — https://freesound.org/people/FOSSarts/sounds/740116/
- squeeze — https://freesound.org/people/craigsmith/sounds/482857/
- cut — https://freesound.org/people/spanrucker/sounds/272223/
- leaf — https://freesound.org/people/qubodup/sounds/87506/
- slice — https://freesound.org/people/thikhomunyai/sounds/766500/
- crisp — https://freesound.org/people/RobertWedderburn/sounds/487030/
- eggs, combo_2 — cut from tap, place and combo_4 by `Tools/art/gen_kitchen_sfx.py`
- splat_ahmed — ful on bread and on a plate; sent by Ahmed from myinstants (26 Dec 2026), author and licence not known
- place — https://freesound.org/people/FoxWingGo/sounds/584291/
- serve — https://freesound.org/people/luke_harris_01/sounds/462659/
- coin — https://freesound.org/people/HoseNoseSounds/sounds/510735/
- combo_3 — https://freesound.org/people/FlatHill/sounds/211454/
- ready — https://freesound.org/people/JohnsonBrandEditing/sounds/173946/
- clink — https://freesound.org/people/ibiles1/sounds/506552/
- button — https://freesound.org/people/boop_7/sounds/684366/
- wrong — https://freesound.org/people/peqdavid5/sounds/580564/
- tick — https://freesound.org/people/jstan904/sounds/444023/
- bite — https://freesound.org/people/vmgraw/sounds/257704/
- burnt — https://freesound.org/people/LamaMakesMusic/sounds/403531/
- trash — https://freesound.org/people/IENBA/sounds/848945/
- boil — https://freesound.org/people/FOSSarts/sounds/740116/
- unlock — https://freesound.org/people/egnu/sounds/748571/
- win — https://freesound.org/people/FlatHill/sounds/211453/
- lose — https://freesound.org/people/RealSquink/sounds/851295/

## Cairo and breakfast service
Freesound CC0 recordings, excerpted and filtered. The two Cairo loops alternate between shifts.

- khan — https://freesound.org/people/3bagbrew/sounds/511005/
- garden — https://freesound.org/people/Arisha_232/sounds/672935/
- kettle — https://freesound.org/people/FOSSarts/sounds/740167/
- glass — https://freesound.org/people/KJose/sounds/510146/
- whistle — our own, made by `Tools/art/gen_whistle.py`; nothing to license
- breadSnap — https://freesound.org/people/Erbsland-Music/sounds/623368/
- oil — https://freesound.org/people/PhilllChabbb/sounds/264451/

The 14 customer voices use Gemini Flash TTS and Gemini Flash-Lite TTS with original Egyptian Arabic dialogue. The driver’s two phrases were performed as one greeting. The guest requesting a gift has no anger cue. Ibrahim retains his supplied recordings.

Run `python scripts/cast.py` for the cast script. With GEMINI_API_KEY set, pass individual IDs as arguments to audition using Gemini TTS. Review files in output/auditions for natural dialect, timing and role before copying approved takes to public/audio and listing their basenames in src/cast.json. No generation calls from the game.

## Soundtrack

Four hummed a cappella takes that Ahmed made with Suno (Maqam Bayati Morning) and sent on 25 Dec 2026.
**Rights:** Suno gives commercial use only for songs made, and since September 2026 downloaded, on a paid plan; paying later does not cover earlier songs. Confirm the plan for all four before the game earns money.

| File | Take | Where | Length |
|---|---|---|---|
| menu.ogg | 3 | menus, first turn | 55 s |
| menu2.ogg | 2 | menus, second turn | 56 s |
| day1.ogg | 4 | kitchen, odd shifts | 58 s, two turns, the second with more bounce |
| day2.ogg | 1 (suno 01d3b47c-0bf9-4230-bfe5-6ae190d956cf) | kitchen, even shifts | 116 s |

Cleaning: `Tools/audio/music/remove_drums.py` takes away only what the drums and bass models of htdemucs_ft (Demucs 4, MIT) hear. Vocal extractors were tried first and threw away good humming, because they take it for an instrument. Takes 1 and 4 had low drum hits, under 90 Hz, 5 to 7 dB below the voices; takes 2 and 3 had none. A second pass found nothing more. `cut_loops.py` then finds the join, lifts the voices to where a phone speaker can play them and evens the loudness. Whether a soft held pad hides under takes 2 and 3 can't be settled by measuring.

Altered on 1 January 2027 at Ahmed's ask, voices only, nothing added (`Tools/audio/music/alter_loops.py`): no note is held
longer than about a quarter of a second, and the bars that were one long vowel are cut (menu 4.7-6.4, 48.7-52.3, 61.4-66.7;
menu2 0-12.3, 50.1-53.6, 60.6-67.5; day1 9.4-19.8, 22.8-25.4; day2 60.4-64.5, 81.9-86.1, in seconds of the track before). The
menu tracks are 4% faster, with low and high voices taking turns on the beat; the kitchen tracks are 3% slower and deeper.
More of the voice sits above 450 Hz, where a phone's speaker begins. The tracks before this are in the git history (2c34401).
