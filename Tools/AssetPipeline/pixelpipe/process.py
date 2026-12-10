"""Xu ly 1 asset: tach nen -> khoi phuc luoi pixel -> don dep -> anh pixel goc (alpha 0/255)."""
from __future__ import annotations

from dataclasses import dataclass, field

import numpy as np
from PIL import Image
from scipy import ndimage

from . import checker as ck
from . import pixelgrid as pg


@dataclass
class Result:
    image: np.ndarray                 # RGBA uint8, do phan giai pixel goc
    period: float                     # px anh nguon / 1 pixel nghe thuat
    confidence: float
    checker_levels: tuple | None = None
    erase_native: list = field(default_factory=list)  # (x0,y0,x1,y1) theo pixel dau ra
    notes: list = field(default_factory=list)


def load_rgba(path) -> np.ndarray:
    return np.asarray(Image.open(path).convert("RGBA")).copy()


def _apply_erase(fg: np.ndarray, rects) -> None:
    h, w = fg.shape
    for x0, y0, x1, y1 in rects:
        fg[int(y0 * h):int(np.ceil(y1 * h)), int(x0 * w):int(np.ceil(x1 * w))] = False


def _apply_protect(fg: np.ndarray, rects, notes: list, margin: int = 3) -> None:
    """Vung bao ve (vat the cung mau voi o ca-ro, vd da xam): ben trong giu nguyen la tien canh,
    tru dai `margin` px sat mep vung (de van cat sach nen bao quanh)."""
    h, w = fg.shape
    for x0, y0, x1, y1 in rects:
        ya, yb = int(y0 * h) + margin, int(np.ceil(y1 * h)) - margin
        xa, xb = int(x0 * w) + margin, int(np.ceil(x1 * w)) - margin
        before = int((~fg[ya:yb, xa:xb]).sum())
        fg[ya:yb, xa:xb] = True
        notes.append(f"vung bao ve {xa},{ya}-{xb},{yb}: giu {before}px")


def _remove_thin_gray_fringe(img: np.ndarray, levels, notes: list) -> None:
    """Xoa vien xam mong 1px (vet nen ca-ro / duong ke) dinh vao vung trong suot."""
    rgb = img[..., :3].astype(float)
    op = img[..., 3] > 0
    sat = rgb.max(2) - rgb.min(2)
    lum = rgb.mean(2)
    lo, hi = levels
    gray = op & (sat <= 30) & (lum >= lo - 25) & (lum <= hi + 45)
    thick = ndimage.binary_opening(gray, structure=np.ones((2, 2)))
    thin = gray & ~thick & ndimage.binary_dilation(~op)
    if thin.any():
        img[thin] = 0
        notes.append(f"xoa vien xam mong {int(thin.sum())}px")


def _remove_corner_watermark(img: np.ndarray, notes: list) -> None:
    """Dau ✦ cua cong cu tao anh: nam o goc phai duoi, nho, tach roi khoi sprite."""
    h, w = img.shape[:2]
    op = img[..., 3] > 0
    lab, n = ndimage.label(op)
    if not n:
        return
    bx0, by0 = int(w * 0.90), int(h * 0.80)
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        ys, xs = sl
        small = (xs.stop - xs.start) <= max(6, 0.06 * w) and (ys.stop - ys.start) <= max(6, 0.2 * h)
        if xs.start >= bx0 and ys.start >= by0 and small:
            img[lab == i] = 0
            notes.append(f"xoa dau watermark goc tai {xs.start},{ys.start}")


