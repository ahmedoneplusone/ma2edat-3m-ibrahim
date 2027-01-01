#!/usr/bin/env python3
"""Takes the long held ahhh and yaaa out of Ahmed's four voice tracks, and makes them louder. Nothing else is touched.

    python3 trim_holds.py <folder with his menu.ogg menu2.ogg day1.ogg day2.ogg> <out folder>

His tracks are the ones at commit 2c34401. Each cut leaves the song just before a note and comes back just before another note
in the same place in the bar, so the ear gets an ordinary change of note and the beat keeps its step. Between the cuts every
sample is his, turned up by one fixed gain; a limiter catches only the peaks that gain would push over.
"""
import os, subprocess, sys
import numpy as np, soundfile as sf

SR, FADE, LOUD, CEIL = 44100, .015, -14.5, 10 ** (-1 / 20)
# seconds in his track: (the note we leave before, the note we come back on, how much earlier it may land to sit on the beat)
TRACKS = {
    "menu": dict(start=9.947, end=50.463, cuts=[(30.966, 38.085, 0)]),                            # out: 0-9.9, 31.0-38.1, 50.5 to the end
    "menu2": dict(start=12.438, end=81.524, cuts=[(20.821, 29.378, 0), (46.647, 53.582, .020), (60.587, 67.511, .035)]),
    "day1": dict(cuts=[(9.841, 29.822, 0)]),
    "day2": dict(cuts=[(58.819, 65.048, 0), (113.176, 119.439, 0)]),
}


def blend(a, b):
    """a goes out while b comes in; alike sounds keep their level, unlike ones keep their power."""
    p = np.linspace(0, 1, len(a))[:, None]; f, g = np.cos(p * np.pi / 2), np.sin(p * np.pi / 2)
    c = max(0, (a * b).sum() / np.sqrt((a * a).sum() * (b * b).sum() + 1e-12)); return (a * f + b * g) / np.sqrt(f * f + g * g + 2 * c * f * g)


def trim(x, cuts, start=None, end=None):
    """The track without its cuts, and where the joins are in it (samples)."""
    n, pre = int(FADE * SR), int(.004 * SR); s = int((start or 0) * SR) - (pre if start else 0); out = x[s:s]; at = s; joins = []; keep = []
    for a, b, early in cuts:
        a, b = int((a - early) * SR) - pre, int(b * SR) - pre                      # a hair before each attack
        out = np.concatenate([out, x[at:a - n], blend(x[a - n:a], x[b - n:b])]); keep.append((at, a - n)); joins.append(len(out)); at = b
    e = int(end * SR) - pre if end else len(x); out = np.concatenate([out, x[at:e]]); keep.append((at, e))
    if start: out[-n:] = blend(x[e - n:e], x[s - n:s]); joins.append(len(out))       # the same join, from the end back to the start
    return out, joins, keep


def louder(y):
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    sf.write("/tmp/_l.wav", y, SR); r = subprocess.run(["ffmpeg", "-nostats", "-i", "/tmp/_l.wav", "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True).stderr
    now = float(r.rsplit("I:", 1)[1].split("LUFS")[0]); k = 10 ** ((LOUD - now) / 20); z = y * k
    w = int(.005 * SR) | 1; need = np.minimum(1, CEIL / (np.abs(np.concatenate([z[-w:], z, z[:w]])).max(1) + 1e-9))
    g = uniform_filter1d(minimum_filter1d(need, 2 * w + 1), w)[w:-w]; return z * g[:, None], now, k, g


def main(src, dst):
    for n, t in TRACKS.items():
        x, sr = sf.read(os.path.join(src, n + ".ogg"), always_2d=True); assert sr == SR
        y, joins, _ = trim(x, **t); z, now, k, g = louder(y); sf.write(os.path.join(dst, n + ".wav"), z, SR, subtype="PCM_24")
        print("%s %.1f -> %.1f s, joins at %s, %.1f LUFS %+.1f dB, limiter at most %.1f dB and working %.1f%% of the time" %
              (n, len(x) / SR, len(y) / SR, " ".join("%.2f" % (j / SR) for j in joins), now, 20 * np.log10(k), 20 * np.log10(g.min()), 100 * (g < .97).mean()))


if __name__ == "__main__": main(*sys.argv[1:3])
