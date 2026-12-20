"""Arabic text and UI sprites for the Unity game (Unity's TextMeshPro does not join Arabic letters, so the words
are drawn here with HarfBuzz shaping through Pillow's raqm layout and imported as sprites).

Everything is drawn at 4 px per design unit, the same as the rest of the art, so ArtImport's default (no manifest
entry: 4 px per design unit, centred pivot) puts each sprite at its design size.
Usage: python3 gen_text.py <Resources/Art dir>
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

K = 4
FONTS = os.environ.get("MAEDA_FONTS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")
DISPLAY = f"{FONTS}/lalezar-arabic-400.ttf"
SIGNS = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
BODY = f"{FONTS}/bb2-arabic-800.ttf"
INK = (0x2B, 0x1A, 0x10, 255)
CREAM = (0xFF, 0xF4, 0xDC, 255)
RED = (0xB8, 0x32, 0x1F, 255)
YEL = (0xFF, 0xC9, 0x4A, 255)
YEL_D = (0xE0, 0xA5, 0x20, 255)
TEAL = (0x0F, 0x8F, 0x8A, 255)
GREY = (0xC9, 0xC2, 0xB4, 255)
GREY_INK = (0x6E, 0x66, 0x5C, 255)
GREEN = (0x1F, 0x6B, 0x3A, 255)

OUT = None


def font(path, size):
    return ImageFont.truetype(path, int(size * K), layout_engine=ImageFont.Layout.RAQM)


def text_size(fnt, s):
    l, t, r, b = fnt.getbbox(s, direction="rtl", language="ar")
    return l, t, r, b


def save(name, im):
    path = os.path.join(OUT, "Text", name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)


def text_img(s, path, size, fill, outline=None, ow=0.0, pad=2.0):
    """A line (or lines split on \n) of Arabic text, centred, with an optional outline."""
    fnt = font(path, size)
    lines = s.split("\n")
    boxes = [text_size(fnt, ln) for ln in lines]
    lh = size * 1.55 * K
    w = max(b[2] - b[0] for b in boxes) + 2 * (pad + ow) * K
    h = lh * len(lines) + 2 * (pad + ow) * K
    im = Image.new("RGBA", (int(w + 1), int(h + 1)), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for i, (ln, b) in enumerate(zip(lines, boxes)):
        x = (w - (b[2] - b[0])) / 2 - b[0]
        y = (pad + ow) * K + i * lh + (lh - size * K) / 2 - size * K * 0.32
        kw = dict(font=fnt, fill=fill, direction="rtl", language="ar")
        if outline:
            kw.update(stroke_width=int(ow * K), stroke_fill=outline)
        d.text((x, y), ln, **kw)
    return im


def rounded(w, h, r, fill, border=None, bw=0.0, inner=None, iw=0.0):
    im = Image.new("RGBA", (int(w * K), int(h * K)), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    half = bw * K / 2
    box = (half, half, w * K - half - 1, h * K - half - 1)
    d.rounded_rectangle(box, r * K, fill=fill, outline=border, width=int(bw * K) if border else 0)
    if inner:
        o = (bw + iw / 2 + 1.2) * K
        d.rounded_rectangle((o, o, w * K - o - 1, h * K - o - 1), max(1, (r - bw - 1.5)) * K, outline=inner, width=int(iw * K))
    return im


def paste_center(base, im, dy=0.0):
    x = (base.width - im.width) // 2
    y = (base.height - im.height) // 2 + int(dy * K)
    base.alpha_composite(im, (x, max(0, y)))
    return base


def day_prefix(label):
    """The HUD's white neighbourhood and «يوم», with the same small dark shadow as the web."""
    ink = text_img(label + "، يوم", BODY, 17.94, (255, 255, 255, 255), pad=0)
    shadow = Image.new("RGBA", ink.size, (58, 34, 36, 0))
    shadow.putalpha(ink.getchannel("A").point(lambda a: int(a * .69)))
    out = Image.new("RGBA", (ink.width, ink.height + 7), (0, 0, 0, 0))
    out.alpha_composite(shadow, (0, 6))
    out.alpha_composite(ink, (0, 0))
    return out.crop(out.getchannel("A").getbbox())