def _remove_gray_islands(img: np.ndarray, levels, notes: list, tol: float = 16.0) -> None:
    """Xoa cum pixel tach roi (khong noi voi vat the nao), xam dong nhat, mau khop 1 muc ca-ro:
    do la manh o ca-ro con sot, khong phai noi dung."""
    op = img[..., 3] > 0
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    if not n:
        return
    rgb = img[..., :3].astype(float)
    lum = rgb.mean(2)
    sat = rgb.max(2) - rgb.min(2)
    lo, hi = levels
    idx = np.arange(1, n + 1)
    msat = ndimage.mean(sat, lab, idx)
    mlum = ndimage.mean(lum, lab, idx)
    slum = ndimage.standard_deviation(lum, lab, idx)
    size = ndimage.sum(op, lab, idx)
    bad = (msat <= 14) & (slum <= 10) & ((np.abs(mlum - lo) <= tol) | (np.abs(mlum - hi) <= tol)
                                          | ((mlum > lo) & (mlum < hi)))
    bad &= size <= 0.02 * op.sum() + 4
    kill = np.isin(lab, idx[bad])
    if kill.any():
        img[kill] = 0
        notes.append(f"xoa {int(bad.sum())} dao xam ca-ro ({int(kill.sum())}px)")


def _fix_separator_lines(img: np.ndarray, notes: list) -> None:
    """Vach trang/xam 1px phan cach cac o tile trong sheet nguon -> thay bang mau pixel ben trai."""
    rgb = img[..., :3].astype(int)
    op = img[..., 3] > 0
    lum = rgb.mean(2)
    sat = rgb.max(2) - rgb.min(2)
    light = op & (sat <= 30) & (lum >= 150)
    vert = ndimage.binary_opening(light, structure=np.ones((6, 1)))
    wide = ndimage.binary_opening(light, structure=np.ones((1, 2)))
    line = vert & ~wide
    line[:, 0] = False
    left_ok = np.roll(op, 1, axis=1) & ~np.roll(light, 1, axis=1)
    line &= left_ok
    if line.sum() >= 6:
        ys, xs = np.nonzero(line)
        img[ys, xs] = img[ys, xs - 1]
        notes.append(f"thay {len(ys)}px vach phan cach")


STAR_OFFSET = (112, 113)   # tam dau ✦ cach goc phai duoi anh NGUON (px), do tren moi sheet 2400-2752px
STAR_RADIUS = 52           # hinh sao 4 canh (astroid): |dx|^(2/3) + |dy|^(2/3) <= R^(2/3)


def _star_distance(h: int, w: int):
    cx, cy = w - STAR_OFFSET[0], h - STAR_OFFSET[1]
    r = STAR_RADIUS + 12
    y0, y1, x0, x1 = max(0, cy - r), min(h, cy + r), max(0, cx - r), min(w, cx + r)
    yy, xx = np.mgrid[y0:y1, x0:x1]
    d = (np.abs(xx - cx) ** (2 / 3) + np.abs(yy - cy) ** (2 / 3)) ** 1.5
    return (slice(y0, y1), slice(x0, x1)), d


def unblend_source_watermark(rgba: np.ndarray, levels, notes: list) -> float:
    """Dau ✦ cua cong cu tao anh = lop TRANG ban trong suot: P = (1-a)*C + a*255.
    Do duc a: trung vi ti le sang len giua cap diem ngay trong / ngay ngoai vien sao; neu vien khong ro
    thi chon a de pixel xam trong sao trung 2 muc ca-ro sau khi tron trang. Roi giai nguoc C = (P - 255a)/(1-a) -> khoi phuc ca noi dung
    bi sao de len (khong duc lo); nen ca-ro ben duoi tro lai dung muc nen tach nen binh thuong."""
    h, w = rgba.shape[:2]
    if h < 2 * STAR_RADIUS + 140 or w < 2 * STAR_RADIUS + 140:
        return 0.0
    sl, d = _star_distance(h, w)
    R = STAR_RADIUS
    rgb = rgba[sl][..., :3].astype(float)
    lum = rgb.mean(2)
    sat = rgb.max(2) - rgb.min(2)
    v = lum[(d <= R - 4) & (sat <= 12)]
    lo, hi = levels[:2]

    def support(al):
        return int(((np.abs(v - (lo + al * (255 - lo))) <= 4) | (np.abs(v - (hi + al * (255 - hi))) <= 4)).sum())

    # cach 1: so cap diem ngay trong / ngay ngoai vien sao theo tung huong (dung ca khi sao de len vat the)
    a, frac = _star_edge_opacity(rgba, R)
    how = f"vien {frac:.0%}"
    if frac < 0.8 or a < 0.12:
        # cach 2: pixel ca-ro trong sao phai trung 2 muc ca-ro sau khi tron trang
        cands = np.arange(0.10, 0.93, 0.01)
        scores = np.array([support(al) for al in cands])
        if scores.max() < max(150, 1.5 * support(0.0)):
            return 0.0
        a, how = float(cands[int(np.argmax(scores))]), "ca-ro"
    a = min(a, 0.92)
    # mep sao mem ~2px: do duc giam tuyen tinh tu R-1 den R+2
    wgt = np.clip((R + 2 - d) / 3.0, 0, 1)[..., None] * a
    fixed = (rgb - 255.0 * wgt) / (1.0 - wgt)
    rgba[sl][..., :3] = np.clip(np.round(fixed), 0, 255).astype(np.uint8)
    notes.append(f"go dau ✦ (do duc {a:.2f}, theo {how})")
    return a


