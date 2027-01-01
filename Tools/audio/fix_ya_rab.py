#!/usr/bin/env python3
"""«يا ساتر يا رب» without the alif that was heard before «رب» (Ahmed, 1 January 2027: "it actually says يا ساتر يا ارب").

The «يا» before «رب» was held for a third of a second, and the end of it was heard as a letter of its own: «يا أرب».
This shortens that one vowel to the length it has in speech, whole voice periods at a time, so the pitch and the sound
stay his. It also lets the line end with him, and not with the note that rang on behind him in the recording.

    python3 fix_ya_rab.py <ya_sater.ogg> <out.wav>      (ya_sater.ogg is his own recording, untouched)
"""
import sys
import numpy as np
import soundfile as sf

Y = (.925, 1.065, .80)          # the ya's first sound: from, to, how much of it stays
AA = (1.085, 1.325, .50)        # its long a
END = 1.93                      # the last of his voice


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


if __name__ == "__main__":
    x, sr = sf.read(sys.argv[1]); x = x if x.ndim == 1 else x.mean(1)
    x = x[:int(END * sr)].copy(); f = int(.05 * sr); x[-f:] *= np.cos(np.linspace(0, np.pi / 2, f))
    before = len(x)
    x, _ = shorten(x, sr, *AA)                                            # the later cut first, so that times hold
    x, _ = shorten(x, sr, *Y)
    sf.write(sys.argv[2], x, sr, subtype="PCM_16")
    print("%.2f s, was %.2f" % (len(x) / sr, before / sr))
