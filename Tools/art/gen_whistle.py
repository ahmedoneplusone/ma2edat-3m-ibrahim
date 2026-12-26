"""The tea kettle's whistle when the water boils: steam finds the hole in the lid, the note climbs and settles with a
flutter, then dies away as the kettle is poured. Synthesised, nothing to license.
Usage: python3 Tools/art/gen_whistle.py <Resources/Audio dir>"""
import sys
import numpy as np
import gen_audio as A

A.OUT = sys.argv[1]
SR, D = A.SR, 1.05
rng = np.random.default_rng(11)
n = int(D * SR); t = np.arange(n) / SR
rise = 1 - np.exp(-t / .11)
fall = np.clip((t - .72) / .33, 0, 1)
f = (1180 + 930 * rise) * (1 - .42 * fall ** 1.6) * (1 + .010 * np.sin(2 * np.pi * 24 * t) * rise) * (1 + .004 * np.sin(2 * np.pi * 7 * t))
p = 2 * np.pi * np.cumsum(f) / SR
breath = 1 + .16 * A.lp(rng.standard_normal(n), 60, 1) / .05 * .4
tone = np.sin(p) + .34 * np.sin(2 * p + .4) + .5 * np.sin(p * 1.262 + 1.1) + .12 * np.sin(3 * p)      # two holes a third apart, as a real whistle has
steam = A.bp(rng.standard_normal(n), 2400, 9500)
steam /= np.abs(steam).max()
env = np.minimum(1, t / .05) * (1 - fall) ** 1.3 * (.45 + .55 * rise)
x = (tone * breath * .5 + steam * (1.15 - .55 * rise)) * env
A.write("Sfx/whistle", A.hp(x, 500), .8)
