"""All the game's sounds, synthesised from scratch (no recordings, so nothing to license):
effects, mumbled customer voices, the street around the cart, and two music loops in maqam Hijaz.
Usage: python3 gen_audio.py <out dir>   (writes .ogg through ffmpeg)
"""
import os
import subprocess
import sys

import numpy as np
from scipy.signal import butter, lfilter, sosfilt

SR = 44100
rng = np.random.default_rng(7)
OUT = None


# ------------------------------------------------------------------ basics

def t_(d):
    return np.arange(int(d * SR)) / SR


def env(n, a=0.005, d=0.1, s=0.0, r=0.05, sus=0.0):
    """ADSR over n samples: attack a, decay d to level s, hold, release r (seconds)."""
    e = np.zeros(n)
    ia, idd, ir = int(a * SR), int(d * SR), int(r * SR)
    ia = max(1, min(ia, n))
    e[:ia] = np.linspace(0, 1, ia)
    j = ia
    k = min(n, j + idd)
    e[j:k] = np.linspace(1, s, k - j) if k > j else []
    e[k:] = s
    if ir > 0 and s > 0:
        e[max(0, n - ir):] *= np.linspace(1, 0, n - max(0, n - ir))
    return e


def expdecay(n, tau):
    return np.exp(-np.arange(n) / (tau * SR))


def bp(x, lo, hi, order=2):
    sos = butter(order, [lo / (SR / 2), min(hi / (SR / 2), 0.99)], btype="band", output="sos")
    return sosfilt(sos, x)


def lp(x, f, order=2):
    sos = butter(order, min(f / (SR / 2), 0.99), btype="low", output="sos")
    return sosfilt(sos, x)


def hp(x, f, order=2):
    sos = butter(order, f / (SR / 2), btype="high", output="sos")
    return sosfilt(sos, x)


def noise(n):
    return rng.standard_normal(n)


def mix(n, *parts):
    y = np.zeros(n)
    for start, x in parts:
        i = int(start * SR)
        if i >= n:
            continue
        m = min(len(x), n - i)
        y[i:i + m] += x[:m]
    return y


def norm(x, peak=0.89):
    m = np.max(np.abs(x)) + 1e-9
    return x * (peak / m)


def fade(x, a=0.003, r=0.01):
    x = x.copy()
    ia, ir = int(a * SR), int(r * SR)
    if ia:
        x[:ia] *= np.linspace(0, 1, ia)
    if ir:
        x[-ir:] *= np.linspace(1, 0, ir)
    return x


def write(name, x, peak=0.89, stereo=None, quality=4):
    path = os.path.join(OUT, name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if stereo is not None:
        data = np.stack([x, stereo], axis=1)
        m = np.max(np.abs(data)) + 1e-9
        data = data * (peak / m)
        ch = 2
    else:
        data = norm(x, peak)[:, None]
        ch = 1
    pcm = (np.clip(data, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(SR), "-ac", str(ch), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", str(quality), path], input=pcm, check=True)


# ------------------------------------------------------------------ instruments

def pluck(freq, dur, bright=0.5, damp=0.996):
    """Karplus-Strong string (oud-like): a noise burst through a tuned feedback delay."""
    n = int(dur * SR)
    N = max(2, int(SR / freq))
    burst = lp(noise(N), 1500 + 5000 * bright)
    x = np.zeros(n)
    x[:N] = burst
    a = np.zeros(N + 2)
    a[0] = 1
    a[N] = -damp / 2
    a[N + 1] = -damp / 2
    y = lfilter([1.0], a, x)
    y = lp(y, 3200 + 2500 * bright)
    # oud body: a soft resonance
    y = y + 0.35 * bp(y, 180, 400)
    return fade(y * expdecay(n, dur * 0.55), 0.001, 0.03)


def ney(freq, dur, vib=5.2):
    """Breathy flute: sine with vibrato, a little 2nd/3rd harmonic and breath noise."""
    t = t_(dur)
    v = 1 + 0.012 * np.sin(2 * np.pi * vib * t) * np.clip(t / 0.25, 0, 1)
    ph = 2 * np.pi * np.cumsum(freq * v) / SR
    tone = np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph)
    breath = bp(noise(len(t)), freq * 0.8, freq * 3.5) * 0.25
    e = env(len(t), 0.07, 0.15, 0.8, 0.12)
    return (tone + breath) * e


def doum(dur=0.35):
    t = t_(dur)
    f = 95 + 60 * np.exp(-t * 30)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) * expdecay(len(t), 0.12)
    x += 0.15 * lp(noise(len(t)), 800) * expdecay(len(t), 0.02)
    return x


def tek(dur=0.12, vol=1.0):
    n = int(dur * SR)
    x = bp(noise(n), 1800, 7000) * expdecay(n, 0.018)
    t = t_(dur)
    x += 0.4 * np.sin(2 * np.pi * 780 * t) * expdecay(n, 0.015)
    return x * vol


def riq(dur=0.18, vol=0.5):
    n = int(dur * SR)
    t = t_(dur)
    jingles = sum(np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) for f in (5200, 6900, 8300, 9700, 11800))
    x = (hp(noise(n), 6000) * 0.6 + 0.15 * jingles) * expdecay(n, 0.05)
    return x * vol


