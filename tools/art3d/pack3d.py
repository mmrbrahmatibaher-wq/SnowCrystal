"""Packs the Blender renders (default dir /workspace/deskfx-r3d) into src/Barfi.Core/Assets/art.pak.z and writes the
vacuum/closet icons. Each render is SS x the authored 2x-DIP size and gets downsampled here (premultiplied Lanczos).
Run: python3 tools/art3d/pack3d.py [render_dir]"""
import os, sys, struct, zlib
from PIL import Image
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = sys.argv[1] if len(sys.argv) > 1 else '/workspace/deskfx-r3d'

import os
team_n = 16 if os.path.exists(os.path.join(SRC, 'team_15.png')) else 8
peng_n = 16 if os.path.exists(os.path.join(SRC, 'penguin_15.png')) else 8
tree_n = sum(1 for i in range(16) if os.path.exists(os.path.join(SRC, f'tree_{i}.png')))
slide_n = sum(1 for i in range(16) if os.path.exists(os.path.join(SRC, f'penguin_slide_{i}.png')))
slides = ([('penguin_dive', 72, 56)] if os.path.exists(os.path.join(SRC, 'penguin_dive.png')) else []) + ([(f'penguin_slide_{i}', 72, 50) for i in range(slide_n)] if slide_n
          else ([('penguin_slide', 64, 46)] if os.path.exists(os.path.join(SRC, 'penguin_slide.png')) else []))
plows = [(f'plow_{i}', 170, 100) for i in range(8) if os.path.exists(os.path.join(SRC, f'plow_{i}.png'))]
RAW = os.path.exists(os.path.join(SRC, 'santa_cut.png'))   # round 11: user's own art, stored 1:1 (no shadow catcher, no resize)
orns = [(n, w, h) for n, w, h in (
    ('orn_red', 36, 44), ('orn_gold', 36, 44), ('orn_blue', 36, 44),
    ('orn_sil', 36, 44), ('orn_green', 36, 44), ('orn_star', 56, 56)
) if os.path.exists(os.path.join(SRC, n + '.png'))]
SPRITES = ([(f'team_{i}', 410, 132) for i in range(team_n)] +
           [(f'penguin_{i}', 46, 56) for i in range(peng_n)] + slides +
           [(f'snowball_{i}', 136, 136) for i in range(16)] +
           [(f'sm_head_{k}', 160, 230) for k in ('top', 'red', 'blue', 'green')] +
           [(f'sm_scarf_{k}', 160, 230) for k in ('red', 'blue', 'green')] +
           [('sm_arm', 110, 60), ('sm_coal', 14, 14), ('vacuum_top', 100, 100)] +
           [(f'tree_{i}', 150, 240) for i in range(tree_n)] + plows + orns)


# shadow-catcher sprites: keep only a soft contact shadow ellipse under the subject
CONTACT = {'penguin_': (3, 0.36, 5), 'penguin_slide': (4, 0.42, 5), 'penguin_slide_': (4, 0.42, 5), 'tree_': (6, 0.40, 8), 'plow_': (6, 0.42, 8)}

def contact_shadow(im, name, w, h):
    key = next((k for k in CONTACT if name == k or (k.endswith('_') and name.startswith(k) and not name.endswith('slide'))), None)
    if key is None: return im
    g, rx, ry = CONTACT[key]
    a = np.array(im).astype(np.float32); H_, W_ = a.shape[:2]; k = W_ / w
    yy, xx = np.mgrid[0:H_, 0:W_]
    yg = H_ - g * k; e = ((xx - W_ / 2) / (rx * W_)) ** 2 + ((yy - yg) / (ry * k)) ** 2
    shadow = a[:, :, :3].max(axis=2) <= 4
    keep = np.clip(1.3 - e, 0, 1) ** 1.5
    a[:, :, 3] = np.where(shadow, a[:, :, 3] * keep * 0.85, a[:, :, 3])
    return Image.fromarray(a.astype(np.uint8), 'RGBA')

def load(name, w, h):
    im = Image.open(os.path.join(SRC, name + '.png')).convert('RGBA')
    raw = RAW and name.startswith(('team_', 'penguin_', 'plow_', 'orn_', 'tree_'))
    if not raw: im = contact_shadow(im, name, w, h)
    tw, th = w * 2, h * 2
    if not raw and im.size != (tw, th):
        im = im.convert('RGBa').resize((tw, th), Image.LANCZOS).convert('RGBA')
    a = np.array(im)
    a[a[:, :, 3] < 3] = 0                 # drop render noise in empty space (compresses better, no halos)
    return Image.fromarray(a, 'RGBA')

def main():
    buf = bytearray(b'WTA1') + struct.pack('<i', len(SPRITES))
    for name, w, h in SPRITES:
        im = load(name, w, h)
        n = name.encode(); buf += bytes([len(n)]) + n + struct.pack('<ii', im.width, im.height) + im.tobytes()
    out = os.path.join(ROOT, 'src/Barfi.Core/Assets/art.pak.z')
    open(out, 'wb').write(zlib.compress(bytes(buf), 9))
    print(out, os.path.getsize(out), 'bytes,', len(SPRITES), 'sprites')
    for name in ('vacuum',):
        p = os.path.join(SRC, f'icon_{name}.png')
        if not os.path.exists(p): print('missing', p); continue
        im = Image.open(p).convert('RGBA')
        bb = im.getbbox(); im = im.crop(bb)
        side = max(im.size); sq = Image.new('RGBA', (side, side)); sq.paste(im, ((side - im.width) // 2, (side - im.height) // 2))
        big = sq.convert('RGBa').resize((248, 248), Image.LANCZOS).convert('RGBA')
        canvas = Image.new('RGBA', (256, 256)); canvas.paste(big, (4, 4))
        canvas.save(os.path.join(ROOT, f'src/Barfi/Assets/{name}.png'))
        canvas.save(os.path.join(ROOT, f'src/Barfi/Assets/{name}.ico'), sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)])
        print(name, 'icon ok')

if __name__ == '__main__':
    main()