def _star_edge_opacity(rgba: np.ndarray, R: int, gap: float = 5.0):
    h, w = rgba.shape[:2]
    cx, cy = w - STAR_OFFSET[0], h - STAR_OFFSET[1]
    th = np.linspace(0, 2 * np.pi, 720, endpoint=False)
    c3, s3 = np.cos(th) ** 3, np.sin(th) ** 3
    keep = np.hypot(c3, s3) > 0.2             # bo vung eo (vien cong vao sat tam) -> diem qua sat nhau
    rgb = rgba[..., :3].astype(float)

    def at(scale):
        x = np.clip(np.round(cx + scale * c3[keep]).astype(int), 0, w - 1)
        y = np.clip(np.round(cy + scale * s3[keep]).astype(int), 0, h - 1)
        return rgb[y, x]

    p_in, p_out = at(R - gap), at(R + gap)
    ok = p_out.mean(1) < 215
    if ok.sum() < 50:
        return 0.0, 0.0
    r = ((p_in - p_out) / np.maximum(255.0 - p_out, 1.0)).mean(1)[ok]
    return float(np.median(r)), float((r > 0.12).mean())


def _remove_checker_specks(img: np.ndarray, levels, notes: list, tol: float = 14.0) -> None:
    """Xoa cum pixel con sot mau ca-ro (xam dung muc) nam tro troi canh vung trong suot."""
    rgb = img[..., :3].astype(float)
    lum = rgb.mean(2)
    sat = rgb.max(2) - rgb.min(2)
    op = img[..., 3] > 0
    lo, hi = levels
    chk = op & (sat <= 14) & ((np.abs(lum - lo) <= tol) | (np.abs(lum - hi) <= tol)
                             | ((lum > lo) & (lum < hi)))
    lab, n = ndimage.label(chk)
    if not n:
        return
    transparent = ~op
    near_t = ndimage.binary_dilation(transparent)
    removed = 0
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        comp = lab[sl] == i
        size = comp.sum()
        # vien cua cum: phan lon tiep giap trong suot => la vet nen sot
        ring = ndimage.binary_dilation(comp) & ~comp
        sub_t = transparent[sl]
        touch = (ring & sub_t).sum() / max(1, ring.sum())
        if size <= 6 and touch >= 0.5 and near_t[sl][comp].all():
            img[sl][comp] = 0
            removed += size
    if removed:
        notes.append(f"xoa {removed} pixel ca-ro sot")


