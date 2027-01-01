#!/usr/bin/env python3
"""«يا ساتر يا رب» without the alif before «رب» (Ahmed, 1 January 2027: it "actually says يا ساتر يا ارب"; "remove the
standalone أ before the رب").

What the recording really holds after «ساتر», in seconds:

    0.92 to 1.33   يا
    1.34 to 1.38   his throat closes
    1.39 to 1.53   a whole separate vowel, as loud as the others: the أ nobody asked for
    1.53 to 1.63   the ر, rolled: the tongue taps every 32 ms
    1.63 to 1.74   a closed mouth, still voiced
    1.75 to 1.90   the a of رب, which stops short

So from the end of يا straight to the first tap of the ر. "cut" leaves all the rest as he said it. "spelled" puts رب in the
order of its letters, out of the same sounds: the rolled ر, its a, and then the closed mouth, which is the ب. "apart" is
the same with a small separation after يا. Two earlier tries took the throat's closing for the ر itself, and
kept the أ: shortening يا, and a gap before the أ.

On 1 January he asked for more versions "with clear رب". These change the رب itself, and take its missing parts from his
own other lines, which sit in the same folder: hader.ogg ends in a rolled ر, and bilhana.ogg starts with a ب.

    "strong"  the spelled رب with the roll louder, and the ب opened at the end (the one he picked; it is in the game)
    "tap"     one tap of the ر, as Cairo often says it, then a and the opened ب
    "hader"   the rolled ر from the end of his «حاضر», then a and the opened ب
    "said"    everything as he said it after the ر (only the أ is gone), with the opened ب

    python3 fix_ya_rab.py <ya_sater.ogg> <out.wav> [spelled|apart|cut|strong|tap|hader|said]      (ya_sater.ogg is his own recording)
"""
import os
import sys
import numpy as np
import soundfile as sf

Y, AA = (.925, 1.065, .80), (1.085, 1.27, .55)     # the two sounds of «يا»: from, to, how much of each stays ("they should be short only")
A_END = 1.318                   # the last of «يا» that is still open
R, R_END = 1.5295, 1.628        # the rolled ر, from its first tap
R2 = 1.563                      # its second tap: out of silence, the first opening would be heard as a vowel again
ROOM = (.757, .792)             # a stop inside «ساتر»: nothing but the room
BAR = (1.645, 1.732)            # the closed mouth
A = (1.772, 1.884)              # the open part of the a
END, LAST = 1.972, .03          # after he stops; then only a note rings on behind him
HADER_R = (1.148, 1.272)        # حاضر: the ر after its last vowel, three taps
BILHANA_B = (.060, .128)        # بالهنا: the voiced closing of the ب and its release, stopped before the vowel


def opened_b(folder, sr, lift=1.0):
    """The end of رب: lips shut with the voice still on, then they open. From his «بالهنا»."""
    x, r = sf.read(os.path.join(folder, "bilhana.ogg")); x = x if x.ndim == 1 else x.mean(1); assert r == sr
    b = x[int(BILHANA_B[0] * sr):int(BILHANA_B[1] * sr)] * lift; e = int(.012 * sr); b[-e:] *= np.cos(np.linspace(0, np.pi / 2, e)) ** 2
    return b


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
    """Takes whole voice periods out of a held vowel, evenly, so that the pitch and the sound stay his."""
    m = marks(x, sr, a, b); gaps = np.diff(m); n = len(gaps); want = max(2, round(n * keep))
    pick = np.round(np.linspace(0, n, want + 1)).astype(int)            # the marks that stay; both ends are among them
    y = np.zeros(len(x)); norm = np.zeros(len(x)); at = m[0]
    for k in pick:
        g = int(gaps[min(k, n - 1)]); w = np.hanning(2 * g + 1)
        y[at - g:at + g + 1] += x[m[k] - g:m[k] + g + 1] * w; norm[at - g:at + g + 1] += w
        last = at; at += g
    return np.concatenate([x[:m[0]], (y / np.maximum(norm, .3))[m[0]:last], x[m[pick[-1]]:]])


