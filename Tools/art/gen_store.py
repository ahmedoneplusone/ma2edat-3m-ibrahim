"""The coin store's words, its "no ads" badge, and the currency that stands beside a price.

Words: one line of Baloo Bhaijaan 2 ExtraBold in gen_kit.py's own styles (same size, colour, shadow and line box), without the
browser that script needs. Currency: «ج.م» for Egypt (Kit/cur_EGP) and the letters A to Z (Kit/cur_A ...), which spell the
store's own code everywhere else («SAR», «USD»), so no player ever sees a price in a currency that is not his. They are cut to
the HUD's digits (Text/latin_0 ...): the same size and shadow on a picture 1.8 times as tall, its middle on theirs, because
«ج» hangs below the line.
Usage: python3 Tools/art/gen_store.py <baloo-bhaijaan-2 arabic 800 woff2/ttf> <latin 800 woff2/ttf>
       (npm pack @fontsource/baloo-bhaijaan-2 holds both; needs Pillow with raqm, and fonttools with brotli for woff2)
"""
import os, string, sys, tempfile
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ART = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art"))
S = 4                       # pixels to a design unit
ASCENT, LINE = 1.08, 1.32   # the font's own ascent, and gen_kit's line height; its content box is 1.712 em


def plain(path):
    """A font PIL can read: woff2 is unpacked first."""
    if not path.endswith("woff2"): return path
    from fontTools.ttLib import TTFont
    f = TTFont(path); f.flavor = None
    out = os.path.join(tempfile.mkdtemp(), "font.ttf"); f.save(out)
    return out


def joined(*paths):
    """The npm package cuts the font by script: the Arabic part has no «!» and no «.»."""
    from fontTools.merge import Merger
    out = os.path.join(tempfile.mkdtemp(), "joined.ttf"); Merger().merge(list(paths)).save(out)
    return out


LATIN = plain(sys.argv[2])
ARABIC = joined(plain(sys.argv[1]), LATIN)

# size, colour, and a shadow as (down, blur, colour): .wb .ws .h .n .s .g in gen_kit.py
STYLE = {
    "wb": (16, (255, 255, 255), (1.7, 1, (0, 0, 0, 0x77))), "ws": (12.5, (255, 255, 255), (1.3, 1, (0, 0, 0, 0x77))),
    "h": (16, (0x71, 0x32, 0x12), None), "n": (13.5, (0x71, 0x32, 0x12), None), "s": (12, (0x8D, 0x5A, 0x34), None), "g": (13, (0, 0x72, 0x5F), None),
}


