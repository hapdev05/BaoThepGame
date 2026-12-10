"""Khoi phuc luoi pixel goc cua anh "gia pixel" (pixel art bi phong to khong nguyen + nhoe).

- estimate_period: tim kich thuoc 1 pixel nghe thuat (px anh goc) bang pho tan so cua tin hieu canh.
- snap_lines: dat cac duong luoi theo chu ky, moi duong duoc "hut" vao canh manh nhat gan no
  -> chiu duoc viec luoi bi troi (AI ve khong deu).
- downsample: moi o luoi -> 1 pixel: mau = trung vi cac pixel tien canh ben trong o,
  alpha = 255 neu > 50% o la tien canh, nguoc lai 0 (alpha nhi phan, canh sac).
"""
from __future__ import annotations

import numpy as np


def edge_signals(rgb: np.ndarray, fg: np.ndarray, thr: float = 36.0):
    rgb = rgb.astype(float)
    dx = np.abs(np.diff(rgb, axis=1)).sum(2)
    dy = np.abs(np.diff(rgb, axis=0)).sum(2)
    vx = fg[:, 1:] & fg[:, :-1]
    vy = fg[1:, :] & fg[:-1, :]
    sx = ((dx > thr) & vx).sum(0).astype(float)
    sy = ((dy > thr) & vy).sum(1).astype(float)
    # alpha edges cung la canh luoi
    ax = (fg[:, 1:] != fg[:, :-1]).sum(0).astype(float)
    ay = (fg[1:, :] != fg[:-1, :]).sum(1).astype(float)
    # vi tri i trong sx ung voi bien giua pixel i va i+1 => duong luoi tai i+1
    return np.concatenate([[0.0], sx + ax]), np.concatenate([[0.0], sy + ay])


def _spectrum_period(sig: np.ndarray, pmin: float, pmax: float):
    s = sig - sig.mean()
    n = len(s)
    if n < 16 or not np.any(s):
        return None, 0.0
    pad = 1 << int(np.ceil(np.log2(n * 8)))
    F = np.abs(np.fft.rfft(s * np.hanning(n), pad))
    fr = np.fft.rfftfreq(pad)
    band = (fr >= 1.0 / pmax) & (fr <= 1.0 / pmin)
    if not band.any():
        return None, 0.0
    Fb = np.where(band, F, 0)
    i = int(np.argmax(Fb))
    noise = np.median(F[band]) + 1e-9
    return 1.0 / fr[i], float(F[i] / noise)


def estimate_period(rgb: np.ndarray, fg: np.ndarray, pmin: float = 2.5, pmax: float = 14.0):
    """Tra ve (chu ky, do tin cay). Pixel vuong => gop 2 truc."""
    sx, sy = edge_signals(rgb, fg)
    px, cx = _spectrum_period(sx, pmin, pmax)
    py, cy = _spectrum_period(sy, pmin, pmax)
    cands = [(p, c) for p, c in ((px, cx), (py, cy)) if p]
    if not cands:
        return None, 0.0
    # neu 2 truc lech > 12% => lay truc tin cay hon
    if len(cands) == 2 and abs(px - py) / min(px, py) < 0.12:
        return (px * cx + py * cy) / (cx + cy), min(cx, cy)
    p, c = max(cands, key=lambda t: t[1])
    return p, c


def snap_lines(sig: np.ndarray, period: float, length: int, snap: float = 0.34) -> np.ndarray:
    """Danh sach vi tri duong luoi (so nguyen, tang dan) tu 0..length."""
    # pha toan cuc: diem bat dau toi uu
    best_phase, best_score = 0.0, -1.0
    for ph in np.linspace(0, period, max(4, int(period * 4)), endpoint=False):
        idx = np.round(np.arange(ph, length, period)).astype(int)
        idx = idx[(idx > 0) & (idx < length)]
        sc = sig[idx].sum()
        if sc > best_score:
            best_score, best_phase = sc, ph
    strong = np.percentile(sig[sig > 0], 60) if np.any(sig > 0) else 0
    lines = [0]
    pos = best_phase if best_phase >= 0.5 else best_phase + period
    w = max(1, int(round(period * snap)))
    while pos < length - 0.5:
        c = int(round(pos))
        lo, hi = max(lines[-1] + 1, c - w), min(length - 1, c + w)
        if lo <= hi:
            seg = sig[lo:hi + 1]
            j = lo + int(np.argmax(seg))
            if seg.max() >= max(1.0, 0.5 * strong):
                c = j  # hut vao canh manh nhat gan vi tri du doan
        c = min(max(c, lines[-1] + 1), length)
        if c - lines[-1] >= max(1, int(period * 0.55)):
            lines.append(c)
        pos = c + period
    if length - lines[-1] < period * 0.5 and len(lines) > 1:
        lines[-1] = length
    else:
        lines.append(length)
    return np.array(lines, dtype=int)


def downsample(rgba: np.ndarray, fg: np.ndarray, xs: np.ndarray, ys: np.ndarray) -> np.ndarray:
    H, W = len(ys) - 1, len(xs) - 1
    out = np.zeros((H, W, 4), np.uint8)
    rgb = rgba[..., :3]
    # loi: tien canh cach nen >= 2px -> lay mau tu day de tranh vien pha tron (fringe)
    from scipy import ndimage
    core = ndimage.binary_erosion(fg, iterations=2, border_value=1)
    for j in range(H):
        y0, y1 = ys[j], ys[j + 1]
        iy0, iy1 = (y0 + 1, y1 - 1) if y1 - y0 >= 3 else (y0, y1)
        for i in range(W):
            x0, x1 = xs[i], xs[i + 1]
            cell_fg = fg[y0:y1, x0:x1]
            if cell_fg.mean() <= 0.5:
                continue
            ix0, ix1 = (x0 + 1, x1 - 1) if x1 - x0 >= 3 else (x0, x1)
            # uu tien long o (bo 1px vien o: vien bi nhoe pha mau o ben canh)
            px = rgb[iy0:iy1, ix0:ix1][core[iy0:iy1, ix0:ix1]]
            if len(px) == 0:
                px = rgb[y0:y1, x0:x1][core[y0:y1, x0:x1]]
            if len(px) < 2:
                px = rgb[iy0:iy1, ix0:ix1][fg[iy0:iy1, ix0:ix1]]
            if len(px) == 0:
                px = rgb[y0:y1, x0:x1][cell_fg]
            out[j, i, :3] = np.median(px, axis=0).astype(np.uint8)
            out[j, i, 3] = 255
    return out


def box_downscale(rgba: np.ndarray, factor: int, alpha_thr: int = 128) -> np.ndarray:
    """Thu nho he so nguyen cho anh ve tay (khong phai pixel art): trung binh co trong so alpha."""
    h, w, _ = rgba.shape
    H, W = h // factor, w // factor
    a = rgba[:H * factor, :W * factor].astype(float).reshape(H, factor, W, factor, 4)
    al = a[..., 3:4] / 255.0
    wsum = al.sum(axis=(1, 3))
    col = (a[..., :3] * al).sum(axis=(1, 3)) / np.maximum(wsum, 1e-6)
    cover = wsum[..., 0] / (factor * factor)
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = np.clip(np.round(col), 0, 255).astype(np.uint8)
    out[..., 3] = np.where(cover * 255 >= alpha_thr, 255, 0).astype(np.uint8)
    out[out[..., 3] == 0, :3] = 0
    return out
