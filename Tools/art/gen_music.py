"""The game's music, written here as notes and rendered with the free FluidR3 GM soundfont (MIT) plus a tabla, riq and
claps made from scratch: original tunes, nothing sampled from a record. Every track loops without a seam.
Usage: python3 Tools/art/gen_music.py <out dir> [menu day1 day2 ...]     needs: fluidsynth, fluid-soundfont-gm, ffmpeg, mido, numpy, scipy"""
import os, subprocess, sys, tempfile
import numpy as np, mido
from scipy.signal import butter, sosfilt, fftconvolve
SR, SF = 44100, "/usr/share/sounds/sf2/FluidR3_GM.sf2"
rng = np.random.default_rng(5)

# ------------------------------------------------------------------ percussion
def env(n, t60): return np.exp(-6.9 * np.arange(n) / SR / t60)
def band(x, lo, hi): return sosfilt(butter(2, [lo, hi], "band", fs=SR, output="sos"), x)
def dum(v=1.):
    n = int(.42 * SR); t = np.arange(n) / SR; f = 88 + 95 * np.exp(-t * 48)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(n, .34) + .35 * np.sin(2 * np.pi * np.cumsum(f * 1.6) / SR) * env(n, .13)
    return v * np.tanh(1.7 * (x + .5 * band(rng.standard_normal(n), 300, 2500) * env(n, .02)))
def tek(v=1., bright=1.):
    n = int(.16 * SR); t = np.arange(n) / SR
    ring = sum(a * np.sin(2 * np.pi * f * t + p) for f, a, p in ((610 * bright, .5, 0), (1015 * bright, .55, 1), (1490 * bright, .35, 2), (2260 * bright, .25, 0)))
    return v * np.tanh(1.5 * (ring * env(n, .085) + 1.1 * band(rng.standard_normal(n), 1800, 9000) * env(n, .03)))
def ka(v=1.): return tek(v * .7, .84)
def riq(v=1., long=False):
    n = int((.30 if long else .11) * SR); t = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * t + i) for i, f in enumerate((5230, 6170, 7410, 8890, 10300))) * .16 + .8 * band(rng.standard_normal(n), 5500, 14000)
    return v * x * env(n, .24 if long else .075) * .55
def clap(v=1.):
    n = int(.2 * SR); x = np.zeros(n)
    for d in (0, .009, .019, .027):
        k = int(d * SR); m = n - k; x[k:] += band(rng.standard_normal(m), 900, 4200) * env(m, .028 if d < .027 else .12)
    return v * x * .75
def sagat(v=1.):
    n = int(.5 * SR); t = np.arange(n) / SR
    return v * .32 * sum(np.sin(2 * np.pi * f * t) * env(n, d) for f, d in ((3120, .4), (4710, .3), (6890, .2), (3166, .42)))

GROOVE = {  # sixteenth steps of a bar: D dum, T tek, k ka, . rest
    "maqsum": "D.T.k.T.D.kkT.kk", "baladi": "D.D.k.T.D.kkT.kk", "saidi": "D.T.kkD.D.kkT.kk", "wahda": "D.kkk.T.k.D.T.kk",
    "malfuf": "D.kT.kT.D.kT.kTk", "fill": "D.TTT.TTDkTkTTTT", "light": "D...k.T.D...T...", "stop": "D.T.T...D......."}

