#!/usr/bin/env python3
"""Cuts the real Wine screen recording of `SnowCrystal.exe --demo` into docs/promo.mp4.
Only edits: trim, fade in/out, music track. Frames where the X compositor dropped the overlay for a single
capture (an Xvfb/picom capture glitch, see cov check) are replaced by the previous captured frame."""
import sys, subprocess, numpy as np, cv2
src, wall, out, t0, dur = sys.argv[1], sys.argv[2], sys.argv[3], float(sys.argv[4]), float(sys.argv[5])
music = '/workspace/deskfx/src/Barfi/Assets/Music/all-i-want.mp3'
W, H, FPS = 1280, 720, 30
w = cv2.imread(wall).astype(np.int16)
cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
       '-ss', '45', '-t', str(dur), '-i', music, '-map', '0:v', '-map', '1:a',
       '-vf', f'fade=t=in:st=0:d=0.6,fade=t=out:st={dur-0.8}:d=0.8',
       '-af', f'afade=t=in:st=0:d=1.5,afade=t=out:st={dur-2.2}:d=2.2',
       '-c:v', 'libx264', '-preset', 'slow', '-crf', '20', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart', '-shortest', out]
p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
def frames():
    c = cv2.VideoCapture(src); c.set(cv2.CAP_PROP_POS_FRAMES, int(t0 * FPS))
    for i in range(int(dur * FPS)):
        ok, f = c.read()
        if not ok: return
        yield f
covs = [(np.abs(f[60:660].astype(np.int16) - w[60:660]).max(axis=2) > 40).mean() for f in frames()]
n = len(covs)
# a capture glitch is a short dip (<= 3 frames) well below the frames on BOTH sides
bad = set(i for i in range(n) if covs[i] < 0.45 * max(covs[max(0, i - 3):i] or [0]) and covs[i] < 0.45 * max(covs[i + 1:i + 4] or [0]))
prev = None; fixed = []
for i, f in enumerate(frames()):
    if i in bad and prev is not None: fixed.append(i); f = prev
    else: prev = f
    p.stdin.write(f.tobytes())
p.stdin.close(); p.wait()
print('glitch frames replaced:', len(fixed), fixed)