def word(name, style, text):
    size, ink, shade = STYLE[style]
    font = ImageFont.truetype(ARABIC, size * S, layout_engine=ImageFont.Layout.RAQM)
    rtl = dict(direction="rtl", language="ar")
    w, h = round(font.getlength(text, **rtl) + 10 * S), -(-int((size * LINE + 8) * S + 3) // S) * S
    base = (3 + size * (ASCENT - (1.712 - LINE) / 2)) * S
    mask = Image.new("L", (w, h)); ImageDraw.Draw(mask).text((5 * S, base), text, font=font, fill=255, anchor="ls", **rtl)
    im = Image.new("RGBA", (w, h), ink + (0,))
    if shade:
        down, blur, colour = shade
        soft = ImageChops.offset(mask, 0, round(down * S)).filter(ImageFilter.GaussianBlur(blur * S / 2)).point(lambda v: v * colour[3] // 255)
        im = Image.merge("RGBA", [Image.new("L", (w, h), c) for c in colour[:3]] + [soft])
    front = Image.new("RGBA", (w, h), ink + (255,)); front.putalpha(mask)
    im.alpha_composite(front)
    im.save(os.path.join(ART, "Kit", f"w_{name}.png"))


word("na_title", "h", "من غير إعلانات")
word("na_what", "s", "مرة واحدة وللأبد، ومفيش إعلان بعد أي يوم تخلّصه")
word("na_have", "g", "شكراً ليك! الإعلانات اتشالت للأبد")
word("b_noads", "wb", "من غير إعلانات")
word("b_restore", "ws", "رجّع مشترياتي")
word("b_off", "wb", "مش متاح")
word("c_ask", "n", "ثواني، بنكلّم المتجر")
word("c_wait", "n", "الدفع لسه بيتأكد، وحاجتك هتوصل لوحدها")
word("c_fail", "n", "الشراء ماتمّش، جرّب تاني")
word("c_off", "n", "المتجر مش واصل، اتأكد من النت وجرّب تاني")
word("c_none", "n", "مالقيناش مشتريات قديمة على حسابك")
word("c_back", "n", "مشترياتك رجعت")
word("c_thanks", "n", "وصلت! شكراً ليك")
# Android: the backup in the player's Google account (the switch in the settings, and the line under the packs until he is signed in)
word("set_google", "n", "حفظ Google")
word("c_google", "n", "ادخل بحساب Google عشان عملاتك ترجع لك لو غيّرت الموبايل")
word("b_google", "ws", "سجّل دخول")

# ---- the currency, in the digits' own size: the height of «1» says how big they were drawn
digit = Image.open(os.path.join(ART, "Text", "latin_1.png")).convert("RGBA")
pixels = [[digit.getpixel((x, y)) for x in range(digit.width)] for y in range(digit.height)]
white = [y for y in range(digit.height) if any(p[3] > 200 and min(p[:3]) > 240 for p in pixels[y])]
top, bottom = white[0], white[-1] + 1
probe = ImageFont.truetype(LATIN, 1000).getbbox("1", anchor="ls")
SIZE = (bottom - top) / (probe[3] - probe[1]) * 1000
TALL, DOWN, SHADE = round(digit.height * 1.8), round(SIZE * 1.58 / 22.62), (0x4B, 0x12, 0x0A)
BASE = bottom + (TALL - digit.height) // 2


def unit(name, text, path, **how):
    font = ImageFont.truetype(path, SIZE, layout_engine=ImageFont.Layout.RAQM)
    left, _, right, _ = font.getbbox(text, anchor="ls", **how)
    side = 7
    mask = Image.new("L", (right - left + 2 * side, TALL)); ImageDraw.Draw(mask).text((side - left, BASE), text, font=font, fill=255, anchor="ls", **how)
    im = Image.new("RGBA", mask.size, SHADE + (0,)); low = Image.new("RGBA", mask.size, SHADE + (255,)); low.putalpha(mask)
    for d in range(1, DOWN + 1): im.alpha_composite(Image.merge("RGBA", ImageChops.offset(low, 0, d).split()))
    front = Image.new("RGBA", mask.size, (255, 255, 255, 255)); front.putalpha(mask)
    im.alpha_composite(front)
    im.save(os.path.join(ART, "Kit", f"cur_{name}.png"))


unit("EGP", "ج.م", ARABIC, direction="rtl", language="ar")
for letter in string.ascii_uppercase: unit(letter, letter, LATIN)

# ---- the badge: a blue little screen with a play mark, struck out (blue, so the red stroke stays clear at phone size)
K = 4
INK, RED, BLUE, LIGHT = (0x2B, 0x1A, 0x10, 255), (0xE8, 0x2F, 0x22, 255), (0x1F, 0x8F, 0xC9, 255), (0x6F, 0xC9, 0xF0, 255)
side = 176
big = Image.new("RGBA", (side * K, side * K)); pen = ImageDraw.Draw(big)
middle, outer = side * K / 2, side * K / 2 - 2 * K


def box(x, y, r, colour): pen.rounded_rectangle([middle - x * K, middle - y * K, middle + x * K, middle + y * K], r * K, fill=colour)


def play(grow, colour): pen.polygon([(middle + x * K, middle + y * K) for x, y in ((-20 - grow, -28 - 1.7 * grow), (30 + 1.9 * grow, 0), (-20 - grow, 28 + 1.7 * grow))], fill=colour)


def ring(width, colour, reach):
    pen.ellipse([middle - reach, middle - reach, middle + reach, middle + reach], outline=colour, width=round(width))


def bar(width, colour, reach):
    d = reach * .7071
    pen.line([middle - d, middle - d, middle + d, middle + d], fill=colour, width=round(width))


box(58, 44, 14, INK); box(52, 38, 9, BLUE)
pen.rounded_rectangle([middle - 44 * K, middle - 33 * K, middle + 44 * K, middle - 27 * K], 3 * K, fill=LIGHT)
play(3.5, INK); play(0, (255, 255, 255, 255))
ring(22 * K, INK, outer); bar(20 * K, INK, outer - 8 * K)
ring(14 * K, RED, outer - 4 * K); bar(13 * K, RED, outer - 8 * K)
big.resize((side, side), Image.LANCZOS).save(os.path.join(ART, "Kit", "no_ads.png"))
print("16 words, 27 currency pictures, 1 badge; digits were drawn at", round(SIZE, 1), "px, bottom at", bottom)