class Song:
    def __init__(self, bpm, bars, swing=.0):
        self.bpm, self.bars, self.step, self.swing = bpm, bars, 60 / bpm / 4, swing
        self.len = int(round(bars * 16 * self.step * SR)); self.tracks = {}; self.perc = np.zeros((2, self.len))
    def at(self, bar, step): return (bar * 16 + step + (self.swing if int(step) % 2 else 0)) * self.step
    def note(self, tr, bar, step, dur, pitch, vel): self.tracks.setdefault(tr, []).append((self.at(bar, step), dur * self.step * .93, pitch, vel))
    def hit(self, bar, step, x, pan=0., human=.004):
        i = int((self.at(bar, step) + rng.uniform(0, human)) * SR); idx = (i + np.arange(len(x))) % self.len      # tails wrap into the loop's start
        np.add.at(self.perc[0], idx, x * np.sqrt(.5 * (1 - pan))); np.add.at(self.perc[1], idx, x * np.sqrt(.5 * (1 + pan)))
    def groove(self, bar, name, vol=1., riqs=True, claps=False, brass=False):
        for s, c in enumerate(GROOVE[name]):
            a = vol * rng.uniform(.9, 1.05)
            if c == "D": self.hit(bar, s, dum(.95 * a), -.05)
            if c == "T": self.hit(bar, s, tek(.62 * a), .12)
            if c == "k": self.hit(bar, s, ka(.34 * a), .18)
        if riqs:
            for s in range(0, 16, 1 if riqs == "busy" else 2): self.hit(bar, s, riq(vol * (.34 if s % 4 == 2 else .17 if s % 2 == 0 else .10), s in (4, 12)), -.35)
        if claps:
            for s in ((4, 12) if claps is True else claps): self.hit(bar, s, clap(.5 * vol), .3); self.hit(bar, s, clap(.36 * vol), -.4, .012)
        if brass:
            for s in (0, 6, 8, 14): self.hit(bar, s, sagat(.18 * vol), .5)
    def line(self, tr, bar, text, scale, root, vel=92, octave=0, grace=False):
        """'5:2 6:1 -:1 | ...' : scale degree (1 = root, 8 = octave, 0 = the note below) : length in sixteenths; '~' slides in from above."""
        pos = 0.
        for tok in text.replace("|", " ").split():
            d, l = tok.split(":"); l = float(l)
            if d != "-":
                orn = d.endswith("~"); acc = d.count("#") - d.count("b"); k = int(d.strip("~#b")) - 1
                p = root + 12 * (octave + k // 7) + scale[k % 7] + acc
                b, s = bar + int(pos // 16), pos % 16; v = vel + (7 if s % 8 == 0 else 3 if s % 4 == 0 else -4) + int(rng.integers(-3, 4))
                if (orn or grace) and l >= 2:
                    up = root + 12 * (octave + (k + 1) // 7) + scale[(k + 1) % 7]
                    self.note(tr, b, s, .55, up, v - 12); self.note(tr, b, s + .5, l - .5, p, v)
                else: self.note(tr, b, s, l, p, v)
            pos += l
        return pos / 16
    def render(self, mix, path, target=-20.5):
        """mix: track -> (GM program, gain, pan, reverb send, low cut)"""
        dry, wet = self.perc * mix.get("perc", 1.), self.perc * .10
        for tr, notes in self.tracks.items():
            prog, gain, pan, send, cut = mix[tr]
            x = self.stem(notes, prog)
            if cut: x = sosfilt(butter(2, cut, "high", fs=SR, output="sos"), x, axis=1)
            x = x / (np.sqrt(np.mean(x[np.abs(x) > 1e-4] ** 2)) + 1e-9) * .09 * gain
            x = np.stack([x[0] * np.sqrt(1 - pan) , x[1] * np.sqrt(1 + pan)]); dry = dry + x; wet = wet + x * send
        n = int(1.1 * SR); ir = np.stack([band(rng.standard_normal(n), 250, 6500) * env(n, .95) for _ in range(2)]); ir[:, :int(.012 * SR)] = 0; ir /= np.sqrt((ir ** 2).sum(1, keepdims=True))
        w = np.stack([fftconvolve(np.concatenate([wet[c][-n:], wet[c]]), ir[c])[n:n + self.len] for c in (0, 1)])     # the room wraps too
        y = dry + .55 * w
        lo = sosfilt(butter(2, 34, "high", fs=SR, output="sos"), y, axis=1); y = lo
        for _ in range(4):
            rms = 20 * np.log10(np.sqrt(np.mean(y ** 2)) + 1e-9); y = np.tanh(y * 10 ** ((target - rms) / 20) * 1.02)
        y = y / max(1, np.abs(y).max() / .93)
        wav = path + ".wav"
        import scipy.io.wavfile as wf; wf.write(wav, SR, (y.T * 32767).astype(np.int16))
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", path + ".ogg"], check=True)
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", wav, "-b:a", "192k", path + ".mp3"], check=True); os.remove(wav)
        print(os.path.basename(path), f"{self.len / SR:.1f}s peak {np.abs(y).max():.2f} rms {20 * np.log10(np.sqrt(np.mean(y ** 2))):.1f} dB")
    def stem(self, notes, prog):
        mid = mido.MidiFile(ticks_per_beat=960); t = mido.MidiTrack(); mid.tracks.append(t); t.append(mido.MetaMessage("set_tempo", tempo=500000)); t.append(mido.Message("program_change", program=prog))
        ev = []
        for s, d, p, v in notes: ev += [(s, 1, p, v), (s + max(.03, d), 0, p, 0)]
        ev.sort(key=lambda e: (e[0], e[1])); now = 0
        for s, on, p, v in ev:
            tick = int(round(s * 1920)); t.append(mido.Message("note_on" if on else "note_off", note=int(p), velocity=int(np.clip(v, 1, 127)), time=max(0, tick - now))); now = max(now, tick)
        with tempfile.TemporaryDirectory() as tmp:
            mid.save(tmp + "/a.mid"); subprocess.run(["fluidsynth", "-ni", "-q", "-r", str(SR), "-g", ".7", "-R", "0", "-C", "0", "-F", tmp + "/a.wav", SF, tmp + "/a.mid"], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            import scipy.io.wavfile as wf; _, a = wf.read(tmp + "/a.wav")
        a = a.T.astype(float) / 32768; out = np.zeros((2, self.len))
        for k in range(0, a.shape[1], self.len): part = a[:, k:k + self.len]; out[:, :part.shape[1]] += part      # what rings past the end starts the loop
        return out

HIJAZ, NAHAWAND, AJAM, KURD = [0, 1, 4, 5, 7, 8, 10], [0, 2, 3, 5, 7, 8, 11], [0, 2, 4, 5, 7, 9, 11], [0, 1, 3, 5, 7, 8, 10]
ACC, MIZMAR, QANUN, OUD, STR, PIZZ, TUBA, BASS, CLAR, BRASS = 21, 111, 15, 24, 48, 45, 58, 33, 71, 61

def bassline(s, tr, bar, root, kind="bounce", vel=100, fifth=7):
    pat = {"bounce": ((0, 0, 3), (4, fifth, 1.6), (6, 0, 1.6), (8, 0, 2.6), (11, fifth, 1), (12, 12, 1.8), (14, fifth, 1.6)),
           "oompah": ((0, 0, 2.4), (4, fifth - 12, 2.4), (8, 0, 2.4), (12, fifth - 12, 2.4)),
           "drive": tuple((k, 12 if k in (6, 14) else fifth if k in (4, 12) else 0, 1.5) for k in range(0, 16, 2))}[kind]
    for st, off, d in pat: s.note(tr, bar, st, d, root + off, vel + (6 if st in (0, 8) else -6))
def chops(s, tr, bar, chord, steps=(2, 6, 10, 14), d=1.1, vel=74):
    for st in steps:
        for p in chord: s.note(tr, bar, st, d, p, vel)

def menu():
    """'Good morning, uncle': a strolling, cheeky tune in D Hijaz with a tuba walking under it."""
    s = Song(108, 32, .12); R = 62
    D, Eb, Gm, Cm, A = (62, 66, 69), (63, 67, 70), (62, 67, 70), (60, 63, 67), (61, 64, 69)
    A1 = ("5:3 4:1 3:2 4:2 5:4 -:2 5:1 6:1", "7:2 6:1 5:1 4:2 6:2 5:6 -:2", "4:3 3:1 2:2 3:2 4:4 -:2 4:1 5:1", "6:2 5:1 4:1 3:2 2:2 1:6 -:2")
    A2 = ("5:3 4:1 3:2 4:2 5:4 -:2 5:1 6:1", "7:2 6:1 5:1 6:2 7:2 8~:6 -:2", "8:2 7:1 6:1 5:2 4:2 6:2 5:1 4:1 3:2 2:2", "3:1 4:1 3:1 2:1 1:4 1:2 5:2 1:4")
    B1 = ("8:2 8:1 9:1 8:2 7:2 6:2 7:2 8:4", "7:2 7:1 8:1 7:2 6:2 5:2 6:2 7:4", "6:2 6:1 7:1 6:2 5:2 4:2 5:2 6:4", "5:1 6:1 5:1 4:1 3:2 4:2 5:4 -:4")
    B2 = ("8:2 8:1 9:1 10:2 9:2 8:2 7:2 8:4", "7:2 7:1 8:1 9:2 8:2 7:2 6:2 7:4", "6:1 7:1 6:1 5:1 4:2 6:2 5:1 6:1 5:1 4:1 3:2 5:2", "4:1 3:1 2:1 3:1 1:6 -:6")
    chA, chB = (D, Cm, Cm, D, D, Gm, Cm, D), (D, Cm, Gm, D, D, Cm, Eb, D)
    ro = {D: 38, Eb: 39, Gm: 43, Cm: 36, A: 45}
    for sec, (lines, ch, lead) in enumerate(((A1 + A2, chA, "acc"), (B1 + B2, chB, "qan"), (A1 + A2, chA, "clar"), (B1 + B2, chB, "acc"))):
        for i in range(8):
            b = sec * 8 + i
            s.line(lead, b, lines[i], HIJAZ, R, 96, 1 if lead == "qan" else 0, False)
            if sec == 3: s.line("qan", b, lines[i], HIJAZ, R, 80, 1)
            if sec in (1, 3) and i % 2: s.line("pizz", b, "-:8 5:1 6:1 5:1 4:1 3:2 1:2", HIJAZ, R, 84, 0)
            c = ch[i]; bassline(s, "tuba", b, ro[c], "oompah", 102)
            chops(s, "pizz", b, c, (2, 6, 10, 14), 1., 78)
            s.groove(b, "fill" if i == 7 else "light" if sec == 0 and i < 4 else "maqsum", .8, True, claps=sec in (1, 3), brass=sec == 3)
    return s, {"perc": .72, "acc": (ACC, 1.0, -.12, .22, 180), "qan": (QANUN, .8, .28, .3, 260), "clar": (CLAR, .95, .05, .28, 200), "pizz": (PIZZ, .62, .3, .22, 160), "tuba": (TUBA, .95, 0., .05, 0)}

def day1():
    """'The queue is long': fast shaabi in D minor/Hijaz, accordion against mizmar, for the busy cart."""
    s = Song(128, 40); R = 62
    Dm, Gm, A, Bb, C = (62, 65, 69), (62, 67, 70), (61, 64, 69), (62, 65, 70), (64, 67, 72)
    ro = {Dm: 38, Gm: 43, A: 45 - 12 + 12, Bb: 46 - 12, C: 36}
    hook = ("1:1 1:1 3:1 1:1 5:2 4:1 3:1 4:2 3:1 2:1 3:2 -:2", "2:1 2:1 4:1 2:1 6:2 5:1 4:1 5:2 4:1 3:1 4:2 -:2", "5:1 5:1 6:1 5:1 8:2 7:1 6:1 5:2 6:1 5:1 4:1 3:1 2:2", "3:1 4:1 3:1 2:1 1:2 0:2 1:4 -:4")
    hook2 = ("1:1 1:1 3:1 1:1 5:2 4:1 3:1 4:2 3:1 2:1 3:2 -:2", "2:1 2:1 4:1 2:1 6:2 5:1 4:1 5:2 4:1 3:1 4:2 -:2", "8:1 7:1 8:1 9:1 8:2 6:2 7:1 6:1 5:1 6:1 5:2 4:2", "3:1 4:1 5:1 4:1 3:1 2:1 0:1 2:1 1:2 1:2 1:4")
    call = ("8:2 8:2 9:1 8:1 7:1 8:1 6:4 -:4", "7:2 7:2 8:1 7:1 6:1 7:1 5:4 -:4", "6:2 6:2 7:1 6:1 5:1 6:1 4:4 -:4", "5:1 6:1 7:1 5:1 8:4 -:8")
    ans = ("-:12 5:1 6:1 7:1 8:1", "-:12 4:1 5:1 6:1 7:1", "-:12 3:1 4:1 5:1 6:1", "-:8 8:1 7:1 6:1 5:1 4:1 3:1 2:1 0:1")
    chH, chC = (Dm, Gm, Bb, Dm, Dm, Gm, A, Dm), (Gm, A, Gm, Dm)
    for sec in range(5):
        for i in range(8):
            b = sec * 8 + i
            if sec in (0, 2, 4):
                ln = (hook + hook2)[i]; c = chH[i]
                s.line("acc", b, ln, NAHAWAND, R, 98)
                if sec == 2: s.line("qan", b, ln, NAHAWAND, R, 84, 1)
                if sec == 4: s.line("miz", b, ln, NAHAWAND, R, 92, 1)
                g, cl = ("maqsum" if sec == 0 else "baladi"), sec > 0
            elif sec == 1:
                c = chC[i % 4]; s.line("miz", b, call[i % 4], NAHAWAND, R, 98, 0); s.line("acc", b, ans[i % 4], NAHAWAND, R, 92, 0); g, cl = "saidi", True
            else:
                c = (Dm, Dm, Gm, Gm, Bb, C, A, A)[i]
                solo = ("5:1 4:1 5:1 6:1 5:1 4:1 3:1 4:1 3:1 2:1 3:1 4:1 3:1 2:1 1:2", "1:1 3:1 5:1 8:1 7:1 6:1 5:1 6:1 5:1 4:1 3:1 5:1 4:1 3:1 2:2", "4:1 5:1 6:1 5:1 8:2 7:1 6:1 7:1 6:1 5:1 4:1 6:2 5:2", "4:1 3:1 4:1 5:1 6:1 5:1 4:1 3:1 4:4 -:4",
                        "6:1 5:1 6:1 7:1 8:1 7:1 6:1 8:1 9:2 8:1 7:1 8:2 6:2", "7b:1 6:1 7b:1 8:1 9:1 8:1 7b:1 9:1 10:2 9:1 8:1 9:2 7b:2", "9:1 8:1 7:1 6:1 5:1 6:1 7:1 8:1 9:1 8:1 7:1 6:1 5:1 4:1 3:1 2:1", "2:1 3:1 4:1 5:1 6:1 5:1 4:1 7:1 5:2 5:2 5:4")[i]
                s.line("qan", b, solo, NAHAWAND, R, 94, 1); g, cl = "malfuf", (4, 12)
            bassline(s, "bass", b, ro[c], "drive" if sec in (1, 4) else "bounce", 104)
            chops(s, "oud", b, c, (2, 6, 10, 14) if sec != 3 else (4, 7, 12, 15), 1.2, 80)
            if sec in (1, 4):
                for p in c: s.note("str", b, 0, 7.5, p + 12, 66); s.note("str", b, 8, 7.5, p + 12, 62)
            s.groove(b, "fill" if i == 7 else g, .95, "busy", cl, brass=sec in (2, 4))
    return s, {"perc": .82, "acc": (ACC, 1.0, -.18, .16, 200), "miz": (MIZMAR, .70, .2, .22, 350), "qan": (QANUN, .82, .3, .25, 280), "oud": (OUD, .58, .34, .12, 180), "str": (STR, .42, 0., .4, 260), "bass": (BASS, 1.05, 0., 0., 0)}

def day2():
    """'One more plate': a sunny wedding-band strut in F Ajam, brass and mizmar over a Saidi beat."""
    s = Song(122, 40, .06); R = 65
    F, Bb, C, Dm, Gm = (65, 69, 72), (65, 70, 74), (64, 67, 72), (62, 65, 69), (62, 67, 70)
    ro = {F: 41, Bb: 46 - 12, C: 36, Dm: 38, Gm: 43}
    A1 = ("1:2 1:1 2:1 3:2 5:2 5:1 6:1 5:1 4:1 3:2 -:2", "4:2 4:1 5:1 6:2 4:2 5:1 6:1 5:1 4:1 3:2 -:2", "2:2 2:1 3:1 4:2 2:2 3:1 4:1 3:1 2:1 1:2 -:2", "2:1 3:1 4:1 3:1 2:2 0:2 2:2 3:2 2:4")
    A2 = ("1:2 1:1 2:1 3:2 5:2 5:1 6:1 5:1 4:1 3:2 -:2", "4:2 4:1 5:1 6:2 8:2 8:1 9:1 8:1 6:1 5:2 -:2", "6:1 5:1 4:1 5:1 6:2 4:2 5:1 4:1 3:1 4:1 5:2 3:2", "4:1 3:1 2:1 3:1 4:1 3:1 2:1 0:1 1:2 1:2 1:4")
    B = ("8:3 7:1 6:2 5:2 6:2 5:1 4:1 5:4", "6:3 5:1 4:2 3:2 4:2 3:1 2:1 3:4", "8:3 7:1 6:2 5:2 6:1 7:1 8:1 9:1 8:4", "9:1 8:1 7:1 6:1 5:2 6:2 5:2 4:2 2:2 -:2")
    stab = ((0, 3), (3, 1), (6, 2), (12, 1), (14, 1))
    chA, chB = (F, Bb, Gm, C, F, Bb, C, F), (F, Dm, Bb, C)
    for sec in range(5):
        for i in range(8):
            b = sec * 8 + i
            if sec in (0, 2, 4):
                ln, c = (A1 + A2)[i], chA[i]; lead = ("clar", None, "acc", None, "acc")[sec]
                s.line(lead, b, ln, AJAM, R, 98)
                if sec == 4: s.line("miz", b, ln, AJAM, R, 90, 0)
                if sec == 2 and i % 2: s.line("pizz", b, "-:12 5:1 4:1 3:1 2:1", AJAM, R, 88, 1)
                g = "maqsum" if sec == 0 else "saidi"
            elif sec == 1:
                ln, c = B[i % 4], chB[i % 4]; s.line("miz", b, ln, AJAM, R, 96, 0); g = "saidi"
                for st, d in stab:
                    for p in c: s.note("brass", b, st, d * .8, p, 84)
            else:
                # the maqam turns: the same strut in F minor for eight bars, so the way back smiles
                c = ((65, 68, 72), (61, 65, 68), (63, 67, 70), (60, 64, 67))[i % 4]; root = (41, 37, 39, 36)[i % 4]
                ln = ("5:2 5:1 6:1 5:1 4:1 3:1 4:1 5:4 -:2 5:2", "6:2 6:1 7b:1 6:1 5:1 4:1 5:1 6:4 -:2 6:2", "7b:2 7b:1 8:1 7b:1 6:1 5:1 6:1 5:2 4:2 3:2 4:2", "5:1 4:1 3:1 2:1 3:1 2:1 0:1 2:1 1:2 0:2 -:4" if i < 4 else "5:1 4:1 3:1 4:1 5:1 6:1 7:1 8:1 9:2 7:2 5:4")[i % 4]
                s.line("qan", b, ln, NAHAWAND, R, 94, 1); g = "wahda"
            bassline(s, "bass", b, root if sec == 3 else ro[c], "bounce" if sec in (0, 3) else "drive", 104)
            chops(s, "oud", b, c, (2, 6, 10, 14), 1.1, 80)
            s.groove(b, "fill" if i == 7 else g, .95, "busy" if sec in (1, 4) else True, sec in (1, 2, 4), brass=sec in (1, 4))
    return s, {"perc": .82, "acc": (ACC, 1.0, -.15, .16, 200), "miz": (MIZMAR, .68, .15, .22, 350), "qan": (QANUN, .85, .28, .25, 280), "clar": (CLAR, .95, -.1, .22, 200), "pizz": (PIZZ, .7, .3, .2, 180), "oud": (OUD, .56, .34, .12, 180), "brass": (BRASS, .5, -.25, .25, 220), "bass": (BASS, 1.05, 0., 0., 0)}

if __name__ == "__main__":
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for name in sys.argv[2:] or ["menu", "day1", "day2"]:
        song, mix = globals()[name](); song.render(mix, os.path.join(out, name))
