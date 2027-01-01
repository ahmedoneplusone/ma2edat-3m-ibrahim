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

Four tunes written for this game on 1 January 2027 and made by `Tools/audio/music/songs.py`: every note is in that file.
**Rights:** nothing to license and nobody to credit for the tunes. The darbuka, oud, qanun, street keyboard, bass, claps
and the rest are synthesized by `band.py`. The accordion, clarinet, whistle, nay, flute, xylophone, tuba, pizzicato and
guitar are played on MuseScore General (S. Christian Collins, from FluidR3 by Frank Wen), MIT licence: free in a paid game
with ads; keep its copyright line in the credits.

| File | Tune | Where | Tempo | Length |
|---|---|---|---|---|
| menu.ogg | street fair in G, maqsum: whistle and accordion | menus, first turn | 112 | 69 s |
| menu2.ogg | Bayati on D, saidi: oud, accordion, clarinet | menus, second turn | 104 | 74 s |
| day1.ogg | funk in D with a darbuka: street keyboard, oud | kitchen, odd shifts | 98 | 78 s |
| day2.ogg | Hijaz on E, slower and heavier: nay, oud | kitchen, even shifts | 92 | 84 s |

Each loop is made on a circle, so it has no join. Mastered at -14 LUFS. On a phone speaker's band the music now plays
about 9 dB under the voices and a little over the street; the one before sat 25 dB under the voices.

The four hummed Suno takes used from 25 December 2026 to 1 January 2027 are in the git history (commit 2c34401), with the
two scripts that cleaned them.

MuseScore General: Copyright (c) 2000-2002, 2008 Frank Wen; mono version (c) 2014-2017 Michael Cowgill; adaptation (c)
2018-2021 S. Christian Collins. MIT licence.
