"""The three buttons of the home screen in one cartoon style: ink outline, gold rim, puffy face, lettering like the logo.
Kit/home_play (240 x 120 design units), Kit/home_levels and Kit/home_shop (92 x 114), Kit/home_day (the word on the play
button's plaque), all at 4 px per unit.
Usage: python3 Tools/art/gen_home_buttons.py <baloo-arabic.woff2>"""
import base64, os, sys
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
FONT = base64.b64encode(open(sys.argv[1], "rb").read()).decode()
INK = "#3a1a0c"
CSS = f"@font-face{{font-family:B;src:url(data:font/woff2;base64,{FONT});font-weight:400 800}}body{{margin:0;background:transparent}}text{{font-family:B;font-weight:800;text-anchor:middle;direction:rtl}}"
DEFS = """<defs>
<linearGradient id="gold" x2="0" y2="1"><stop offset="0" stop-color="#fff3a8"/><stop offset=".45" stop-color="#ffcf3a"/><stop offset="1" stop-color="#ef8a12"/></linearGradient>
<linearGradient id="green" x2="0" y2="1"><stop offset="0" stop-color="#b6f23c"/><stop offset=".5" stop-color="#62d21c"/><stop offset="1" stop-color="#2da312"/></linearGradient>
<linearGradient id="blue" x2="0" y2="1"><stop offset="0" stop-color="#6fe3ff"/><stop offset=".5" stop-color="#1fa8f0"/><stop offset="1" stop-color="#1268cf"/></linearGradient>
<linearGradient id="wood" x2="0" y2="1"><stop offset="0" stop-color="#c25a1c"/><stop offset="1" stop-color="#8a3510"/></linearGradient>
<linearGradient id="letter" x2="0" y2="1"><stop offset=".3" stop-color="#ffffff"/><stop offset="1" stop-color="#fff0b8"/></linearGradient>
<linearGradient id="gloss" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".75"/><stop offset="1" stop-color="#fff" stop-opacity=".06"/></linearGradient>
<filter id="soft" x="-20%" y="-20%" width="140%" height="160%"><feGaussianBlur stdDeviation="3.2"/></filter></defs>"""

def puff(cx, cy, w, h, sag=.5):
    """A fat cushion: straight nowhere, a little heavier at the bottom."""
    a, b, k = w / 2, h / 2, .80
    t, u = b * k, a * .74
    return (f"M{cx - a} {cy}C{cx - a} {cy - t} {cx - u} {cy - b} {cx} {cy - b}S{cx + a} {cy - t} {cx + a} {cy}"
            f"S{cx + u} {cy + b + sag} {cx} {cy + b + sag}S{cx - a} {cy + t} {cx - a} {cy}Z")

def letters(word, x, y, size, line, dark, fill="url(#letter)", drop=3.0):
    base = f'font-size="{size}" x="{x}"'
    j = 'stroke-linejoin="round" stroke-linecap="round"'
    return (f'<text {base} y="{y + drop}" fill="{dark}" stroke="{dark}" stroke-width="{line}" {j}>{word}</text>'
            f'<text {base} y="{y}" fill="{dark}" stroke="{dark}" stroke-width="{line}" {j}>{word}</text>'
            f'<text {base} y="{y}" fill="{fill}">{word}</text>')

PLAY = f"""<path d="{puff(120, 64, 222, 98)}" fill="#1b0b04" opacity=".42" filter="url(#soft)" transform="translate(0 6)"/>
<path d="{puff(120, 61, 224, 100)}" fill="url(#wood)" stroke="{INK}" stroke-width="4"/>
<path d="{puff(120, 54, 224, 98)}" fill="url(#gold)" stroke="{INK}" stroke-width="4"/>
<path d="{puff(120, 54, 207, 82)}" fill="#1c7a0c" stroke="{INK}" stroke-width="2.4"/>
<path d="{puff(120, 52.4, 204, 77)}" fill="url(#green)"/>
<path d="M31 42C36 24 74 17.500 120 17.500S204 24 209 42C196 34.500 160 32 120 32S44 34.500 31 42Z" fill="url(#gloss)"/>
<ellipse cx="35" cy="54" rx="3.4" ry="5" fill="#fff" opacity=".65" transform="rotate(14 35 54)"/><circle cx="37.500" cy="64" r="2" fill="#fff" opacity=".5"/>
<path d="M56 28Q55.500 23 60 25.300L82 38.300Q86 40.800 82 43.300L60 56.300Q55.500 58.600 56 53.600Z" fill="#1b6b0c" stroke="#1b6b0c" stroke-width="8" stroke-linejoin="round" transform="translate(0 4.6)"/>
<path transform="translate(0 2)" d="M56 28Q55.500 23 60 25.300L82 38.300Q86 40.800 82 43.300L60 56.300Q55.500 58.600 56 53.600Z" fill="#ffd93a" stroke="#1b6b0c" stroke-width="7" stroke-linejoin="round" paint-order="stroke"/>
<path transform="translate(0 2)" d="M61 31.500v12" stroke="#fff" stroke-width="3.4" stroke-linecap="round" opacity=".8"/>
{letters("العب", 141, 53, 43, 8, "#1b6b0c", drop=2.6)}
<rect x="81" y="70" width="78" height="20" rx="10" fill="#125208"/><rect x="81" y="71.500" width="78" height="18.500" rx="9.250" fill="#1c730d"/>"""
DAY = letters("اليوم", 24, 15, 15, 0, "none", "#fff", 0)

