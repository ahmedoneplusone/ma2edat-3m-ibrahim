"""The instruments behind the game's own music: everything here is synthesized, or played on MuseScore General (MIT).

Every voice returns one mono note; `Mix` lays the notes on a circle as long as the loop, so a tail that runs past the
end comes back at the beginning and the join is not a join at all.
"""
import functools, os, re, struct, subprocess, tempfile
import numpy as np
import soundfile as sf
from scipy.fft import next_fast_len
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, lfilter, sosfilt

SR = 48000
SF2 = os.environ.get("MAEDA_SF2", "/usr/share/sounds/sf2/MuseScore_General_Full.sf2")
STEP = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):
    """C4 = 60; # and b as usual, d for half a flat (the quarter tone of Bayati and Rast)."""
    m = re.fullmatch(r"([A-G])(#|b|d)?(-?\d)", name)
    return STEP[m[1]] + {"#": 1, "b": -1, "d": -.5, None: 0}[m[2]] + 12 * (int(m[3]) + 1)


def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def line(text, unit=2, at=0):
    """'G4 B4:4 r ~D5' -> [(start, length, midi, accent, grace)], counted in sixteenths. '>' accents, '~' adds a grace note."""
    out, t = [], at
    for tok in text.replace("|", " ").split():
        name, _, n = tok.partition(":")
        n = float(n) if n else unit
        mark = name[:1]
        name = name.lstrip("~>")
        if name != "r":
            out.append((t, n, midi(name), mark == ">", mark == "~"))
        t += n
    return out, t


# ------------------------------------------------------------------ plucked, struck and blown by arithmetic

@functools.lru_cache(4096)
def filt(lo, hi, order):
    if lo and hi: return butter(order, [lo, hi], "band", fs=SR, output="sos")
    return butter(order, lo or hi, "high" if lo else "low", fs=SR, output="sos")


def band(x, lo=None, hi=None, order=2):
    return sosfilt(filt(lo, hi, order), x)


def string(f, length, vel, rng, bright=.5, damp=.996, pick=.13):
    """One plucked string (Karplus and Strong), tuned exactly by a last small resample."""
    n = max(2, int(round(SR / f - .5)))
    size = int(length * SR)
    burst = rng.uniform(-1, 1, n)
    burst = lfilter([1 - .86 * (1 - bright)], [1, -.86 * (1 - bright)], np.tile(burst, 2))[n:]
    burst -= np.roll(burst, int(n * pick) + 1) * .8
    x = np.zeros(size + 64); x[:n] = burst / (np.abs(burst).max() + 1e-9)
    a = np.zeros(n + 2); a[0] = 1; a[n] = a[n + 1] = -.5 * damp
    y = lfilter([1], a, x)
    ratio = f / (SR / (n + .5))
    return np.interp(np.arange(size) * ratio, np.arange(len(y)), y, right=0) * vel


def fade(x, out=.03):
    n = min(len(x), int(out * SR)); x = x.copy()
    x[-n:] *= np.linspace(1, 0, n) ** 2
    return x


def oud(m, length, vel, rng):
    f = hz(m); size = min(1.6, length + .5)
    a = string(f * 2 ** (-3 / 1200), size, vel, rng, .42, .9935, .16)
    b = string(f * 2 ** (3.5 / 1200), size, vel * .85, rng, .36, .9930, .14)
    y = a; k = int(.0035 * SR); y[k:] += b[:-k]
    y += .9 * band(y, 140, 420, 1) + .25 * band(y, 1500, 3200, 1)
    hold = int(length * SR)
    if hold < len(y): y[hold:] *= np.exp(-np.arange(len(y) - hold) / (.07 * SR))
    return fade(y) * .5


def qanun(m, length, vel, rng):
    f = hz(m); size = min(1.8, length + .8)
    y = sum(string(f * 2 ** (c / 1200), size, vel * g, rng, .78, .9965, .09) for c, g in ((-3, 1), (0, .9), (4, .8)))
    return fade(y - .5 * band(y, hi=250)) * .33


