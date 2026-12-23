"""Latin digits in the sheet's own body face, for the counts that sit inside a sheet's line of text.

The HUD's digits are white Baloo with a hard shadow, drawn for the bar over the street. Inside a sheet the page
prints its numbers in the same brown as the words around them: rgb(113,50,18), Baloo Bhaijaan 2, weight 900, at
15.21px in the sheet's own em. «معاك ٦ نجمة» in the HUD's white glyphs is what made the decorate row read as a
different, heavier line than the words beside it.

Usage: python3 gen_sheet_digits.py <Resources/Art dir>
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

K = 4
SIZE = 15.21                      # the page's .row strong font-size, in design units
BROWN = (113, 50, 18, 255)        # rgb(113,50,18), the page's own colour for that line
FONTS = os.environ.get("MAEDA_FONTS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")
BODY = os.path.join(FONTS, "bb2-arabic-800.ttf")


def main(out):
    fnt = ImageFont.truetype(BODY, int(SIZE * K))
    folder = os.path.join(out, "Text")
    os.makedirs(folder, exist_ok=True)
    for d in list(range(10)) + ['/']:
        ch = str(d)
        pad = 8
        im = Image.new("RGBA", (int(SIZE * K * 1.6) + pad * 2, int(SIZE * K * 1.6) + pad * 2), (0, 0, 0, 0))
        dr = ImageDraw.Draw(im)
        dr.text((pad, pad), ch, font=fnt, fill=BROWN)
        box = im.getbbox()
        if box is None:
            raise SystemExit("nothing drawn for " + ch)
        im.crop(box).save(os.path.join(folder, "sheetdigit_%s.png" % ("slash" if d == "/" else d)))
    print("sheet digits written to", folder)


if __name__ == "__main__":
    main(sys.argv[1])