def fix_hero_sparkle(rgba: np.ndarray, frames: int, box) -> int:
    """Va dau ✦ de len khung `box[0]` (vung x0,y0,x1,y1 tinh trong khung) bang pixel cung vi tri
    cua khung lien truoc (cac khung idle gan nhu trung nhau). Tra ve so pixel da va."""
    h, w = rgba.shape[:2]
    fw = w // frames
    f, (x0, y0, x1, y1) = box
    cur = rgba[y0:y1, f * fw + x0: f * fw + x1].astype(int)
    prev = rgba[y0:y1, (f - 1) * fw + x0: (f - 1) * fw + x1].astype(int)
    rgb = cur[..., :3].astype(float)
    sat = rgb.max(2) - rgb.min(2)
    lum = rgb.mean(2)
    diff = np.abs(cur[..., :3] - prev[..., :3]).sum(2)
    spark = (cur[..., 3] > 0) & (sat < 34) & (lum > 70) & (diff > 45)
    spark = ndimage.binary_dilation(spark, iterations=2)
    cur[spark] = prev[spark]
    rgba[y0:y1, f * fw + x0: f * fw + x1] = cur.astype(np.uint8)
    return int(spark.sum())


def remove_gray_remnants(rgba: np.ndarray) -> int:
    """Xoa mang nen xam sot (khoi xam phang, it bao hoa, dinh vao vung trong suot) quanh nhan vat."""
    rgb = rgba[..., :3].astype(float)
    sat = rgb.max(2) - rgb.min(2)
    lum = rgb.mean(2)
    op = rgba[..., 3] > 0
    gray = op & (sat <= 16) & (lum >= 120) & (lum <= 225)
    lab, n = ndimage.label(gray)
    transparent_nb = ndimage.binary_dilation(~op)
    removed = 0
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        comp = lab[sl] == i
        size = int(comp.sum())
        if size < 6:
            continue
        touches = (transparent_nb[sl] & comp).sum() / size
        flat = lum[sl][comp].std() <= 14
        if touches >= 0.08 and flat:
            rgba[sl][comp] = 0
            removed += size
    return removed


def figure_height(fg: np.ndarray) -> float:
    """Chieu cao trung vi cua cac hinh (frame) trong sprite sheet, tinh bang px anh nguon."""
    m = ndimage.binary_closing(fg, iterations=3)
    lab, n = ndimage.label(m)
    if not n:
        return float(fg.shape[0])
    objs = ndimage.find_objects(lab)
    areas = ndimage.sum(np.ones_like(lab), lab, index=np.arange(1, n + 1))
    big = [o for o, a in zip(objs, areas) if a >= 0.15 * areas.max()]
    return float(np.median([o[0].stop - o[0].start for o in big]))


def resample_area(rgba: np.ndarray, out_w: int, out_h: int, alpha_thr: float = 0.5) -> np.ndarray:
    """Thu nho dien tich (premultiplied alpha) toi kich thuoc bat ky; alpha nhi phan."""
    a = rgba[..., 3].astype(np.float32) / 255.0
    chans = []
    for c in range(3):
        ch = Image.fromarray((rgba[..., c].astype(np.float32) * a), "F")
        chans.append(np.asarray(ch.resize((out_w, out_h), Image.BOX)))
    al = np.asarray(Image.fromarray(a, "F").resize((out_w, out_h), Image.BOX))
    out = np.zeros((out_h, out_w, 4), np.uint8)
    for c in range(3):
        out[..., c] = np.clip(np.round(chans[c] / np.maximum(al, 1e-6)), 0, 255)
    out[..., 3] = np.where(al >= alpha_thr, 255, 0)
    out[out[..., 3] == 0, :3] = 0
    return out


