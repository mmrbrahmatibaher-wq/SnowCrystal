#!/usr/bin/env python3
"""v3 promo: ONE continuous real screen recording (60 fps x11grab of `SnowCrystal.exe --demo` under Wine+picom).
No crops, captions or montage. Capture glitch frames (rare 1-frame compositor flashes) are DROPPED, never patched:
the 60 fps source is resampled to 30 fps by taking whichever of the two source frames in each slot is clean.
usage: cut_v3.py raw.mkv start_s dur_s out.mp4"""
import sys, subprocess, cv2, numpy as np
src, start, dur, out = sys.argv[1], float(sys.argv[2]), float(sys.argv[3]), sys.argv[4]
MUSIC = '/workspace/deskfx/src/Barfi/Assets/Music/all-i-want.mp3'
c = cv2.VideoCapture(src); F = []; S = []
while True:
    ok, f = c.read()
    if not ok: break
    F.append(f); S.append(cv2.resize(f, (160, 90), interpolation=cv2.INTER_AREA).astype(np.int16))
n = len(F); dd = lambda a, b: np.abs(S[a] - S[b]).mean()
bad = set()
for i in range(1, n - 1):
    a, b, ab = dd(i, i - 1), dd(i, i + 1), dd(i - 1, i + 1)
    if a > 1.2 and b > 1.2 and ab < 0.5 * min(a, b): bad.add(i)
# overlay-missing flashes: the layered overlay (snow, trees, plow) is absent for 1-3 captured frames while another window repaints
def strip(f):
    g = cv2.cvtColor(f[560:672], cv2.COLOR_BGR2GRAY); return (g > 150).mean()
ST = np.array([strip(f) for f in F])
for i in range(n):
    nb = np.r_[ST[max(0, i - 12):i], ST[i + 1:min(n, i + 13)]]
    if len(nb) and ST[i] < 0.6 * np.median(nb): bad.add(i)
print('dropped glitch frames:', len(bad))
cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', '1280x720', '-r', '30', '-i', '-',
       '-ss', '69.2', '-i', MUSIC, '-t', str(dur), '-map', '0:v', '-map', '1:a',
       '-af', f'afade=t=in:st=0:d=0.4,afade=t=out:st={dur-1.6}:d=1.6',
       '-c:v', 'libx264', '-preset', 'slow', '-crf', '18', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart', out]
p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
s0 = int(round(start * 60)); last = None; used_bad = 0
for k in range(int(dur * 30)):
    cand = [s0 + 2 * k, s0 + 2 * k + 1]
    good = [i for i in cand if i < n and i not in bad]
    if good: f = F[good[-1]]; last = f
    else:
        j = next((i for i in range(cand[1] + 1, min(n, cand[1] + 16)) if i not in bad), None)   # nearest later clean frame, else hold the last clean one
        f = F[j] if j is not None else last; used_bad += 1
    p.stdin.write(f.tobytes())
p.stdin.close(); p.wait(); print('slots with no clean source frame (repeated previous):', used_bad)
