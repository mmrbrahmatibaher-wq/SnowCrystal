import sys
from PIL import Image
# usage: pv.py out.png scale in1.png in2.png ...
out, sc, ins = sys.argv[1], float(sys.argv[2]), sys.argv[3:]
ims = [Image.open(p).convert('RGBA') for p in ins]
ims = [im.resize((max(1,int(im.width*sc)), max(1,int(im.height*sc))), Image.LANCZOS) for im in ims]
W = sum(i.width for i in ims) + 20*(len(ims)+1); H = max(i.height for i in ims) + 40
bg = Image.new('RGBA', (W, H))
for y in range(H):
    t = y / H; c = (int(40+60*t), int(60+80*t), int(110+90*t), 255)
    bg.paste(c, (0, y, W, y+1))
x = 20
for im in ims:
    bg.alpha_composite(im, (x, 20)); x += im.width + 20
bg.convert('RGB').save(out)
