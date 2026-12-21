"""Convert the two user-approved web tracks to streamed Unity music clips."""
from pathlib import Path
import re
import subprocess
import sys
import uuid

source = Path(sys.argv[1]) if len(sys.argv) > 1 else Path('/workspace/game/public/audio')
out = Path('Assets/_Game/Resources/Audio/Music')
out.mkdir(parents=True, exist_ok=True)
template = subprocess.check_output(['git', 'show', 'HEAD:Assets/_Game/Resources/Audio/Music/bayati1.ogg.meta'], text=True)
for key in ('bayati1', 'bayati2'):
    src, dst = source / (key + '.m4a'), out / (key + '.ogg')
    if not src.is_file(): raise FileNotFoundError(src)
    # Rebuild timestamps from decoded samples; the source container can have small timestamp discontinuities.
    subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-y', '-i', str(src), '-af', 'asetpts=N/SR/TB',
                    '-c:a', 'libvorbis', '-q:a', '5', str(dst)], check=True)
    meta = dst.with_suffix('.ogg.meta')
    if not meta.exists(): meta.write_text(re.sub(r'guid: [0-9a-f]+', 'guid: ' + uuid.uuid4().hex, template))
print('Imported the two web tracks with streaming audio settings')