def choose_period(entry: dict, rgba: np.ndarray, fg: np.ndarray, notes: list):
    """Chon kich thuoc 1 pixel nghe thuat (px nguon) theo chinh sach dong bo:
    - period co dinh trong config -> dung luon (dong bo theo man / pixel art that).
    - native (anh co luoi that): period = native * k, k nguyen >= 1 -> khong bao gio pha luoi, khong phong to.
    - anh mem: period = chieu cao nguon / target_h, toi thieu MIN_SMOOTH_PERIOD.
    """
    from . import config

    if "period" in entry:
        return float(entry["period"]), 99.0
    desired = None
    if "target_h" in entry:
        fh = figure_height(fg)
        desired = fh / entry["target_h"]
        notes.append(f"chieu cao hinh nguon {fh:.0f}px, muc tieu {entry['target_h']}px")
    if "native" in entry:
        nat = float(entry["native"])
        k = max(1, int(round(desired / nat))) if desired else 1
        notes.append(f"luoi goc {nat}px x{k}")
        return nat * k, 99.0
    if desired is not None:
        if desired < config.MIN_SMOOTH_PERIOD:
            notes.append(f"chu ky {desired:.2f} < {config.MIN_SMOOTH_PERIOD} -> giu {config.MIN_SMOOTH_PERIOD} "
                         f"(anh nguon nho hon thang chuan)")
            return config.MIN_SMOOTH_PERIOD, 99.0
        return desired, 99.0
    return pg.estimate_period(rgba[..., :3], fg)


def remove_white_background(rgba: np.ndarray) -> int:
    """Anh nen trang dac (khong co alpha): xoa vung trang/xam rat sang noi voi mep anh.
    Ao ba lo trang cua nhan vat nam trong vien den nen khong bi loang vao."""
    rgb = rgba[..., :3].astype(int)
    light = (rgb.min(2) > 228) & ((rgb.max(2) - rgb.min(2)) < 22)
    lab, _ = ndimage.label(light)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, border[border > 0])
    # vien chuyen mau trang -> net ve (khu rang cua): an them 2px sang mau sang
    ring = ndimage.binary_dilation(bg, iterations=2) & ~bg & (rgb.min(2) > 200)
    bg |= ring
    rgba[bg] = 0
    return int(bg.sum())


def remove_corner_sparkle(rgba: np.ndarray, region=(0.94, 0.80), max_px: int = 3000) -> int:
    """Xoa dau ✦ (watermark cua cong cu tao anh) o goc duoi phai: cum alpha nho nam han trong vung goc."""
    h, w = rgba.shape[:2]
    op = rgba[..., 3] > 0
    lab, n = ndimage.label(op, np.ones((3, 3)))
    removed = 0
    for i, sl in enumerate(ndimage.find_objects(lab), start=1):
        if sl[1].start >= region[0] * w and sl[0].start >= region[1] * h:
            comp = lab[sl] == i
            if comp.sum() <= max_px:
                rgba[sl][comp] = 0
                removed += int(comp.sum())
    return removed


def _strip_anchor(cell: np.ndarray, align: str):
    """Diem neo cua 1 khung (toa do pixel nghe thuat):
    feet  : x = tam ngang vung than (35-65% chieu cao hinh, bo sung/lua o hai dau), y = day chan
    center: tam khung bao (khung nhay lon vong)."""
    a = cell[..., 3] > 0
    rows = np.nonzero(a.any(1))[0]
    cols = np.nonzero(a.any(0))[0]
    top, bot = rows[0], rows[-1]
    if align == "center":
        return (cols[0] + cols[-1] + 1) / 2.0, (top + bot + 1) / 2.0
    hgt = bot - top + 1
    band = a[top + int(hgt * 0.35): top + int(hgt * 0.65) + 1]
    xs = np.nonzero(band)[1]
    return float(np.median(xs)) + 0.5, float(bot + 1)


