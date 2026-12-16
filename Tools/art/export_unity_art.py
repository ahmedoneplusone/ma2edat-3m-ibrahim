#!/usr/bin/env python3
"""Exports the play-screen art as separate transparent PNGs, laid out like a Unity Assets folder.

Usage: export_unity_art.py <out_dir> <cook_png_dir> <customers_png_dir>
Writes <out_dir>/Assets/Art/... and <out_dir>/Assets/Art/art-manifest.json (design sizes and play-screen placement).
Design space is the 844x390 play screen; every sprite is rendered at SCALE pixels per design unit.

The kitchen is the foul cart's: bread is cut in halves, eggs are boiled and fried food comes out on its own plate,
and everything is put together on round steel prep plates. Timer rings and ticks are not baked into the cookers:
the game draws them. The phrases on the cart are baked into the pictures with the display face (Lalezar).
"""
import json
import os
import re
import shutil
import subprocess
import sys

OUT_DIR, COOK_DIR, CUST_DIR = sys.argv[1], sys.argv[2], sys.argv[3]
sys.argv[1] = OUT_DIR  # gen_wide reads its output folder from argv[1] at import time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_wide as gw  # noqa: E402

try:
    import gen_wide2 as gw2  # noqa: E402
except ImportError:
    # gen_wide2.py is not in the repository (it was never committed). Only the four "later_*" dish pictures come from
    # it, so the rest of the export still runs; those four are skipped and named at the end of the run.
    gw2 = None

SCALE = 4
ART = os.path.join(OUT_DIR, "Assets", "Art")
MANIFEST = {"designScreen": [844, 390], "pixelsPerDesignUnit": SCALE, "sprites": []}
SKIPPED = []    # pictures this run could not draw, named again at the end


def render(folder, name, body, vb, px_w, px_h):
    d = os.path.join(ART, folder)
    os.makedirs(d, exist_ok=True)
    svg_path = os.path.join(d, name + ".svg")
    with open(svg_path, "w", encoding="utf-8") as fh:
        fh.write(f'<svg xmlns="http://www.w3.org/2000/svg" width="{px_w}" height="{px_h}" viewBox="{vb}" '
                 f'font-family="Baloo Bhaijaan 2">{body}</svg>')
    subprocess.run(["rsvg-convert", svg_path, "-o", os.path.join(d, name + ".png")], check=True)
    os.remove(svg_path)


def sprite(folder, name, body, w, h, pad=10, scale=SCALE, **extra):
    """A sprite drawn in a w x h design box; pad keeps steam, shadows and strokes that leave the box."""
    render(folder, name, body, f"{-pad} {-pad} {w + 2 * pad} {h + 2 * pad}", (w + 2 * pad) * scale, (h + 2 * pad) * scale)
    MANIFEST["sprites"].append({"file": f"{folder}/{name}.png", "designW": w, "designH": h, "pad": pad, "scale": scale, **extra})


def from_svg_element(folder, name, element, px):
    """Renders one of the small <svg> icon helpers (they carry their own viewBox)."""
    vb = re.search(r'viewBox="([^"]+)"', element).group(1)
    body = element[element.index(">") + 1:element.rindex("</svg>")]
    render(folder, name, body, vb, px, px)
    MANIFEST["sprites"].append({"file": f"{folder}/{name}.png", "viewBox": vb, "pixels": px})