def reeds(f, vel, size, harm, detune, rng):
    """Detuned pairs of a harmonic wave; f is a curve, harm(k) the strength of each harmonic."""
    y = np.zeros(size)
    for cents, g in detune:
        ph = 2 * np.pi * np.cumsum(f * 2 ** (cents / 1200)) / SR + rng.uniform(0, 6)
        top = int(min(34, 13000 / f.max()))
        for k in range(1, top + 1): y += g * harm(k, f.mean()) * np.sin(k * ph)
    return y * vel


def lead(notes, sec, rng, glide=.035, cut=2600, kind="org", vib=.18):
    """A street keyboard, one finger at a time: it slides from note to note and shakes on the long ones."""
    end = max(s + n for s, n, *_ in notes) * sec + .4
    size = int(end * SR); pitch = np.zeros(size); amp = np.zeros(size); last = None
    for s, n, m, acc, grace in notes:
        a, b = int(s * sec * SR), int((s + n) * sec * SR)
        t = np.arange(b - a) / SR
        p = np.full(b - a, float(m))
        if grace: p[t < .055] += 1.0 if m % 12 in (4, 11, 9, 2) else 2.0
        if last is not None and a - last[1] < .09 * SR: p += (last[0] - m) * np.exp(-t / glide * 2.2)
        p += vib * np.clip((t - .2) / .2, 0, 1) * np.sin(2 * np.pi * 5.6 * t)
        pitch[a:b] = p
        on = np.minimum(1, t / .006) * (.72 + .28 * np.exp(-t / .12)) * (1.0 if acc else .86)
        off = np.minimum(1, (len(t) / SR - t) / .022).clip(0)
        amp[a:b] = on * off; last = (m, b)
    hold = pitch == 0
    idx = np.where(~hold, np.arange(size), 0); np.maximum.accumulate(idx, out=idx); pitch = pitch[idx]
    pitch[pitch == 0] = notes[0][2]
    f = hz(pitch); y = np.zeros(size)
    shapes = {"org": lambda k: (1 if k % 2 else .55) / k, "reed": lambda k: 1 / k ** .8, "soft": lambda k: 1 / k ** 1.8}
    for cents, g in ((-5, 1), (6, .9)):
        ph = 2 * np.pi * np.cumsum(f * 2 ** (cents / 1200)) / SR
        for k in range(1, 24):
            kf = k * f
            g_k = shapes[kind](k) / np.sqrt(1 + (kf / cut) ** 4) * np.clip((15000 - kf) / 3000, 0, 1)
            y += g * g_k * np.sin(k * ph)
    return np.tanh(y * amp * .8) * .5


def bass(notes, sec, drive=1.6, cut=520, pluck=900):
    end = max(s + n for s, n, *_ in notes) * sec + .1
    y = np.zeros(int(end * SR) + 1)
    for s, n, m, acc, grace in notes:
        size = int(n * sec * SR * .96); t = np.arange(size) / SR; f = hz(m)
        ph = 2 * np.pi * f * t; fc = cut + pluck * np.exp(-t / .07) * (1.3 if acc else 1)
        v = np.sin(ph) * 1.1
        for k in range(2, 22):
            if k * f > 5000: break
            v += np.sin(k * ph) / k / np.sqrt(1 + (k * f / fc) ** 4) * 1.5
        env = np.minimum(1, t / .004) * (.75 + .25 * np.exp(-t / .15)) * np.minimum(1, (size / SR - t) / .018)
        a = int(s * sec * SR); y[a:a + size] += v * env * (1 if acc else .85)
    return np.tanh(y * drive) / np.tanh(drive) * .55


def rhodes(m, length, vel, rng):
    size = int((length + .25) * SR); t = np.arange(size) / SR; f = hz(m)
    idx = (1.5 * vel + .25) * np.exp(-t / .35)
    y = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t))
    y += .12 * vel * np.sin(2 * np.pi * f * 7 * t) * np.exp(-t / .05)
    env = np.minimum(1, t / .003) * np.exp(-t / 1.1) * np.minimum(1, np.exp(-(t - length) / .05))
    return fade(y * env * vel) * .34


# ------------------------------------------------------------------ skins, metal and hands

def modes(fs, taus, gains, size, rng, spread=.015):
    t = np.arange(size) / SR
    return sum(g * np.sin(2 * np.pi * f * (1 + rng.normal(0, spread)) * t + rng.uniform(0, .6)) * np.exp(-t / tau)
               for f, tau, g in zip(fs, taus, gains))