def process_hero_strip(entry: dict, rgba: np.ndarray, notes: list) -> np.ndarray:
    """Dai dong tac nhan vat chinh ve do phan giai cao (frames khung ngang hang):
    tach nen trang, xoa ✦, thu nho dien tich theo `period` chung (dong bo voi hero_idle),
    roi dat tung khung vao o cell x cell: tam than o giua, chan cach day 1px (giong hero_idle)."""
    if rgba[..., 3].min() == 255:
        n = remove_white_background(rgba)
        notes.append(f"tach nen trang: {n} px")
    n = remove_corner_sparkle(rgba)
    if n:
        notes.append(f"xoa dau ✦ goc duoi phai: {n} px")
    rgba[rgba[..., 3] == 0, :3] = 0
    frames, cell, period = entry["frames"], entry["cell"], float(entry["period"])
    align = entry.get("align", "feet")
    h, w = rgba.shape[:2]
    out = np.zeros((cell, cell * frames, 4), np.uint8)
    for i in range(frames):
        x0, x1 = round(i * w / frames), round((i + 1) * w / frames)
        src = rgba[:, x0:x1]
        small = resample_area(src, max(1, round((x1 - x0) / period)), max(1, round(h / period)))
        if not (small[..., 3] > 0).any():
            raise ValueError(f"khung {i + 1} rong")
        ax, ay = _strip_anchor(small, align)
        if align == "center":
            dx, dy = round(cell / 2 - ax), round(cell / 2 - ay)
        else:
            dx, dy = round(cell / 2 - ax), round(cell - 1 - ay)
        sh, sw = small.shape[:2]
        # dat vao o, cat phan tran (bao loi neu cat vao pixel co mau)
        ys0, xs0 = max(0, -dy), max(0, -dx)
        ys1, xs1 = min(sh, cell - dy), min(sw, cell - dx)
        lost = int((small[..., 3] > 0).sum()) - int((small[ys0:ys1, xs0:xs1, 3] > 0).sum())
        if lost:
            notes.append(f"khung {i + 1}: cat {lost} px ra ngoai o {cell}px")
        out[ys0 + dy:ys1 + dy, i * cell + xs0 + dx:i * cell + xs1 + dx] = small[ys0:ys1, xs0:xs1]
    _remove_floating_specks(out, notes)
    return out


def compose_hero_strip(entry: dict, notes: list) -> np.ndarray:
    """Ghep tam dai dong tac con thieu tu 2 dai da xu ly (cung o cell x cell):
    than tren (tu dau toi eo, hang <= upper_cut) cua tung khung `upper` dat len chan dung (hang > upper_cut - shift)
    cua khung `legs_frame` trong `legs`. Vd. dung ban ngang = than tren ngoi ban + chan dung cua dai ban cheo."""
    from . import config
    up = load_rgba(config.OUTPUT_ROOT / entry["upper"])
    lg = load_rgba(config.OUTPUT_ROOT / entry["legs"])
    c, n, cut, dy = entry["cell"], entry["frames"], entry["upper_cut"], entry["shift"]
    lf = entry.get("legs_frame", 0)
    out = np.zeros((c, c * n, 4), np.uint8)
    for i in range(n):
        cell = lg[:, lf * c:(lf + 1) * c].copy()
        cell[:cut - dy + 1] = 0
        top = up[:, i * c:(i + 1) * c].copy()
        top[cut + 1:] = 0
        moved = np.zeros_like(top)
        moved[:c - dy] = top[dy:]
        m = moved[..., 3] > 0
        cell[m] = moved[m]
        out[:, i * c:(i + 1) * c] = cell
    notes.append(f"ghep: than tren {entry['upper']} (eo hang {cut}, nang {dy}px) + chan {entry['legs']} khung {lf + 1}")
    _remove_floating_specks(out, notes)
    return out


