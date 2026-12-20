"""Bake the web game's Egyptian Arabic customer stories using the existing shaped UI font."""
import ast
import sys
import uuid
from pathlib import Path
import gen_text as t

t.OUT = sys.argv[1]
web = Path(sys.argv[2])
friends = (web / 'src/friends.ts').read_text()
stories = ast.literal_eval(friends.split('export const stories=', 1)[1].split('\nexport const visits', 1)[0].strip())
visitors = (web / 'src/specials.ts').read_text().split('export const visitors=', 1)[1].strip()
people = ast.literal_eval(visitors)
t.button('btn_friends', 'حكايات الزباين', w=140, h=36, fill=t.GREEN, size=17)
for i, (name, bio) in enumerate(people):
    t.save(f'friend_name_{i}', t.text_img(name, t.DISPLAY, 24, t.CREAM))
    t.save(f'friend_bio_{i}', t.text_img(bio, t.BODY, 12, t.INK))
    for j, story in enumerate(stories[i]): t.save(f'friend_story_{i}_{j}', t.text_img(story, t.BODY, 12, t.INK))
for j, visits in enumerate((1, 3, 7)):
    t.save(f'friend_locked_{j}', t.text_img(f'الحكاية بتتفتح بعد {visits} زيارات', t.BODY, 12, t.GREY_INK))
for j, rank in enumerate(('لسه هنتقابل', 'معرفة', 'زبون دايم', 'عِشرة')):
    t.save(f'friend_rank_{j}', t.text_img(rank, t.BODY, 13, t.INK))
t.save('friend_visits', t.text_img('الزيارات', t.BODY, 12, t.INK))
folder = Path(t.OUT) / 'Text'
template = (folder / 'btn_coach.png.meta').read_text()
for image in [folder/'btn_friends.png', *folder.glob('friend_*.png')]:
    meta = Path(str(image) + '.meta')
    if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
