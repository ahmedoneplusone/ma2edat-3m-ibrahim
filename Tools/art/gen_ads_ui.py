"""Rewarded-ad pieces: the video badge drawn on reward buttons, and the 'double the coins' button.
Usage: python3 gen_ads_ui.py <Resources/Art dir>"""
import sys
sys.argv[:] = [sys.argv[0], sys.argv[1]]
import gen_ui as u

u.button("btn_double", "ضاعف الفلوس", w=176, colour="green")
# a little TV with a play triangle: says "watch a short video for this"
g, gd = u.grad("#ff6a4d", "#c8321c")
s = (f'<rect x="1.5" y="4.5" width="27" height="20" rx="5" fill="{u.INK}" fill-opacity="0.3"/>'
     f'<rect x="0" y="2" width="27" height="20" rx="5" fill="url(#{g})" stroke="{u.INK}" stroke-width="2"/>'
     f'<path d="M10.5 7.5L18.5 12L10.5 16.5Z" fill="#fff6e0" stroke="{u.INK}" stroke-width="1.2" stroke-linejoin="round"/>'
     f'<path d="M4 6Q4 4.5 6 4.5H20" fill="none" stroke="#fff" stroke-opacity="0.55" stroke-width="1.6" stroke-linecap="round"/>')
u.render("UI/icon_ad", 28, 24, s, gd, pad=3)
