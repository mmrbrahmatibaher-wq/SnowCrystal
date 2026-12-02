"""Cuts the user's own reference images (refs/) out of their white backgrounds. Pixels of the subject are kept as-is;
only the background is made transparent (flood fill from the border + 1px feathered edge with colour decontamination)."""
import os, numpy as np
from PIL import Image
from scipy import ndimage as ndi
R = '/workspace/deskfx/refs'; OUT = '/workspace/deskfx-r11'

def matte(rgb, thr=236):
    a = rgb.astype(np.int16)
    white = a.min(axis=2) >= thr
    # thin gaps in the outline must not let the background leak into white parts of the subject: close them first
    lab, n = ndi.label(ndi.binary_erosion(white, iterations=3, border_value=1))
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = ndi.binary_dilation(np.isin(lab, list(border)), iterations=3) & white
    subj = ~bg
    subj = ndi.binary_opening(subj, iterations=1) | ndi.binary_erosion(subj, iterations=2)   # drop jpeg specks
    lab2, n2 = ndi.label(subj)
    if n2:
        sizes = ndi.sum(subj, lab2, range(1, n2 + 1)); keep = [i + 1 for i, s in enumerate(sizes) if s >= 40]
        subj = np.isin(lab2, keep)
    subj = ndi.binary_fill_holes(subj) | subj
    alpha = ndi.gaussian_filter(subj.astype(np.float32), 0.7)
    alpha = np.clip((alpha - 0.15) / 0.7, 0, 1) * (ndi.binary_dilation(subj, iterations=1))
    # colour of fringe pixels comes from the nearest solid interior pixel (no white halo)
    core = ndi.binary_erosion(subj, iterations=1)
    idx = ndi.distance_transform_edt(~core, return_distances=False, return_indices=True)
    col = rgb[idx[0], idx[1]]
    col = np.where(core[..., None], rgb, col)
    out = np.dstack([col, (alpha * 255).astype(np.uint8)])
    return Image.fromarray(out.astype(np.uint8), 'RGBA')

def crop(im, pad=0):
    bb = im.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    return im.crop(bb)

def main():
    santa = crop(matte(np.array(Image.open(f'{R}/santa.jpg').convert('RGB'))))
    santa.save(f'{OUT}/santa_cut.png')
    pg = matte(np.array(Image.open(f'{R}/penguins.jpg').convert('RGB')))
    a = np.array(pg.getchannel('A')) > 20
    lab, n = ndi.label(ndi.binary_dilation(a, iterations=4))
    comps = []
    for i in range(1, n + 1):
        m = (lab == i) & a
        if m.sum() < 400: continue
        ys, xs = np.where(m); comps.append((xs.min(), i, m))
    comps.sort(key=lambda t: t[0])
    print('penguin components', len(comps), [int(c[2].sum()) for c in comps])
    for name, (_, _, m) in zip(('stand', 'dive', 'slide'), comps):
        arr = np.array(pg).copy(); arr[..., 3] = np.where(ndi.binary_dilation(m, iterations=1), arr[..., 3], 0)
        crop(Image.fromarray(arr, 'RGBA')).save(f'{OUT}/peng_{name}.png')
    plow = Image.open(f'{R}/snowplow.png').convert('RGBA'); crop(plow).save(f'{OUT}/plow_cut.png')
    # icon: make the corners outside the rounded square transparent, pad to a square canvas
    ic = np.array(Image.open(f'{R}/icon.jpg').convert('RGB'))
    white = ic.min(axis=2) >= 245
    lab, _ = ndi.label(white)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    alpha = np.clip(1 - ndi.gaussian_filter(bg.astype(np.float32), 0.7) * 1.15, 0, 1)
    alpha = np.where(bg, 0, np.maximum(alpha, 0)); alpha = np.where(ndi.binary_dilation(bg, iterations=2) & ~bg, alpha, 1.0)
    core = ~ndi.binary_dilation(bg, iterations=2)
    idx = ndi.distance_transform_edt(~core, return_distances=False, return_indices=True)
    col = np.where(core[..., None], ic, ic[idx[0], idx[1]])
    im = Image.fromarray(np.dstack([col, (alpha * 255).astype(np.uint8)]).astype(np.uint8), 'RGBA')
    side = max(im.size); sq = Image.new('RGBA', (side, side)); sq.paste(im, ((side - im.width) // 2, (side - im.height) // 2))
    sq.save(f'{OUT}/icon_cut.png')
    print('santa', santa.size, 'plow', crop(plow).size, 'icon', sq.size)
main()