def doum(vel, rng):
    size = int(.42 * SR); t = np.arange(size) / SR
    f = 96 * (1 + .55 * np.exp(-t / .016)); ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) * np.exp(-t / .13) + .42 * np.sin(2.02 * ph) * np.exp(-t / .06) + .3 * np.sin(3.3 * ph) * np.exp(-t / .035)
    y += .35 * band(rng.normal(0, 1, size), 250, 1600, 1) * np.exp(-t / .006)
    return np.tanh(1.5 * y * vel) * .8


def tek(vel, rng, hard=1.0):
    size = int(.16 * SR); t = np.arange(size) / SR
    y = modes((410, 705, 1120, 1690, 2480, 3650), (.045, .05, .036, .026, .018, .012), (.35, .8, .75, .6, .5, .35), size, rng)
    y += 1.3 * band(rng.normal(0, 1, size), 2200, 8500, 1) * np.exp(-t / (.009 * hard))
    return fade(y * np.minimum(1, t / .0006) * vel * .3)


def ka(vel, rng):
    return band(tek(vel, rng, .7), hi=5200, order=1) * .8


def slap(vel, rng):
    size = int(.12 * SR); t = np.arange(size) / SR
    return fade((modes((820, 1480, 2300), (.02, .016, .012), (.8, .7, .5), size, rng)
                 + 1.6 * band(rng.normal(0, 1, size), 900, 4200, 1) * np.exp(-t / .014)) * vel * .36)


def jingle(vel, rng, ring=.055):
    size = int(.3 * SR); t = np.arange(size) / SR
    fs = rng.uniform(4600, 11500, 16)
    y = modes(fs, ring * rng.uniform(.5, 1.5, 16), np.full(16, .3), size, rng, 0)
    return fade(y * np.minimum(1, t / .001) * vel * .16)


def sagat(vel, rng):
    size = int(.5 * SR)
    return fade(modes((2950, 4210, 5630, 7480, 9100), (.1, .13, .09, .06, .04), (.5, .6, .5, .35, .2), size, rng, .004) * vel * .12)


def shaker(vel, rng):
    size = int(.09 * SR); t = np.arange(size) / SR
    return band(rng.normal(0, 1, size), 5200, 12500, 1) * np.minimum(1, t / .012) * np.exp(-t / .022) * vel * .28


def hat(vel, rng, tau=.03):
    size = int(.25 * SR); t = np.arange(size) / SR
    return fade(band(rng.normal(0, 1, size), 7200, order=2) * np.exp(-t / tau) * vel * .2)


def clap(vel, rng, people=1):
    size = int(.28 * SR); y = np.zeros(size); t = np.arange(size) / SR
    for _ in range(people):
        late = abs(rng.normal(0, .007)) if people > 1 else 0
        fc = rng.uniform(1000, 1700)
        n = band(rng.normal(0, 1, size), fc * .6, fc * 2.1, 1)
        for d in (0, .010, .021):
            k = int((late + d + rng.uniform(0, .002)) * SR)
            y[k:] += (n * np.exp(-t / (.006 if d < .02 else .045)))[:size - k]
    return fade(y * vel * .5 / people ** .6)


def kick(vel, rng):
    size = int(.34 * SR); t = np.arange(size) / SR
    f = 52 + 130 * np.exp(-t / .022); ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) * np.exp(-t / .12) + .6 * np.sin(2 * ph) * np.exp(-t / .03) + .5 * band(rng.normal(0, 1, size), 1500, 5000, 1) * np.exp(-t / .004)
    return fade(np.tanh(1.8 * y) * vel * .8)


def snare(vel, rng):
    size = int(.26 * SR); t = np.arange(size) / SR
    y = .7 * np.sin(2 * np.pi * (185 + 60 * np.exp(-t / .01)) * t) * np.exp(-t / .05) + band(rng.normal(0, 1, size), 1100, 9000, 1) * np.exp(-t / .055)
    return fade(y * vel * .5)


# ------------------------------------------------------------------ sampled players

