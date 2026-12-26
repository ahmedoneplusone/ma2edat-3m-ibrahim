"""Three short sounds cut from recordings the game already has. They took the place of "scoop", a deep ringing note that
Ahmed could not stand (26 Dec 2026), and of a first combo chime far lower than the others.
  eggs     boiled eggs roll onto the big dish: three light taps of the real `tap`, then the real plate
  ladle    ful: a short wet dollop out of the real `pour`, no note in it
  combo_2  the combo_4 chime two and a half steps lower, so the combo climbs
Usage: python3 Tools/art/gen_kitchen_sfx.py <folder with the .wav of tap, place, pour, combo_4> <out folder>"""
import subprocess, sys, wave
import numpy as np
SR = 44100; src, out = sys.argv[1:3]
def rd(n): w = wave.open(f"{src}/{n}.wav"); return np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768
def rate(x, k): t = np.arange(0, len(x) - 1, k); return np.interp(t, np.arange(len(x)), x)
def low(x, hz): F = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(F / np.sqrt(1 + (q / hz) ** 6), len(x))
def high(x, hz): F = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(F * (1 - 1 / np.sqrt(1 + (q / hz) ** 6)), len(x))
def write(n, x, peak):
    x = x * peak / np.abs(x).max(); x[-220:] *= np.linspace(1, 0, 220)
    raw = (x * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", f"{out}/{n}.ogg"], input=raw, check=True)
tap, place, pour = rd("tap"), rd("place"), rd("pour")
e = np.zeros(int(.42 * SR))
for at, k, v in ((0, .62, .55), (.075, .72, .75), (.135, .58, .6)): y = low(rate(tap, k), 3800); i = int(at * SR); e[i:i + len(y)] += y / np.abs(y).max() * v
y = place[int(.03 * SR):]; i = int(.16 * SR); n = min(len(y), len(e) - i); e[i:i + n] += y[:n] / np.abs(y).max() * .6
write("eggs", e, .7)
i = int(.62 * SR); d = low(high(rate(pour[i:i + int(.2 * SR)], .8), 260), 2600); t = np.arange(len(d)) / SR
write("ladle", d * np.minimum(1, t / .006) * np.exp(-t / .055), .75)
c = rate(rd("combo_4"), 2 ** (-2.5 / 12)); write("combo_2", c * np.minimum(1, np.arange(len(c))[::-1] / 4000), .8)