# Hijaz on D: D Eb F# G A Bb C D (semitones from D)
HIJAZ = [0, 1, 4, 5, 7, 8, 10, 12, 13, 16, 17, 19]
D3 = 146.83


def hz(deg, octave=0):
    o, i = divmod(deg, 7)
    return D3 * 2 ** ((HIJAZ[i] + 12 * (o + octave)) / 12)


# ------------------------------------------------------------------ music

def music(name, bpm, bars, melody, lively=True):
    beat = 60 / bpm
    eighth = beat / 2
    bar = 8 * eighth
    total = bars * bar
    n = int(total * SR)
    L = np.zeros(n)
    R = np.zeros(n)

    def add(start, x, pan=0.0, vol=1.0):
        i = int(start * SR) % n
        x = x * vol
        m = min(len(x), n - i)
        lg, rg = np.sqrt(0.5 * (1 - pan)), np.sqrt(0.5 * (1 + pan))
        L[i:i + m] += x[:m] * lg
        R[i:i + m] += x[:m] * rg
        if m < len(x):   # wrap the tail to the loop start
            L[:len(x) - m] += x[m:] * lg
            R[:len(x) - m] += x[m:] * rg

    # maqsum: D T . T D . T .
    pattern = [("D", 0), ("T", 1), ("T", 3), ("D", 4), ("T", 6)]
    for b in range(bars):
        for kind, step in pattern:
            st = b * bar + step * eighth
            if kind == "D":
                add(st, doum(), -0.1, 0.9 if lively else 0.7)
            else:
                add(st, tek(), 0.15, 0.55 if lively else 0.35)
        if lively:
            for step in range(8):
                if step in (2, 5, 7):
                    add(b * bar + step * eighth, tek(0.08, 0.25), 0.3)
                add(b * bar + step * eighth, riq(0.15, 0.22 if step % 2 == 0 else 0.12), 0.45)
        else:
            for step in (0, 4):
                add(b * bar + step * eighth, riq(0.3, 0.18), 0.45)

    # bass oud: root and fifth on the doums
    roots = [0, 0, 3, 0, 4, 3, 0, 0] if lively else [0, 0, 3, 0]
    for b in range(bars):
        r = roots[b % len(roots)]
        add(b * bar, pluck(hz(r, -1), bar * 0.5, 0.3), -0.25, 0.55)
        add(b * bar + 4 * eighth, pluck(hz(r + 4, -1) if r == 0 else hz(r, -1), bar * 0.45, 0.3), -0.25, 0.45)

    # melody: list of (degree, eighths) per bar sequence; oud plays it, ney doubles phrase ends
    pos = 0.0
    for i, (deg, length) in enumerate(melody):
        d = length * eighth
        if deg is not None:
            add(pos, pluck(hz(deg), max(d * 1.6, 0.35), 0.65), 0.2, 0.8)
            if length >= 3:
                add(pos, ney(hz(deg, 1 if lively else 0), d * 0.98), -0.3, 0.32)
        pos += d
        if pos >= total:
            break

    # a little room: two short echoes
    for delay, g in ((0.11, 0.22), (0.23, 0.12)):
        k = int(delay * SR)
        L2, R2 = np.roll(R, k) * g, np.roll(L, k) * g
        L, R = L + lp(L2, 3500), R + lp(R2, 3500)
    write("Music/" + name, L, stereo=R, peak=0.8, quality=5)


