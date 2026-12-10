"""Kiem tra anh dau ra trong Assets/Art: tach nen sach, dung pixel, dong bo ti le (PPU 16)."""
from __future__ import annotations

from collections import defaultdict

import numpy as np
import pytest
from scipy import ndimage

from conftest import asset_ids, load_output
from pixelpipe import config
from pixelpipe.process import STAR_OFFSET, STAR_RADIUS, checker_colored, figure_height

ASSETS = config.ASSETS
CHECKER = [e for e in ASSETS if e["mode"] == "checker"]
SPRITES = [e for e in ASSETS if e["role"] in ("enemy", "boss")]
FOUR = ndimage.generate_binary_structure(2, 1)


def _edge(img):
    op = img[..., 3] > 0
    return ndimage.binary_dilation(~op, structure=FOUR) & op


# ---------------------------------------------------------------- co ban

def test_config_is_consistent():
    dsts = [e["dst"] for e in ASSETS]
    assert len(dsts) == len(set(dsts)), "trung ten file dich"
    assert config.PPU == 16
    for e in ASSETS:
        assert e["mode"] in ("checker", "alpha", "opaque", "hero", "hero_strip", "hero_compose"), e["dst"]
        assert e["role"] in ("hero", "enemy", "boss", "tiles", "props", "background"), e["dst"]
    for dst in config.KNOWN_UNDERSIZED:
        assert dst in dsts, f"KNOWN_UNDERSIZED tro toi asset khong ton tai: {dst}"


@pytest.mark.parametrize("entry", ASSETS, ids=asset_ids(ASSETS))
def test_output_exists_and_in_manifest(entry, records):
    img = load_output(entry["dst"])
    assert img.ndim == 3 and img.shape[2] == 4
    rec = records.get(entry["dst"])
    assert rec is not None, "thieu trong manifest"
    assert rec["ppu"] == config.PPU
    assert list(rec["size"]) == [img.shape[1], img.shape[0]], "manifest lech kich thuoc anh"
    assert (img[..., 3] > 0).sum() > 0, "anh rong"


@pytest.mark.parametrize("entry", ASSETS, ids=asset_ids(ASSETS))
def test_alpha_is_binary_and_clean(entry):
    """Pixel art dung: alpha chi 0 hoac 255, pixel trong suot khong giu mau rac."""
    img = load_output(entry["dst"])
    a = img[..., 3]
    assert set(np.unique(a)) <= {0, 255}
    assert not img[a == 0, :3].any(), "pixel trong suot con mau (gay vien khi loc anh)"


# ---------------------------------------------------------------- tach nen sach

@pytest.mark.parametrize("entry", CHECKER, ids=asset_ids(CHECKER))
def test_no_checker_on_sprite_edges(entry, records):
    """Mep vat the (pixel duc ke pixel trong suot) khong duoc la mau o ca-ro."""
    img = load_output(entry["dst"])
    levels = records[entry["dst"]]["checker_levels"]
    edge = _edge(img)
    bad = edge & checker_colored(img, levels)
    keep = np.zeros(edge.shape, bool)
    h, w = edge.shape
    for x0, y0, x1, y1 in entry.get("protect", []):   # vung da xam duoc bao ve thu cong
        keep[int(y0 * h):int(np.ceil(y1 * h)), int(x0 * w):int(np.ceil(x1 * w))] = True
    bad &= ~keep
    ratio = bad.sum() / max(1, edge.sum())
    assert ratio <= 0.01, f"{int(bad.sum())} px mau ca-ro o mep ({ratio:.1%})"


