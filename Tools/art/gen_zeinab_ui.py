"""السيدة زينب pieces: the tea glass (order papers and the glass that flies to the customer), the map title,
the neighbourhood arrows on the level board, and the first tea hint.
Usage: python3 gen_zeinab_ui.py <Resources/Art dir>"""
import sys
art = sys.argv[1]
sys.argv[:] = [sys.argv[0], art]
import gen_ui as u
import gen_text as T
T.OUT = art
INK = u.INK

# an Egyptian tea glass: tapered, amber tea, a mint sprig, on a little saucer
g, gd = u.grad("#e0892a", "#9c4a12")
s = f'<ellipse cx="16" cy="38" rx="15" ry="3.6" fill="{INK}" fill-opacity="0.18"/>'
s += f'<ellipse cx="16" cy="35.5" rx="14" ry="3.6" fill="#e9eef0" stroke="{INK}" stroke-width="1.6"/>'
s += f'<path d="M6 6L9 34H23L26 6Z" fill="#f3f7f8" fill-opacity="0.55" stroke="{INK}" stroke-width="1.8" stroke-linejoin="round"/>'
s += f'<path d="M7 12L9.4 33H22.6L25 12Z" fill="url(#{g})"/>'
s += f'<path d="M7 12H25" stroke="#f6c27a" stroke-width="1.4"/>'
s += f'<path d="M10 14L11.5 31" stroke="#fff" stroke-opacity="0.55" stroke-width="1.6" stroke-linecap="round"/>'
s += f'<path d="M6 6L9 34H23L26 6" fill="none" stroke="{INK}" stroke-width="1.8" stroke-linejoin="round"/>'
s += f'<path d="M19 9q4 -7 9 -6q-2 5 -9 6z" fill="#4f9a3a" stroke="{INK}" stroke-width="1"/>'
s += f'<path d="M19 9q-5 -6 -9 -4q3 4 9 4z" fill="#5fb24a" stroke="{INK}" stroke-width="1"/>'
u.render("Dishes/icon_tea", 32, 40, s, gd, pad=3)

# map title and the neighbourhood arrows
size = 30
for name, txt in (("map_note_zeinab", "السيدة زينب"),):
    tw, th = size * len(txt) * 0.55 + 20, size * 1.5
    u.render("Text/" + name, tw, th, u.label(tw / 2, th * 0.7, txt, size, "#ffd866", sw=size * 0.14), pad=4)
for name, flip in (("hood_next", False), ("hood_prev", True)):
    s, d, bh = u.raised(40, 40, 20, "yellow", depth=3.5)
    pts = "15,11 27,19 15,27" if not flip else "25,11 13,19 25,27"
    s += f'<polygon points="{pts}" fill="#fff6e0" stroke="{INK}" stroke-width="2.4" stroke-linejoin="round"/>'
    u.render("Text/" + name, 40, 40, s, d)

T.save("hint_25", T.text_img("فيه زباين عايزين شاي\nدوس على البرّاد يصبّ كوباية لأول واحد مستني", T.BODY, 15, T.INK))
T.save("hood_unlocked", T.text_img("حي جديد اتفتح: السيدة زينب", T.DISPLAY, 18, (0x1F, 0x6B, 0x3A, 255)))
print("zeinab ui written")
