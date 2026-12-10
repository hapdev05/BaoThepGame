"""Phat hien va tach nen ca-ro gia (checkerboard duoc ve chet vao anh).

Y tuong:
1. Lay mau vien anh -> tim 2 muc xam cua o ca-ro (L1, L2).
2. Pixel "giong ca-ro" = it bao hoa mau + do sang gan L1/L2 (hoac nam giua, la vach ke 1px).
3. Thanh phan lien thong cham vien anh => chac chan la nen.
4. Tu vung nen chac chan, dung lai luoi o ca-ro (vi tri cac duong bien o) -> biet o nao phai la
   L1, o nao phai la L2. Cac lo nen bi kep giua sprite (khe chan, khe sung...) duoc nhan ra khi
   mau cua chung khop dung muc xam ky vong tai vi tri do.
"""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np
from scipy import ndimage


@dataclass
class CheckerInfo:
    levels: tuple[float, float]  # 2 muc chinh (toi, sang) cua o ca-ro
    cell: float                  # kich thuoc o ca-ro (px)
    sat_tol: float
    extra: tuple = ()            # muc xam phu (vach ke, o thu 3) neu co


def _lum(rgb: np.ndarray) -> np.ndarray:
    return rgb.mean(axis=2)


def _sat(rgb: np.ndarray) -> np.ndarray:
    return rgb.max(axis=2) - rgb.min(axis=2)


def letterbox(rgb: np.ndarray, thr: float = 10.0) -> tuple[int, int, int, int]:
    """Do day vien den (top, bottom, left, right) bao quanh anh, neu co."""
    lum = rgb.astype(float).mean(2)
    h, w = lum.shape

    def run(seq):
        n = 0
        for v in seq:
            if v < thr:
                n += 1
            else:
                break
        return n

    rows = np.percentile(lum, 98, axis=1)
    cols = np.percentile(lum, 98, axis=0)
    return run(rows), run(rows[::-1]), run(cols), run(cols[::-1])


def detect_checker(rgb: np.ndarray, border: int = 6) -> CheckerInfo | None:
    """Tra ve thong tin ca-ro neu vien anh la ca-ro xam, nguoc lai None."""
    h, w, _ = rgb.shape
    strip = np.concatenate([
        rgb[:border].reshape(-1, 3), rgb[-border:].reshape(-1, 3),
        rgb[:, :border].reshape(-1, 3), rgb[:, -border:].reshape(-1, 3),
    ]).astype(float)
    sat = strip.max(1) - strip.min(1)
    lum_all = strip.mean(1)
    # chi lay pixel xam, khong qua toi (vien/noi dung toi cham mep khong tinh)
    gray = strip[(sat <= 14) & (lum_all > 30)]
    if len(gray) < 0.35 * len(strip):
        return None
    lum = gray.mean(1)
    hist, edges = np.histogram(lum, bins=64, range=(0, 256))
    order = np.argsort(-hist)
    p1 = order[0]
    p2 = next((b for b in order[1:] if abs(int(b) - int(p1)) >= 4), None)
    if p2 is None or hist[p2] < 0.12 * hist[p1]:
        return None
    c1 = lum[np.abs(lum - (edges[p1] + 2)) < 8].mean()
    c2 = lum[np.abs(lum - (edges[p2] + 2)) < 8].mean()
    lo, hi = sorted((float(c1), float(c2)))
    # muc phu: dinh thu 3 du lon, cach xa 2 muc chinh
    extra = []
    for bb in order[1:12]:
        c = edges[bb] + 2
        if hist[bb] >= 0.12 * hist[p1] and min(abs(c - lo), abs(c - hi)) >= 14                 and all(abs(c - e) >= 14 for e in extra):
            sel = lum[np.abs(lum - c) < 8]
            if len(sel):
                extra.append(float(sel.mean()))
        if len(extra) >= 1:
            break
    # kich thuoc o: do do dai doan lien tuc cung muc tren hang vien
    # chon hang vien (tren/duoi) co nhieu xam nhat de do kich thuoc o
    top, bot = rgb[2].astype(float), rgb[-3].astype(float)
    gfrac = lambda r: ((r.max(1) - r.min(1) <= 14) & (r.mean(1) > 30)).mean()
    row = (top if gfrac(top) >= gfrac(bot) else bot).mean(1)
    lvl = (row > (lo + hi) / 2).astype(int)
    runs = np.diff(np.flatnonzero(np.diff(lvl) != 0))
    runs = runs[runs >= 6]
    cell = float(np.median(runs)) if len(runs) else 32.0
    return CheckerInfo(levels=(lo, hi), cell=cell, sat_tol=14.0, extra=tuple(extra))


