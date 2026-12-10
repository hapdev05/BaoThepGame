"""Fixtures dung chung cho test pipeline asset.

Chay:  cd Tools/AssetPipeline && python -m pytest
(Test doc anh trong config.OUTPUT_ROOT va manifest -> chay run_pipeline.py truoc.)
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import numpy as np
import pytest
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))

from pixelpipe import config  # noqa: E402


@pytest.fixture(scope="session")
def manifest() -> dict:
    if not config.MANIFEST.exists():
        pytest.fail(f"Chua co manifest {config.MANIFEST}: chay `python run_pipeline.py` truoc")
    return json.loads(config.MANIFEST.read_text("utf-8"))


@pytest.fixture(scope="session")
def records(manifest) -> dict:
    return {a["dst"]: a for a in manifest["assets"]}


_cache: dict = {}


def load_output(dst: str) -> np.ndarray:
    if dst not in _cache:
        p = config.OUTPUT_ROOT / dst
        if not p.exists():
            pytest.fail(f"Thieu anh dau ra {p}: chay `python run_pipeline.py`")
        _cache[dst] = np.asarray(Image.open(p).convert("RGBA"))
    return _cache[dst]


def asset_ids(entries):
    return [e["dst"] for e in entries]