def nav(icon, word):
    return f"""<circle cx="46" cy="44" r="35" fill="#1b0b04" opacity=".42" filter="url(#soft)" transform="translate(0 5)"/>
<circle cx="46" cy="44" r="35.500" fill="url(#wood)" stroke="{INK}" stroke-width="3.600"/><circle cx="46" cy="39.500" r="35.500" fill="url(#gold)" stroke="{INK}" stroke-width="3.600"/>
<circle cx="46" cy="39.500" r="28.500" fill="url(#blue)" stroke="{INK}" stroke-width="2.200"/><path d="M22 32Q28 14 46 13.500T70 32Q60 24 46 24T22 32Z" fill="url(#gloss)"/>
{icon}{letters(word, 46, 99, 20.5, 6.5, INK, "#fff", 1.6)}"""
J = f'stroke="{INK}" stroke-width="2.200" stroke-linejoin="round" stroke-linecap="round"'
MAP = f"""<g transform="rotate(-5 46 42)"><path d="M28 33l12-4.500 12 4.500 12-4.500v22l-12 4.500-12-4.500-12 4.500Z" fill="#ffe9a6" {J}/><path d="M40 28.500l12 4.500v22l-12-4.500Z" fill="#ffc95c" {J}/>
<path d="M32 49q3-7 7-4t7 0" fill="none" stroke="#d0431f" stroke-width="2.600" stroke-dasharray="3.400 3.600" stroke-linecap="round"/></g>
<path d="M54 46Q44 34 45.500 28.500A8.700 8.700 0 0 1 62.500 28.500Q64 34 54 46Z" fill="#f0402f" {J}/><circle cx="54" cy="29.800" r="3.500" fill="#fff" stroke="{INK}" stroke-width="1.600"/>"""
SHOP = f"""<rect x="31.500" y="38" width="29" height="20" rx="1.500" fill="#ffe0a0" {J}/><rect x="48.500" y="43" width="8.500" height="15" rx="1" fill="#a5501f" {J}/><rect x="35.500" y="43.500" width="9" height="8" rx="1" fill="#59d3ff" {J}/>
<path d="M32 25h28l5 13q0 4.500-4.700 4.500T55.500 39q0 3.500-4.700 3.500T46 39q0 3.500-4.800 3.500T36.500 39q0 3.500-4.800 3.500T27 38Z" fill="#fff" {J}/>
<path d="M32 25h7l-2.500 14q0 3.300-4.800 3.300T27 38Z M46 25h-0.200M44 25h6.500l5 14q0 0 0 0Q55 42.300 50.800 42.300T46 39Z" fill="none"/>
<path d="M32 25h6.200L36.500 39q0 3.500-4.800 3.500T27 38ZM43.300 25h5.400L50.800 42.500Q46 42.500 46 39 46 42.500 41.200 42.500ZM53.800 25H60l5 13q0 4.500-4.700 4.500T55.500 39Z" fill="#f0402f"/>
<path d="M32 25h28l5 13q0 4.500-4.700 4.500T55.500 39q0 3.500-4.700 3.500T46 39q0 3.500-4.800 3.500T36.500 39q0 3.500-4.800 3.500T27 38Z" fill="none" {J}/>"""
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    for name, art, w, h in (("home_play", PLAY, 240, 120), ("home_levels", nav(MAP, "المراحل"), 92, 114), ("home_shop", nav(SHOP, "التطوير"), 92, 114), ("home_day", DAY, 48, 22)):
        g = b.new_page(viewport={"width": w, "height": h}, device_scale_factor=4)
        g.set_content(f'<style>{CSS}</style><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" style="display:block">{DEFS}{art}</svg>')
        g.evaluate("document.fonts.load('800 20px B','العب').then(()=>document.fonts.ready)"); g.wait_for_timeout(150)
        g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g.close()
    b.close()
