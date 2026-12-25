"""The customers, cut into parts the game can move: torso, arms, head, the happy and angry faces, eyelids and mouth.

The game used to compose each customer on the phone from five big pictures, many times a second. This draws every part
once here instead (GaitFigure.cs, the same drawing code), packs one sheet per customer into Resources/Art/Guest and
writes where each part lies and the joint it turns about into GuestParts.cs. GaitPose.cs and GaitRig.cs move them.
Needs dotnet 8, Pillow and numpy.   Usage: python3 Tools/guests/build.py"""
import os, shutil, struct, subprocess, tempfile
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Game", "Resources", "Art", "Guest"); GAP = 8
work = tempfile.mkdtemp(); os.makedirs(work + "/raw"); os.makedirs(OUT, exist_ok=True)
for name in ("front", "turn", "profiles", "satisfied", "annoyed"):
    im = Image.open(f"{HERE}/atlas/{name}.png").convert("RGBA")
    open(f"{work}/raw/Web_{name}.rgba", "wb").write(struct.pack("<ii", *im.size) + im.tobytes())
subprocess.run(["dotnet", "build", HERE + "/guests.csproj", "-c", "Release", "-nologo", "-v", "q", "-o", work + "/bin", f"-p:BaseIntermediateOutputPath={work}/obj/"], check=True)
subprocess.run(["dotnet", work + "/bin/guests.dll"], cwd=work, check=True)
parts = {}
for line in open(work + "/parts/index.txt"):
    f = line.split(); parts.setdefault(int(f[0]), []).append((int(f[1]), int(f[2]), f[3], int(f[4]), int(f[5]), *map(float, f[6:])))
def pack(items, width):
    x = y = GAP; row = 0; at = {}
    for v, p, n, w, h, *_ in sorted(items, key=lambda i: -i[4]):
        if x + w + GAP > width: x = GAP; y += row + GAP; row = 0
        at[(v, p)] = (x, y); x += (w + GAP + 3) // 4 * 4; row = max(row, h)
    return at, (y + row + GAP + 3) // 4 * 4
rows = []
for id, items in sorted(parts.items()):
    width = min(range(560, 1400, 20), key=lambda w: w * pack(items, w)[1] + 300 * abs(w - pack(items, w)[1]))
    at, height = pack(items, width); sheet = np.zeros((height, width, 4), np.uint8)
    for v, p, n, w, h, jx, jy, bx, by in items:
        x, y = at[(v, p)]
        sheet[y:y + h, x:x + w] = np.fromfile(f"{work}/parts/{id}_{v}_{n}.rgba", np.uint8).reshape(h, w, 4)
        rows.append(f"            {{ {id * 24 + v * 8 + p}, new Part({x}, {height - y - h}, {w}, {h}, {jx / w:.5f}f, {1 - jy / h:.5f}f, {bx:.3f}f, {by:.3f}f) }},")
    Image.fromarray(sheet, "RGBA").save(f"{OUT}/g{id}.png"); print(id, width, height)
open(ROOT + "/Assets/_Game/Scripts/Game/GuestParts.cs", "w").write("""// Written by Tools/guests/build.py. Do not edit.
using System.Collections.Generic;

namespace Maeda
{
    /// <summary>Where each part of each customer lies on their sheet (pixels, y up), the joint it turns about as the
    /// sprite's pivot, and where that joint sits in the figure's 110 by 112 box (y down).</summary>
    public static class GuestParts
    {
        public const float PixelsPerUnit = 4f;
        public readonly struct Part
        {
            public readonly int x, y, w, h; public readonly float pivotX, pivotY, boxX, boxY;
            public Part(int x, int y, int w, int h, float pivotX, float pivotY, float boxX, float boxY)
            { this.x = x; this.y = y; this.w = w; this.h = h; this.pivotX = pivotX; this.pivotY = pivotY; this.boxX = boxX; this.boxY = boxY; }
        }

        /// <summary>Keyed by customer * 24 + view * 8 + part.</summary>
        public static readonly Dictionary<int, Part> All = new Dictionary<int, Part>
        {
""" + "\n".join(rows) + "\n        };\n    }\n}\n")
shutil.rmtree(work)