def process(entry: dict, src_path) -> Result:
    mode = entry["mode"]
    notes: list = []
    if mode == "hero_compose":
        return Result(compose_hero_strip(entry, notes), 1.0, 1.0, notes=notes)
    rgba = load_rgba(src_path)

    if mode == "hero_strip":
        out = process_hero_strip(entry, rgba, notes)
        return Result(out, float(entry["period"]), 1.0, notes=notes)

    if mode == "hero":
        frames, fs = entry["frames"], entry["frame_size"]
        if "sparkle" in entry:
            n = fix_hero_sparkle(rgba, frames, entry["sparkle"])
            notes.append(f"va dau ✦ khung {entry['sparkle'][0] + 1}: {n} px")
        n = remove_gray_remnants(rgba)
        notes.append(f"xoa mang xam sot: {n} px")
        h, w = rgba.shape[:2]
        fw = w // frames
        tiles = [resample_area(rgba[:, i * fw:(i + 1) * fw], fs, fs) for i in range(frames)]
        out = np.concatenate(tiles, axis=1)
        _remove_floating_specks(out, notes)
        return Result(out, fw / fs, 1.0, notes=notes)

    levels = None
    H, W = rgba.shape[:2]
    if mode == "checker":
        t, b, l, r = ck.letterbox(rgba[..., :3])
        if t or b or l or r:
            t, b, l, r = [v + 2 if v else 0 for v in (t, b, l, r)]
            notes.append(f"vien den t{t} b{b} l{l} r{r}")
        inner = rgba[t:H - b, l:W - r, :3]
        info = ck.detect_checker(inner)
        if info is None:
            raise RuntimeError(f"{src_path}: khong tim thay nen ca-ro")
        unblend_source_watermark(rgba, info.levels, notes)
        inner = rgba[t:H - b, l:W - r, :3]
        if entry.get("extra_levels"):
            info = ck.CheckerInfo(info.levels, info.cell, info.sat_tol,
                                  tuple(info.extra) + tuple(entry["extra_levels"]))
        bg_in, s_in = ck.background_and_parity(inner, info)
        fg = np.zeros((H, W), bool)
        fg[t:H - b, l:W - r] = ~bg_in
        _apply_protect(fg, entry.get("protect", []), notes)
        rgb_fix, alpha = ck.dechecker(inner, fg[t:H - b, l:W - r], s_in, info)
        mixed = alpha < 0.999
        rgba[t:H - b, l:W - r, :3] = rgb_fix
        sub = fg[t:H - b, l:W - r]
        sub &= alpha >= 0.5          # phan trong mo qua nhat => thanh nen
        levels = info.levels
        notes.append(f"ca-ro {info.levels[0]:.0f}/{info.levels[1]:.0f}, o {info.cell:.0f}px, "
                     f"go ca-ro vung trong mo {int(mixed.sum())}px")
    elif mode == "alpha":
        fg = rgba[..., 3] >= 128
    elif mode == "opaque":
        fg = np.ones((H, W), bool)
    else:
        raise ValueError(mode)

    erase = entry.get("erase", [])
    _apply_erase(fg, erase)

    period, conf = choose_period(entry, rgba, fg, notes)

    if entry.get("exact"):
        p = int(round(period))
        xs, ys = np.arange(0, W + 1, p), np.arange(0, H + 1, p)
        if xs[-1] != W:
            xs = np.append(xs, W)
        if ys[-1] != H:
            ys = np.append(ys, H)
        out = pg.downsample(rgba, fg, xs, ys)
    elif period is None or period < 1.5:
        out = rgba.copy()
        out[..., 3] = np.where(fg, 255, 0)
        out[~fg, :3] = 0
        period, conf = 1.0, conf or 0.0
        xs, ys = np.arange(W + 1), np.arange(H + 1)
    else:
        sx, sy = pg.edge_signals(rgba[..., :3], fg)
        xs = pg.snap_lines(sx, period, W)
        ys = pg.snap_lines(sy, period, H)
        out = pg.downsample(rgba, fg, xs, ys)

    _remove_corner_watermark(out, notes)
    if levels is not None:
        _remove_thin_gray_fringe(out, levels, notes)
        keep = _native_mask(entry.get("protect", []), xs, ys, W, H)
        _peel_checker_border(out, levels, keep, notes)
        _remove_thin_checker_strips(out, levels, keep, notes)
        _peel_checker_border(out, levels, keep, notes)
        _remove_checker_specks(out, levels, notes)
        _remove_gray_islands(out, levels, notes)
        _fix_separator_lines(out, notes)
    if not entry.get("exact"):          # pixel art that: pixel le la chu y cua hoa si -> giu
        _remove_floating_specks(out, notes)

    erase_native = []
    for x0, y0, x1, y1 in erase:
        nx0 = int(np.searchsorted(xs, x0 * W, side="left"))
        ny0 = int(np.searchsorted(ys, y0 * H, side="left"))
        nx1 = int(np.searchsorted(xs, x1 * W, side="right")) - 1
        ny1 = int(np.searchsorted(ys, y1 * H, side="right")) - 1
        erase_native.append((nx0 + 1, ny0 + 1, max(nx0 + 1, nx1 - 1), max(ny0 + 1, ny1 - 1)))
    return Result(out, float(period), float(conf), levels, erase_native, notes)


