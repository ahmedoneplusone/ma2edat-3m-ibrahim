"""The words of «بلّغ عن إعلان» (Game.ShowReport) and the address its mails go to, in gen_kit.py's styles.

The drawing is gen_store.py's own, and so is the font. The address is a picture too, like every word of the menus: after a
change of AdReport.Address, run this again with the new one.
Usage: python3 Tools/art/gen_report.py <baloo-bhaijaan-2 arabic 800 ttf> <latin 800 ttf> [address]
       (the whole font in one file, like Save the Dates' BalooBhaijaan2-ExtraBold.ttf, goes in both places)
"""
import os, sys

src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "gen_store.py"), encoding="utf-8").read()
if sys.argv[1] == sys.argv[2]: src = src.replace("ARABIC = joined(plain(sys.argv[1]), LATIN)", "ARABIC = LATIN")
exec(src[:src.index('\nword("na_title"')])
STYLE["wt"] = (27, (255, 255, 255), (2.2, 0, (0x91, 0x16, 0x08, 255)))

word("t_report", "wt", "بلّغ عن إعلان")
word("b_report", "ws", "بلّغ عن إعلان")
word("rp_1", "h", "شفت إعلان مش مناسب لكل الأعمار أو ضايقك؟")
word("rp_2", "n", "ابعتلنا إيميل وهنراجعه. الرسالة جاهزة وفيها كود الإعلان،")
word("rp_3", "n", "إنت بس اكتب إيه اللي ضايقك فيه")
word("rp_4", "s", "لو إنت صغير، خلّي حد كبير يبعته")
word("b_write", "wb", "اكتب الإيميل")
word("b_copy", "wb", "انسخ البلاغ")
word("rp_copied", "g", "البلاغ اتنسخ، الصقه في أي إيميل")
if len(sys.argv) > 3: word("rp_mail", "n", sys.argv[3])
