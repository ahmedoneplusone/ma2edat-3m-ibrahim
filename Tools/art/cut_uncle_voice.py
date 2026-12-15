#!/usr/bin/env python3
"""Cuts عم إبراهيم's voice lines out of three recorded takes.

Usage:
    python3 cut_uncle_voice.py <short> <medium> <long> [out_dir]

The short take is one "يا والي" on its own. The medium and the long take each carry several lines, and the cut points
below are the moments the speaker stops. The takes are not in the repository (a few MB of audio), so either pass them,
or drop them in Tools/art/in/uncle/ as short.*, medium.* and long.* and run this with no arguments.

Writes <out_dir>/<line>.ogg: 44.1 kHz mono Vorbis, loudness brought to -16 LUFS with a -1.5 dBTP ceiling, ready to copy
into Assets/_Game/Resources/Audio/Voices/Uncle (Sound.cs plays <line>.ogg, or <line>_1.ogg, _2... for several takes).
Needs ffmpeg on the PATH and numpy.
"""
import glob
import os
import subprocess
import sys
import tempfile

import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
IN_DIR = os.path.join(HERE, "in", "uncle")
OUT_DEFAULT = os.path.join(HERE, "out", "uncle")

# Where a line ends inside its take, in seconds: the cut lands on the quietest 20 ms window within +-0.18 s of it.
CUT_MED_YA_WALY = 1.70
CUT_LNG_YA_WALY = 1.68
CUT_MED_KOL_ELNEAM = 3.14
CUT_LNG_KOL_ELNEAM = 2.86


def load(f):
    raw = subprocess.run(['ffmpeg', '-loglevel', 'error', '-i', f, '-af', 'highpass=f=70', '-f', 's16le', '-ac', '1',
                          '-ar', str(SR), '-'], capture_output=True).stdout
    if not raw:
        sys.exit(f"ffmpeg read nothing from {f}: is it an audio file ffmpeg knows?")
    return np.frombuffer(raw, '<i2').astype(float) / 32768


def quiet_point(x, t, span=0.18):
    """the quietest 20 ms window within +-span of t"""
    w = int(0.02 * SR)
    best = None
    for c in range(int((t - span) * SR), int((t + span) * SR), int(0.005 * SR)):
        if c < 0 or c + w > len(x):
            continue
        e = np.mean(x[c:c + w] ** 2)
        if best is None or e < best[0]:
            best = (e, c + w // 2)
    return best[1] / SR


def trim(x, thr_db=-38):
    w = int(0.01 * SR)
    env = np.array([np.sqrt(np.mean(x[i:i + w] ** 2)) for i in range(0, len(x) - w, w)])
    db = 20 * np.log10(env + 1e-9)
    on = np.where(db > thr_db)[0]
    a = max(0, on[0] * w - int(0.03 * SR))
    b = min(len(x), (on[-1] + 1) * w + int(0.08 * SR))
    return x[a:b]


def save(out_dir, tmp_dir, name, x):
    x = trim(x)
    f = int(0.012 * SR)
    x = x.copy()
    x[:f] *= np.linspace(0, 1, f)
    f = int(0.06 * SR)
    x[-f:] *= np.linspace(1, 0, f)
    pcm = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    wav = os.path.join(tmp_dir, name + '.wav')
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 's16le', '-ar', str(SR), '-ac', '1', '-i', '-', wav],
                   input=pcm, check=True)
    # loudness to -16 LUFS (two-pass loudnorm is overkill for 2-8 s clips; one pass with a true-peak ceiling)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', wav, '-af', 'loudnorm=I=-16:TP=-1.5:LRA=11',
                    '-ar', str(SR), '-c:a', 'libvorbis', '-q:a', '6', os.path.join(out_dir, name + '.ogg')], check=True)
    print(name, f"{len(x) / SR:.2f}s")


def find(name):
    """The take: the path given on the command line, or Tools/art/in/uncle/<name>.<anything>."""
    hits = sorted(glob.glob(os.path.join(IN_DIR, name + '.*')))
    if not hits:
        sys.exit(f"no {name} take: pass it on the command line, or put {name}.wav (or .m4a, .mp3...) in {IN_DIR}")
    return hits[0]


def main():
    args = sys.argv[1:]
    if len(args) == 3 or len(args) == 4:
        short_path, med_path, lng_path = args[0], args[1], args[2]
        out_dir = args[3] if len(args) == 4 else OUT_DEFAULT
    elif not args:
        short_path, med_path, lng_path = find('short'), find('medium'), find('long')
        out_dir = OUT_DEFAULT
    else:
        sys.exit(__doc__)

    os.makedirs(out_dir, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp_dir:
        short, med, lng = load(short_path), load(med_path), load(lng_path)
        save(out_dir, tmp_dir, 'ya_waly', short)
        c1 = quiet_point(med, CUT_MED_YA_WALY)
        save(out_dir, tmp_dir, 'ya_waly_1', med[:int(c1 * SR)])
        c2 = quiet_point(lng, CUT_LNG_YA_WALY)
        save(out_dir, tmp_dir, 'ya_waly_2', lng[:int(c2 * SR)])
        c3 = quiet_point(med, CUT_MED_KOL_ELNEAM)
        save(out_dir, tmp_dir, 'kol_elneam', med[:int(c3 * SR)])
        c4 = quiet_point(lng, CUT_LNG_KOL_ELNEAM)
        save(out_dir, tmp_dir, 'kol_elneam_1', lng[:int(c4 * SR)])
        save(out_dir, tmp_dir, 'madad', med)
        save(out_dir, tmp_dir, 'madad_long', lng)
        print('cuts', c1, c2, c3, c4)
    print('written to', out_dir)


if __name__ == '__main__':
    main()