@pytest.mark.parametrize("entry", CHECKER, ids=asset_ids(CHECKER))
def test_no_floating_checker_islands(entry, records):
    """Khong con manh o ca-ro troi noi: cum tach roi ma toan pixel mau ca-ro."""
    img = load_output(entry["dst"])
    levels = records[entry["dst"]]["checker_levels"]
    op = img[..., 3] > 0
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    if not n:
        return
    chk = checker_colored(img, levels)
    idx = np.arange(1, n + 1)
    frac = ndimage.mean(chk, lab, idx)
    size = ndimage.sum(op, lab, idx)
    islands = (frac >= 0.9) & (size >= 1)
    assert islands.sum() == 0, f"{int(islands.sum())} dao xam ca-ro ({int(size[islands].sum())} px)"


RESAMPLED = [e for e in ASSETS if not e["mode"].startswith("hero") and not e.get("exact")]


@pytest.mark.parametrize("entry", RESAMPLED, ids=asset_ids(RESAMPLED))
def test_no_dust_pixels(entry):
    """Khong con bui 1-2 pixel tach roi do thu nho (pixel art that `exact` giu nguyen y do hoa si)."""
    img = load_output(entry["dst"])
    op = img[..., 3] > 0
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    sizes = ndimage.sum(op, lab, np.arange(1, n + 1)) if n else np.array([])
    assert (sizes <= 2).sum() == 0, f"{int((sizes <= 2).sum())} cum bui"


@pytest.mark.parametrize("entry", [e for e in ASSETS if e.get("erase")],
                         ids=asset_ids([e for e in ASSETS if e.get("erase")]))
def test_text_labels_erased(entry, records):
    """Cac dong chu/nhan trong sheet nguon da bi xoa sach."""
    img = load_output(entry["dst"])
    for x0, y0, x1, y1 in records[entry["dst"]]["erase_native"]:
        assert not (img[y0:y1, x0:x1, 3] > 0).any(), f"con pixel trong vung chu {x0},{y0}-{x1},{y1}"


@pytest.mark.parametrize("entry", CHECKER, ids=asset_ids(CHECKER))
def test_source_watermark_removed(entry, records):
    """Dau ✦ (lop trang ban trong suot hinh sao 4 canh, goc phai duoi anh nguon) da duoc go:
    doc theo vien hinh sao, ben trong KHONG con sang deu hon ben ngoai."""
    img = load_output(entry["dst"])
    p = records[entry["dst"]]["period"]
    h, w = img.shape[:2]
    cx, cy, R = w - STAR_OFFSET[0] / p, h - STAR_OFFSET[1] / p, STAR_RADIUS / p
    th = np.linspace(0, 2 * np.pi, 360, endpoint=False)
    c3, s3 = np.cos(th) ** 3, np.sin(th) ** 3
    keep = np.hypot(c3, s3) > 0.3

    def at(scale):
        x = np.clip(np.round(cx + scale * c3[keep]).astype(int), 0, w - 1)
        y = np.clip(np.round(cy + scale * s3[keep]).astype(int), 0, h - 1)
        return img[y, x]

    p_in, p_out = at(R - 2), at(R + 2)
    ok = (p_in[:, 3] > 0) & (p_out[:, 3] > 0) & (p_out[:, :3].mean(1) < 215)
    if ok.sum() < 20:
        return                      # vung sao nam tren nen trong suot / da xoa: khong con gi de lo
    r = ((p_in[:, :3].astype(float) - p_out[:, :3]) / np.maximum(255.0 - p_out[:, :3], 1)).mean(1)[ok]
    # da go: trung vi ~0 (<= 0.04 tren cac sheet); chua go: >= 0.2 (do duc that ~0.5)
    med = float(np.median(r))
    assert med < 0.1, f"ben trong vien sao van sang hon {med:.2f} -> dau ✦ con"


# ---------------------------------------------------------------- dung pixel