def vlq(n):
    out = [n & 127]
    while n > 127: n >>= 7; out.insert(0, n & 127 | 128)
    return bytes(out)


def player(notes, sec, seconds, program, bank=0, rng=None, legato=.96, bend=True, vel=92, loose=.004, tune=0):
    """Plays notes on the sound font and returns mono sound. Quarter tones are pitch bends, and so is `tune`, in cents, for an instrument sampled off pitch."""
    tick = 960 / 1.0; ev = []
    ev.append((0, 0, bytes([0xB0, 0, bank if bank < 128 else 0]))); ev.append((0, 0, bytes([0xB0, 32, 0]))); ev.append((0, 1, bytes([0xC0, program])))
    for s, n, m, acc, grace in notes:
        t0 = max(0, s * sec + (rng.normal(0, loose) if rng is not None else 0)); t1 = (s + n * legato) * sec
        v = int(np.clip(vel + (14 if acc else 0) + (rng.normal(0, 5) if rng is not None else 0), 20, 127))
        k = int(np.ceil(m - 1e-6)); off = m - k
        if grace:
            g = min(.07, n * sec * .35); up = k + (1 if k % 12 in (4, 11) else 2)
            ev.append((t0, 3, bytes([0x90, up, max(20, v - 16)]))); ev.append((t0 + g, 2, bytes([0x80, up, 0]))); t0 += g
        if bend:
            b = int(8192 + (off + tune / 100) / 2 * 8192); ev.append((max(0, t0 - .001), 2, bytes([0xE0, b & 127, b >> 7])))
        ev.append((t0, 3, bytes([0x90, k, v]))); ev.append((max(t0 + .03, t1), 2, bytes([0x80, k, 0])))
    ev.sort(key=lambda e: (e[0], e[1]))
    data, last = b"\x00\xFF\x51\x03" + (1000000).to_bytes(3, "big"), 0
    for t, _, b in ev:
        k = int(round(t * tick)); data += vlq(k - last) + b; last = k
    data += vlq(int((seconds + 3) * tick) - last) + b"\xFF\x2F\x00"
    d = tempfile.mkdtemp()
    with open(d + "/a.mid", "wb") as f: f.write(b"MThd" + struct.pack(">IHHH", 6, 0, 1, 960) + b"MTrk" + struct.pack(">I", len(data)) + data)
    subprocess.run(["fluidsynth", "-niq", "-R", "0", "-C", "0", "-g", ".6", "-r", str(SR), "-O", "float", "-T", "wav", "-F", d + "/a.wav",
                    "-o", "synth.midi-bank-select=gm" if bank == 0 else "synth.midi-bank-select=gs", SF2, d + "/a.mid"], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return sf.read(d + "/a.wav")[0].mean(1)


# ------------------------------------------------------------------ the desk

class Mix:
    def __init__(self, bars, bpm, seed, swing=0.0):
        self.n = next_fast_len(int(round(bars * 16 * 60 / bpm / 4 * SR)))        # a hair slower, and every filter is quick
        self.sec = self.n / SR / bars / 16; self.bars = bars
        self.rng = np.random.default_rng(seed); self.swing = swing; self.stems = {}

    def stem(self, name):
        return self.stems.setdefault(name, np.zeros(self.n))

    def time(self, step):
        i = int(step); return (step + (self.swing if i % 2 and step == i else 0)) * self.sec

    def put(self, name, sound, seconds):
        """Adds a sound at a time; what runs past the end wraps round to the start."""
        out = self.stem(name); i = (int(round(seconds * SR)) + np.arange(len(sound))) % self.n
        if len(sound) <= self.n: out[i] += sound
        else: np.add.at(out, i, sound)

    def hits(self, name, voice, steps, loose=.0025):
        """Each strength is struck ten times and the strokes are dealt out at random, so no two bars are the same."""
        struck = {}
        for s, v in steps:
            takes = struck.setdefault(round(v, 1), [])
            if len(takes) < 10: takes.append(voice(round(v, 1), self.rng)); one = takes[-1]
            else: one = takes[self.rng.integers(10)]
            self.put(name, one * self.rng.normal(1, .06), max(0, self.time(s) + self.rng.normal(0, loose)))

    def notes(self, name, voice, notes, vel=.8, loose=.003):
        for s, n, m, acc, grace in notes:
            t = max(0, self.time(s) + self.rng.normal(0, loose)); v = vel * (1.18 if acc else 1) * self.rng.normal(1, .05)
            if grace:
                self.put(name, voice(m + (1 if m % 12 in (4, 11) else 2), .05, v * .6, self.rng), t); t += .055
            self.put(name, voice(m, n * self.sec, v, self.rng), t)

    def play(self, name, notes, program, bank=0, **kw):
        kw.setdefault("rng", self.rng)
        self.put(name, player(notes, self.sec, self.n / SR, program, bank, **kw), 0)


def level(x, db):
    """Sets a stem by how loud it is while it plays, not over its rests."""
    k = SR // 10; e = np.sqrt(uniform_filter1d(x ** 2, k, mode="wrap")[::k].clip(0) + 1e-12)
    loud = np.sqrt((e[e > e.max() * .2] ** 2).mean())
    return x * 10 ** (db / 20) / loud


def room(n, seconds, rng, dark=4200, pre=.012):
    size = int(seconds * 3 * SR); t = np.arange(size) / SR; out = []
    for _ in range(2):
        ir = rng.normal(0, 1, size) * np.exp(-6.9 * t / (seconds * 2)); ir = band(band(ir, hi=dark, order=1), 220, order=1)
        ir = np.concatenate([np.zeros(int(pre * SR)), ir]); ir /= np.sqrt((ir ** 2).sum())
        if len(ir) > n: ir = ir[:n]
        out.append(np.fft.rfft(ir, n))
    return out


def circle(x, f):
    return np.fft.irfft(np.fft.rfft(x) * f, len(x))


def tilt(x, points):
    """A gentle EQ on the circle: points are (Hz, dB), straight lines between them on a log scale."""
    f = np.fft.rfftfreq(len(x), 1 / SR); lf = np.log2(np.maximum(f, 10))
    g = np.interp(lf, [np.log2(a) for a, _ in points], [b for _, b in points])
    return np.fft.irfft(np.fft.rfft(x) * 10 ** (g / 20), len(x))


def echo(x, seconds, feed=.35, turns=4):
    y = np.zeros_like(x)
    for k in range(1, turns + 1): y += np.roll(x, int(seconds * k * SR)) * feed ** k
    return y


def duck(x, hits, n, depth=.35, back=.14):
    g = np.ones(n); size = int(back * 3 * SR); t = np.arange(size) / SR
    shape = 1 - depth * np.exp(-t / back) * np.minimum(1, t / .004)
    for h in hits:
        i = (int(h * SR) + np.arange(size)) % n; g[i] = np.minimum(g[i], shape)
    return x * g


PHONE = "highpass=f=450:p=2,highpass=f=300:p=1,"


def loud(path, pre=""):
    e = subprocess.run(["ffmpeg", "-hide_banner", "-i", path, "-af", pre + "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+)", e)[-1]), float(re.findall(r"Peak:\s+(-?[\d.]+)", e)[-1])


def master(y, out, lufs=-14.0):
    """Squeezes and limits three turns of the loop and keeps the middle one, so the join is treated like everywhere else."""
    d = tempfile.mkdtemp(); n = len(y)
    def turn(y, af):
        sf.write(d + "/a.wav", np.concatenate([y, y, y]), SR, subtype="FLOAT")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", d + "/a.wav", "-af", af, "-c:a", "pcm_f32le", d + "/b.wav"], check=True)
        return sf.read(d + "/b.wav")[0][n:2 * n]
    y = y * 10 ** ((-18 - 20 * np.log10(np.sqrt((y ** 2).mean()))) / 20)
    y = turn(y, "acompressor=threshold=-19dB:ratio=2:attack=22:release=180:knee=6")
    for _ in range(3):
        sf.write(d + "/c.wav", y, SR, subtype="FLOAT"); g = lufs - loud(d + "/c.wav")[0]
        if abs(g) < .25: break
        y = turn(y, "volume=%.2fdB,alimiter=limit=0.84:attack=3:release=70:level=false" % g)
    sf.write(out, y, SR, subtype="PCM_24")
    return loud(out), loud(out, PHONE)[0]
