"""Fail the build if an artwork PNG is an unexpanded Git LFS pointer or another non-PNG file."""
import sys
from pathlib import Path

root = Path(sys.argv[1])
if not root.is_dir():
    raise SystemExit(f'Artwork directory is missing: {root}')
invalid = []
images = list(root.rglob('*.png'))
if not images:
    raise SystemExit(f'No PNG artwork found under {root}')
for path in images:
    with path.open('rb') as image:
        if image.read(8) != b'\x89PNG\r\n\x1a\n':
            invalid.append(path)
if invalid:
    for path in invalid[:30]:
        print(f'::error file={path}::Not a PNG; check that Git LFS downloaded the artwork')
    raise SystemExit(f'{len(invalid)} artwork PNG files could not be imported')
print(f'Artwork check passed: {len(images)} PNG files have valid signatures.')