def join(a, b, sr, over=.006, slide=.0025):
    """Lays b on the end of a where the two waves agree best."""
    n, best = int(over * sr), None
    for d in range(int(slide * sr)):
        u, v = a[-n:], b[d:d + n]; c = (u * v).sum() / np.sqrt((u ** 2).sum() * (v ** 2).sum() + 1e-12)
        if best is None or c > best[0]: best = (c, d)
    b = b[best[1]:]; w = np.sin(np.linspace(0, np.pi / 2, n)) ** 2
    return np.concatenate([a[:-n], a[-n:] * (1 - w) + b[:n] * w, b[n:]])


def make(x, sr, how, folder="."):
    at = lambda t: int(t * sr)
    ya = shorten(shorten(x[:at(A_END)].copy(), sr, *AA), sr, *Y)
    f = at(.024); ya[-f:] *= np.linspace(1, .42, f)                               # he was letting go already; the tap is softer still
    roll = x[at(R):at(R_END)] * 1.35                                             # the ر was spoken under the أ; now it stands alone
    if how == "cut":
        rab = x[at(R_END):at(END)].copy(); e = at(LAST); rab[-e:] *= np.cos(np.linspace(0, np.pi / 2, e))
        return join(join(ya, roll, sr), rab, sr)
    a = x[at(A[0]):at(A[1])].copy(); g = at(.018); a[:g] *= np.linspace(.35, 1, g); g = at(.022); a[-g:] *= np.linspace(1, .22, g)
    b = x[at(BAR[0]):at(BAR[1])] * 1.25; e = at(.045); b[-e:] *= np.cos(np.linspace(0, np.pi / 2, e))
    if how in ("strong", "tap", "hader", "said"):
        if how == "strong": roll = x[at(R):at(R_END)] * 1.9
        if how == "tap": roll = x[at(R):at(R2)] * 1.7; e = at(.006); roll[-e:] *= np.linspace(1, .5, e)
        if how == "hader":
            h, r = sf.read(os.path.join(folder, "hader.ogg")); h = h if h.ndim == 1 else h.mean(1)
            roll = h[at(HADER_R[0]):at(HADER_R[1])] * (np.sqrt((x[at(R):at(R_END)] ** 2).mean() / (h[at(HADER_R[0]):at(HADER_R[1])] ** 2).mean()) * 1.5)
        if how == "said":
            rab = x[at(R_END):at(A[1])].copy(); g = at(.022); rab[-g:] *= np.linspace(1, .22, g)
            return join(join(join(ya, roll * 1.3, sr), rab, sr), opened_b(folder, sr), sr)
        shut = x[at(BAR[0]):at(BAR[1] - .035)] * 1.25                             # the lips close after the a, then open
        return join(join(join(join(ya, roll, sr), a, sr), shut, sr), opened_b(folder, sr), sr)
    if how == "apart":
        ya[-f:] /= np.linspace(1, .42, f); f = at(.045); ya[-f:] *= np.cos(np.linspace(0, np.pi / 2, f)) ** 1.5
        n = at(.09); roll = x[at(R2):at(R_END)] * 1.6; i = at(.004); roll[:i] *= np.linspace(0, 1, i)
        still = x[at(ROOM[0]):at(ROOM[1])]; still = np.resize(np.concatenate([still, still[::-1]]), n + at(.03)) * .4
        k = at(.015); still[:k] *= np.linspace(0, 1, k); still[-k:] *= np.linspace(1, 0, k)
        y = np.concatenate([ya, np.zeros(n), join(join(roll, a, sr), b, sr)]); y[len(ya) - k:len(ya) - k + len(still)] += still
        return y
    return join(join(join(ya, roll, sr), a, sr), b, sr)


if __name__ == "__main__":
    x, sr = sf.read(sys.argv[1]); x = x if x.ndim == 1 else x.mean(1)
    y = make(x, sr, sys.argv[3] if len(sys.argv) > 3 else "strong", os.path.dirname(os.path.abspath(sys.argv[1]))); sf.write(sys.argv[2], y, sr, subtype="PCM_16"); print("%.2f s" % (len(y) / sr))
