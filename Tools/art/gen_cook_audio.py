"""Cooking sounds that last as long as the cooking: seamless loops for the frying pans and the egg pot, and the
one-shots that start them (food hitting hot oil, an egg plopped into boiling water).
Synthesised from physical models rather than recordings:
- frying = a bright hiss of tiny steam bursts (thousands of 1-6 ms crackles, heavy-tailed loudness) plus a few
  bigger oil pops, with the hiss breathing slowly the way a real pan does;
- boiling = Minnaert bubbles (each a short sine whose pitch rises as the bubble collapses, f ~ 300-1400 Hz) plus
  the low churn of the water.
Usage: python3 gen_cook_audio.py <Resources/Audio dir>"""
import sys
import numpy as np
import gen_audio as A

A.OUT = sys.argv[1]
SR = A.SR
rng = np.random.default_rng(23)


def seamless(x, cross):
    """Loop x seamlessly: its tail is cross-faded into its head."""
    c = int(cross * SR)
    body = x[:-c].copy()
    w = np.linspace(0, 1, c)
    body[:c] = body[:c] * w + x[-c:] * (1 - w)
    return body


def slow_mod(n, rate, lo, hi):
    m = A.lp(rng.standard_normal(n), rate, 1)
    m = (m - m.min()) / (m.max() - m.min() + 1e-9)
    return lo + (hi - lo) * m


def crackles(n, rate_fn, lo=1500, hi=9000):
    out = np.zeros(n)
    t = 0.0
    while True:
        t += rng.exponential(1.0 / max(rate_fn(t), 1e-3))
        i = int(t * SR)
        if i >= n - 400:
            break
        ln = int(rng.uniform(0.001, 0.006) * SR)
        burst = A.bp(rng.standard_normal(ln + 40), lo, hi)[:ln] * np.exp(-np.arange(ln) / (rng.uniform(0.0006, 0.0018) * SR))
        out[i:i + ln] += burst * min(rng.pareto(2.2) * 0.35 + 0.15, 2.5)
    return out


def pops(n, rate):
    out = np.zeros(n)
    t = 0.0
    while True:
        t += rng.exponential(1.0 / rate)
        i = int(t * SR)
        if i >= n - 2000:
            break
        ln = int(0.03 * SR)
        p = A.bp(rng.standard_normal(ln + 80), 500, 3000)[:ln] * np.exp(-np.arange(ln) / (0.006 * SR))
        out[i:i + ln] += p * rng.uniform(0.6, 1.4)
    return out


def sizzle(dur, rate_fn, hiss_lvl=0.35, pop_rate=2.5):
    n = int(dur * SR)
    hiss = A.bp(rng.standard_normal(n), 2500, 10000) * slow_mod(n, 2.5, 0.7, 1.0)
    return hiss * hiss_lvl + crackles(n, rate_fn) + 0.7 * pops(n, pop_rate)


def bubbles(dur, rate, f_lo=280, f_hi=1400):
    n = int(dur * SR)
    out = np.zeros(n)
    t = 0.0
    while True:
        t += rng.exponential(1.0 / rate)
        i = int(t * SR)
        if i >= n - 3000:
            break
        f0 = np.exp(rng.uniform(np.log(f_lo), np.log(f_hi)))
        d = rng.uniform(0.02, 0.05)
        tt = np.arange(int(d * SR)) / SR
        f = f0 * (1 + 0.9 * tt / d)
        b = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / (d * 0.35)) * np.minimum(1, tt * 2000)
        out[i:i + len(b)] += b * rng.uniform(0.25, 1.0) * (600 / f0) ** 0.3
    return out


def churn(dur):
    n = int(dur * SR)
    return (A.bp(rng.standard_normal(n), 120, 900) * slow_mod(n, 6, 0.5, 1.0) * 0.35
            + A.lp(rng.standard_normal(n), 140) * 0.4)


# ---- frying: a steady loop, and the burst when food goes into the oil
L = 6.0
fry = sizzle(L + 0.6, lambda t: 170)
A.write("Sfx/fry_loop", seamless(fry, 0.6), 0.7)

dur = 1.8
drop = sizzle(dur, lambda t: 170 + 900 * np.exp(-t / 0.35), hiss_lvl=0.6, pop_rate=6)
n = len(drop)
env = np.minimum(1, np.arange(n) / (0.008 * SR)) * (0.45 + 0.55 * np.exp(-np.arange(n) / (0.5 * SR)))
whoosh = A.bp(rng.standard_normal(n), 800, 6000) * np.exp(-np.arange(n) / (0.12 * SR)) * 0.8
A.write("Sfx/fry", A.fade(drop * env + whoosh, 0.002, 0.35), 0.85)

# ---- boiling: a steady loop, and the egg going in
b = bubbles(L + 0.6, 34) + churn(L + 0.6)
A.write("Sfx/boil_loop", seamless(b, 0.6), 0.7)

d = 1.0
tt = A.t_(0.35)
plop = np.sin(2 * np.pi * np.cumsum(170 + 380 * np.exp(-tt * 30)) / SR) * np.exp(-tt / 0.07)
splash = A.bp(rng.standard_normal(len(tt)), 1200, 7000) * np.exp(-tt / 0.03) * 0.6
egg = np.zeros(int(d * SR))
egg[:len(tt)] += plop + splash
egg += bubbles(d, 60) * np.exp(-np.arange(len(egg)) / (0.35 * SR)) * 0.6
A.write("Sfx/boil", A.fade(egg, 0.002, 0.2), 0.8)
print("cooking sounds written")