def checker_colored(img: np.ndarray, levels, tol: float = 10.0, sat_max: float = 10.0) -> np.ndarray:
    """Pixel duc, gan nhu khong mau, do sang trung 1 muc ca-ro."""
    rgb = img[..., :3].astype(float)
    lum = rgb.mean(2)
    sat = rgb.max(2) - rgb.min(2)
    near = (lum >= min(levels) - tol) & (lum <= max(levels) + tol)  # ca dai giua 2 muc (o pha tron)
    return (img[..., 3] > 0) & (sat <= sat_max) & near


def _peel_checker_border(img: np.ndarray, levels, keep: np.ndarray, notes: list, layers: int = 4) -> None:
    """Boc dan tung lop pixel mau ca-ro dinh vao vung trong suot (vet nen con sot o mep).
    Sprite pixel art co vien toi nen lop ngoai cung hiem khi trung dung muc xam cua ca-ro."""
    removed = 0
    four = ndimage.generate_binary_structure(2, 1)
    for _ in range(layers):
        op = img[..., 3] > 0
        edge = ndimage.binary_dilation(~op, structure=four) & op
        kill = edge & checker_colored(img, levels) & ~keep
        if not kill.any():
            break
        img[kill] = 0
        removed += int(kill.sum())
    if removed:
        notes.append(f"boc {removed}px mep mau ca-ro")


def _remove_thin_checker_strips(img: np.ndarray, levels, keep: np.ndarray, notes: list) -> None:
    """Dai mau ca-ro hep (< 4px) kep giua 2 tile sat nhau (khe/duong ke cua sheet), chi ho o 2 dau
    -> boc mep khong toi duoc. Xoa ca dai neu no cham vung trong suot."""
    chk = checker_colored(img, levels) & ~keep
    thin = chk & ~ndimage.binary_opening(chk, structure=np.ones((4, 4)))
    lab, n = ndimage.label(thin, structure=np.ones((3, 3)))
    if not n:
        return
    near_t = ndimage.binary_dilation(img[..., 3] == 0, structure=ndimage.generate_binary_structure(2, 1))
    hit = np.unique(lab[near_t & thin])
    hit = hit[hit > 0]
    kill = np.isin(lab, hit)
    if kill.any():
        img[kill] = 0
        notes.append(f"xoa {len(hit)} dai ca-ro hep ({int(kill.sum())}px)")


def _native_mask(rects, xs, ys, W, H) -> np.ndarray:
    m = np.zeros((len(ys) - 1, len(xs) - 1), bool)
    for x0, y0, x1, y1 in rects:
        a = int(np.searchsorted(xs, x0 * W, side="right")) - 1
        b = int(np.searchsorted(xs, x1 * W, side="left"))
        c = int(np.searchsorted(ys, y0 * H, side="right")) - 1
        d = int(np.searchsorted(ys, y1 * H, side="left"))
        m[max(c, 0):d, max(a, 0):b] = True
    return m


def _remove_floating_specks(img: np.ndarray, notes: list, max_size: int = 2) -> None:
    """Xoa cum 1-2 pixel troi noi tach roi (bui sot sau khi thu nho)."""
    op = img[..., 3] > 0
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    if not n:
        return
    sizes = ndimage.sum(op, lab, index=np.arange(1, n + 1))
    small = np.isin(lab, np.flatnonzero(sizes <= max_size) + 1)
    if small.any():
        img[small] = 0
        notes.append(f"xoa {int(small.sum())} pixel bui")
