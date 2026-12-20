"""Rasterize the cart-finish lamp SVG from the web game's trim() function."""
import sys, uuid
from pathlib import Path
import cairosvg

folder = Path(sys.argv[1])
svg = '''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 40 120"><path d="M20 0V50" stroke="#552411" stroke-width="3"/><path fill="#ffb91b" stroke="#8e3e09" stroke-width="3" d="M20 47L37 65L31 92L20 105L9 92L3 65Z"/><path fill="#fffac0" d="M20 55L28 67L24 88L20 94L16 88L12 67Z"/><path stroke="#92370f" stroke-width="4" d="M3 65H37M8 91H32"/></svg>'''
f = folder / 'Web/cart-finish-lamp.png'
cairosvg.svg2png(bytestring=svg.encode(), write_to=str(f), output_width=160, output_height=480)
meta = Path(str(f) + '.meta')
if not meta.exists():
    template = (folder / 'Text/btn_coach.png.meta').read_text()
    meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
