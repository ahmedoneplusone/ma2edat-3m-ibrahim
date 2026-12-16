"""The order ticket papers and the pause glyph, drawn from the web game's own CSS and inline SVG.

The web's ticket is its .bubble: white paper, a brown rim, a warm shadow inside the bottom edge, and a tail on the
left that points at the customer. The game stacks one dish card down the paper every 46 units with the first at
y 86, so the paper is 92 units tall for one dish and grows by one card for each dish after it.
The pause glyph is the two rounded bars inside the web's round pause button.
Usage: python3 gen_web_tickets.py <Resources/Art dir>
"""
import sys
if len(sys.argv) < 2:
    raise SystemExit("usage: gen_web_tickets.py <Resources/Art dir>")
sys.argv = [sys.argv[0], sys.argv[1]]
import gen_ui as u


def ticket(name, cards, w=106.0, pitch=46.0):
    h = 92.0 + (cards - 1) * pitch
    r = 16.0
    d = ('<linearGradient id="paper" x1="0" y1="0" x2="0" y2="1">'
         '<stop offset="0" stop-color="#ffffff"/><stop offset="1" stop-color="#fff8e1"/></linearGradient>'
         '<linearGradient id="lip" x1="0" y1="0" x2="0" y2="1">'
         '<stop offset="0" stop-color="#f3cd93" stop-opacity="0"/><stop offset="1" stop-color="#f3cd93"/></linearGradient>')
    s = f'<rect x="0" y="0" width="{w}" height="{h}" rx="{r}" fill="#823a14"/>'
    s += f'<rect x="2.4" y="2.4" width="{w - 4.8}" height="{h - 4.8}" rx="{r - 2}" fill="url(#paper)"/>'
    s += (f'<rect x="4" y="{h * 0.70}" width="{w - 8}" height="{h * 0.28}" rx="{r * 0.6}"'
          f' fill="url(#lip)" fill-opacity="0.5"/>')
    ty = h * 0.42
    s += f'<path d="M6 {ty} L-8 {ty + 14} L6 {ty + 28} Z" fill="#823a14"/>'
    s += f'<path d="M7.5 {ty + 2.5} L-4.5 {ty + 14} L7.5 {ty + 25.5} Z" fill="#fffdf0"/>'
    u.render("UI/" + name, w, h, s, d, pad=10)


def pause_glyph():
    body = ('<g fill="#ffffff"><rect x="12" y="8" width="14" height="48" rx="5"/>'
            '<rect x="38" y="8" width="14" height="48" rx="5"/></g>')
    u.render("UI/icon_pause", 64, 64, body, "", pad=2)


def main():
    ticket("bubble_1", 1)
    ticket("bubble_2", 2)
    ticket("bubble_3", 3)
    ticket("bubble", 3)
    pause_glyph()
    print("tickets and pause glyph written")


if __name__ == "__main__":
    main()