def _boundaries(trans: np.ndarray, period: float, length: int) -> np.ndarray:
    """Tu histogram so lan doi muc theo cot/hang, suy ra vi tri cac duong bien o ca-ro."""
    if trans.max() <= 0:
        return np.arange(0, length + period, period)
    thr = 0.25 * np.percentile(trans[trans > 0], 95)
    peaks = []
    i = 0
    n = len(trans)
    while i < n:
        if trans[i] >= thr:
            j = i
            while j + 1 < n and trans[j + 1] >= thr:
                j += 1
            seg = trans[i:j + 1]
            peaks.append(i + float(np.argmax(seg)))
            i = j + 1
        else:
            i += 1
    if len(peaks) < 2:
        return np.arange(0, length + period, period)
    peaks = np.array(peaks)
    # bo dinh qua sat nhau (vach ke 1px tao 2 dinh)
    keep = [peaks[0]]
    for p in peaks[1:]:
        if p - keep[-1] >= 0.5 * period:
            keep.append(p)
    peaks = np.array(keep)
    # lap khoang trong bang buoc deu
    out = [peaks[0]]
    for p in peaks[1:]:
        gap = p - out[-1]
        k = int(round(gap / period))
        if k >= 2:
            base = out[-1]
            for t in range(1, k):
                out.append(base + gap * t / k)
        out.append(p)
    out = np.array(sorted(set(np.round(out, 2))))
    # keo dai ra 2 dau
    while out[0] > 0:
        out = np.insert(out, 0, out[0] - period)
    while out[-1] < length:
        out = np.append(out, out[-1] + period)
    return out


def background_mask(rgb_u8: np.ndarray, info: CheckerInfo, tol: float = 12.0) -> np.ndarray:
    """Mask True = pixel nen ca-ro."""
    return background_and_parity(rgb_u8, info, tol)[0]


def _modulation(lum, w, sf, size, eps=1e-6):
    """Hoi quy cuc bo lum ~ k + A*s voi trong so w. Tra ve (A, r2, do phu trong so)."""
    m1 = ndimage.uniform_filter(w, size)
    ms = ndimage.uniform_filter(w * sf, size) / (m1 + eps)
    var = 1.0 - ms ** 2  # s^2 = 1
    mp = ndimage.uniform_filter(w * lum, size) / (m1 + eps)
    mps = ndimage.uniform_filter(w * lum * sf, size) / (m1 + eps)
    mpp = ndimage.uniform_filter(w * lum * lum, size) / (m1 + eps)
    A = np.where(var > 0.25, (mps - mp * ms) / np.maximum(var, eps), 0.0)
    varP = np.maximum(mpp - mp * mp, eps)
    r2 = np.clip(A * A * var / varP, 0, 1)
    return A, r2, m1


