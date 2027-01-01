#!/usr/bin/env python3
"""The game's own music, written for it on 1 January 2027: two tunes for the menus and two grooves for the kitchen.

    sudo apt-get install fluidsynth musescore-general-soundfont-lossless ffmpeg
    python3 songs.py <output folder> [menu menu2 day1 day2]

Every tune loops without a join (see band.py). Times are in sixteenths; a bar is 16.
"""
import os, sys
import numpy as np
from band import *

CH = {"G": "G3 B3 D4", "C": "G3 C4 E4", "D": "F#3 A3 D4", "B": "F#3 A3 B3 D#4", "Em": "G3 B3 E4", "Am": "A3 C4 E4", "D7": "F#3 A3 C4 D4",
      "Dm": "F3 A3 D4", "Gm": "G3 Bb3 D4", "C5": "G3 C4 G4", "Bb": "F3 Bb3 D4", "F": "F3 A3 C4"}


def bars(*rows):
    """Each row is a bar; a bar that does not add up to 16 is a mistake in the writing, not in the playing."""
    out, t = [], 0
    for r in rows:
        n, end = line(r, 2, t)
        assert abs(end - t - 16) < 1e-6, "%s is %s long" % (r, end - t)
        out += n; t = end
    return out


def at(notes, bar, up=0):
    return [(s + bar * 16, n, m + up, a, g) for s, n, m, a, g in notes]


def drum(pattern, bar, count=1):
    """'D-T---T-' -> {'D': [(step, strength)]}; capitals are strong, small letters are ghosts."""
    out = {}
    for b in range(count):
        for i, c in enumerate(pattern):
            if c != "-": out.setdefault(c.upper() if c != "k" else "k", []).append(((bar + b) * 16 + i * 16 / len(pattern), 1.0 if c.isupper() else .5))
    return out


def darbuka(mx, pattern, bar, count=1, gain=1.0):
    for c, steps in drum(pattern, bar, count).items():
        voice = {"D": doum, "T": tek, "k": ka, "S": slap}[c]
        mx.hits("doum" if c == "D" else "darbuka", voice, [(s, v * gain) for s, v in steps])


def roll(mx, bar, start, steps, a=.25, b=1.0):
    for i in range(steps * 2):
        v = a + (b - a) * i / (steps * 2 - 1)
        mx.hits("darbuka", tek if i % 2 == 0 else ka, [(bar * 16 + start + i / 2, v)], .001)