def button(name, label, w=140, h=46, fill=RED, ink=CREAM, frame=YEL, size=22):
    """A painted cart sign: red, framed in yellow, ink outline - the same look as the cart's panels."""
    im = rounded(w, h, 10, fill, INK, 2.5, inner=frame, iw=2.2)
    t = text_img(label, DISPLAY, size, ink)
    save(name, paste_center(im, t, 1.0))


def main():
    global OUT
    OUT = sys.argv[1]

    # digits and signs for counters (Arabic-Indic digits, read left to right)
    for i, ch in enumerate("٠١٢٣٤٥٦٧٨٩"):
        save(f"digit_{i}", text_img(ch, DISPLAY, 20, INK, pad=0.6))
        save(f"digitw_{i}", text_img(ch, DISPLAY, 20, CREAM, outline=INK, ow=1.6, pad=0.6))
    save("sign_slash", text_img("/", SIGNS, 16, INK, pad=0.6))
    save("sign_colon", text_img(":", SIGNS, 16, INK, pad=0.6))
    save("sign_times", text_img("×", SIGNS, 15, INK, pad=0.6))
    save("signw_plus", text_img("+", SIGNS, 17, CREAM, outline=INK, ow=1.6, pad=0.6))

    # panels, chips, bars
    save("panel", rounded(380, 270, 22, CREAM, INK, 3.0, inner=YEL_D, iw=2.0))
    save("chip", rounded(120, 30, 15, CREAM, INK, 2.5))
    save("chip_wide", rounded(170, 30, 15, CREAM, INK, 2.5))
    save("bubble", paste_center(rounded(130, 34, 14, CREAM, INK, 2.5), text_img("يا ولي النعم", DISPLAY, 17, RED)))
    save("served", text_img("اتأكّلوا", BODY, 13, INK, pad=0.5))
    save("level_word", text_img("المرحلة", DISPLAY, 30, RED))
    save("title_win", text_img("عاش يا معلّم", DISPLAY, 34, RED))
    save("title_lose", text_img("الوقت خلص", DISPLAY, 34, RED))
    save("title_pause", text_img("استراحة", DISPLAY, 34, RED))
    save("lose_note", text_img("لسه فيه زباين مستنّيين", BODY, 15, INK))
    save("extra_note", text_img("في النسخة دي من غير إعلان", BODY, 11, GREY_INK))
    save("map_note", text_img("حي الحسين", DISPLAY, 24, GREEN))
    for number, key, label in [(4, "shubra", "شبرا"), (5, "downtown", "وسط البلد"),
                               (6, "imbaba", "إمبابة"), (7, "alexandria", "إسكندرية")]:
        save("day_prefix_" + str(number), day_prefix(label))
        save("map_note_" + key, text_img(label, DISPLAY, 24, GREEN))
    save("tap_hint", text_img("دوس هنا", DISPLAY, 15, CREAM, outline=INK, ow=1.8))

    # the play bar's labels, so a counter reads as what it counts instead of as an icon with a number
    save("word_order", text_img("طلب", BODY, 12, INK, pad=0.4))
    save("word_day", text_img("يوم", DISPLAY, 22, INK, pad=0.6))

    # buttons
    button("btn_start", "يلّا بينا")
    button("btn_next", "اللي بعده")
    button("btn_retry", "تاني")
    button("btn_map", "الخريطة", fill=TEAL)
    button("btn_resume", "كمّل")
    button("btn_extra", "دقيقة زيادة", w=170, fill=GREEN)
    button("btn_ok", "تمام")
    button("tog_music_on", "الموسيقى شغالة", w=210, fill=GREEN)
    button("tog_music_off", "الموسيقى مقفولة", w=210, fill=GREY, ink=INK, frame=CREAM)
    button("tog_sound_on", "المؤثرات شغالة", w=210, fill=GREEN, size=19)
    button("tog_sound_off", "المؤثرات مقفولة", w=210, fill=GREY, ink=INK, frame=CREAM, size=19)
    save("title_settings", text_img("الإعدادات", DISPLAY, 34, RED))
    save("credit_note", text_img("كل الرسوم والأصوات معمولة للعبة دي", BODY, 11, GREY_INK))
    save("round_btn", rounded(44, 44, 22, CREAM, INK, 2.5))
    # ---- shop
    save("title_shop", text_img("السوق", DISPLAY, 34, RED))
    button("btn_shop", "السوق", w=110, h=40, fill=TEAL, size=20)
    save("card", rounded(176, 132, 16, CREAM, INK, 2.5, inner=YEL_D, iw=1.4))
    save("price_btn", rounded(84, 30, 15, GREEN, INK, 2.2))
    save("price_btn_off", rounded(84, 30, 15, GREY, INK, 2.2))
    save("maxed", text_img("مكتمل", DISPLAY, 15, GREEN))
    save("upgrade_building", text_img("بيجهّز", BODY, 12, INK))
    save("upgrade_skip", text_img("سرّع", BODY, 11, CREAM))
    save("upgrade_skip_title", text_img("تسريع التطوير", DISPLAY, 25, CREAM))
    save("upgrade_skip_note", text_img("الوقت بيعدّي واللعبة مقفولة\nآخر 15 ثانية مجانًا", BODY, 13, INK))
    button("btn_upgrade_skip", "خلّص دلوقتي", fill=GREEN, size=18)
    button("btn_upgrade_wait", "استنى", fill=TEAL, size=20)
    button("btn_expand_menu", "التوسعة", w=105, fill=TEAL, size=18)
    save("title_expansion", text_img("توسعة العربية", DISPLAY, 25, CREAM))
    save("expansion_note", text_img("طبق رابع وبرّاد احتياطي\nاغلي الاحتياطي عشان يملا الكبير تلقائي", BODY, 13, INK))
    save("expansion_locked", text_img("اجمع 24 نجمة عشان تفتح التوسعة", BODY, 13, INK))
    button("btn_expand_cart", "وسّع العربية", fill=GREEN, size=18)
    button("btn_shrink_cart", "رجّع 3 أطباق", fill=TEAL, size=17)
    save("reserve_empty", text_img("احتياطي", BODY, 10, INK))
    save("reserve_boiling", text_img("بيغلي", BODY, 10, INK))
    save("reserve_full", text_img("جاهز", BODY, 10, GREEN))
    button("btn_modes", "تحديات", w=110, fill=TEAL, size=18)
    button("btn_coach", "علّمني", w=130, h=32, fill=GREEN, size=16)
    button("btn_skip_coach", "تخطّي الشرح", w=110, h=30, fill=TEAL, size=14)
    button("btn_endless", "وردية مفتوحة", w=190, fill=GREEN, size=18)
    button("btn_rush", "دقيقة زحمة", w=190, fill=RED, size=18)
    save("title_modes", text_img("تحديات العربية", DISPLAY, 25, CREAM))
    save("title_endless", text_img("وردية مفتوحة", DISPLAY, 25, CREAM))
    save("title_rush", text_img("دقيقة زحمة", DISPLAY, 25, CREAM))
    save("hud_endless", text_img("وردية مفتوحة", DISPLAY, 15, CREAM))
    save("hud_rush", text_img("جولة", DISPLAY, 15, CREAM))
    save("intro_endless", text_img("كمّل لحد ما 3 زباين يمشوا", BODY, 13, INK))
    save("intro_rush", text_img("قدّم أكبر عدد في دقيقة واحدة", BODY, 13, INK))
    save("mode_served", text_img("خدمت", BODY, 15, INK))
    save("mode_best", text_img("رقمك", BODY, 15, INK))
    save("fast_daily_bonus", text_img("مكافأة الطلبات السريعة +٣٠", BODY, 12, INK))
    save("title_recipe", text_img("مكونات الطلب", DISPLAY, 25, CREAM))
    button("recipe_badge", "?", w=24, h=24, fill=TEAL, size=14)
    for key, label in {"bread":"عيش", "foul":"فول", "fries":"بطاطس", "egg":"بيض",
                       "falafel":"طعمية", "tomato":"طماطم", "lettuce":"خس", "tahini":"طحينة",
                       "shatta":"شطة", "tea":"شاي", "plate":"طبق", "cheese":"جبنة",
                       "eggplant":"باذنجان", "pickle":"مخلّل", "salad":"سلطة", "zeit":"زيت حار",
                       "feature":"أكلة اليوم"}.items():
        save("recipe_" + key, text_img(label, BODY, 11, INK))
    save("after_level", text_img("بعد المرحلة", BODY, 12, GREY_INK))
    save("pip_on", rounded(12, 12, 6, YEL, INK, 1.6))
    save("pip_off", rounded(12, 12, 6, CREAM, INK, 1.6))
    shop = {
        "up_plates": ("برّاد الشاي", ["٣ كوبايات بدل ٢", "٤ كوبايات بدل ٣", "الغليان أسرع"]),
        "up_egg": ("حلّة البيض", ["٣ بيضات بدل ٢", "٤ بيضات بدل ٣", "السلق أسرع"]),
        "up_falafel": ("طاسة الطعمية", ["٣ حصص بدل ٢", "٤ حصص بدل ٣", "القلي أسرع"]),
        "up_boil": ("حلّة السلق", ["تسلق بيضة زيادة", "السلق أسرع"]),
        "up_eggplate": ("كمية البيض", ["بيضة زيادة في كل سَلقة"]),
        "up_tpan": ("سرعة الطعمية", ["بتقلي أسرع", "بتقلي في نص الوقت"]),
        "up_tplate": ("كمية الطعمية", ["٣ حصص بدل ٢", "٤ حصص بدل ٣"]),
        "up_fpan": ("طاسة البطاطس", ["٣ حصص بدل ٢", "٤ حصص بدل ٣", "القلي أسرع"]),
        "up_foul": ("قدرة الفول", ["٦ حصص بدل ٥", "٧ حصص بدل ٦", "الملء أسرع"]),
        "up_greens": ("صواني الخضار", ["٤ حصص بدل ٣", "٥ حصص بدل ٤", "الملء أسرع"]),
    }
    for key, (title, descs) in shop.items():
        save(key + "_title", text_img(title, DISPLAY, 17, RED))
        for i, d in enumerate(descs):
            save(f"{key}_desc_{i}", text_img(d, BODY, 11.5, INK))
    for key, label in {
        "aubergine": "باذنجان مقلي", "cheese": "جبنة قديمة", "pickles": "مخلّل",
        "mint": "شاي بالنعناع", "oilbeans": "فول بالزيت الحار", "shakshuka": "شكشوكة",
        "stuffed": "طعمية محشية", "moussaka": "مسقعة", "alex": "فول إسكندراني", "sahlab": "سحلب",
    }.items():
        save("special_" + key, text_img(label, DISPLAY, 16, CREAM))
    for key, label in {
        "aubergine": "عيش وبعده باذنجان", "cheese": "عيش وبعده جبنة",
        "pickles": "اختار طبق فاضي ودوس مخلّل", "mint": "اغلي البرّاد ودوس نعناع",
        "oilbeans": "طبق فول وبعده زيت حار", "shakshuka": "بيضة في طبق وبعدها شكشوكة",
        "stuffed": "سندوتش طعمية وبعده الحشوة", "moussaka": "اختار طبق فاضي ودوس مسقعة",
        "alex": "طبق فول وبعده خلطة إسكندرية", "sahlab": "اغلي البرّاد ودوس سحلب",
    }.items():
        save("intro_special_" + key, text_img(label, BODY, 14, INK))
    button("hold_discard", "مسح", w=66, h=28, fill=RED, size=13)
    for key, label in {
        "morningrush": "زحمة الصبح: الزباين جايين أسرع",
        "bus": "أتوبيس وقف: استعد للزحمة",
        "charity": "يوم الخير: الفطار على حساب العربية",
        "ramadan": "سحور رمضان: فول بالبيض وشاي",
        "workshop": "طلبية الورشة: فول وبطاطس",
    }.items():
        save("occasion_" + key, text_img(label, BODY, 14, INK))
    save("tog_vib_on", paste_center(rounded(210, 46, 10, GREEN, INK, 2.5, inner=YEL, iw=2.2), text_img("الاهتزاز شغال", DISPLAY, 22, CREAM), 1.0))
    save("tog_vib_off", paste_center(rounded(210, 46, 10, GREY, INK, 2.5, inner=CREAM, iw=2.2), text_img("الاهتزاز مقفول", DISPLAY, 22, INK), 1.0))
    save("new_plate_note", text_img("العربية كبرت، طبق تحضير تالت هدية", BODY, 14, INK))
    # level buttons on the map
    save("lvl_open", rounded(52, 52, 14, CREAM, INK, 2.5, inner=YEL_D, iw=1.6))
    save("lvl_next", rounded(52, 52, 14, YEL, INK, 2.5, inner=CREAM, iw=1.6))
    lock = rounded(52, 52, 14, GREY, INK, 2.5)
    d = ImageDraw.Draw(lock)
    c = 26 * K
    d.rounded_rectangle((c - 9 * K, c - 2 * K, c + 9 * K, c + 12 * K), 2.5 * K, fill=GREY_INK)
    d.arc((c - 6 * K, c - 13 * K, c + 6 * K, c + 4 * K), 180, 360, fill=GREY_INK, width=int(3 * K))
    save("lvl_locked", lock)

    hints = {
        1: "هات رغيف من السبت، واقطعه بالسكينة\nوبعدين من القدرة فول في النص، ودوس على النص يتسلّم",
        2: "كل زبون له صبر، شوف الشريط تحت ورقته\nلمسة على طبق التحضير تختاره، والأكل يروح له",
        3: "حلّة السلق، لمسة تسلق بيضتين\nلما تستوي، لمسة تنزّلهم في طبق البيض، ومنه للنص",
        4: "نص فول بالبيض، ترتيب الحشو مش مهم",
        5: "طاسة الطعمية، لمسة تقلي، ولو اتسابت تتحرق\nالمحروق بلمسة يروح السلة",
        6: "نص بيض بالطعمية، والطعمية الأول عادي",
        7: "حطيت حاجة غلط، لمستين على الطبق ترميه",
        8: "طبق فول، الأكل يتحط في الطبق الفاضي على طول\nوالرغيف الكامل، لمسة على الرغيف وهو على اللوح",
        9: "طبق طعمية ورغيف",
        10: "بيض سليم بالعدد، البيض يتحط في الطبق الفاضي\nزحمة، زباين أكتر",
        11: "تلات بيضات يعني سلقة، وبعدين سلقة كمان",
        12: "طاسة البطاطس، مقلايتين مع بعض",
        13: "نص طعمية بالبطاطس",
        14: "زحمة، كل اللي فات",
        15: "البتنجان والمخلل، طبق بلمسة",
        16: "طبق فول وطبق مخلل",
        17: "الطحينة، لمسة تحطها على طبق الفول",
        18: "الشطة بزيت، على طبق الفول برضه",
        19: "تمرين على الطحينة والشطة",
        20: "السلطة، طبق بلمسة",
        21: "طبق سلطة مع أي طلب",
        22: "طلبات أكبر",
        23: "تلات حاجات في الورقة",
        24: "زحمة الختام",
    }
    for n, s in hints.items():
        save(f"hint_{n}", text_img(s, BODY, 15, INK))


if __name__ == "__main__":
    main()
