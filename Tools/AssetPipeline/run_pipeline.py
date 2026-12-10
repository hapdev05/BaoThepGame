"""Chay toan bo pipeline asset.

    python Tools/AssetPipeline/run_pipeline.py                # xu ly tat ca
    python Tools/AssetPipeline/run_pipeline.py --only ufo     # chi file co 'ufo' trong ten dich
    python Tools/AssetPipeline/run_pipeline.py --preview D:/tmp/preview   # them anh xem thu tren nen toi

Ket qua: Assets/Art/**.png (pixel goc, alpha 0/255) + Tools/AssetPipeline/asset_manifest.json
"""
from __future__ import annotations

import argparse
import json
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from pixelpipe import config  # noqa: E402
from pixelpipe.process import process  # noqa: E402


def save_preview(img: np.ndarray, path: Path) -> None:
    h, w = img.shape[:2]
    zoom = max(1, min(4, 1600 // max(w, 1)))
    bg = np.zeros((h, w, 3), np.uint8)
    bg[...] = (40, 0, 60)  # nen tim dam: lo ra moi vet xam sot
    a = img[..., 3:4] / 255.0
    comp = (img[..., :3] * a + bg * (1 - a)).astype(np.uint8)
    Image.fromarray(comp).resize((w * zoom, h * zoom), Image.NEAREST).save(path)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--preview", default="")
    args = ap.parse_args()

    manifest = {"ppu": config.PPU, "source_root": str(config.SOURCE_ROOT), "assets": [],
                "reference_only": config.REFERENCE_ONLY}
    old = {}
    if config.MANIFEST.exists():
        old = {a["dst"]: a for a in json.loads(config.MANIFEST.read_text("utf-8")).get("assets", [])}

    for entry in config.ASSETS:
        if args.only and args.only not in entry["dst"]:
            if entry["dst"] in old:
                manifest["assets"].append(old[entry["dst"]])
            continue
        src = (config.LOCAL_SOURCE_ROOT if entry.get("local") else config.SOURCE_ROOT) / entry["src"]
        dst = config.OUTPUT_ROOT / entry["dst"]
        t = time.time()
        res = process(entry, src)
        dst.parent.mkdir(parents=True, exist_ok=True)
        Image.fromarray(res.image, "RGBA").save(dst, optimize=True)
        if args.preview:
            p = Path(args.preview) / (entry["dst"].replace("/", "__"))
            p.parent.mkdir(parents=True, exist_ok=True)
            save_preview(res.image, p)
        h, w = res.image.shape[:2]
        rec = dict(src=entry["src"], dst=entry["dst"], mode=entry["mode"], role=entry.get("role"),
                   target_h=entry.get("target_h"), native=entry.get("native"), exact=entry.get("exact", False),
                   period=round(res.period, 3), confidence=round(res.confidence, 2),
                   size=[w, h], ppu=config.PPU,
                   checker_levels=[round(v, 1) for v in res.checker_levels] if res.checker_levels else None,
                   erase_native=res.erase_native, notes=res.notes)
        if entry["mode"] in ("hero", "hero_strip", "hero_compose"):
            rec["frames"] = entry["frames"]
        manifest["assets"].append(rec)
        print(f"{entry['dst']:48s} {entry['mode']:7s} period={res.period:6.2f} "
              f"conf={res.confidence:6.1f} -> {w}x{h}  ({time.time() - t:.1f}s) {'; '.join(res.notes)}")

    config.MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), "utf-8")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
