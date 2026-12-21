"""Convert the approved web game's sound effects for Unity without changing their timing or pitch."""
from pathlib import Path
import re
import subprocess
import sys
import uuid

source = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('/workspace/game/public/audio')
out = Path('Assets/_Game/Resources/Audio/Sfx')
out.mkdir(parents=True, exist_ok=True)
keys = ('step0', 'step1', 'step2', 'scoop', 'serve', 'place', 'burnt', 'button', 'coin',
        'ready', 'lose', 'win', 'unlock', 'trash', 'wrong', 'tick', 'cut', 'combo_3',
        'fry_loop', 'boil', 'kettle', 'oil', 'breadSnap', 'leaf', 'slice', 'squeeze', 'crisp', 'pour', 'glass')
template = subprocess.check_output(['git', 'show', 'HEAD:Assets/_Game/Resources/Audio/Sfx/scoop.ogg.meta'], text=True)
for key in keys:
    src, dst = source / (key + '.m4a'), out / (key + '.ogg')
    if not src.is_file(): raise FileNotFoundError(src)
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', '-i', str(src), '-c:a', 'libvorbis', '-q:a', '5', str(dst)], check=True)
    meta = dst.with_suffix('.ogg.meta')
    if not meta.exists():
        try:
            existing = subprocess.check_output(['git', 'show', 'HEAD:' + str(meta)], stderr=subprocess.DEVNULL)
            meta.write_bytes(existing)
        except subprocess.CalledProcessError:
            meta.write_text(re.sub(r'guid: [0-9a-f]+', 'guid: ' + uuid.uuid4().hex, template))
print(f'Imported {len(keys)} web sound effects')
