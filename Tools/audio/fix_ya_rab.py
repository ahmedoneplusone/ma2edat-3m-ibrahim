#!/usr/bin/env python3
"""«يا ساتر يا رب» with a small separation between «يااا» and «رب» (Ahmed, 1 January 2027: it was heard as «يا ساتر يا ارب»;
shortening the vowel alone did not help, so "make a small separation between the ااا in يااا and رب").

In the recording the long a runs straight into رب through one light tap of the tongue, and a tap between two vowels
carries the first vowel over with it. Here the a ends by itself, there is a breath of the same room, and رب starts on its ر.
After a silence one light tap is hardly an ر any more, so it can be rolled: the same tap twice.

    python3 fix_ya_rab.py <ya_sater.ogg> <out.wav> [gap in ms] [plain|rolled]      (ya_sater.ogg is his own recording)
"""
import sys
import numpy as np
import soundfile as sf

A_END, A_FADE = 1.312, .05      # where the long a stops, before the tongue starts to rise for the ر, and how softly
TAP, OPEN = 1.348, 1.384        # the ر: the tongue is up from here, and down again here
BLIP = .024                     # the short opening between two taps of a rolled ر
END = 1.93                      # the last of his voice; after it only a note rings on behind him
ROOM = (.757, .792)             # a stop inside «ساتر»: nothing but the room


Y, AA = (.925, 1.065, .80), (1.085, 1.27, .55)     # the two sounds of «يا»: from, to, how much of each stays ("they should be short only")


def marks(x, sr, a, b, f0=275):
    """One mark a period, each where the next period looks most like this one."""
    p = sr / f0; out = [int(a * sr)]
    while out[-1] < b * sr:
        t, w = out[-1], int(p * 1.5); best = None
        for d in range(int(p * .8), int(p * 1.25)):
            u, v = x[t - w:t + w], x[t + d - w:t + d + w]
            c = (u * v).sum() / np.sqrt((u ** 2).sum() * (v ** 2).sum() + 1e-12)
            if best is None or c > best[0]: best = (c, d)
        p = .7 * p + .3 * best[1]; out.append(t + best[1])
    return out


def shorten(x, sr, a, b, keep):
    m = marks(x, sr, a, b); gaps = np.diff(m); n = len(gaps); want = max(2, round(n * keep))
    pick = np.round(np.linspace(0, n, want + 1)).astype(int)            # the marks that stay; both ends are among them
    y = np.zeros(len(x)); norm = np.zeros(len(x)); at = m[0]
    for i, k in enumerate(pick):
        g = int(gaps[min(k, n - 1)]); w = np.hanning(2 * g + 1)
        lo = at - g
        y[lo:lo + 2 * g + 1] += x[m[k] - g:m[k] + g + 1] * w; norm[lo:lo + 2 * g + 1] += w
        last = at; at += g
    mid = y / np.maximum(norm, .3); f = int(gaps[0])
    head, tail = x[:m[0]].copy(), x[m[pick[-1]]:]
    out = np.concatenate([head, np.zeros(last - m[0]), tail]); ramp = np.ones(len(out)); ramp[m[0]:last] = 0
    return np.where(ramp > 0, out, mid[:len(out)] if len(mid) >= len(out) else np.pad(mid, (0, len(out) - len(mid)))), (m[pick[-1]] - last) / sr


def join(a, b, sr, over=.004, slide=.0025):
    """Lays b on the end of a where the two waves agree best."""
    n, best = int(over * sr), None
    for d in range(int(slide * 2 * sr)):
        u, v = a[-n:], b[d:d + n]; c = (u * v).sum() / np.sqrt((u ** 2).sum() * (v ** 2).sum() + 1e-12)
        if best is None or c > best[0]: best = (c, d)
    b = b[best[1]:]; w = np.sin(np.linspace(0, np.pi / 2, n)) ** 2
    return np.concatenate([a[:-n], a[-n:] * (1 - w) + b[:n] * w, b[n:]])


def room(x, sr, n, rng):
    """As much of the room as is asked for: the sound of the stop with its phases shuffled."""
    s = x[int(ROOM[0] * sr):int(ROOM[1] * sr)]; s = s * np.hanning(len(s))
    f = np.interp(np.fft.rfftfreq(n, 1 / sr), np.fft.rfftfreq(len(s), 1 / sr), np.abs(np.fft.rfft(s)))
    y = np.fft.irfft(f * np.exp(2j * np.pi * rng.random(len(f))), n)
    return y / (y.std() + 1e-12) * s.std() * .45


def make(x, sr, gap, rolled):
    at = lambda t: int(t * sr)
    a = shorten(shorten(x[:at(A_END)].copy(), sr, *AA)[0], sr, *Y)[0]; f = at(A_FADE); a[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 1.5
    tap = x[at(TAP):at(OPEN)] * 2.0                                         # lifted, or nobody hears that it is voiced
    rest = x[at(OPEN):at(END)].copy(); e = at(.05); rest[-e:] *= np.cos(np.linspace(0, np.pi / 2, e))
    r = tap
    if rolled:
        blip = x[at(OPEN):at(OPEN + BLIP)].copy(); blip *= .2 + .8 * np.sin(np.linspace(.15, np.pi, len(blip)))
        r = join(join(tap, blip, sr), tap, sr)
    r = join(r, rest, sr); i = at(.006); r[:i] *= np.linspace(0, 1, i)
    n = at(gap); y = np.concatenate([a, np.zeros(n), r])
    under = room(x, sr, n + at(.05), np.random.default_rng(1)); k = at(.025)
    under[:k] *= np.linspace(0, 1, k); under[-k:] *= np.linspace(1, 0, k)
    y[len(a) - k:len(a) - k + len(under)] += under
    return y


if __name__ == "__main__":
    x, sr = sf.read(sys.argv[1]); x = x if x.ndim == 1 else x.mean(1)
    gap = float(sys.argv[3]) / 1000 if len(sys.argv) > 3 else .15
    y = make(x, sr, gap, (sys.argv[4] if len(sys.argv) > 4 else "rolled") == "rolled")
    sf.write(sys.argv[2], y, sr, subtype="PCM_16")
    print("%.2f s, gap %d ms" % (len(y) / sr, gap * 1000))