def dechecker(rgb_u8: np.ndarray, fg: np.ndarray, s: np.ndarray, info: CheckerInfo):
    """Go ca-ro khoi vung trong mo (kinh, quang lua, khoi) da bi tron voi nen ca-ro.

    Mo hinh: P = a*F + (1-a)*C, C = Cm + s*D (s=+1 o sang, -1 o toi, D=(hi-lo)/2).
    Trong cua so ~2 o, hoi quy P theo s: P ~ k + A*s  =>  A = (1-a)*D.
    => a = 1 - A/D ; F = (P - A*s - (1-a)*Cm) / a.
    Chi chap nhan khi R^2 cao (dao dong giai thich duoc bien thien) -> van be mat that khong bi dung.
    Hai lan hoi quy: (1) tren moi tien canh (kinh mau), (2) chi tren pixel it mau (quang sang canh
    loi lua mau dam) - nhanh (2) khong bao gio tac dong len pixel mau dam.
    Tra ve (rgb da go, alpha uoc luong 0..1).
    """
    lo, hi = info.levels
    D = (hi - lo) / 2.0
    Cm = (hi + lo) / 2.0
    size = max(5, int(round(info.cell * 2)))
    rgb = rgb_u8.astype(float)
    lum = rgb.mean(2)
    satv = rgb.max(2) - rgb.min(2)
    sf = s.astype(float)
    near_bg = ndimage.distance_transform_edt(fg) <= 1.5 * info.cell
    r2_need = np.where(near_bg, 0.3, 0.5)
    thr = max(0.18 * D, 6.0)

    A1, r21, _ = _modulation(lum, fg.astype(float), sf, size)
    m_all = fg & (A1 > thr) & (r21 >= r2_need)
    low = fg & (satv <= 45)
    A2, r22, cov = _modulation(lum, low.astype(float), sf, size)
    m_low = low & (cov >= 0.35) & (A2 > thr) & (r22 >= r2_need)

    A = np.where(m_all, A1, np.where(m_low, A2, 0.0))
    A = np.clip(A, 0, D)
    mixed = m_all | m_low
    alpha = 1.0 - A / D
    out = rgb.copy()
    a3 = np.maximum(alpha, 0.05)[..., None]
    F = (rgb - (A * sf)[..., None] - ((1 - alpha) * Cm)[..., None]) / a3
    out[mixed] = np.clip(F[mixed], 0, 255)
    alpha_full = np.where(mixed, alpha, 1.0)
    return out.astype(np.uint8), alpha_full