def melody_play():
    # 16 bars of maqsum, 8 eighths each; degrees of Hijaz from D (0 = D, 1 = Eb, 2 = F#, 3 = G, 4 = A, 5 = Bb, 6 = C, 7 = D')
    a = [(4, 2), (5, 1), (4, 1), (2, 2), (1, 2),
         (2, 1), (3, 1), (4, 2), (3, 1), (2, 1), (1, 2),
         (0, 2), (1, 1), (2, 1), (3, 2), (4, 2),
         (5, 1), (4, 1), (3, 1), (2, 1), (1, 4)]
    b = [(7, 2), (6, 1), (5, 1), (4, 2), (5, 2),
         (6, 1), (5, 1), (4, 1), (3, 1), (2, 4),
         (4, 1), (5, 1), (4, 1), (3, 1), (2, 2), (3, 2),
         (2, 1), (1, 1), (2, 1), (1, 1), (0, 4)]
    return a + b + a + b


def melody_menu():
    return [(0, 3), (1, 1), (2, 4), (3, 2), (2, 1), (1, 1), (0, 4),
            (4, 3), (5, 1), (4, 2), (3, 2), (2, 6), (None, 2),
            (2, 2), (3, 2), (4, 2), (5, 2), (4, 3), (3, 1), (2, 2), (1, 2),
            (2, 2), (1, 1), (0, 1), (1, 4), (0, 8)]


# ------------------------------------------------------------------ voices (mumbled, like many cooking games)

VOWELS = {  # formant frequencies F1, F2, F3
    "a": (750, 1250, 2600), "e": (480, 1850, 2600), "i": (300, 2250, 3000), "o": (480, 900, 2500), "u": (330, 850, 2400),
}


def formant_voice(pitch_curve, vowels, dur, breath=0.05, rough=0.0):
    """A glottal pulse train shaped by moving vowel formants; syllables cut by consonant-like dips."""
    n = int(dur * SR)
    f0 = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(pitch_curve)), pitch_curve)
    f0 = f0 * (1 + 0.01 * np.sin(2 * np.pi * 5.5 * np.arange(n) / SR))
    if rough:
        f0 *= 1 + rough * lp(noise(n), 40) * 0.5
    ph = np.cumsum(f0) / SR
    src = (ph % 1.0) * 2 - 1                    # sawtooth
    src = lp(src, 4000) + breath * noise(n)
    syll = len(vowels)
    out = np.zeros(n)
    seg = n // syll
    for k, v in enumerate(vowels):
        i0, i1 = k * seg, n if k == syll - 1 else (k + 1) * seg
        x = src[i0:i1]
        y = sum(g * bp(x, f * 0.85, f * 1.15) for f, g in zip(VOWELS[v], (1.0, 0.6, 0.25)))
        e = np.ones(i1 - i0)
        c = int(0.02 * SR)
        e[:c] = np.linspace(0.1, 1, c)
        e[-c:] = np.linspace(1, 0.15, c)
        out[i0:i1] = y * e
    return fade(out, 0.01, 0.04)


VOICE_KINDS = {  # base pitch Hz
    "man": 125, "oldman": 110, "woman": 225, "oldwoman": 200, "kid": 320, "cook": 105,
}


def voices():
    syl = "aeiou"
    for kind, p in VOICE_KINDS.items():
        rough = 0.25 if kind.startswith("old") else 0.05
        for i in range(3):   # order: a short question
            vs = [syl[rng.integers(0, 5)] for _ in range(rng.integers(3, 5))]
            curve = [p, p * 1.08, p * 0.98, p * 1.18]
            write(f"Voices/{kind}_order_{i}", formant_voice(curve, vs, 0.16 * len(vs), rough=rough), 0.7)
        for i in range(2):   # happy: rising, quick
            vs = [syl[rng.integers(0, 5)] for _ in range(3)]
            curve = [p * 1.1, p * 1.3, p * 1.45]
            write(f"Voices/{kind}_happy_{i}", formant_voice(curve, vs, 0.42), 0.7)
        for i in range(2):   # angry: falling, rough
            vs = ["o", "a", "u"] if i == 0 else ["e", "o"]
            curve = [p * 1.15, p * 0.95, p * 0.8]
            write(f"Voices/{kind}_angry_{i}", formant_voice(curve, vs, 0.5, breath=0.12, rough=0.4), 0.7)


