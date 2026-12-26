"""عم إبراهيم's robe and apron carried on down from just above the hem of his own picture (Web/host), so his body goes on
behind the stool and out of the screen, on a tablet too. Kit/host_robe is drawn over his hem at the same scale; its first
row is row Y0 of his picture. Usage: python3 Tools/art/gen_robe.py"""
import os
import numpy as np
from PIL import Image
ART = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art"))
Y0, ROWS, LEFT = 668, 460, 60
h = np.array(Image.open(os.path.join(ART, "Web/host.png")).convert("RGBA")).astype(float); W = h.shape[1]
edge = lambda y: (lambda q: (q.min(), q.max()))(np.where(h[y, :, 3] > 40)[0])
(l0, r0), (l1, r1) = edge(Y0), edge(Y0 - 22); sl, sr = (l0 - l1) / 22 * .8, (r0 - r1) / 22 * .8
prof = h[Y0 - 3:Y0 + 1].mean(0); xs = np.arange(W); wide = np.arange(-LEFT, W + LEFT); N = np.zeros((ROWS, len(wide), 4))
for t in range(ROWS):
    s = 240 * (1 - np.exp(-t / 240))      # it flares as it falls, then hangs almost straight
    l, r = l0 + sl * s, r0 + sr * s; u = l0 + (wide - l) / (r - l) * (r0 - l0)
    N[t] = np.stack([np.interp(u, xs, prof[:, c], 0, 0) for c in range(4)], 1); N[t, :, :3] *= 1 - min(.3, t / 600)
print("robe", N.shape, "edges", l0, r0, "->", round(l), round(r))
Image.fromarray(N.clip(0, 255).astype("uint8"), "RGBA").save(os.path.join(ART, "Kit/host_robe.png"))
