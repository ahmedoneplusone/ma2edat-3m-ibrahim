"""Pieces the web game draws with its own CSS and inline SVG, rasterised for Unity: the clock icon, the four
station tags and the neighbourhood names the day pill carries.

Nothing here is invented. The clock is the web's own path data (src/icons.ts, key `clock`) with its goldPaint
gradient; the tags use the web's .tag rule from src/style.css (brown body, gold rim, cream text with its shadow);
the names are the web's own neighbourhood strings in the game's UI font. Rendered through the Chrome rasteriser.
Usage: python3 gen_web_hud.py <Resources/Art dir>
"""
import sys, os
sys.argv = [sys.argv[0], sys.argv[1]]
import gen_ui as u

HOODS = ['الحسين', 'السيدة زينب', 'العتبة', 'شبرا', 'وسط البلد', 'إمبابة', 'إسكندرية']

GOLD_DEF = ('<linearGradient id="goldPaint" x1="0" y1="0" x2="0" y2="1">'
            '<stop offset="0" stop-color="#fffea8"/><stop offset="0.4" stop-color="#ffed25"/>'
            '<stop offset="1" stop-color="#ff9400"/></linearGradient>')

# the web's clock, verbatim from src/icons.ts
CLOCK = ('<rect x="25" y="2" width="14" height="9" rx="3" fill="#f90"/>'
         '<circle cx="32" cy="35" r="26" fill="url(#goldPaint)" stroke="#80401a" stroke-width="3"/>'
         '<circle cx="32" cy="35" r="20"/>'
         '<path d="M32 20V36L42 40" stroke="#613422" stroke-width="5" fill="none"/>')


def clock_icon():
    body = ('<g transform="translate(4,4) scale(0.875)" fill="none" stroke-linejoin="round" stroke-linecap="round">'
            + CLOCK + '</g>')
    u.render("UI/icon_clock", 64, 64, body, GOLD_DEF, pad=2)


def tag(name, txt, size=11.5):
    """The web's .tag: a brown pill with the gold rim and cream text, as it sits under each station."""
    tw = size * len(txt) * 0.62 + size * 2.2
    th = size * 1.75
    d = ('<linearGradient id="body" x1="0" y1="0" x2="0" y2="1">'
         '<stop offset="0" stop-color="#43211c"/><stop offset="1" stop-color="#823913"/></linearGradient>')
    r = th * 0.62
    s = f'<rect x="0" y="0" width="{tw}" height="{th}" rx="{r}" fill="url(#body)" stroke="#ffda60" stroke-width="{th*0.11}"/>'
    s += (f'<rect x="{th*0.10}" y="{th*0.08}" width="{tw-th*0.2}" height="{th*0.30}" rx="{r*0.7}"'
          f' fill="#ffffff" fill-opacity="0.10"/>')
    s += u.label(tw / 2, th * 0.50 + size * 0.36, txt, size, "#fffecb", "#4e0d00", sw=size * 0.10)
    u.render("Text/" + name, tw, th, s, d, pad=3)


def hoodname(n, txt, size=19):
    tw = size * len(txt) * 0.60 + 10
    th = size * 1.5
    # the day pill reads «الحسين، يوم ١»: the comma belongs to the name, as it does in the web's markup
    u.render(f"Text/hoodname_{n}", tw, th, u.label(tw / 2, th * 0.72, txt + "،", size, "#fff6e0", sw=size * 0.13), pad=4)


def band_motto(txt="يا ولي النعم", size=26):
    """The cart band's motto: the web's .playing .table b, cream gold over a dark red shadow, no outline."""
    tw = size * len(txt) * 0.60 + 24
    th = size * 1.55
    s = (f'<text x="{tw/2}" y="{th*0.72 + size*0.085}" font-family="{u.BODY_FONT}" font-size="{size}" text-anchor="middle"'
         f' direction="rtl" fill="#64200e">{txt}</text>')
    s += (f'<text x="{tw/2}" y="{th*0.72}" font-family="{u.BODY_FONT}" font-size="{size}" text-anchor="middle"'
          f' direction="rtl" fill="#ffdea1">{txt}</text>')
    u.render("Text/band_motto", tw, th, s, "", pad=4)


def main():
    clock_icon()
    band_motto()
    tag("tag_foul", "فول")
    tag("tag_bread", "عيش")
    tag("tag_fries", "بطاطس")
    tag("tag_tea", "اغلي الميّه", size=10.5)
    for i, h in enumerate(HOODS, 1):
        hoodname(i, h)
    print("web hud pieces written")


if __name__ == "__main__":
    main()
