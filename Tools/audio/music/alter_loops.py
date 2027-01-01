#!/usr/bin/env python3
"""Ahmed's four voice tracks, lightly altered (1 January 2027): the voices are his, nothing is added to them.

What he asked for: louder, more fun in the menus, cooler in the kitchen, and "remove weird long ahhhhh yaaaaa sounds, they
should be short only".

  short     No voice sounds longer than about a quarter of a second: it is let go, and begins again with the next beat or
            the next sung note, so a long «آآآآ» becomes «آ آ آ» in time with the song. In the menu the low and the high
            voices take turns on the beat, which makes it bounce.
  cuts      Whole bars where there is nothing but one long vowel go out.
  louder    More of the voice where a phone's speaker begins, a little warmth, and an even level.

    python3 alter_loops.py <folder with the four originals> <out folder> [menu menu2 day1 day2]

The originals are in the git history: commit 2c34401, Assets/_Game/Resources/Audio/Music.
"""
import os, re, subprocess, sys, tempfile
import librosa
import numpy as np
import soundfile as sf
from scipy.signal import resample

SR, NFFT, HOP = 44100, 2048, 256
FPS = SR / HOP
# keep: the part that is used; cuts: whole bars that go out, each one long vowel; beat: seconds between beats (the gate's clock);
# hold, fall: how long a note may sound; bounce: bass and voices take turns; twice: a second turn that bounces; speed: 1.04 is 4% faster and
# brighter, .97 a little slower and deeper
TRACKS = {
    "menu": dict(cuts=[(4.68, 6.44), (48.71, 52.25), (61.37, 66.66)], beat=.4375, hold=.17, fall=.12, bounce=True, speed=1.04),
    "menu2": dict(keep=(12.33, 81.47), cuts=[(50.14, 53.60), (60.57, 67.52)], beat=.4340, hold=.15, fall=.11, bounce=True, speed=1.04),
    "day1": dict(cuts=[(9.42, 19.77), (22.81, 25.36)], beat=.3195, hold=.13, fall=.10, bounce=False, speed=.97, twice=True),
    "day2": dict(cuts=[(60.39, 64.54), (81.93, 86.09)], beat=.5190, hold=.11, fall=.09, bounce=False, speed=.97),
}
PHONE = "highpass=f=450:p=2,highpass=f=300:p=1,"


def onsets(y):
    S = librosa.feature.melspectrogram(y=y, sr=SR, n_fft=NFFT, hop_length=HOP, fmin=100, fmax=8000, n_mels=138)
    return librosa.onset.onset_strength(S=librosa.power_to_db(S, ref=np.max), sr=SR, hop_length=HOP, lag=2, max_size=3)


def beats(y, beat):
    """Beat times that follow the singers, a tempo that is known beforehand."""
    _, b = librosa.beat.beat_track(onset_envelope=onsets(y), sr=SR, hop_length=HOP, bpm=60 / beat, tightness=300, trim=False, units="frames")
    return b


def strikes(y, beat):
    """Every moment a new note may begin: the beats, and the singers' own notes between them."""
    o = onsets(y); b = beats(y, beat) / FPS
    own = librosa.onset.onset_detect(onset_envelope=o, sr=SR, hop_length=HOP, units="time", delta=.07, wait=int(.09 * FPS))
    # a voice that only slides to another pitch is not a new note: a note begins louder than what was there
    h = SR // 200; e = np.log10((y[:len(y) // h * h].reshape(-1, h) ** 2).mean(1) + 1e-9) * 10
    rise = lambda t: e[int(t * 200):int(t * 200) + 9].max(initial=-90) - np.median(e[max(0, int(t * 200) - 12):max(1, int(t * 200) - 2)])
    own = np.array([t for t in own if rise(t) > 2.5])
    near = lambda t, s, d: len(s) and np.abs(s - t).min() < d
    b = np.array([own[np.abs(own - t).argmin()] if near(t, own, .05) else t for t in b])       # the singers are right, not the clock
    return b, np.array([t for t in own if not near(t, b, .10)])


def gate(n, times, hold, fall, floor, level=None):
    """1 from each strike for `hold`, then down to `floor` dB over `fall`; the next strike opens it again in 14 ms."""
    times = np.sort(times); last = np.full(n, 9.0); gain = np.ones(n)
    for k, t in enumerate(times):
        i = max(0, int((t - .016) * SR)); last[i:] = np.arange(n - i) / SR
        if level is not None: gain[i:] = level[k]
    d = np.clip((last - hold) / fall, 0, 1)
    db = floor * (1 - np.cos(np.pi * d)) / 2
    g = 10 ** (db / 20) * gain
    a = int(.014 * SR); w = np.hanning(a + 2)[1:-1]
    return np.convolve(g, w / w.sum(), "same")


def shorten(x, beat, hold, fall, bounce):
    """No voice, however long it is held or wherever it slides, sounds past its note: everything above the bass is let go
    after `hold` seconds and begins again with the next beat or the next sung note. `bounce`: bass on one beat, voices up on the next."""
    f = np.fft.rfftfreq(len(x), 1 / SR); split = 1 / (1 + (f / 180) ** 8)                       # the bass has its own gate
    low = np.fft.irfft(np.fft.rfft(x, axis=0) * split[:, None], len(x), axis=0); high = x - low
    b, own = strikes(x.mean(1), beat); n = len(x)
    every = np.sort(np.concatenate([b, own]))
    if bounce:
        turn = np.searchsorted(b, every + .01) - 1
        lv = np.where(np.isin(every, b) & (turn % 2 == 0), .84, 1.0)
        gh = gate(n, every, hold, fall, -30, lv); gl = gate(n, b[::2], .30, .14, -14)
    else:
        gh = gate(n, every, hold, fall, -26); gl = gate(n, every, hold * 1.5, fall * 1.5, -16)
    return high * gh[:, None] + low * gl[:, None]