def chords(rows, bar, steps, length, voicing=CH, up=0):
    """One chord a bar, or two with a space between."""
    out = []
    for b, row in enumerate(rows):
        names = row.split()
        for s in steps:
            for tok in voicing[names[min(len(names) - 1, int(s * len(names) // 16))]].split():
                out.append(((bar + b) * 16 + s, length, midi(tok) + up, False, False))
    return out


def desk(mx, table, out, rooms=((.55, 4800),), glue=-14.0):
    """table: stem -> (level dB, pan -1..1, room, [(Hz, dB)...])"""
    n = mx.n; L = np.zeros(n); R = np.zeros(n); wet = np.zeros((2, n))
    for name, x in mx.stems.items():
        db, pan, send, eq = table[name]
        x = level(x, db)
        if os.environ.get("STEMS"): np.save(os.path.join(OUT, out + "." + name), x.astype("float32"))
        if eq: x = tilt(x, eq)
        a = (pan + 1) * np.pi / 4; L += x * np.cos(a) * 1.414; R += x * np.sin(a) * 1.414
        wet += x * send
    ir = room(n, rooms[0][0], np.random.default_rng(5), rooms[0][1])
    L += circle(wet[0], ir[0]); R += circle(wet[1], ir[1])
    y = np.stack([L, R], 1)
    y = np.stack([tilt(y[:, c], [(20, -40), (45, -4), (70, 0), (20000, 0)]) for c in (0, 1)], 1)
    path = os.path.join(OUT, out + ".wav")
    (I, peak), phone = master(y, path, glue)
    print("%-6s %5.1f s  %.1f LUFS  peak %.1f  phone band %.1f" % (out, n / SR, I, peak, phone), flush=True)


WARM = [(60, -12), (200, -3), (500, 0), (3000, 1), (9000, -2)]
CLEAR = [(80, -24), (180, -8), (350, 0), (2500, 2.5), (7000, 1), (14000, -3)]


# ------------------------------------------------------------------ the main menu: a street fair

def menu():
    mx = Mix(32, 112, 11, swing=.10)
    a = bars("G4 B4 >D5:3 D5:1 ~E5 D5 >B4:4", "C5:3 C5:1 E5 C5 >B4 A4 G4:4", "G4 B4 >D5:3 D5:1 ~E5 D5 >G5:4", "F#5 E5 D5 C5 >A4:4 r:4",
             "G4 B4 >D5:3 D5:1 ~E5 D5 >B4:4", "C5:3 C5:1 E5 G5 >E5:4 D5 C5", "E5 C5 C5 E5 D5 B4 B4 D5", "C5 A4 F#4 A4 >G4:4 >G5 r")
    under = bars("B3 D4 >B4:3 B4:1 C5 B4 >G4:4", "E4:3 E4:1 G4 E4 >G4 E4 D4:4", "B3 D4 >B4:3 B4:1 C5 B4 >B4:4", "A4 G4 F#4 E4 >F#4:4 r:4",
                 "B3 D4 >B4:3 B4:1 C5 B4 >G4:4", "E4:3 E4:1 G4 E5 >C5:4 B4 A4", "G4 E4 E4 G4 B4 G4 G4 B4", "A4 F#4 D4 F#4 >D4:4 >B4 r")
    b = bars(">B4:3 C5:1 ~D#5:4 C5 B4 r:4", "D#5 E5 >~F#5:4 E5 D#5 C5 B4", ">E5:3 F#5:1 ~G5:4 F#5 E5 r:4", "G5 F#5 E5 D#5 >B4:4 r:4",
             ">C5 E5 G5 E5 C5 E5 >G5:4", "~A5 G5 E5 C5 >A4:4 B4 C5", ">D#5 C5 B4 C5 D#5 F#5 A5 F#5", "F#5 A5 F#5 D5 E5:1 D5:1 C5:1 B4:1 >A4:4")
    reply = bars("r:12 B4:1 C5:1 D#5:2", "r:16", "r:12 E5:1 F#5:1 G5:2", "r:8 r:4 D#5:1 C5:1 B4:2", "r:16", "r:16", "r:16", "r:16")
    call = bars(">G5:1 G5:1 D5 B4 D5 r:8", "r:16", ">E5:1 E5:1 C5 G4 C5 r:8", "r:16", ">G5:1 G5:1 D5 B4 D5 r:8", "r:16",
                "C5 E5 A5 E5 D5 F#5 A5 F#5", ">D5:1 E5:1 F#5:1 G5:1 >A5:4 r:8")
    answer = bars("r:8 >B5:1 B5:1 G5 D5 G5", "r:16", "r:8 >G5:1 G5:1 E5 C5 E5", "r:8 >F#5:1 F#5:1 D5 A4 D5", "r:8 >B5:1 B5:1 G5 D5 G5", "r:8 >G5:1 G5:1 E5 B4 E5", "r:16", "r:16")
    ca = ["G", "C G", "G", "D", "G", "C", "C G", "D G"]; cb = ["B", "B", "Em", "B", "C", "Am", "B", "D7"]; cc = ["G", "G", "C", "D", "G", "Em", "Am D", "D7"]
    song = ca + ca + cb + cc

    mx.play("whistle", at(a, 0, 12), 78, vel=80, legato=.8, tune=-20); mx.play("whistle", at(answer, 24), 78, vel=88, legato=.7, tune=-20)
    mx.notes("oud", oud, at(a, 0) + at(a, 8) + at(reply, 16, -12), .8)
    mx.play("accordion", at(a, 8) + at(call, 24), 21, 8, vel=100, legato=.86)
    mx.play("accordion2", at(under, 8), 21, 8, vel=78, legato=.82)
    mx.play("clarinet", at(b, 16), 71, vel=98, legato=.9)
    mx.notes("qanun", qanun, at(reply, 16, 12) + at(b, 16, 12)[36:], .7)
    mx.play("xylo", at(a, 8, 12) + at(call, 24, 12), 13, vel=78, legato=.5, bend=False)
    mx.play("pizz", chords(song, 0, (2, 6, 10, 14), 1.2, up=12), 45, vel=84, bend=False)
    low = []
    root = {"G": "G2 D2", "C": "C2 G2", "D": "D2 A2", "B": "B1 F#2", "Em": "E2 B1", "Am": "A1 E2", "D7": "D2 A2"}
    for i, row in enumerate(song):
        names = row.split(); r = [midi(t) for n in (names * 2)[:2] for t in root[n].split()]
        pat = ((0, r[0]), (4, r[1]), (8, r[2] if len(names) > 1 else r[0]), (12, r[3] if len(names) > 1 else r[1]))
        low += [(i * 16 + s, 2.6, m, s == 0, False) for s, m in pat]
        if i % 4 == 3: low.append((i * 16 + 14, 1.6, r[0], False, False))
    mx.put("bass", bass(low, mx.sec, 1.5, 480, 700), 0)
    mx.play("tuba", low, 58, vel=92, bend=False, legato=.7)

    main, busy = "D-T---T-D---T---", "DkT-kkTkD-kkT-kk"
    for i in range(32):
        if i in (24, 25): darbuka(mx, "D-T-kkT-DkkkTkkk" if i == 25 else "D-T---T-D-kkTkTk", i)
        elif i % 4 == 3 and i != 31: darbuka(mx, "DkT-kkTkD-kkTkTT", i)
        elif i == 31: darbuka(mx, "D-T---T-", i); roll(mx, i, 8, 8)
        else: darbuka(mx, busy if i >= 8 else main, i, gain=.95)
    mx.hits("clap", lambda v, r: clap(v, r, 7), [(i * 16 + s, .9) for i in range(8, 24) for s in (4, 12)] + [(i * 16 + s, 1) for i in (24, 25, 26, 27, 28, 29) for s in (12, 14)]
            + [(i * 16 + 4, .8) for i in range(2, 8)])
    mx.hits("riq", jingle, [(i * 16 + s, .95 if s % 4 == 2 else .45) for i in range(32) for s in range(0, 16, 1 if i >= 8 else 2)])
    mx.hits("sagat", sagat, [(i * 16 + s, v) for i in range(8, 32) for s, v in ((0, .9), (6, .7), (8, .8), (14, .6))])
    mx.hits("kick", kick, [(i * 16 + s, .9) for i in list(range(8, 24)) + [28, 29, 30] for s in (0, 8)])
    desk(mx, {"whistle": (-24, .15, .35, CLEAR), "oud": (-20, -.3, .18, WARM), "accordion": (-19, .12, .16, CLEAR), "accordion2": (-25, -.35, .18, CLEAR),
              "clarinet": (-19, .05, .25, CLEAR), "qanun": (-24, .4, .28, CLEAR), "xylo": (-26.5, .3, .2, CLEAR), "pizz": (-24, -.25, .22, CLEAR),
              "bass": (-18.5, 0, 0, [(40, -2), (90, 0), (700, 3), (3000, 2)]), "tuba": (-25, 0, .05, WARM), "doum": (-18, 0, .05, None), "darbuka": (-20, -.12, .12, None),
              "clap": (-21, .1, .3, None), "riq": (-27, .35, .12, None), "sagat": (-30, -.4, .2, None), "kick": (-22, 0, 0, None)}, "menu")


# ------------------------------------------------------------------ the main menu, second turn: Bayati with a smile

def menu2():
    mx = Mix(32, 104, 23, swing=.12)
    a = bars(">D5 Ed5 ~F5:4 Ed5 D5 C5 D5", ">F5 G5 F5 Ed5 D5:4 r:4", ">D5 Ed5 ~F5:4 G5 F5 Ed5 F5", "Ed5 D5 C5 Ed5 >D5:4 r:4",
             ">G5:3 G5:1 ~A5 G5 F5:4 G5 F5", "Ed5 F5 G5 F5 >C5:4 r:4", ">D5 Ed5 F5 G5 F5 Ed5 D5 C5", "D5 Ed5 C5 Ed5 >D5:6 r")
    b = bars(">Bb5:3 A5:1 G5 F5 G5 A5 Bb5:4", "A5 G5 F5 A5 >C6:4 r:4", ">Bb5:3 A5:1 G5 F5 G5 Bb5 A5 G5", "F5 G5 A5 F5 >G5:4 r:4",
             ">D5 F5 ~Bb5:4 A5 G5 F5:4", "A5 F5 C5 F5 >A5:4 G5 F5", "G5 A5 Bb5 G5 Ed5 F5 G5 Ed5", ">D5:4 r D5:1 D5:1 >D5:4 r:4")
    fills = bars("r:16", "r:12 >A5:1 G5:1 F5:2", "r:16", "r:12 >D5:1 F5:1 A5:2", "r:16", "r:12 >G5:1 F5:1 C5:2", "r:16", "r:16")
    ca = ["Dm", "Dm", "Dm", "C5 Dm", "Gm", "C5", "Dm", "C5 Dm"]; cb = ["Bb", "F", "Gm", "F C5", "Bb", "F", "Gm C5", "Dm"]
    song = ca + ca + cb + cb
    mx.notes("oud", oud, at(a, 0, -12) + at(a, 8, -12) + at(b, 24, -12), .85)
    mx.play("accordion", at(a, 8) + at(b, 24), 21, 8, vel=100, legato=.88)
    mx.play("clarinet", at(b, 16), 71, vel=98, legato=.9)
    mx.play("whistle", at(fills, 0, 12) + at(fills, 8, 12) + at(fills, 24, 12), 78, vel=84, legato=.7, tune=-20)
    mx.notes("qanun", qanun, at(fills, 16) + at(b, 24), .7)
    mx.play("pizz", chords(song, 0, (2, 6, 10, 14), 1.2, up=12), 45, vel=84, bend=False)
    root = {"Dm": "D2 A1", "C5": "C2 G1", "Gm": "G1 D2", "Bb": "Bb1 F2", "F": "F2 C2"}; low = []
    for i, row in enumerate(song):
        n = (row.split() * 2)[:2]; p, q = root[n[0]].split(), root[n[1]].split()
        low += [(i * 16 + s, k, midi(m), s == 0, False) for s, k, m in ((0, 2.5, p[0]), (3, 1, p[0]), (6, 1.8, p[1]), (8, 2.5, q[0]), (12, 2.2, q[1]), (14, 1.6, q[0]))]
    mx.put("bass", bass(low, mx.sec, 1.6, 480, 800), 0)
    mx.play("tuba", low, 58, vel=88, bend=False, legato=.65)
    for i in range(32):
        if i == 31: darbuka(mx, "D-T---D-", i); roll(mx, i, 8, 8)
        elif i % 4 == 3: darbuka(mx, "D-TkkkD-D-kkTkTT", i)
        else: darbuka(mx, "D-T---D-D---T---" if i < 4 else "D-TkkkD-DkkkT-kk", i, gain=.95)
    mx.hits("clap", lambda v, r: clap(v, r, 7), [(i * 16 + s, .9) for i in range(4, 32) for s in ((4, 12) if i % 4 != 3 else (4, 10, 12, 14))])
    mx.hits("riq", jingle, [(i * 16 + s, .95 if s % 4 == 2 else .4) for i in range(32) for s in range(0, 16, 1 if i >= 8 else 2)])
    mx.hits("sagat", sagat, [(i * 16 + s, v) for i in range(8, 32) for s, v in ((0, .9), (3, .5), (6, .8), (12, .7))])
    mx.hits("kick", kick, [(i * 16 + s, .9) for i in range(8, 32) for s in (0, 6, 8)])
    desk(mx, {"oud": (-18.5, -.25, .18, WARM), "accordion": (-19, .15, .16, CLEAR), "clarinet": (-19, .05, .25, CLEAR), "whistle": (-25, .3, .35, CLEAR),
              "qanun": (-23, .4, .28, CLEAR), "pizz": (-24, -.25, .22, CLEAR), "bass": (-18.5, 0, 0, [(40, -2), (90, 0), (700, 3), (3000, 2)]), "tuba": (-25, 0, .05, WARM),
              "doum": (-18, 0, .05, None), "darbuka": (-20, -.12, .12, None), "clap": (-21, .1, .3, None), "riq": (-27, .35, .12, None),
              "sagat": (-30, -.4, .2, None), "kick": (-22, 0, 0, None)}, "menu2")


# ------------------------------------------------------------------ the kitchen, odd shifts: funk in D with a darbuka

def day1():
    mx = Mix(32, 98, 37, swing=.16)
    hook = bars(">D5:3 >F5:3 E5 D5 C5:1 D5:1 A4:4", "r:4 C5 D5 >F5:3 D5:1 r:4", ">G5:3 >Bb5:3 A5 G5 F5:1 G5:1 D5:4", ">E5 F5:1 E5:1 C#5 Bb4 >A4:4 r:4",
                ">D5:3 >F5:3 E5 D5 C5:1 D5:1 A4:4", "r:4 C5:1 D5:1 F5 >G5:3 A5:1 F5 D5", ">Bb5:3 A5:1 G5 F5 G5 A5 G5 F5", "E5 G5 F5:1 E5:1 C#5 >D5:6 r")
    riff = bars(">D4 F4:1 G4:1 A4 r Ab4:1 G4:1 F4 D4 r", "r C4:1 D4:1 F4 D4 r:8", ">G4 Bb4:1 C5:1 D5 r C5:1 Bb4:1 G4 F4 r", ">A4:1 Bb4:1 C#5 D5:1 C#5:1 Bb4 A4:4 r:4",
                ">D4 F4:1 G4:1 A4 r C5:1 A4:1 G4 F4 r", "r C4:1 D4:1 F4 G4 >A4 r:6", ">Bb4 A4:1 G4:1 F4 G4 D5 C5:1 Bb4:1 G4 r", ">A4:1 G4:1 E4 F4:1 E4:1 C#4 D4:4 r:4")
    b = bars(">D2 r:1 D2:1 r C3:1 D3:1 r A2 r:1 C3:1 A2", ">D2 r:1 D2:1 r F2 r G2 >A2 C3", ">G2 r:1 G2:1 r F2:1 G2:1 r D2 r:1 F2:1 G2", ">A2 r:1 A2:1 r C#3 r E2 >A2 G2")
    turn = bars(">D2 r:1 D2:1 r C3:1 D3:1 r A2 r:1 C3:1 A2", ">D2 r:1 D2:1 r F2 r G2 >A2 C3", ">Bb1 r:1 Bb1:1 r D2:1 F2:1 r G2 r:1 F2:1 D2", ">A1 r:1 A1:1 C#2 E2 >D2 D2:1 F2:1 G2 A2")
    V = {"Dm7": "F3 A3 C4 D4", "Gm7": "F3 Bb3 D4 G4", "A7": "G3 Bb3 C#4 E4", "Bb7": "F3 A3 D4", "Dm": "F3 A3 D4"}
    four, alt = ["Dm7", "Dm7", "Gm7", "A7"], ["Dm7", "Dm7", "Bb7", "A7 Dm"]
    song = (four + alt) * 4
    mx.put("lead", lead(at(hook, 0), mx.sec, mx.rng, cut=2400), 0)
    mx.put("lead", lead(at(hook, 16), mx.sec, mx.rng, cut=3000), 0)
    mx.put("lead2", lead(at([(s, n, m - 12, a, g) for s, n, m, a, g in hook], 16), mx.sec, mx.rng, cut=1800, kind="reed"), 0)
    mx.notes("oud", oud, at(riff, 8) + at(riff, 24), .9)
    mx.notes("qanun", qanun, at(riff, 24, 12), .6)
    mx.play("nay", at(bars("r:8 >A5:6 G5", "F5:3 G5:1 >D5:8 r:4", "r:8 >D6:6 C6", "Bb5:1 A5:1 G5 >A5:8 r:4"), 12), 77, vel=84, legato=1.0)
    mx.notes("rhodes", rhodes, chords(song, 0, (4, 7), 1.4, V) + chords(song, 0, (12,), 3, V), .75)
    mx.play("guitar", chords(song, 0, (2, 6, 10, 14, 15), .55, V, 12), 28, 8, vel=70, bend=False)
    mx.put("bass", bass(at(b, 0) + at(turn, 4) + at(b, 8) + at(turn, 12) + at(b, 16) + at(turn, 20) + at(b, 24) + at(turn, 28), mx.sec, 2.6, 640, 1300), 0)
    ks = [(i * 16 + s, v) for i in range(32) for s, v in (((0, 1), (7, .7), (10, .9)) if i % 2 == 0 else ((0, 1), (6, .6), (10, .9), (15, .5))) if not 24 <= i < 26]
    mx.hits("kick", kick, ks, .001)
    mx.hits("snare", lambda v, r: snare(v, r) * .8 + clap(v, r, 3)[:int(.26 * SR)] * .8, [(i * 16 + s, 1) for i in range(32) for s in (4, 12) if not 24 <= i < 26], .001)
    mx.hits("hat", hat, [(i * 16 + s, .9 if s % 4 == 2 else .5) for i in range(32) for s in range(0, 16, 2)] + [(i * 16 + s, .32) for i in range(8, 32) for s in range(1, 16, 2)])
    for i in range(32):
        if i % 8 == 7: darbuka(mx, "D-T---T-DkTkkTkT", i)
        elif i == 23: roll(mx, i, 8, 8)
        elif 24 <= i < 26: darbuka(mx, "DkTkkkTkDkkkTkTT", i, gain=1.1)
        else: darbuka(mx, "D-T---T-D---T-kk" if i < 8 else "DkT-kkT-D-kkT-kk", i, gain=.8)
    mx.hits("riq", jingle, [(i * 16 + s, .8) for i in range(16, 32) for s in (2, 6, 10, 14)])
    mx.stems["lead"] += echo(mx.stems["lead"], mx.sec * 3, .28, 3)
    beat = [mx.time(s) for s, v in ks if v > .8]
    for k in ("bass", "rhodes", "guitar"): mx.stems[k] = duck(mx.stems[k], beat, mx.n, .32)
    desk(mx, {"lead": (-21, .05, .16, CLEAR), "lead2": (-28, -.3, .14, CLEAR), "oud": (-18.5, -.15, .16, WARM), "qanun": (-25, .4, .25, CLEAR), "nay": (-24, .2, .4, CLEAR),
              "rhodes": (-20, .3, .18, CLEAR), "guitar": (-25, -.45, .1, CLEAR), "bass": (-17.5, 0, 0, [(40, -2), (90, 0), (700, 4), (3000, 3)]), "kick": (-17, 0, 0, None),
              "snare": (-19, 0, .2, None), "hat": (-27.5, .25, .05, None), "doum": (-22, 0, .06, None), "darbuka": (-22, -.25, .12, None), "riq": (-28.5, .4, .12, None)},
         "day1", ((.45, 5200),))


# ------------------------------------------------------------------ the kitchen, even shifts: Hijaz on E, slower and heavier

def day2():
    mx = Mix(32, 92, 53, swing=.14)
    nay = bars(">E5:4 F5:1 E5:1 G#5 >~A5:4 G#5 F5", "G#5 F5:1 E5:1 >F5:4 r:8", ">B5:4 A5:1 B5:1 C6 B5 A5 G#5 A5", "G#5:1 A5:1 G#5:1 F5:1 >E5:6 r:6",
               ">A5:3 B5:1 ~C6:4 B5 A5 G#5 A5", "B5 A5:1 G#5:1 >B5:4 r:8", ">D6 C6 B5 A5 C6 B5 A5 F5", "A5 G#5:1 F5:1 G#5 F5 >E5:6 r")
    org = bars(">E5:1 r:1 E5:1 r:1 F5 E5 r G#5 F5:1 E5:1 r", ">F5:1 r:1 F5:1 r:1 G#5 F5 r A5 G#5:1 F5:1 r", ">E5:1 r:1 E5:1 r:1 F5 E5 r G#5 A5:1 G#5:1 r", "B5 A5 G#5 F5 >E5:4 r:4",
               ">A5:1 r:1 A5:1 r:1 B5 A5 r C6 B5:1 A5:1 r", ">B5:1 r:1 B5:1 r:1 A5 G#5 r B5 A5:1 G#5:1 r", ">D5:1 r:1 D5:1 r:1 F5 D5 r A5 F5:1 D5:1 r", "F5 G#5 F5:1 E5:1 D5 >E5:4 r:4")
    riff = bars(">E4 r:1 E4:1 F4 G#4 r A4:1 G#4:1 F4 E4", "r C4 >F4:3 E4:1 r:8", ">E4 r:1 E4:1 G#4 B4 r A4:1 G#4:1 F4 E4", "D4:1 E4:1 F4 >E4:4 r:8",
                ">A4 r:1 A4:1 C5 B4 r A4:1 G#4:1 A4 r", "B4:1 A4:1 G#4 >E4:4 r:8", ">D4 F4 A4 F4 C5 B4:1 A4:1 G#4 F4", "A4:1 G#4:1 F4 D4 F4 >E4:4 r:4")
    b = bars(">E2:3 E2:1 r:4 G#2 r B2 E2", ">F2:3 F2:1 r:4 A2 r C3 F2", ">E2:3 E2:1 r:4 B2 r G#2 E2", ">E2:3 E2:1 r:4 D2 r G#1 B1",
             ">A1:3 A1:1 r:4 E2 r C2 A1", ">E2:3 E2:1 r:4 B2 r G#2 E2", ">D2:3 D2:1 r:4 A2 r F2 D2", ">F2:3 F2:1 r:4 >E2:4 E2 G#2")
    V = {"E": "E3 B3 E4", "F": "A3 C4 F4", "Am": "A3 C4 E4", "Dm": "A3 D4 F4", "E7": "G#3 B3 D4"}
    song = ["E", "F", "E", "E7", "Am", "E", "Dm", "F E"] * 4
    mx.notes("oud", oud, at(riff, 0) + at(org, 16, -12), .9)
    mx.play("nay", at(nay, 8) + at(nay, 24), 77, vel=92, legato=1.0)
    mx.play("flute", at(nay, 24, -12), 73, vel=80, legato=.98)
    mx.notes("qanun", qanun, at(nay, 24, 0), .6)
    mx.put("lead", lead(at(org, 16), mx.sec, mx.rng, cut=2600), 0)
    mx.notes("rhodes", rhodes, chords(song, 0, (4,), 3, V) + chords(song, 0, (11, 14), 1.3, V), .75)
    mx.play("guitar", chords(song, 0, (2, 6, 7, 10, 14), .5, V, 12), 28, 8, vel=70, bend=False)
    mx.put("bass", bass(sum([at(b, k) for k in (0, 8, 16, 24)], []), mx.sec, 2.6, 620, 1250), 0)
    ks = [(i * 16 + s, v) for i in range(32) for s, v in (((0, 1), (3, .7), (8, .9)) if i % 2 == 0 else ((0, 1), (3, .7), (8, .8), (10, .9), (14, .5)))]
    mx.hits("kick", kick, ks, .001)
    mx.hits("snare", lambda v, r: snare(v, r) * .7 + clap(v, r, 4)[:int(.26 * SR)], [(i * 16 + s, 1) for i in range(32) for s in (4, 12)], .001)
    mx.hits("hat", hat, [(i * 16 + s, .85 if s % 4 == 2 else .45) for i in range(32) for s in range(0, 16, 2)]
            + [(i * 16 + s, .35) for i in range(3, 32, 4) for s in (12.5, 13, 13.5, 14, 14.5, 15, 15.5)])
    for i in range(32):
        if i % 8 == 7: darbuka(mx, "D-T---D-", i); roll(mx, i, 8, 8, .2, .9)
        elif i % 4 == 3: darbuka(mx, "D-TkkkD-D-TkkTTk", i, gain=.9)
        else: darbuka(mx, "D-T---D-D---T---" if i < 8 else "D-TkkkD-DkkkT-kk", i, gain=.8)
    mx.hits("riq", jingle, [(i * 16 + s, .8 if s % 4 == 2 else .4) for i in range(8, 32) for s in range(0, 16, 2)])
    mx.stems["nay"] += echo(mx.stems["nay"], mx.sec * 3, .25, 3)
    mx.stems["lead"] += echo(mx.stems["lead"], mx.sec * 3, .28, 3)
    beat = [mx.time(s) for s, v in ks if v > .8]
    for k in ("bass", "rhodes", "guitar"): mx.stems[k] = duck(mx.stems[k], beat, mx.n, .32)
    desk(mx, {"oud": (-18, -.15, .16, WARM), "nay": (-19.5, .1, .35, CLEAR), "flute": (-27, -.25, .3, CLEAR), "qanun": (-25, .4, .25, CLEAR), "lead": (-21.5, .05, .16, CLEAR),
              "rhodes": (-20, .3, .18, CLEAR), "guitar": (-25, -.45, .1, CLEAR), "bass": (-17.5, 0, 0, [(40, -2), (90, 0), (700, 4), (3000, 3)]), "kick": (-17, 0, 0, None),
              "snare": (-19, 0, .2, None), "hat": (-27.5, .25, .05, None), "doum": (-20, 0, .06, None), "darbuka": (-21.5, -.25, .12, None), "riq": (-28.5, .4, .12, None)},
         "day2", ((.5, 5000),))


if __name__ == "__main__":
    OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[2:] or ["menu", "menu2", "day1", "day2"]: globals()[name]()
