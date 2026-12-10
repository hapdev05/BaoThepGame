# BaoThepGame

**BÃO THÉP**: game bắn súng màn hình ngang 2D pixel art (run & gun), 7 màn chơi.

- Unity **6000.3.22f1**, Universal Render Pipeline 2D, C#
- Mở dự án bằng Unity Hub, rồi dùng menu **BAO THEP → Chơi từ đầu (Menu + Play)**
- Báo cáo chi tiết: [Docs/BaoCao_BaoThep.pdf](Docs/BaoCao_BaoThep.pdf)

## Thư mục

| Thư mục | Nội dung |
|---|---|
| `Assets/Game` | Mã nguồn game, editor tools, test |
| `Assets/Art` | Sprite đã xử lý (pixel gốc, 16 px/đơn vị) |
| `Assets/Scenes` | Menu và Map1 … Map7 |
| `Tools/AssetPipeline` | Pipeline Python chuyển ảnh gốc thành sprite game |
| `Tools/ArtSource` | Ảnh gốc nhân vật |
| `Docs` | Báo cáo dự án |

## Asset pipeline

```
python Tools/AssetPipeline/run_pipeline.py
python -m pytest Tools/AssetPipeline/tests
```
