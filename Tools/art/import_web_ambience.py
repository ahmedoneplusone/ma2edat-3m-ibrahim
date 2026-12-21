"""Convert the web game's credited Cairo street recordings for Unity streaming."""
from pathlib import Path
import re
import subprocess
import sys
import uuid

source = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('/workspace/game/public/audio')
out = Path('Assets/_Game/Resources/Audio/Ambience')
out.mkdir(parents=True, exist_ok=True)
template = subprocess.check_output(['git', 'show', 'HEAD:Assets/_Game/Resources/Audio/Ambience/street.ogg.meta'], text=True)
for key in ('khan', 'garden'):
    src, dst = source / (key + '.m4a'), out / (key + '.ogg')
    if not src.is_file(): raise FileNotFoundError(src)
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', '-i', str(src), '-af', 'asetpts=N/SR/TB',
                    '-c:a', 'libvorbis', '-q:a', '5', str(dst)], check=True)
    meta = dst.with_suffix('.ogg.meta')
    if not meta.exists(): meta.write_text(re.sub(r'guid: [0-9a-f]+', 'guid: ' + uuid.uuid4().hex, template))
print('Imported two Cairo ambience recordings with streaming settings')
