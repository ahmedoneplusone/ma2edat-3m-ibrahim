"""Trim captured recipe labels to their visible pixels, keeping their metadata and GUIDs."""
from pathlib import Path
import sys
from PIL import Image

root = Path(sys.argv[1])
for pattern in ('book-name-*.png', 'book-note-*.png', 'book-rank-*.png', 'book-arrow.png'):
    for path in root.glob(pattern):
        with Image.open(path) as source:
            image = source.convert('RGBA')
        bounds = image.getchannel('A').getbbox()
        if not bounds:
            raise ValueError(f'Empty captured artwork: {path}')
        image.crop(bounds).save(path, optimize=True)
