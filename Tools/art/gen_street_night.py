"""Street sound for the later neighbourhoods. Same building blocks as the al-Hussein street (gen_audio):
- evening (السيدة زينب): a busy evening crowd, distant horns, a tea glass clinking now and then, the call of a
  sweets seller (a rising hum), no gas seller (he works mornings);
- night (العتبة): fewer, nearer voices, a low city hum, a scooter passing, crickets, a radio far off (a soft
  hummed tune), keys of a shop shutter at the end.
Usage: python3 gen_street_night.py <Resources/Audio dir>"""
import sys
import numpy as np
import gen_audio as A

A.OUT = sys.argv[1]
SR = A.SR
rng = np.random.default_rng(31)


def loop(dur, build):
    n = int(dur * SR)
    L, R = np.zeros(n), np.zeros(n)

    def put(x, st, pan, vol):
        i = int(st * SR) % n
        m = min(len(x), n - i)
        lg, rg = np.sqrt(0.5 * (1 - pan)), np.sqrt(0.5 * (1 + pan))
        L[i:i + m] += x[:m] * vol * lg
        R[i:i + m] += x[:m] * vol * rg
        if m < len(x):
            L[:len(x) - m] += x[m:] * vol * lg
            R[:len(x) - m] += x[m:] * vol * rg

    build(n, L, R, put)
    c = int(1.0 * SR)
    for ch in (L, R):
        ch[:c] = ch[:c] * np.linspace(0, 1, c) + ch[-c:] * np.linspace(1, 0, c)
    return L[:-c], R[:-c]


def clink():
    t = A.t_(0.6)
    f = rng.uniform(2900, 3400)
    x = sum(g * np.sin(2 * np.pi * f * r * t) * np.exp(-t / tau) for r, g, tau in ((1, 1, .12), (2.7, .5, .06), (5.1, .25, .03)))
    return x * 0.6


def scooter(dur=5.0):
    t = A.t_(dur)
    pos = np.linspace(-1, 1, len(t))
    f = 95 + 25 * np.exp(-((pos) ** 2) * 3)                   # doppler-ish rise and fall
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sign(np.sin(ph)) * 0.4 + 0.3 * np.sin(2 * ph)
    x = A.lp(x, 900) * np.exp(-(pos ** 2) * 2.5)
    return x


def crickets(n):
    t = np.arange(n) / SR
    chirp = (np.sin(2 * np.pi * 4300 * t) * (np.sin(2 * np.pi * 28 * t) > 0.3) *
             (0.5 + 0.5 * np.sin(2 * np.pi * 0.7 * t + 1.3)) ** 4)
    return chirp * 0.05


def hum_tune(dur=6.0):
    """A radio far away: a slow melody of soft tones, filtered thin."""
    notes = [293.7, 311.1, 370.0, 392.0, 370.0, 311.1, 293.7, 261.6]
    d = dur / len(notes)
    parts = []
    for k, f in enumerate(notes):
        t = A.t_(d)
        x = (np.sin(2 * np.pi * f * t) + .3 * np.sin(4 * np.pi * f * t)) * A.env(len(t), .05, .1, .7, .1, sus=.6)
        parts.append((k * d, x))
    return A.bp(A.mix(int(dur * SR), *parts), 400, 2200)


def evening(n, L, R, put):
    dur = n / SR
    bed = A.lp(A.noise(n), 450) * 0.22 + A.bp(A.noise(n), 500, 2500) * 0.05
    L += bed; R += np.roll(bed, 3000)
    L += A.babble(dur, 18); R += A.babble(dur, 18)
    for st in np.arange(4, dur - 2, 5.5):
        put(clink(), st + rng.uniform(0, 3), rng.uniform(-.9, .9), 0.1)
    for st in (12.0, 33.0, 52.0):
        put(A.horn(rng.uniform(.25, .5)), st, rng.uniform(-.9, .9), 0.1)
    for st in (20.0, 45.0):
        put(A.formant_voice([180, 210, 260, 240], ["a", "e", "a", "o"], 1.6), st, rng.uniform(-.6, .6), 0.25)


def night(n, L, R, put):
    dur = n / SR
    bed = A.lp(A.noise(n), 250) * 0.18
    L += bed; R += np.roll(bed, 4000)
    L += A.babble(dur, 6) * 0.8; R += A.babble(dur, 6) * 0.8
    cr = crickets(n)
    L += cr; R += np.roll(cr, 9000)
    put(scooter(), 9.0, 0.0, 0.25)
    put(scooter(4.0), 41.0, 0.0, 0.2)
    put(hum_tune(), 24.0, -0.7, 0.07)
    for st in (17.0, 50.0):
        put(clink(), st, rng.uniform(-.8, .8), 0.08)
    put(A.horn(.3), 33.0, .8, 0.07)


for name, fn in (("street_zeinab", evening), ("street_ataba", night)):
    L, R = loop(64.0, fn)
    A.write("Ambience/" + name, L, stereo=R, peak=0.7, quality=3)
print("night streets written")
