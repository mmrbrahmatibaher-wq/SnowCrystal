"""WinTool icon: the four-pane Windows logo in white on transparent, with a soft dark outline so it
stays visible on light taskbars. Writes wintool.ico (16..256, PNG entries) and wintool.png."""
import io, struct, sys
from PIL import Image, ImageDraw, ImageFilter

def frame(n):
    S = n * 8                                   # supersample
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    pad = S * (0.10 if n >= 32 else 0.06)
    gap = S * (0.06 if n >= 32 else 0.085)
    w = (S - 2 * pad - gap) / 2
    m = Image.new('L', (S, S), 0); d = ImageDraw.Draw(m)
    for ix in range(2):
        for iy in range(2):
            x0 = pad + ix * (w + gap); y0 = pad + iy * (w + gap)
            d.rectangle([x0, y0, x0 + w, y0 + w], fill=255)
    # dark outline / shadow (stronger at small sizes)
    ow = max(1, int(S * (0.045 if n <= 24 else 0.03)))
    if n <= 32:
        edge = m.filter(ImageFilter.MaxFilter(ow * 2 + 1)).filter(ImageFilter.GaussianBlur(ow * 0.6))
        a_edge = edge.point(lambda v: int(v * 0.75))
    else:   # big sizes: just a soft drop shadow
        edge = m.filter(ImageFilter.GaussianBlur(S * 0.02))
        a_edge = edge.point(lambda v: int(v * 0.35))
    im.paste(Image.new('RGBA', (S, S), (20, 24, 32, 255)), (0, 0), a_edge)
    im.paste(Image.new('RGBA', (S, S), (255, 255, 255, 255)), (0, 0), m)
    return im.resize((n, n), Image.LANCZOS)

sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
frames = [frame(n) for n in sizes]
blobs = []
for f in frames:
    b = io.BytesIO(); f.save(b, 'PNG'); blobs.append(b.getvalue())
out = io.BytesIO()
out.write(struct.pack('<HHH', 0, 1, len(sizes)))
off = 6 + 16 * len(sizes)
for n, b in zip(sizes, blobs):
    out.write(struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(b), off)); off += len(b)
for b in blobs: out.write(b)
open(sys.argv[1] + '/wintool.ico', 'wb').write(out.getvalue())
frames[-1].save(sys.argv[1] + '/wintool.png')
# preview sheet on light and dark taskbar colours
sheet = Image.new('RGBA', (760, 300), (0, 0, 0, 0))
for row, bg in enumerate([(243, 243, 243, 255), (32, 32, 32, 255)]):
    ImageDraw.Draw(sheet).rectangle([0, row * 150, 760, row * 150 + 150], fill=bg)
    x = 12
    for f in frames:
        g = f if f.width <= 128 else f.resize((128, 128), Image.LANCZOS)
        sheet.alpha_composite(g, (x, row * 150 + 75 - g.height // 2))
        x += g.width + 12
if len(sys.argv) > 2: sheet.save(sys.argv[2])
