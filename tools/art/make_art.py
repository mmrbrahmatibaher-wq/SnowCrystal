"""Builds src/Barfi.Core/Assets/art.pak.z (all sprites, rasterized at 2x DIP) and the vacuum/closet icons.
Run: python3 tools/art/make_art.py   (needs rsvg-convert and Pillow)"""
import os, struct, zlib, sys
sys.path.insert(0, os.path.dirname(__file__))
import common
from common import render
import santa, penguin, props
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
items = []
def add(name, svg_text):
    im = render(svg_text)
    items.append((name, im))

for f in range(8): add(f'team_{f}', santa.team(f, 8))
for i, fr in enumerate(penguin.FRAMES): add(f'penguin_{i}', penguin.penguin(**fr))
add('penguin_slide', penguin.slide())
add('sm_carrot', props.carrot()); add('sm_tophat', props.tophat()); add('sm_arm', props.arm()); add('sm_coal', props.coal())
for c in ('red', 'blue', 'green'):
    add(f'sm_beanie_{c}', props.beanie(c)); add(f'sm_scarf_{c}', props.scarf(c))
add('vacuum_top', props.vacuum_top())
for k in range(5): add(f'closet_{k}', props.closet(k / 4))

buf = bytearray(b'WTA1') + struct.pack('<i', len(items))
for name, im in items:
    n = name.encode(); buf += bytes([len(n)]) + n + struct.pack('<ii', im.width, im.height) + im.tobytes()
out = os.path.join(ROOT, 'src/Barfi.Core/Assets/art.pak.z')
open(out, 'wb').write(zlib.compress(bytes(buf), 9))
print(out, os.path.getsize(out), 'bytes,', len(items), 'sprites')

# icons (window / tray / settings) for the robot vacuum and the closet
common.RS = 2
for name, f in [('vacuum', props.vacuum_icon), ('closet', props.closet_icon)]:
    big = render(f())                     # 256x256
    big.save(os.path.join(ROOT, f'src/Barfi/Assets/{name}.png'))
    big.save(os.path.join(ROOT, f'src/Barfi/Assets/{name}.ico'), sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)])
    print(name, 'icon ok')