# ------------------------------------------------------------------ street

def gas_clank(strikes=3, gap=0.22, base=None):
    """A wrench struck on a gas cylinder: a bright, inharmonic ring (the street call of the gas seller)."""
    base = base or rng.uniform(820, 980)
    partials = [(1.0, 1.0, 0.9), (2.32, 0.6, 0.7), (3.87, 0.45, 0.5), (5.43, 0.3, 0.35), (7.9, 0.15, 0.2)]
    one_d = 1.6
    t = t_(one_d)
    one = sum(g * np.sin(2 * np.pi * base * r * t + rng.uniform(0, 6)) * np.exp(-t / (tau * 0.6)) for r, g, tau in partials)
    one += 0.5 * hp(noise(len(t)), 3000) * expdecay(len(t), 0.004)
    parts = []
    st = 0.0
    for k in range(strikes):
        parts.append((st, one * (1.0 if k % 3 != 2 else 0.8)))
        st += gap * (1.0 if k % 2 == 0 else 0.75)
    return mix(int((st + one_d) * SR), *parts)


def babble(dur, voices_n=14):
    n = int(dur * SR)
    out = np.zeros(n)
    for _ in range(voices_n):
        p = rng.choice([110, 125, 140, 200, 220, 250])
        st = 0.0
        while st < dur:
            k = int(rng.integers(2, 6))
            vs = [("aeiou")[rng.integers(0, 5)] for _ in range(k)]
            d = 0.13 * k
            curve = p * (1 + 0.15 * rng.standard_normal(4))
            x = formant_voice(np.abs(curve), vs, d) * rng.uniform(0.2, 0.6)
            i = int(st * SR)
            m = min(len(x), n - i)
            if m > 0:
                out[i:i + m] += x[:m]
            st += d + rng.uniform(0.1, 1.4)
    out = lp(out, 2600)   # a few metres away
    return out


def horn(dur=0.5):
    t = t_(dur)
    f = rng.uniform(380, 460)
    x = np.sign(np.sin(2 * np.pi * f * t)) * 0.5 + np.sign(np.sin(2 * np.pi * f * 1.26 * t)) * 0.5
    return lp(x, 1800) * env(len(t), 0.02, 0.05, 0.8, 0.08)


def street():
    dur = 64.0
    n = int(dur * SR)
    L = np.zeros(n)
    R = np.zeros(n)
    bed = lp(noise(n), 500) * 0.25 + bp(noise(n), 500, 2500) * 0.05   # traffic rumble
    L += bed
    R += np.roll(bed, 3000)
    bl, br = babble(dur), babble(dur)
    L += bl
    R += br

    def put(x, st, pan, vol):
        i = int(st * SR) % n
        m = min(len(x), n - i)
        lg, rg = np.sqrt(0.5 * (1 - pan)), np.sqrt(0.5 * (1 + pan))
        L[i:i + m] += x[:m] * vol * lg
        R[i:i + m] += x[:m] * vol * rg
        if m < len(x):
            L[:len(x) - m] += x[m:] * vol * lg
            R[:len(x) - m] += x[m:] * vol * rg

    # the gas seller walks past: a run of clanks moving left to right, twice per loop
    for start in (6.0, 38.0):
        for k in range(7):
            pan = -0.8 + k * 0.27
            vol = 0.45 * (1 - abs(pan) * 0.5)
            put(gas_clank(int(rng.integers(3, 5))), start + k * 2.1, pan, vol)
    for st in (15.0, 29.5, 51.0):
        put(horn(rng.uniform(0.25, 0.6)), st, rng.uniform(-0.9, 0.9), 0.12)
    # loop seam: crossfade end into start
    c = int(1.0 * SR)
    for ch in (L, R):
        ch[:c] = ch[:c] * np.linspace(0, 1, c) + ch[-c:] * np.linspace(1, 0, c)
    L, R = L[:-c], R[:-c]
    write("Ambience/street", L, stereo=R, peak=0.7, quality=3)
    write("Ambience/gas_clank", gas_clank(4), 0.8)


