#!/usr/bin/env python3
"""Edits the real Wine screen capture of `SnowCrystal.exe --demo` into an Instagram-style reel (9:16) and a 16:9 cut.
Only screen capture is used: each scene is a static crop of the captured screen (no camera moves), with a caption
bubble on top, and an end card. Soundtrack: All I Want for Christmas Is You (from its beat drop).
usage: reel.py raw.mp4 offset_seconds outdir"""
import sys, subprocess, numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont
src, off, outdir = sys.argv[1], float(sys.argv[2]), sys.argv[3]
FPS = 30
MUSIC = '/workspace/deskfx/src/Barfi/Assets/Music/all-i-want.mp3'
ICON = '/workspace/deskfx/src/Barfi/Assets/snowcrystal.png'
SERIF = '/usr/share/fonts/truetype/sand-box/google/DM Serif Display/DMSerifDisplay-Regular.ttf'
SANS = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
EMOJI = '/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf'
# (duration, demo time at scene start, crop x,y,w,h on the 1280x720 capture or None = full screen, caption, emoji)
SCENES = [l for l in eval(open(sys.argv[4]).read())] if len(sys.argv) > 4 else []

cap = cv2.VideoCapture(src)
NF = int(cap.get(cv2.CAP_PROP_FRAME_COUNT))
frames = []
while True:
    ok, f = cap.read()
    if not ok: break
    frames.append(f)
# capture glitch filter: a 1-2 frame flash where a layered window is missing in the grab is replaced by the previous frame
small = [cv2.resize(f, (160, 90), interpolation=cv2.INTER_AREA).astype(np.int16) for f in frames]
fixed = 0
for i in range(1, len(frames) - 2):
    d = lambda a, b: np.abs(small[a] - small[b]).mean()
    for k in (1, 2):
        if i + k < len(frames) and d(i, i - 1) > 2.5 and d(i + k, i - 1) < d(i, i - 1) / 3:
            for j in range(i, i + k): frames[j] = frames[i - 1]; small[j] = small[i - 1]
            fixed += k; break
print('glitch frames replaced', fixed)
def frame_at(t):
    return frames[max(0, min(len(frames) - 1, int(round((t + off) * FPS))))]

def emoji_img(ch, size):
    f = ImageFont.truetype(EMOJI, 109)
    im = Image.new('RGBA', (136, 128), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((0, 0), ch, font=f, embedded_color=True)
    im = im.crop(im.getbbox())
    return im.resize((int(im.width * size / im.height), size), Image.LANCZOS)

def bubble(text, emo, maxw, fs):
    font = ImageFont.truetype(SERIF, fs)
    words, lines, cur = text.split(), [], ''
    for w in words:
        t = (cur + ' ' + w).strip()
        if font.getlength(t) > maxw - 2 * fs and cur: lines.append(cur); cur = w
        else: cur = t
    lines.append(cur)
    lh = int(fs * 1.18)
    ew = int(fs * 1.05) if emo else 0
    tw = max(font.getlength(l) for l in lines) + (ew + fs * 0.25 if emo else 0)
    W, H = int(tw + fs * 1.4), int(lh * len(lines) + fs * 0.8)
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 0, W - 1, H - 1), radius=int(fs * 0.55), fill=(255, 255, 255, 245))
    y = int(fs * 0.32)
    for i, l in enumerate(lines):
        lw = font.getlength(l) + (ew + fs * 0.25 if emo and i == len(lines) - 1 else 0)
        x = (W - lw) / 2
        d.text((x, y), l, font=font, fill=(22, 22, 28))
        if emo and i == len(lines) - 1:
            e = emoji_img(emo, int(fs * 0.95)); im.alpha_composite(e, (int(x + font.getlength(l) + fs * 0.25), int(y + fs * 0.12)))
        y += lh
    return im

def paste(base_bgr, rgba, x, y):
    a = np.asarray(rgba).astype(np.float32)
    h, w = a.shape[:2]
    roi = base_bgr[y:y + h, x:x + w].astype(np.float32)
    al = a[..., 3:4] / 255
    roi = roi * (1 - al) + a[..., 2::-1] * al
    base_bgr[y:y + h, x:x + w] = roi.astype(np.uint8)

