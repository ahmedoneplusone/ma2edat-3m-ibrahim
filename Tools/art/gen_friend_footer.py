"""Bake the friend sheet's closing line: the heart, or how many visits until the next story.

The web writes it as one inline <strong>: '♥ من أهل العربية' once every story is open, and
'فاضل N على الحكاية الجاية' before that. N can only be 1..4 (visits unlock at 1, 3 and 7), so
each of those is its own line with the Latin digit the game uses.
"""
import sys
import uuid
from pathlib import Path
import gen_text as t

t.OUT = sys.argv[1]
t.save('friend_family', t.text_img('♥ من أهل العربية', t.BODY, 12, t.INK))
for n in range(1, 5):
    t.save('friend_left_%d' % n, t.text_img('فاضل %d على الحكاية الجاية' % n, t.BODY, 12, t.INK))
folder = Path(t.OUT) / 'Text'
template = (folder / 'btn_coach.png.meta').read_text()
for name in ['friend_family'] + ['friend_left_%d' % n for n in range(1, 5)]:
    meta = folder / (name + '.png.meta')
    if not meta.exists():
        meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