def main():
    # ---- where each thing sits on the worktop, read from the play screen's own layout
    cook, prep, spots = gw.play2_layout()
    cook_ids = ["hold_plate_egg", "boil_pot", "hold_plate_taameya", "fry_pan_taameya", "hold_plate_fries", "fry_pan_fries",
                "station_eggplant", "station_pickle", "station_salad", "station_tahini", "station_shatta", "station_foul_pot"]
    prep_ids = ["bin_basket", "charity_box", "cutting_board", "station_bread_basket"]
    assert len(cook_ids) == len(cook) and len(prep_ids) == len(prep)
    place = {}
    for ids, row, bottom in ((cook_ids, cook, 300), (prep_ids, prep, gw.PREP_BOTTOM)):
        for sid, (label, spr, lw, lh, x, s) in zip(ids, row):
            place[sid] = {"playX": x, "playBottom": bottom, "playScale": s}
    MANIFEST["prepPlates"] = {"box": [96, 70], "top": gw.PREP_TOP, "x": sorted((x for x, label, spr, sel in spots), reverse=True),
                              "lockedX": gw.LOCKED_SPOT_X, "sandwichOffset": [16, 8], "foodOffset": [8, 17.4], "foodScale": 1.25,
                              "note": "x runs right to left: the first plate is the one beside the cutting board. "
                                      "A half loaf (Food/half_*) is placed at sandwichOffset; plate food (Food/food_*) at foodOffset, scaled by foodScale"}

    def st(name, body, w, h, label, sid=None):
        sprite("Stations", name, body, w, h, label=label, **place.get(sid or name, {}))

    # ---- stations that serve with one tap
    st("station_foul_pot", gw.pot_cup(), 100, 84, "قدرة الفول والكوز")
    st("station_tahini", gw.tahini_bowl(), 100, 84, "الطحينة")
    st("station_shatta", gw.shatta_bottle(), 64, 84, "الشطة بزيت")
    st("station_salad", gw.salad_bowl(), 100, 84, "السلطة")
    st("station_eggplant", gw.eggplant_plate(), 100, 84, "طشت البتنجان")
    st("station_pickle", gw.pickle_jar(), 70, 84, "برطمان المخلل")
    # ---- bread
    st("station_bread_basket", gw.bread_basket(), 100, 84, "سبت العيش")
    for state, label in ((None, "لوح التقطيع: فاضي"), ("loaf", "لوح التقطيع: عليه رغيف"), ("half", "لوح التقطيع: عليه نص رغيف")):
        st(f"cutting_board_{state or 'empty'}", gw.cutting_board(state), 100, 60, label, sid="cutting_board")
    # ---- cookers, one sprite per state
    for state, name, label in (("idle", "boil_pot_idle", "حلّة السلق: فاضية"), ("boil", "boil_pot_boiling", "حلّة السلق: على النار"),
                               ("ready", "boil_pot_ready", "حلّة السلق: البيض استوى")):
        st(name, gw.boil_pot(state, timer=False), 76, 70, label, sid="boil_pot")
        if state != "idle":
            st(name + "3", gw.boil_pot(state, timer=False, eggs=3), 76, 70, label + " (٣ بيضات)", sid="boil_pot")
    for kind, ar in (("taameya", "الطعمية"), ("fries", "البطاطس")):
        for state, suffix, label in (("idle", "idle", "فاضية"), ("cook", "cooking", "على النار أو استوت"), ("burnt", "burnt", "اتحرقت")):
            st(f"fry_pan_{kind}_{suffix}", gw.fry_pan(kind, state, timer=False), 100, 84, f"طاسة {ar}: {label}", sid=f"fry_pan_{kind}")
    # ---- the plate each cooked food comes out on, empty or holding one or two portions
    for kind, ar in (("egg", "البيض"), ("taameya", "الطعمية"), ("fries", "البطاطس")):
        for n in range(4):
            st(f"hold_plate_{kind}_{n}", gw.hold_plate(kind, n), 64, 44, f"طبق {ar}: {n}", sid=f"hold_plate_{kind}")
    # ---- prep plates
    for name, body, label in (("prep_plate_empty", gw.prep_spot(), "طبق تحضير فاضي"),
                              ("prep_plate_selected", gw.prep_spot(selected=True), "طبق التحضير المختار"),
                              ("prep_plate_matched", gw.prep_spot(matched=True), "طبق تحضير عليه طلب مطابق"),
                              ("prep_plate_locked", gw.prep_spot(locked_spot=True), "طبق تحضير مقفول")):
        sprite("Stations", name, body, 96, 70, label=label)
    st("bin_basket", gw.bin_basket(), 56, 60, "سلة الغلط والمحروق")
    st("charity_box", gw.charity(), 70, 62, "وجبات الخير")
    # ---- stations of the later neighbourhoods (not placed on the worktop yet)
    sprite("Stations", "station_zeit_har", gw.zeit_bottle(), 44, 84, label="زيت حار", later="السيدة زينب")
    sprite("Stations", "station_kettle", gw.kettle(), 84, 84, label="الشاي", later="العتبة")

    # ---- food as it sits on a prep plate: every filling set of a half loaf, the whole loaf, plate food alone and on its plate
    for mask in range(16):
        fill = tuple(k for i, k in enumerate(gw.FILLINGS) if mask >> i & 1)
        sprite("Food", "half_" + ("_".join(fill) if fill else "plain"), gw.half_loaf(fill), 64, 46, fillings=list(fill))
    sprite("Food", "loaf", gw.loaf(), 64, 40)
    plates = [("foul", ("foul", 1, None)), ("foul_tahini", ("foul", 1, "tahini")), ("foul_shatta", ("foul", 1, "shatta")), ("foul_zeit", ("foul", 1, "zeit")),
              ("taameya", ("taameya", 1, None)), ("eggplant", ("eggplant", 1, None)), ("pickle", ("pickle", 1, None)),
              ("salad", ("salad", 1, None))] + [(f"eggs_{n}", ("eggs", n, None)) for n in range(1, 5)]
    for nm, (kind, n, top) in plates:
        sprite("Food", "food_" + nm, gw.plate_food(kind, n, top), 64, 44, use="drawn over a prep plate")
        sprite("Food", "dish_" + nm, gw.dish(kind, n, top), 64, 44, use="on its own small plate: menu cards and order papers")
    sprite("Food", "dish_empty", gw.dish(None), 64, 44)

    # ---- small pictures of the later neighbourhoods' items, and the loaf picture of the order papers
    sprite("Dishes", "icon_bread", gw.ic_bread(), 24, 24, pad=2, scale=8)
    if gw2 is None:
        SKIPPED.extend(["Dishes/later_lemon_cumin.png", "Dishes/later_green_onion.png",
                        "Dishes/later_cheese_tomato.png", "Dishes/later_tea.png"])
    else:
        for nm, body, later in (("later_lemon_cumin", gw2.lemon_cumin(), "السيدة زينب"), ("later_green_onion", gw2.green_onion(), "السيدة زينب"),
                                ("later_cheese_tomato", gw2.cheese_plate(), "العتبة"), ("later_tea", gw2.tea_glass(), "العتبة")):
            sprite("Dishes", nm, body, 100, 84, later=later)

    # ---- the cart itself
    sprite("Cart", "foul_cart", gw.foul_cart(), 340, 270, pad=6, label="عربية عم إبراهيم كاملة")
    sprite("Cart", "wheel", gw.spoked_wheel(40, 40, 38), 80, 80, pad=4)
    for text, w in (("يا ولي النعم", 98), ("صلّي على النبي", 112), ("الصبر مفتاح الفرج", 128), ("بالهنا والشفا", 100), ("رزقي على الله", 104),
                    ("مائدة عم إبراهيم", 124)):
        idx = len([1 for sp in MANIFEST["sprites"] if sp["file"].startswith("Cart/sign_")]) + 1
        sprite("Cart", f"sign_{idx}", gw.sign_panel(2, 2, w - 4, 26, text, 15), w, 30, pad=2, text=text)

    # ---- UI pieces
    ink, red = gw.INK, gw.RED
    paper = "M2 40H50V158L44 164L38 158L32 164L26 158L20 164L14 158L8 164L2 158Z"
    pin = gw.R(21, 31, 10, 18, gw.WOOD, ink, 1.5, rx=2) + gw.P("M26 34v11", "none", gw.WOOD_DD, 1.5)
    sprite("UI", "ticket_paper", gw.P("M26 0V42", "none", ink, 1.5) + gw.P(paper, "#fffaf0", ink, 2) + pin, 52, 168, pad=2)
    guest = (gw.P("M26 0V42", "none", ink, 1.5) + gw.P(paper, "#fffaf0", red, 2.5) + pin
             + gw.C(44, 44, 9, gw.YEL, ink, 1.5) + gw.G(37.5, 37.5, 0.54, gw.P(gw.HEART, "#d6402f")))
    sprite("UI", "ticket_paper_guest", guest, 52, 168, pad=2)
    sprite("UI", "count_badge", gw.C(9, 9, 7.5, gw.YEL, ink, 1.5), 18, 18, pad=2, scale=8)
    sprite("UI", "timer_track", gw.timer_ring(12, 12, 0), 24, 24, pad=2, scale=8)
    sprite("UI", "timer_done", gw.timer_ring(12, 12, 1.0), 24, 24, pad=2, scale=8)
    from_svg_element("UI", "icon_coin", gw.coin_svg(20), 160)
    from_svg_element("UI", "icon_heart", gw.heart_svg(24), 192)
    from_svg_element("UI", "icon_star", gw.star_svg(40), 240)
    from_svg_element("UI", "icon_star_empty", gw.star_svg(40, "#efe4cc"), 240)
    from_svg_element("UI", "icon_hourglass", gw.hourglass_svg(24), 192)
    sprite("UI", "icon_pause", gw.P("M5 3v12M13 3v12", "none", ink, 4), 18, 18, pad=3, scale=8)

    # ---- backgrounds: two full-screen layers; the customers and the cook go between them
    W, H = 844, 390
    marks = [(x + lw * s / 2, lw * s * 0.42) for label, spr, lw, lh, x, s in cook[6:]]
    render("Backgrounds", "play_wall", gw.play_wall(W), f"0 0 {W} {H}", W * SCALE, H * SCALE)
    render("Backgrounds", "play_front", gw.play2_front(marks, W), f"0 0 {W} {H}", W * SCALE, H * SCALE)
    for nm, order in (("play_wall", "behind the customers"),
                      ("play_front", "in front of the customers, behind the stations: the cart's top board, painted back board and zinc worktop")):
        MANIFEST["sprites"].append({"file": f"Backgrounds/{nm}.png", "designW": W, "designH": H, "pad": 0, "scale": SCALE, "layer": order})

    # ---- characters: the cook's cut-outs as supplied, and the customer cast
    cook_dir = os.path.join(ART, "Characters", "AmIbrahim")
    os.makedirs(cook_dir, exist_ok=True)
    for src, dst in (("am2-stand", "am_ibrahim_stand"), ("am2-walk", "am_ibrahim_walk"), ("am2-point", "am_ibrahim_point"),
                     ("am2-carry", "am_ibrahim_carry"), ("am2-cheer", "am_ibrahim_cheer"), ("am2-avatar", "am_ibrahim_avatar")):
        shutil.copyfile(os.path.join(COOK_DIR, src + ".png"), os.path.join(cook_dir, dst + ".png"))
        MANIFEST["sprites"].append({"file": f"Characters/AmIbrahim/{dst}.png", "source": "supplied character sheet"})
    cust = os.path.join(ART, "Characters", "Customers")
    os.makedirs(cust, exist_ok=True)
    for fn in sorted(os.listdir(CUST_DIR)):
        if fn.startswith("zaboun-") and fn.endswith(".png"):
            dst = "customer_" + fn[len("zaboun-"):]
            shutil.copyfile(os.path.join(CUST_DIR, fn), os.path.join(cust, dst))
            MANIFEST["sprites"].append({"file": f"Characters/Customers/{dst}", "designW": 170, "designH": 330, "pad": 0, "scale": 3,
                                        "pivot": "bottom centre; feet at y=322 of 330"})
    with open(os.path.join(ART, "art-manifest.json"), "w", encoding="utf-8") as fh:
        json.dump(MANIFEST, fh, ensure_ascii=False, indent=1)
    print("sprites:", len(MANIFEST["sprites"]))
    if SKIPPED:
        print("skipped (gen_wide2.py is not in the repository): " + ", ".join(SKIPPED))
        print("  the game reads Dishes/later_cheese_tomato.png for the cheese station and Dishes/later_tea.png for the",
              "tea glass, so copy those two from the committed art rather than deleting them")


if __name__ == "__main__":
    main()