def render(W, H, out, vertical):
    cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
           '-ss', '69.0', '-i', MUSIC, '-map', '0:v', '-map', '1:a', '-shortest',
           '-c:v', 'libx264', '-preset', 'medium', '-crf', '19', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart']
    total = sum(s[0] for s in SCENES) + 1.6
    cmd[cmd.index('-shortest'):cmd.index('-shortest') + 1] = ['-t', f'{total:.2f}', '-af', f'afade=t=in:st=0:d=0.3,afade=t=out:st={total - 1.3:.2f}:d=1.3']
    p = subprocess.Popen(cmd + [out], stdin=subprocess.PIPE)
    cache = {}
    for (dur, t0, crop, cap_, emo) in SCENES:
        key = (cap_, emo)
        if key not in cache: cache[key] = bubble(cap_, emo, int(W * 0.86), 66 if vertical else 50)
        b = cache[key]
        for i in range(int(round(dur * FPS))):
            f = frame_at(t0 + i / FPS)
            out_f = compose(f, crop, W, H, vertical)
            by = int(H * 0.13) if vertical else 34
            paste(out_f, b, (W - b.width) // 2, by)
            p.stdin.write(out_f.tobytes())
    # end card over the last captured frame
    t_end = SCENES[-1][1] + SCENES[-1][0]
    icon = Image.open(ICON).convert('RGBA'); isz = int(min(W, H) * 0.24); icon = icon.resize((isz, isz), Image.LANCZOS)
    t1 = ImageFont.truetype(SERIF, int(min(W, H) * 0.11)); t2 = ImageFont.truetype(SANS, int(min(W, H) * 0.038))
    card = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(card)
    cy = H // 2 - isz
    card.alpha_composite(icon, ((W - isz) // 2, cy))
    for txt, font, yy, col in [('Snow Crystal', t1, cy + isz + 20, (255, 255, 255)), ('for Windows  ·  free on GitHub', t2, cy + isz + 20 + int(min(W, H) * 0.14), (220, 232, 255))]:
        d.text(((W - font.getlength(txt)) / 2, yy), txt, font=font, fill=col)
    n = int(1.6 * FPS)
    for i in range(n):
        f = frame_at(t_end + i / FPS)
        bg = cv2.GaussianBlur(cv2.resize(cover(f, W, H), (W, H)), (0, 0), 18)
        k = min(1, i / 8)
        bg = (bg * (1 - 0.45 * k)).astype(np.uint8)
        c = card.copy(); c.putalpha(c.getchannel('A').point(lambda v: int(v * k)))
        paste(bg, c, 0, 0)
        p.stdin.write(bg.tobytes())
    p.stdin.close(); p.wait()

def cover(f, W, H):
    h, w = f.shape[:2]; s = max(W / w, H / h)
    r = cv2.resize(f, (int(w * s) + 1, int(h * s) + 1), interpolation=cv2.INTER_AREA)
    y, x = (r.shape[0] - H) // 2, (r.shape[1] - W) // 2
    return r[y:y + H, x:x + W]

def compose(f, crop, W, H, vertical):
    if not vertical:
        r = cv2.resize(f, (W, H), interpolation=cv2.INTER_CUBIC)
        return r
    bg = cv2.GaussianBlur(cover(f, W // 4, H // 4), (0, 0), 6)
    bg = (cv2.resize(bg, (W, H)) * 0.55).astype(np.uint8)
    x, y, w, h = crop if crop else (0, 0, f.shape[1], f.shape[0])
    c = f[y:y + h, x:x + w]
    s = W / w
    if h * s > H * 0.62: s = H * 0.62 / h
    c = cv2.resize(c, (int(w * s), int(h * s)), interpolation=cv2.INTER_CUBIC if s > 1 else cv2.INTER_AREA)
    ox, oy = (W - c.shape[1]) // 2, int(H * 0.56 - c.shape[0] / 2)
    bg[oy:oy + c.shape[0], ox:ox + c.shape[1]] = c
    return bg

render(1080, 1920, outdir + '/promo-reel.mp4', True)
render(1920, 1080, outdir + '/promo-16x9.mp4', False)
print('ok')
