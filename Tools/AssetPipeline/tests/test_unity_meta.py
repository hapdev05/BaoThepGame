"""Kiem tra file .meta do Unity tao (sau khi Unity import Assets/Art): dung chuan pixel art.
Bo qua neu Unity chua import (chua co .meta) - khi do chay EditMode test trong Unity Test Runner."""
from __future__ import annotations

import re

import pytest

from conftest import asset_ids
from pixelpipe import config

ASSETS = config.ASSETS


def _meta(entry):
    p = config.OUTPUT_ROOT / (entry["dst"] + ".meta")
    if not p.exists():
        pytest.skip("chua co .meta (mo Unity de import Assets/Art)")
    return p.read_text("utf-8")


def _int(text, key):
    m = re.search(rf"^\s*{key}: (-?\d+)", text, re.M)
    assert m, f"khong thay {key} trong .meta"
    return int(m.group(1))


@pytest.mark.parametrize("entry", ASSETS, ids=asset_ids(ASSETS))
def test_meta_pixel_perfect(entry):
    t = _meta(entry)
    assert _int(t, "textureType") == 8, "phai la Sprite"
    assert _int(t, "spritePixelsToUnits") == config.PPU
    assert _int(t, "filterMode") == 0, "loc Point"
    assert _int(t, "enableMipMap") == 0
    assert _int(t, "nPOTScale") == 0
    # cai dat nen cua nen tang mac dinh (cac nen tang khac chi co hieu luc khi overridden: 1)
    block = t.split("buildTarget: DefaultTexturePlatform", 1)
    assert len(block) == 2, "thieu platformSettings mac dinh"
    assert _int(block[1].split("- serializedVersion", 1)[0], "textureCompression") == 0, "khong nen"
    for b in re.split(r"- serializedVersion: \d+\n", t)[1:]:
        if re.search(r"^\s*overridden: 1", b, re.M):
            assert _int(b, "textureCompression") == 0, "nen tang override dang bat nen"
