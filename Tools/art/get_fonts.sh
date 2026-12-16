#!/bin/sh
# Downloads the two Arabic faces the text and UI scripts draw with, into Tools/art/fonts (git-ignored).
# Lalezar draws the display words, Baloo Bhaijaan 2 at weight 800 the body lines. Both are OFL, free to use.
# Run once on a machine that will re-draw art:  sh Tools/art/get_fonts.sh
set -eu
here=$(cd "$(dirname "$0")" && pwd)
out="$here/fonts"
mkdir -p "$out"
base=https://github.com/google/fonts/raw/main/ofl
curl -sSL -o "$out/lalezar-arabic-400.ttf" "$base/lalezar/Lalezar-Regular.ttf"
curl -sSL -o "$out/bb2-var.ttf" "$base/baloobhaijaan2/BalooBhaijaan2%5Bwght%5D.ttf"
python3 - "$out" <<'PY'
import os, sys
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
out = sys.argv[1]
f = TTFont(os.path.join(out, 'bb2-var.ttf'))
instantiateVariableFont(f, {'wght': 800}, inplace=True).save(os.path.join(out, 'bb2-arabic-800.ttf'))
os.remove(os.path.join(out, 'bb2-var.ttf'))
print('fonts ready in', out)
PY
