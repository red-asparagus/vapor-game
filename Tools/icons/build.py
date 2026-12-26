"""Render all icons to Assets/Vapor/Art/VaporIcons.png and verify the sheet.

Run through ./build.sh, which sets up the Python packages.
Optional argument: a folder to write contact sheets to.
"""
import io
import os
import sys
from multiprocessing import Pool

import numpy as np
import resvg_py
from PIL import Image
from scipy.ndimage import distance_transform_edt

from draw import finish
from icons import ICONS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "../../Assets/Vapor/Art/VaporIcons.png"))
COLS, ROWS, CELL, SS = 16, 9, 128, 8   # Ui.cs and VaporMap.shader know these numbers
MARGIN, BORDER, OUTLINE = 8, 4, 5
FIT = CELL - 2 * MARGIN - 2 * BORDER - 0.5   # art size, leaving room for the sticker border
PAD = 64                                     # spare room round the measuring pass


def raster(svg):
    png = bytes(resvg_py.svg_to_bytes(svg_string=svg))
    return np.asarray(Image.open(io.BytesIO(png)).convert("RGBA")).astype(np.float64) / 255


def bbox(mask):
    ys, xs = np.where(mask)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def render(icon):
    body, scale = icon(), 0.8
    box = CELL + 2 * PAD

    def measure():
        svg = finish(body, scale, PAD, PAD, OUTLINE, box * 4, box)
        return [v / 4 for v in bbox(raster(svg)[..., 3] > 0.02)]
    for _ in range(4):   # outline width is fixed, so the scale converges in a few steps
        x0, y0, x1, y1 = measure()
        scale *= FIT / max(x1 - x0, y1 - y0)
    x0, y0, x1, y1 = measure()
    tx, ty = PAD + CELL / 2 - (x0 + x1) / 2, PAD + CELL / 2 - (y0 + y1) / 2
    art = raster(finish(body, scale, tx, ty, OUTLINE, CELL * SS, CELL))
    a = art[..., 3:]
    dist = distance_transform_edt(a[..., 0] < 0.5) / SS
    white = np.clip((BORDER - dist) * SS + 0.5, 0, 1)[..., None]
    alpha = a + white * (1 - a)
    pre = art[..., :3] * a + white * (1 - a)

    def down(m):
        return m.reshape(CELL, SS, CELL, SS, -1).mean((1, 3))
    alpha, pre = down(alpha), down(pre)
    rgb = np.where(alpha > 1e-6, pre / np.maximum(alpha, 1e-6), 1.0)
    out = np.round(np.clip(np.concatenate([rgb, alpha], -1), 0, 1) * 255).astype(np.uint8)
    out[out[..., 3] == 0] = (255, 255, 255, 0)   # white under alpha 0: no dark fringe
    return out


def verify(path):
    im = Image.open(path)
    assert im.size == (COLS * CELL, ROWS * CELL) and im.mode == "RGBA", (im.size, im.mode)
    a = np.asarray(im)
    assert a[..., 3].min() == 0 and a[..., 3].max() == 255
    assert (a[a[..., 3] == 0][:, :3] == 255).all(), "transparent pixels must be white"
    margins = []
    for i in range(len(ICONS)):
        y, x = i // COLS * CELL, i % COLS * CELL
        x0, y0, x1, y1 = bbox(a[y:y + CELL, x:x + CELL, 3] > 0)
        m = (x0, y0, CELL - x1, CELL - y1)
        assert min(m) >= MARGIN, (i, m)
        assert abs(m[0] - m[2]) <= 1 and abs(m[1] - m[3]) <= 1, ("off centre", i, m)
        margins.append(min(m))
    edge = a[(a[..., 3] > 0) & (a[..., 3] < 255)][:, :3]
    print(f"OK {path}\n{im.size} {im.mode}, alpha 0-255, {len(margins)} cells centred, clear margin "
          f"{min(margins)}-{max(margins)} px, darkest channel on partly transparent pixels {edge.min()}")


def contact(sheet, folder):
    os.makedirs(folder, exist_ok=True)
    im = Image.fromarray(sheet)
    bgs = ["#2B1B4D", "#FF6B6B", "#3FCF8E", "#FFFFFF", "#2F80ED", "#FFC93C"]
    big = Image.new("RGB", im.size)
    for i in range(COLS * ROWS):
        x, y = i % COLS * CELL, i // COLS * CELL
        big.paste(bgs[(i + i // COLS) % 6], (x, y, x + CELL, y + CELL))
    big.paste(im, (0, 0), im)
    big.save(os.path.join(folder, "contact_128.png"))

    def small(ids, px, zoom, name):
        step, h = px + 6, -(-len(ids) // 10) * (px + 6)
        s = Image.new("RGB", (10 * step, h * 3))
        for b, bg in enumerate((bgs[0], bgs[2], bgs[4])):
            s.paste(bg, (0, b * h, s.width, (b + 1) * h))
            for k, i in enumerate(ids):
                x, y = i % COLS * CELL, i // COLS * CELL
                t = im.crop((x, y, x + CELL, y + CELL)).convert("RGBa").resize((px, px), Image.BOX).convert("RGBA")
                s.paste(t, (k % 10 * step + 3, b * h + k // 10 * step + 3), t)
        s.resize((s.width * zoom, s.height * zoom), Image.NEAREST).save(os.path.join(folder, name))
    small([*range(20), *range(48, 92)], 32, 3, "nouns_32.png")
    small([*range(20, 40), *range(92, 136)], 30, 3, "genres_30.png")


if __name__ == "__main__":
    assert len(ICONS) == 137
    with Pool() as pool:
        cells = pool.map(render, ICONS)
    empty = np.full((CELL, CELL, 4), (255, 255, 255, 0), np.uint8)
    cells += [empty] * (COLS * ROWS - len(cells))
    sheet = np.concatenate([np.concatenate(cells[r * COLS:(r + 1) * COLS], 1) for r in range(ROWS)], 0)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray(sheet).save(OUT, optimize=True)
    verify(OUT)
    if len(sys.argv) > 1:
        contact(sheet, sys.argv[1])