def room(y, seconds=.38, send=.16):
    """The little room the voices stand in, on the circle of the loop, so that short notes are short and not chopped."""
    rng = np.random.default_rng(7); n = len(y); t = np.arange(int(seconds * 2 * SR)) / SR; out = y.copy()
    for c in (0, 1):
        ir = rng.normal(0, 1, len(t)) * np.exp(-6.9 * t / seconds); spec = np.fft.rfft(np.concatenate([np.zeros(int(.009 * SR)), ir])[:n], n)
        f = np.fft.rfftfreq(n, 1 / SR); spec *= 1 / np.sqrt(1 + (f / 3800) ** 2) * (f / 260) ** 2 / (1 + (f / 260) ** 2); spec /= np.sqrt((ir ** 2).sum())
        out[:, c] += send * 1.6 * np.fft.irfft(np.fft.rfft(y.mean(1) * .6 + y[:, c] * .4) * spec, n)
    return out


def loud(path, pre=""):
    e = subprocess.run(["ffmpeg", "-hide_banner", "-i", path, "-af", pre + "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+)", e)[-1]), float(re.findall(r"Peak:\s+(-?[\d.]+)", e)[-1])


def tone(y, bass=0.0):
    """EQ on the circle of the loop: less mud, more of what a phone can play."""
    f = np.maximum(np.fft.rfftfreq(len(y), 1 / SR), 1); lf = np.log2(f)
    db = np.interp(lf, np.log2([60, 110, 220, 420, 800, 1600, 3200, 6000, 12000]), [bass - 10, bass - 3, bass * .7 - 3, 1, 6, 8, 7, 3, 0])
    return np.fft.irfft(np.fft.rfft(y, axis=0) * 10 ** (db / 20)[:, None], len(y), axis=0)


def warm(y, amount=.35):
    """A touch of overdrive on the voice itself: its own overtones, which a small speaker needs to carry a low hum."""
    r = np.sqrt((y ** 2).mean()); z = np.tanh(y / r * .9) * r
    return y * (1 - amount) + z * amount * 1.25


def master(y, out, lufs=-14.0):
    d = tempfile.mkdtemp(); n = len(y)
    def turn(y, af):
        sf.write(d + "/a.wav", np.concatenate([y, y, y]), SR, subtype="FLOAT")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", d + "/a.wav", "-af", af, "-c:a", "pcm_f32le", d + "/b.wav"], check=True)
        return sf.read(d + "/b.wav")[0][n:2 * n]
    y = y * 10 ** ((-18 - 20 * np.log10(np.sqrt((y ** 2).mean()))) / 20)
    y = turn(y, "acompressor=threshold=-22dB:ratio=2.5:attack=15:release=160:knee=6")
    for _ in range(4):
        sf.write(d + "/c.wav", y, SR, subtype="FLOAT"); g = lufs - loud(d + "/c.wav")[0]
        if abs(g) < .3: break
        y = turn(y, "volume=%.2fdB,alimiter=limit=0.84:attack=3:release=60:level=false" % g)
    sf.write(out, y, SR, subtype="PCM_24")
    return loud(out), loud(out, PHONE)[0]


def cut(x, spans, fade=.02):
    """Takes spans out, each join slid a little to where the two sides agree."""
    for a, b in sorted(spans, reverse=True):
        A, B, n, r = int(a * SR), int(b * SR), int(fade * SR), int(.006 * SR)
        u = x[A:A + n].mean(1); best = max(range(-r, r), key=lambda d: (u * x[B + d:B + d + n].mean(1)).sum())
        B += best; w = np.sin(np.linspace(0, np.pi / 2, n))[:, None] ** 2
        x = np.concatenate([x[:A], x[A:A + n] * (1 - w) + x[B:B + n] * w, x[B + n:]])
    return x


def alter(src, name, out):
    t = TRACKS[name]; x, sr = sf.read(os.path.join(src, name + ".ogg")); assert sr == SR
    spans = list(t["cuts"])
    if "keep" in t:                                                     # a new loop: its end is laid over what came before its start
        a, b = (int(v * SR) for v in t["keep"]); f = int(.03 * SR); w = np.sin(np.linspace(0, np.pi / 2, f))[:, None] ** 2
        y = x[a:b].copy(); y[-f:] = y[-f:] * (1 - w) + x[a - f:a] * w; x = y; spans = [(p - t["keep"][0], q - t["keep"][0]) for p, q in spans]
    x = cut(x, spans)
    n = len(x); pad = 4 * SR; turn = np.concatenate([x[-pad:], x, x[:pad]])              # the loop's end knows its beginning
    y = shorten(turn, t["beat"], t["hold"], t["fall"], t["bounce"])[pad:pad + n]
    if t.get("twice"):                                                  # too short to go round alone: the second time it bounces
        y = np.concatenate([y, shorten(turn, t["beat"], t["hold"], t["fall"], True)[pad:pad + n]]); n *= 2
    if t["speed"] != 1:                                                 # on a circle too, so the join stays whole
        y = resample(y, int(round(n / t["speed"])), axis=0)
    y = room(warm(tone(y, -6.0 if t["bounce"] else 0.0)))
    (I, peak), phone = master(y, os.path.join(out, name + ".wav"))
    print("%-6s %.1f s  %.1f LUFS  peak %.1f  phone band %.1f" % (name, len(y) / SR, I, peak, phone), flush=True)


if __name__ == "__main__":
    os.makedirs(sys.argv[2], exist_ok=True)
    for name in sys.argv[3:] or list(TRACKS): alter(sys.argv[1], name, sys.argv[2])
