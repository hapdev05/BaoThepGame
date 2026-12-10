"""Test co dap an: tao pixel art ngau nhien -> lam gia nhu anh AI (phong to KHONG nguyen,
lam nhoe, dat len nen ca-ro ve chet) -> pipeline phai khoi phuc dung tung pixel."""
from __future__ import annotations

import numpy as np
import pytest
from PIL import Image, ImageFilter

from pixelpipe import pixelgrid as pg
from pixelpipe.process import process

PALETTE = np.array([
    (200, 40, 40), (40, 160, 60), (30, 70, 200), (230, 190, 40), (120, 50, 150),
    (20, 20, 30), (240, 120, 30), (60, 200, 210), (150, 90, 40), (250, 240, 220),
], np.uint8)


def make_art(rng, w=40, h=28):
    """Sprite ngau nhien: khoi mau lien (giong pixel art) + vung trong suot o vien."""
    idx = rng.integers(0, len(PALETTE), size=(h // 2 + 1, w // 2 + 1))
    idx = np.kron(idx, np.ones((2, 2), int))[:h, :w]
    noise = rng.random((h, w)) < 0.25                       # chi tiet 1 pixel
    idx[noise] = rng.integers(0, len(PALETTE), noise.sum())
    rgb = PALETTE[idx]
    yy, xx = np.mgrid[:h, :w]
    alpha = (((xx - w / 2) / (w / 2 - 1)) ** 2 + ((yy - h / 2) / (h / 2 - 1)) ** 2) <= 1.0
    return rgb, alpha


def fake_ai_render(rgb, alpha, period, cell=23, levels=(118, 182), margin=40, blur=0.6):
    h, w = alpha.shape
    W, H = int(round(w * period)), int(round(h * period))
    # phong to khong nguyen: moi pixel nguon lay pixel art gan nhat
    xs = np.minimum((np.arange(W) / period).astype(int), w - 1)
    ys = np.minimum((np.arange(H) / period).astype(int), h - 1)
    big = rgb[ys][:, xs]
    big_a = alpha[ys][:, xs]
    CW, CH = W + 2 * margin, H + 2 * margin
    cy, cx = np.mgrid[:CH, :CW]
    chk = np.where(((cx // cell) + (cy // cell)) % 2 == 0, levels[1], levels[0]).astype(np.uint8)
    canvas = np.repeat(chk[..., None], 3, axis=2)
    region = canvas[margin:margin + H, margin:margin + W]
    region[big_a] = big[big_a]
    img = Image.fromarray(canvas).filter(ImageFilter.GaussianBlur(blur))
    out = np.dstack([np.asarray(img), np.full((CH, CW), 255, np.uint8)])
    return out, margin


@pytest.mark.parametrize("seed,period", [(1, 5.7), (2, 4.55), (3, 6.49), (4, 5.73), (5, 3.0)])
def test_checker_pipeline_recovers_pixels(tmp_path, seed, period):
    rng = np.random.default_rng(seed)
    rgb, alpha = make_art(rng)
    src, margin = fake_ai_render(rgb, alpha, period)
    path = tmp_path / "fake.png"
    Image.fromarray(src, "RGBA").save(path)

    res = process(dict(src="fake.png", dst="t.png", role="tiles", mode="checker", native=period), path)
    out = res.image
    # vi tri tuyet doi trong sheet khong quan trong: tim do lech (dy, dx) khop alpha tot nhat
    oh, ow = out.shape[:2]
    pad = 4
    g_a = np.zeros((oh + 2 * pad, ow + 2 * pad), bool)
    best = None
    ys0, xs0 = np.nonzero(alpha)
    ys1, xs1 = np.nonzero(out[..., 3] > 0)
    by, bx = ys1.min() - ys0.min(), xs1.min() - xs0.min()
    th, tw = alpha.shape
    for dy in range(by - 2, by + 3):
        for dx in range(bx - 2, bx + 3):
            if dy < -pad or dx < -pad or dy + th > oh + pad or dx + tw > ow + pad:
                continue
            g = np.zeros_like(g_a)
            g[pad + dy:pad + dy + th, pad + dx:pad + dx + tw] = alpha
            o = np.zeros_like(g_a)
            o[pad:pad + oh, pad:pad + ow] = out[..., 3] > 0
            iou = (g & o).sum() / (g | o).sum()
            if best is None or iou > best[0]:
                best = (iou, dy, dx, g, o)
    iou, dy, dx, g, o = best
    assert iou >= 0.97, f"alpha khop {iou:.1%} ({int((g != o).sum())} px sai)"
    t_rgb = np.zeros(g.shape + (3,), int)
    t_rgb[pad + dy:pad + dy + th, pad + dx:pad + dx + tw] = rgb
    o_rgb = np.zeros(g.shape + (3,), int)
    o_rgb[pad:pad + oh, pad:pad + ow] = out[..., :3]
    both = g & o
    col_ok = (np.abs(o_rgb - t_rgb).max(2)[both] <= 24).mean()
    assert col_ok >= 0.97, f"mau dung {col_ok:.1%}"
    assert set(np.unique(out[..., 3])) <= {0, 255}


def test_snap_lines_follow_drifting_grid():
    """Luoi ve tay bi troi: duong luoi phai bam theo canh that, khong lech tich luy."""
    true = np.cumsum(np.r_[0, np.random.default_rng(0).uniform(5.3, 6.1, 60)]).round().astype(int)
    length = int(true[-1])
    sig = np.zeros(length + 1)
    sig[true[1:-1]] = 10
    lines = pg.snap_lines(sig, 5.7, length)
    hit = np.isin(true[1:-1], lines).mean()
    assert hit >= 0.95, f"chi bat dung {hit:.0%} duong luoi"
