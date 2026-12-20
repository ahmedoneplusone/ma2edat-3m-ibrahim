"""Generate only the egg/falafel upgrade text for the parity migration."""
import sys
import uuid
from pathlib import Path
import gen_text as t

t.OUT = sys.argv[1]
labels = {
 'up_egg': ('حلّة البيض', ['٣ بيضات بدل ٢', '٤ بيضات بدل ٣', 'السلق أسرع']),
 'up_falafel': ('طاسة الطعمية', ['٣ حصص بدل ٢', '٤ حصص بدل ٣', 'القلي أسرع']),
}
folder = Path(t.OUT) / 'Text'
template = (folder/'btn_coach.png.meta').read_text()
for key, (title, desc) in labels.items():
    t.save(key+'_title', t.text_img(title, t.DISPLAY, 17, t.RED))
    for i, text in enumerate(desc): t.save(f'{key}_desc_{i}', t.text_img(text, t.BODY, 11.5, t.INK))
    for name in [key+'_title']+[f'{key}_desc_{i}' for i in range(len(desc))]:
        meta=folder/(name+'.png.meta')
        if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
