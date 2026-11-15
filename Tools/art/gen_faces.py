"""Face overlays that bring the customers to life: eyes closed (for blinking) and mouth open (while they talk).

Each customer is rendered three times exactly as its game sprite is made (cast.person in the 170 x 330 box at 3 px per
unit): as it is, with the eyes shut, and with the mouth open. Only the pixels that differ are kept, cropped to their box,
so an overlay lies exactly on top of the body sprite. The crop offsets go into Faces.cs for the game.
Usage: python3 gen_faces.py <Resources/Art dir> <Faces.cs path>
"""
import copy
import io
import os
import subprocess
import sys

import numpy as np
from PIL import Image

ART, CS = sys.argv[1], sys.argv[2]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cast  # noqa: E402

K = 3
OUT_DIR = os.path.join(ART, "Characters", "Customers")
PIVOT_X, PIVOT_Y = 85 * K, (330 - 8) * K     # feet: the body sprite's pivot, in pixels from the top-left

_orig_eye = cast.eye
_state = {"closed": False, "skin": "#c98a5e"}


def eye_patched(x, y, rx, ry, iris, sw, side, lash=False, lid=None, look=(0.0, 0.3), detail=1):
    if not _state["closed"] or not detail:
        return _orig_eye(x, y, rx, ry, iris, sw, side, lash, lid, look, detail)
    skin = _state["skin"]
    s = cast.E(x, y, rx + sw * 0.7, ry + sw * 0.7, skin)                         # the lid covers the eye
    s += cast.P(f"M{cast.pts(x - rx, y + 0.5)}Q{cast.pts(x, y + ry * 0.75, x + rx, y + 0.5)}", "none", cast.OUT, sw + 0.6)
    if lash:
        s += cast.P(f"M{cast.pts(x + side * rx * 0.9, y + 1.2)}l{cast.pts(side * 3.6, 1.2)}", "none", cast.OUT, sw * 0.85)
    return s


cast.eye = eye_patched


def render(sp):
    doc = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{cast.BOX_W * K}" height="{cast.BOX_H * K}" '
           f'viewBox="0 0 {cast.BOX_W} {cast.BOX_H}">{cast.person(sp)}</svg>')
    png = subprocess.run(["rsvg-convert"], input=doc.encode(), capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(png)).convert("RGBA")


def overlay(base, variant, name, grow=3):
    a = np.asarray(base).astype(int)
    b = np.asarray(variant).astype(int)
    diff = np.abs(a - b).sum(axis=2) > 24
    ys, xs = np.nonzero(diff)
    if len(xs) == 0:
        return None
    x0, x1 = max(0, xs.min() - grow), min(base.width, xs.max() + 1 + grow)
    y0, y1 = max(0, ys.min() - grow), min(base.height, ys.max() + 1 + grow)
    crop = variant.crop((x0, y0, x1, y1))
    # keep only what differs, with a soft one-pixel feather, so nothing of the old face shows through or doubles up
    mask = Image.fromarray((diff[y0:y1, x0:x1] * 255).astype("uint8")).filter(__import__("PIL.ImageFilter", fromlist=["x"]).MaxFilter(5))
    alpha = Image.fromarray(np.minimum(np.asarray(crop.split()[3]), np.asarray(mask)).astype("uint8"))
    crop.putalpha(alpha)
    crop.save(os.path.join(OUT_DIR, name + ".png"))
    # offset of the crop's bottom-left corner from the feet, in design units (y up)
    return (x0 - PIVOT_X) / K, (PIVOT_Y - y1) / K, (x1 - x0) / K, (y1 - y0) / K


def main():
    rows = []
    manifest_add = []
    for sp in cast.CAST:
        key = sp["key"]
        if not os.path.exists(os.path.join(OUT_DIR, f"customer_{key}.png")):
            continue
        _state["skin"] = sp["skin"]
        _state["closed"] = False
        base = render(sp)
        _state["closed"] = True
        blink = render(sp)
        _state["closed"] = False
        talk_sp = copy.deepcopy(sp)
        # talking alternates the mouth: open for the smiling ones, closed for those drawn with an open grin
        talk_sp["mouth"] = "smile" if sp.get("mouth", "smile") in ("open", "gap", "grin") else "open"
        talk = render(talk_sp)
        b = overlay(base, blink, f"face_{key}_blink")
        t = overlay(base, talk, f"face_{key}_talk")
        if not b or not t:
            print("no overlay for", key)
            continue
        rows.append((key, b, t))
        for nm, o in ((f"face_{key}_blink", b), (f"face_{key}_talk", t)):
            manifest_add.append({"file": f"Characters/Customers/{nm}.png", "designW": o[2], "designH": o[3], "pad": 0, "scale": K})
    lines = ",\n".join(f'            {{ "{k}", new[] {{ {b[0]:.2f}f, {b[1]:.2f}f, {t[0]:.2f}f, {t[1]:.2f}f }} }}' for k, b, t in rows)
    code = f"""using System.Collections.Generic;

namespace Maeda
{{
    /// <summary>
    /// Where each customer's face overlays sit (made by Tools/art/gen_faces.py; do not edit by hand): for every customer,
    /// the bottom-left corner of the eyes-shut and the mouth-open sprite, in design units from the feet (y up).
    /// </summary>
    public static class Faces
    {{
        public static readonly Dictionary<string, float[]> Offsets = new Dictionary<string, float[]>
        {{
{lines}
        }};
    }}
}}
"""
    open(CS, "w").write(code)
    import json
    mp = os.path.join(ART, "manifest.json")
    m = json.load(open(mp))
    names = {e["file"] for e in manifest_add}
    m["sprites"] = [e for e in m["sprites"] if e["file"] not in names] + manifest_add
    json.dump(m, open(mp, "w"), ensure_ascii=False, indent=1)
    print("faces:", len(rows))


main()