# ------------------------------------------------------------------ effects

def sfx():
    write("Sfx/tap", fade(bp(noise(int(0.04 * SR)), 1500, 5000) * expdecay(int(0.04 * SR), 0.006)), 0.6)
    # button: a soft wooden "tok"
    t = t_(0.09)
    write("Sfx/button", np.sin(2 * np.pi * (520 + 300 * np.exp(-t * 60)) * t) * expdecay(len(t), 0.03), 0.7)
    # knife cuts bread: two crusty scrapes and a board knock
    n = int(0.45 * SR)
    scrape = bp(noise(int(0.12 * SR)), 2000, 8000) * env(int(0.12 * SR), 0.01, 0.1)
    knock = np.sin(2 * np.pi * 180 * t_(0.12)) * expdecay(int(0.12 * SR), 0.03)
    write("Sfx/cut", mix(n, (0, scrape), (0.14, scrape * 0.8), (0.3, knock + 0.3 * bp(noise(len(knock)), 300, 1500) * expdecay(len(knock), 0.02))), 0.8)
    # bread from the basket: soft papery thump
    n = int(0.25 * SR)
    write("Sfx/bread", lp(noise(n), 1200) * env(n, 0.005, 0.12) + 0.5 * bp(noise(n), 3000, 7000) * expdecay(n, 0.03), 0.6)
    # foul ladle: wet plop
    t = t_(0.28)
    plop = np.sin(2 * np.pi * np.cumsum(260 + 500 * np.exp(-t * 25)) / SR) * expdecay(len(t), 0.06)
    write("Sfx/scoop", plop + 0.3 * lp(noise(len(t)), 900) * expdecay(len(t), 0.05), 0.75)
    # placed on a plate: a ceramic clink
    t = t_(0.35)
    clink = sum(g * np.sin(2 * np.pi * f * t) * expdecay(len(t), tau) for f, g, tau in ((2350, 1, 0.08), (3720, 0.5, 0.05), (5400, 0.3, 0.03)))
    write("Sfx/place", clink + 0.2 * lp(noise(len(t)), 600) * expdecay(len(t), 0.02), 0.55)
    # boil: bubbles
    n = int(1.2 * SR)
    bub = np.zeros(n)
    for _ in range(26):
        st = rng.uniform(0, 1.05)
        f = rng.uniform(300, 900)
        tt = t_(0.06)
        b = np.sin(2 * np.pi * np.cumsum(f * (1 + 2.5 * tt / 0.06)) / SR) * expdecay(len(tt), 0.015)
        i = int(st * SR)
        bub[i:i + len(b)] += b * rng.uniform(0.3, 1)
    write("Sfx/boil", fade(bub + 0.1 * lp(noise(n), 400), 0.05, 0.2), 0.6)
    # fry: oil sizzle burst
    n = int(1.1 * SR)
    crackle = np.zeros(n)
    for _ in range(300):
        i = int(rng.uniform(0, n - 200))
        crackle[i:i + 60] += hp(noise(60), 3000) * rng.uniform(0.2, 1)
    write("Sfx/fry", fade(hp(noise(n), 2500) * 0.25 + crackle, 0.03, 0.3) * env(n, 0.02, 0.2, 0.6, 0.3), 0.6)
    # ready: a bright two-note bell
    t = t_(0.7)
    def bell(f, d=0.7):
        tb = t_(d)
        return sum(g * np.sin(2 * np.pi * f * r * tb) * expdecay(len(tb), tau) for r, g, tau in ((1, 1, 0.3), (2.76, 0.3, 0.1), (5.4, 0.15, 0.05)))
    write("Sfx/ready", mix(int(0.8 * SR), (0, bell(1318.5)), (0.11, bell(1760))), 0.6)
    # burnt: hiss and a low "oh no"
    t = t_(0.7)
    hiss = hp(noise(len(t)), 2000) * env(len(t), 0.01, 0.6)
    low = np.sin(2 * np.pi * np.cumsum(220 - 90 * t) / SR) * env(len(t), 0.02, 0.6)
    write("Sfx/burnt", hiss * 0.6 + lp(low, 600) * 0.8, 0.7)
    # trash: thud into the basket
    t = t_(0.3)
    write("Sfx/trash", np.sin(2 * np.pi * (90 + 80 * np.exp(-t * 40)) * t) * expdecay(len(t), 0.07) + 0.4 * bp(noise(len(t)), 400, 2000) * expdecay(len(t), 0.04), 0.8)
    # wrong: dull double boop
    b = np.sin(2 * np.pi * 200 * t_(0.09)) * env(int(0.09 * SR), 0.005, 0.08)
    write("Sfx/wrong", lp(mix(int(0.25 * SR), (0, b), (0.12, b)), 1500), 0.55)
    # serve: coins into the tin + a little bell
    n = int(0.6 * SR)
    coin = lambda f: sum(g * np.sin(2 * np.pi * f * r * t_(0.3)) * expdecay(int(0.3 * SR), 0.06) for r, g in ((1, 1), (2.4, 0.5), (3.9, 0.3)))
    write("Sfx/serve", mix(n, (0, coin(2600)), (0.06, coin(3100) * 0.8), (0.13, coin(2850) * 0.6), (0.2, bell(1975) * 0.5)), 0.6)
    write("Sfx/coin", mix(int(0.35 * SR), (0, coin(3000)), (0.05, coin(3600) * 0.7)), 0.55)
    # customer arrives: footsteps
    step = lp(noise(int(0.08 * SR)), 900) * expdecay(int(0.08 * SR), 0.015)
    write("Sfx/steps", mix(int(0.8 * SR), (0, step), (0.22, step * 0.9), (0.44, step), (0.66, step * 0.8)), 0.6)
    # customer leaves angry: door-less huff
    write("Sfx/huff", lp(noise(int(0.4 * SR)), 1200) * env(int(0.4 * SR), 0.05, 0.3), 0.5)
    # star pops (rising)
    for i, f in enumerate((1046.5, 1318.5, 1568)):
        write(f"Sfx/star_{i}", bell(f) + 0.3 * pluck(f / 2, 0.7, 0.8), 0.65)
    # clock: last seconds tick
    t = t_(0.05)
    write("Sfx/tick", np.sin(2 * np.pi * 1900 * t) * expdecay(len(t), 0.008), 0.5)
    # whoosh (panels)
    n = int(0.3 * SR)
    w = noise(n)
    out = np.zeros(n)
    for k in range(6):
        seg = slice(k * n // 6, (k + 1) * n // 6)
        f = 500 + 600 * k
        out[seg] = bp(w, f, f * 2)[seg]
    write("Sfx/whoosh", out * env(n, 0.08, 0.2), 0.45)

    # jingles
    eighth = 0.13
    win = []
    for i, deg in enumerate([0, 2, 4, 7]):
        win.append((i * eighth, pluck(hz(deg, 1), 0.6, 0.8)))
    win.append((4 * eighth, pluck(hz(7, 1), 1.4, 0.8) + 0.5 * pluck(hz(4, 1), 1.4, 0.8) + 0.4 * pluck(hz(2, 1), 1.4)))
    win += [(4 * eighth, doum() * 0.8), (0, riq(0.3)), (4 * eighth, riq(0.4))]
    write("Sfx/win", mix(int(2.0 * SR), *win), 0.8)
    lose = [(i * 0.2, pluck(hz(d), 0.7, 0.4)) for i, d in enumerate([4, 3, 2, 1])]
    lose += [(0.8, pluck(hz(0), 1.4, 0.3)), (0.8, doum() * 0.6)]
    write("Sfx/lose", mix(int(2.4 * SR), *lose), 0.75)
    write("Sfx/unlock", mix(int(1.0 * SR), (0, bell(1568)), (0.1, bell(2093)), (0.2, riq(0.4))), 0.6)


def main():
    global OUT
    OUT = sys.argv[1]
    sfx()
    voices()
    street()
    music("play", 112, 16, melody_play(), lively=True)
    music("menu", 88, 8, melody_menu(), lively=False)


if __name__ == "__main__":
    main()