def background_and_parity(rgb_u8: np.ndarray, info: CheckerInfo, tol: float = 8.0):
    """Tra ve (mask nen, ban do s: +1 = o ca-ro sang ky vong, -1 = o toi).

    Buoc 1: pixel xam KHOP 1 trong 2 muc ca-ro (sai so hep), lien thong voi vien -> dung luoi.
    Buoc 2: pixel la nen khi khop DUNG muc ky vong o vi tri do (theo chan/le cua o), vung phang
            (khong co van/canh), va lien thong voi vien hoac la mot vung du lon (lo kep giua sprite).
    => vat the mau xam (da, thep) khong bi loang vao vi van be mat cua chung khong phang va
       khong khop dung chan/le cua luoi ca-ro.
    """
    rgb = rgb_u8.astype(float)
    h, w, _ = rgb.shape
    lum = _lum(rgb)
    sat = _sat(rgb)
    lo, hi = info.levels
    grayish = sat <= info.sat_tol
    near_lo = np.abs(lum - lo) <= tol
    near_hi = np.abs(lum - hi) <= tol
    between = (lum > lo - tol) & (lum < hi + tol)

    def touching_border(mask):
        lab, n = ndimage.label(mask)
        e = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
        e = e[e > 0]
        return np.isin(lab, e), lab, n

    sure, _, _ = touching_border(grayish & (near_lo | near_hi))

    # dung lai luoi ca-ro tu vung nen chac chan
    level = near_hi.astype(np.int8)
    valid = sure
    tx = ((level[:, 1:] != level[:, :-1]) & valid[:, 1:] & valid[:, :-1]).sum(0).astype(float)
    ty = ((level[1:, :] != level[:-1, :]) & valid[1:, :] & valid[:-1, :]).sum(1).astype(float)
    bx = _boundaries(tx, info.cell, w)
    by = _boundaries(ty, info.cell, h)
    cx = np.searchsorted(bx, np.arange(w) + 0.5)
    cy = np.searchsorted(by, np.arange(h) + 0.5)
    parity = (cy[:, None] + cx[None, :]) % 2
    agree = ((parity == level) & valid).sum()
    disagree = ((parity != level) & valid).sum()
    expect_hi = parity == 1 if agree >= disagree else parity == 0
    expected = np.where(expect_hi, hi, lo)

    near_bx = np.zeros(w, bool)
    for b in bx:
        i = int(round(b))
        near_bx[max(0, i - 2):min(w, i + 2)] = True
    near_by = np.zeros(h, bool)
    for b in by:
        i = int(round(b))
        near_by[max(0, i - 2):min(h, i + 2)] = True
    on_line = near_bx[None, :] | near_by[:, None]

    # do phang tren cua so rong (9px): o ca-ro phang tren ca o, be mat vat the co van/hat pixel
    win = 9
    mx = ndimage.maximum_filter(lum, win)
    mn = ndimage.minimum_filter(lum, win)
    rng = mx - mn
    ref = sure & ~on_line
    small_rng = ndimage.maximum_filter(lum, 3) - ndimage.minimum_filter(lum, 3)
    if ref.sum() > 500:
        noise = float(np.percentile(small_rng[ref], 97))
        dev = np.abs(lum - expected)[ref]
        tol = max(tol, float(np.percentile(dev, 97)) + 3)
    else:
        noise = 8.0
    flat_thr = max(12.0, noise + 6)
    flat = rng <= flat_thr

    all_lv = [lo, hi, *info.extra]
    near_lvl = np.zeros_like(grayish)
    for lv in all_lv:
        near_lvl |= np.abs(lum - lv) <= tol
    band = (lum >= min(all_lv) - tol) & (lum <= max(all_lv) + 25)

    # Tang 1: loi nen = xam, phang tren cua so rong.
    #  - lien thong voi vien: moi tong xam trong dai cac muc (o ca-ro bi sang len/toi di van la nen)
    #  - dao kin ben trong: phai khop dung 1 muc ca-ro
    # Khong dung chan/le cua luoi o day (luoi uoc luong co the lech 1 o o vai vung).
    core_bg, _, _ = touching_border(grayish & band & flat)
    core = grayish & near_lvl & flat
    _, lab2, n2 = touching_border(core)
    if n2:
        idx = np.arange(1, n2 + 1)
        sizes = ndimage.sum(np.ones_like(lab2), lab2, index=idx)
        means = ndimage.mean(lum, lab2, index=idx)
        # do lech so voi muc ca-ro GAN NHAT: dai ca-ro hep kep giua 2 tile chua ca 2 muc
        # nhung moi pixel van dung 1 muc -> phang; be mat vat the co van -> lech lon
        lv_arr = np.array(all_lv)
        resid = lum - lv_arr[np.argmin(np.abs(lum[..., None] - lv_arr), axis=-1)]
        stds = ndimage.standard_deviation(resid, lab2, index=idx)
        min_area = max(16.0, 0.08 * info.cell * info.cell)
        lvl_ok = np.zeros(n2, bool)
        for lv in all_lv:
            lvl_ok |= np.abs(means - lv) <= tol
        lvl_ok |= (means > min(all_lv)) & (means < max(all_lv))
        keep = np.zeros(n2 + 1, bool)
        keep[1:] = (sizes >= min_area) & lvl_ok & (stds <= max(4.0, noise))
        core_bg = core_bg | keep[lab2]
    # Tang 2: lan toi da `win//2 + 1` px qua pixel xam khop muc (ke ca duong ke) -> sach sat mep sprite
    loose = grayish & (near_lvl | (on_line & between))
    bg = core_bg.copy()
    for _ in range(win // 2 + 1):
        nb = ndimage.binary_dilation(bg) & loose
        if not (nb & ~bg).any():
            break
        bg |= nb
    # lap duong ke / dau giao diem luoi con sot giua cac vung nen
    closed = ndimage.binary_closing(bg, iterations=4, border_value=1)
    wide = (lum > lo - 40) & (lum < hi + 40)
    bg = bg | (closed & grayish & wide)
    s = np.where(expect_hi, 1, -1).astype(np.int8)
    return bg, s