def _block_uniformity(img: np.ndarray, k: int) -> float:
    best = 0.0
    h, w = img.shape[:2]
    for py in range(k):
        for px in range(k):
            sub = img[py:py + (h - py) // k * k, px:px + (w - px) // k * k].astype(int)
            H, W = sub.shape[0] // k, sub.shape[1] // k
            if H < 2 or W < 2:
                continue
            b = sub.reshape(H, k, W, k, 4)
            op = b[..., 3].min(axis=(1, 3)) > 0
            if op.sum() < 20:
                continue
            uni = np.abs(b - b[:, :1, :, :1, :]).max(axis=(1, 3, 4)) <= 3
            best = max(best, (uni & op).sum() / op.sum())
    return best


@pytest.mark.parametrize("entry", ASSETS, ids=asset_ids(ASSETS))
def test_one_texel_per_art_pixel(entry):
    """Anh da ve dung luoi goc: khong con la anh phong to (khoi k x k cung mau)."""
    img = load_output(entry["dst"])
    for k in (2, 3):
        u = _block_uniformity(img, k)
        assert u < 0.9, f"{u:.0%} khoi {k}x{k} dong nhat -> anh van bi phong to x{k}"


# ---------------------------------------------------------------- dong bo ti le

def test_hero_sheet_layout():
    e = next(x for x in ASSETS if x["role"] == "hero")
    img = load_output(e["dst"])
    fs, n = e["frame_size"], e["frames"]
    assert img.shape[:2] == (fs, fs * n)
    lo, hi = config.SCALE["hero_h"]
    bottoms, tops = [], []
    for i in range(n):
        op = img[:, i * fs:(i + 1) * fs, 3] > 0
        rows = np.flatnonzero(op.any(1))
        assert len(rows), f"khung {i + 1} rong"
        tops.append(rows[0])
        bottoms.append(rows[-1])
        assert lo <= rows[-1] - rows[0] + 1 <= hi, f"khung {i + 1} cao {rows[-1] - rows[0] + 1}px"
    assert max(bottoms) - min(bottoms) <= 1, f"chan nhan vat khong thang hang: {bottoms}"


STRIPS = [e for e in ASSETS if e["mode"] in ("hero_strip", "hero_compose")]


@pytest.mark.parametrize("entry", STRIPS, ids=asset_ids(STRIPS))
def test_hero_strip_layout(entry):
    """Dai dong tac: n o cell x cell, khong khung rong, khong cham mep o (khong bi cat),
    tam than giua o; khung dung dat: chan cach day 1px nhu hero_idle va cung ti le."""
    img = load_output(entry["dst"])
    c, n = entry["cell"], entry["frames"]
    assert img.shape[:2] == (c, c * n)
    lo, hi = config.SCALE["hero_h"]
    for i in range(n):
        op = img[:, i * c:(i + 1) * c, 3] > 0
        rows, cols = np.flatnonzero(op.any(1)), np.flatnonzero(op.any(0))
        assert len(rows), f"khung {i + 1} rong"
        assert rows[0] > 0 and cols[0] > 0 and cols[-1] < c - 1, f"khung {i + 1} cham mep o -> bi cat"
        if entry.get("align", "feet") == "feet":
            assert rows[-1] == c - 2, f"khung {i + 1}: chan o hang {rows[-1]}, can {c - 2}"
            assert rows[-1] - rows[0] + 1 <= hi + 8, f"khung {i + 1} cao {rows[-1] - rows[0] + 1}px"
        else:
            mid = (rows[0] + rows[-1] + 1) / 2
            assert abs(mid - c / 2) <= 1, f"khung nhay {i + 1} lech tam doc {mid}"


def test_hero_strips_match_idle_scale():
    """Nguoi dung thang (dai chi sung xuong 270) cao bang hero_idle (+-3px)."""
    idle = load_output(next(x for x in ASSETS if x["role"] == "hero")["dst"])
    strip = load_output("Player/hero_aim_270.png")
    hi = np.flatnonzero((idle[:, :48, 3] > 0).any(1))
    hs = np.flatnonzero((strip[:, :64, 3] > 0).any(1))
    assert abs((hs[-1] - hs[0]) - (hi[-1] - hi[0])) <= 3, (hs[-1] - hs[0] + 1, hi[-1] - hi[0] + 1)


@pytest.mark.parametrize("entry", STRIPS, ids=asset_ids(STRIPS))
def test_hero_strip_watermark_and_background_removed(entry):
    """Khong con dau ✦ o goc duoi phai khung cuoi va khong con nen trang dac."""
    img = load_output(entry["dst"])
    c = entry["cell"]
    last = img[:, -c:]
    corner = last[int(c * 0.8):, int(c * 0.75):, 3] > 0
    assert not corner.any(), "con pixel o goc duoi phai khung cuoi (dau ✦?)"
    assert (img[..., 3] == 0).mean() > 0.6, "nen trang chua tach"


def test_hero_sparkle_removed():
    """Khung 5 cua idle.png nguon co dau ✦ tren ong quan: so voi khung 4 khong duoc sang hon."""
    e = next(x for x in ASSETS if x["role"] == "hero")
    img = load_output(e["dst"]).astype(int)
    fs = e["frame_size"]
    src_w = 256
    x0, y0, x1, y1 = [int(round(v * fs / src_w)) for v in e["sparkle"][1]]

    def bright(i):
        sub = img[y0:y1 + 1, i * fs + x0:i * fs + x1 + 1]
        return int(((sub[..., 3] > 0) & (sub[..., :3].min(2) >= 170)).sum())

    assert bright(4) <= bright(3) + 1


@pytest.mark.parametrize("entry", SPRITES, ids=asset_ids(SPRITES))
def test_character_scale_synced(entry):
    """Quai/boss cung thang voi nhan vat chinh (hero 48px)."""
    img = load_output(entry["dst"])
    fh = figure_height(img[..., 3] > 0)
    lo, hi = config.SCALE["enemy_h" if entry["role"] == "enemy" else "boss_h"]
    if entry["dst"] in config.KNOWN_UNDERSIZED:
        assert fh < lo, "da du chuan -> bo khoi KNOWN_UNDERSIZED"
        pytest.skip(config.KNOWN_UNDERSIZED[entry["dst"]])
    assert lo <= fh <= hi, f"chieu cao hinh {fh:.0f}px ngoai [{lo},{hi}]"


@pytest.mark.parametrize("entry", [e for e in ASSETS if e["role"] == "background"],
                         ids=asset_ids([e for e in ASSETS if e["role"] == "background"]))
def test_background_covers_screen(entry):
    img = load_output(entry["dst"])
    mw, mh = config.SCALE["background_min"]
    ok = img.shape[1] >= mw and img.shape[0] >= mh
    if entry["dst"] in config.KNOWN_UNDERSIZED:
        assert not ok, "da du chuan -> bo khoi KNOWN_UNDERSIZED"
        pytest.skip(config.KNOWN_UNDERSIZED[entry["dst"]])
    assert ok


def test_same_sheet_family_same_pixel_size(records):
    """Cac sheet cung nguon (cung tac gia/cung bo) dung CUNG kich thuoc pixel nghe thuat."""
    fam = defaultdict(set)
    for e in ASSETS:
        if e["role"] in ("tiles", "props", "background"):
            fam[e["src"].rsplit("/", 1)[0]].add(round(records[e["dst"]]["period"], 3))
    mixed = {k: v for k, v in fam.items() if len(v) > 1}
    assert not mixed, f"cung bo nhung khac chu ky: {mixed}"


def test_smooth_sources_never_upscaled(records):
    """Khong phong to: moi asset dung >= 1 px nguon cho 1 pixel nghe thuat (anh mem >= 2.5)."""
    for e in ASSETS:
        p = records[e["dst"]]["period"]
        assert p >= 1.0, e["dst"]
        if not e["mode"].startswith("hero") and not e.get("exact") and "native" not in e and "period" not in e:
            assert p >= config.MIN_SMOOTH_PERIOD - 1e-6, f"{e['dst']}: chu ky {p}"
