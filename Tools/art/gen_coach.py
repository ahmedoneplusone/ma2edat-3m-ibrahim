"""The lesson's own art: a pointing hand, the shape of the spotlight's hole and the ring around it.
Usage: python3 Tools/art/gen_coach.py"""
import os
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
INK = "#3a1a0c"
FIST = "M38 64L38 19Q38 8 47.500 8T57 19L57 47Q60 42 66 43.500T73 52Q77 48 82.500 50T89 59Q94 57 98 61T101 73L98 91Q94 111 72 111L57 111Q43 111 35 100L15 77Q9 69 16 63.500T31 66.500L38 75Z"
HAND = f"""<g transform="rotate(-24 60 60)"><path d="M46 108L92 106L95 134L47 136Z" fill="#23a59a" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/><path d="M44 106q26 7 52-2" fill="none" stroke="#ffd34a" stroke-width="6" stroke-linecap="round"/>
<path d="{FIST}" fill="#e79a5b" stroke="{INK}" stroke-width="6.500" stroke-linejoin="round"/><path d="M44 58L44 20Q44 14 48 14" fill="none" stroke="#ffd0a0" stroke-width="5" stroke-linecap="round"/>
<path d="M57 48V66M73 53V67M88.500 60V70" fill="none" stroke="{INK}" stroke-width="4.500" stroke-linecap="round"/><path d="M42.500 17Q47.500 11 52.500 17V23Q47.500 26 42.500 23Z" fill="#ffe3c8" stroke="{INK}" stroke-width="2.400"/></g>"""
SPOT = '<rect x="16" y="16" width="256" height="256" rx="58" fill="#fff"/>'
RING = f'<rect x="16" y="16" width="256" height="256" rx="58" fill="none" stroke="{INK}" stroke-width="17"/><rect x="16" y="16" width="256" height="256" rx="58" fill="none" stroke="#fff" stroke-width="10"/>'
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    for name, art, w, h, k in (("hand", HAND, 130, 145, 3), ("spot", SPOT, 288, 288, 1), ("spot_ring", RING, 288, 288, 1)):
        g = b.new_page(viewport={"width": w, "height": h}, device_scale_factor=k)
        g.set_content(f'<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" style="display:block">{art}</svg>'); g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g.close()
    b.close()
