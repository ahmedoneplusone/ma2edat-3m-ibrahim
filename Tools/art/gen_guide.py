"""عم إبراهيم's guiding lines for the first levels: a cream speech bubble whose tail points right, at him.
Text/guide_<key>.png. Usage: python3 gen_guide.py <Resources/Art dir>"""
import sys
from PIL import Image, ImageDraw
import gen_text as T

T.OUT = sys.argv[1]
K = T.K
LINES = {
    "bread": "هات رغيف من السبت",
    "cut": "دوس على السكينة\nواقسم الرغيف",
    "half": "حط النص التاني\nعلى طبق فاضي",
    "loaf": "الزبون عايز رغيف صحيح\nدوس عليه وقدّمه",
    "plate": "اختار طبق فاضي",
    "pick": "دوس على الطبق\nاللي بتجهزه",
    "bin": "الطبق ده غلط\nارميه في السلة",
    "discard": "اضغط مطوّل على الطبق\nعشان تمسحه",
    "feature": "دوس على أكلة النهارده",
    "foul": "حط فول من القدرة",
    "serve": "الطبق جاهز\nدوس عليه وقدّمه",
    "egg": "حط بيض في الحلة",
    "taameya": "ارمي طعمية في الزيت",
    "fries": "ارمي بطاطس في الزيت",
    "take": "البيض استوى\nنزّله في الطبق الكبير",
    "wait": "استنى شوية\nلحد ما يستوي",
    "tea": "دوس على كوباية الشاي\nوقدّمها للزبون",
    "boil_tea": "دوس على البراد\nعشان تغلي الميّه",
    "tomato": "حط الطماطم\nجوّه السندوتش",
    "lettuce": "حط الخس\nجوّه السندوتش",
    "cheese": "هات طبق الجبنة",
    "zeit": "حط زيت حار على الفول",
    "tahini": "حط الطحينة على الطلب",
    "shatta": "حط الشطة على الطلب",
    "eggplant": "حط بتنجان في الطبق",
    "pickle": "حط مخلل في الطبق",
    "salad": "حط سلطة في الطبق",
    "done": "عاش يا بطل",
}

for key, s in LINES.items():
    txt = T.text_img(s, T.BODY, 13, T.INK, pad=1.0)
    tail = 12
    w = txt.width + 18 * K
    h = txt.height + 10 * K
    im = Image.new("RGBA", (int(w + tail * K), int(h + 2 * K)), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    bw = 2.4 * K
    ty = h * 0.55
    # shadow, then the ink silhouette (body + tail), then the cream inside it
    d.rounded_rectangle((0, 2 * K, w - 1, h + 2 * K - 1), 12 * K, fill=(0, 0, 0, 60))
    def shape(inset, fill):
        d.rounded_rectangle((inset, inset, w - inset - 1, h - inset - 1), 12 * K - inset, fill=fill)
        tip = (w + tail * K - 2 * K - inset * 1.6, ty + 2 * K)
        d.polygon([(w - 14 * K, ty - 10 * K + inset), tip, (w - 14 * K, ty + 8 * K - inset)], fill=fill)
    shape(0, T.INK)
    shape(bw, T.CREAM)
    im.alpha_composite(txt, (int((w - txt.width) / 2), int((h - txt.height) / 2)))
    T.save("guide_" + key, im)
print("guide lines:", len(LINES))
