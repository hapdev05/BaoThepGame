"""Danh sach asset can xu ly: nguon (thu muc game cua nhom) -> dich (Assets/Art trong Unity).

mode:
  checker : nen ca-ro gia ve chet vao anh -> tach nen + khoi phuc luoi pixel
  alpha   : da co nen trong suot that -> khoi phuc luoi pixel, alpha nhi phan
  opaque  : anh nen (background) khong trong suot -> khoi phuc luoi pixel
  hero    : nhan vat ve tay (khong phai pixel art) -> thu nho dien tich ve khung frame_size, va dau ✦

extra_levels: muc xam ca-ro phu (ca-ro ve ben trong khung, khac muc nen ngoai).
protect: vung (ty le 0..1) chua vat the trung mau o ca-ro -> khong bi tach nham.
erase: cac hinh chu nhat (ty le 0..1 cua anh goc: x0, y0, x1, y1) chua chu/nhan can xoa.
period: chu ky co dinh (px nguon / 1 pixel nghe thuat). exact=True: anh la pixel art phong to nguyen lan.
native: kich thuoc khoi pixel goc (anh co luoi) -> period luon la boi so nguyen cua native.
target_h: chieu cao hinh (px nghe thuat) mong muon -> tu tinh period de DONG BO ti le giua cac asset.
"""
from __future__ import annotations

import os
from pathlib import Path

PPU = 16  # 1 don vi Unity = 16 pixel nghe thuat, dung chung cho MOI asset

# Thang dong bo (px nghe thuat). Test kiem tra cac nguong nay.
SCALE = dict(tile=16, hero_frame=48, hero_h=(38, 48), enemy_h=(34, 56), boss_h=(56, 200),
             background_min=(480, 270))

SOURCE_ROOT = Path(os.environ.get(
    "GAME_ASSET_SOURCE", r"D:\download\game-20261206T051122Z-1-001\game"))
PROJECT_ROOT = Path(__file__).resolve().parents[3]
OUTPUT_ROOT = Path(os.environ.get("ART_OUTPUT_ROOT", PROJECT_ROOT / "Assets" / "Art"))
# Asset nhom gui them de ngay trong repo (khong nam trong thu muc nguon chung): entry co local=True
LOCAL_SOURCE_ROOT = PROJECT_ROOT / "Tools" / "ArtSource"
MANIFEST = Path(os.environ.get(
    "ART_MANIFEST", PROJECT_ROOT / "Tools" / "AssetPipeline" / "asset_manifest.json"))

HERO_PERIOD = 19.8

ASSETS = [
    # ---- Nhan vat chinh (Phi) ----
    dict(src="Phi/assets/charactor/animation/idle.png", dst="Player/hero_idle.png", role="hero",
         mode="hero", frame_size=48, frames=5,
         sparkle=(4, (130, 150, 185, 215))),  # khung 5 (chi so 4), vung ong quan co dau ✦

    # Dong tac moi cua Phi (anh ve 4096x1024, 6 khung/dai, ~890px nguoi dung thang).
    # Chu ky chung 19.8 px nguon / 1 px nghe thuat -> nguoi dung cao ~45px, bang hero_idle.
    # Moi dai ra 6 o 64x64: tam than giua o, chan cach day 1px (nhu hero_idle).
    dict(src="Player/run.png", local=True, dst="Player/hero_run.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD),
    dict(src="Player/Jump Spin.png", local=True, dst="Player/hero_jump.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD, align="center"),
    dict(src="Player/cúi bắn.png", local=True, dst="Player/hero_crouch_shoot.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD),
    dict(src="Player/45.png", local=True, dst="Player/hero_aim_45.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD),
    dict(src="Player/90.png", local=True, dst="Player/hero_aim_90.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD),
    dict(src="Player/270.png", local=True, dst="Player/hero_aim_270.png", role="hero",
         mode="hero_strip", frames=6, cell=64, period=HERO_PERIOD),
    # TAM: chua co dai "dung ban ngang" -> ghep than tren cua ngoi ban (sung ngang, lua nong) len chan dung cua dai 45.
    # Khi nhom ve dai that: thay entry nay bang hero_strip nhu tren.
    dict(src="Player/cúi bắn.png", local=True, dst="Player/hero_stand_shoot.png", role="hero",
         mode="hero_compose", frames=6, cell=64, upper="Player/hero_crouch_shoot.png", legs="Player/hero_aim_45.png",
         legs_frame=0, upper_cut=43, shift=10),

    # ---- Quai ----
    dict(src="Minh/asset/player.png", dst="Enemies/soldier_armor.png", role="enemy",
         mode="alpha", target_h=42),
    dict(src="Duy/asset/Map3/Mob3.png", dst="Enemies/soldier_parka.png", role="enemy",
         mode="checker", target_h=46, native=6.49,
         erase=[(0.0, 0.70, 1.0, 1.0)]),  # dong chu IDLE/WALKING/... o day
    dict(src="Duy/asset/Map4/Boss+Mob.png", dst="Enemies/ruins_golem_and_mobs.png", role="boss",
         mode="checker", target_h=120, native=3.0,
         erase=[(0.30, 0.0, 0.70, 0.075),   # tieu de "TONG DAN QUAI VAT..."
                (0.0, 0.485, 1.0, 0.535),   # nhan GIAI DOAN 1/2/3
                (0.0, 0.555, 1.0, 0.62),    # tieu de 3 nhom quai nho
                (0.0, 0.80, 0.75, 0.86),    # nhan DI BO/WALK/ATTACK/...
                (0.0, 0.93, 1.0, 1.0)]),    # nhan dong cuoi

    # ---- Boss ----
    dict(src="Duy/asset/Map3/Boss3.png", dst="Bosses/ice_tank.png", role="boss",
         mode="checker", target_h=96, native=4.55,
         erase=[(0.0, 0.90, 1.0, 1.0)]),
    dict(src="Giang/Boss/Boss map 1.png", dst="Bosses/lava_golem.png", role="boss",
         mode="alpha", target_h=96),
    dict(src="Giang/Boss/Boss map 2.png", dst="Bosses/ice_king.png", role="boss",
         mode="alpha", target_h=96),
    dict(src="Đat/Map+Boss/Boss/Robo_AI.png", dst="Bosses/robo_ai.png", role="boss",
         mode="checker", target_h=96),
    dict(src="Đat/Map+Boss/Boss/UFO.png", dst="Bosses/ufo.png", role="boss",
         mode="checker", target_h=66),

    # ---- Man 1: Rung (Phi) ---- cung bo sinh voi Map3 cua Duy: luoi goc 5.73px
    dict(src="Phi/assets/charactor/map/map1.png", dst="Stages/S1_Jungle/jungle_tiles.png", role="tiles",
         mode="checker", native=5.73,
         erase=[(0.0, 0.0, 1.0, 0.165),     # tieu de "...JUNGLE TILESET"
                (0.0, 0.355, 1.0, 0.41),    # nhan hang 1
                (0.0, 0.64, 1.0, 0.70),     # nhan hang 2
                (0.0, 0.925, 1.0, 1.0)],    # nhan hang 3
         # 3 o da xam co mat da trung mau o ca-ro (189) -> bao ve thu cong
         protect=[(0.748, 0.456, 0.849, 0.639), (0.863, 0.456, 0.966, 0.639),
                  (0.748, 0.724, 0.849, 0.922)]),

    # ---- Man 2: Thanh pho neon (Minh) ---- tile nguon ~81px -> 32px
    dict(src="Minh/asset/map1/tileset.png", dst="Stages/S2_Neon/neon_tiles.png", role="tiles",
         mode="alpha", period=81 / 32),
    # nen parallax: pixel art that, phong to x3
    dict(src="Minh/asset/map1/backgrounds/Nền 01 – Thành phố xa..png", dst="Stages/S2_Neon/bg_far.png",
         role="background", mode="opaque", period=3, exact=True),
    dict(src="Minh/asset/map1/backgrounds/Nền 02 – Tòa nhà trung cảnh..png", dst="Stages/S2_Neon/bg_mid.png",
         role="background", mode="alpha", period=3, exact=True),
    dict(src="Minh/asset/map1/backgrounds/Nền 03 – Đường phố neon.png", dst="Stages/S2_Neon/bg_near.png",
         role="background", mode="alpha", period=3, exact=True),

    # ---- Man 3: Nui bang (Giang) ---- vat the, chu ky chung 4.5
    dict(src="Giang/Map 2/Chướng ngại vật  pixel art.png", dst="Stages/S3_IceMountain/ice_obstacles.png",
         role="props", mode="alpha", period=4.5),
    dict(src="Giang/Map 2/Vật trang trí.png", dst="Stages/S3_IceMountain/ice_decor.png",
         role="props", mode="alpha", period=4.5),

    # ---- Man 4: Can cu bang (Duy) ---- luoi goc 5.73px, khoi 286px -> 50px (~3x16)
    dict(src="Duy/asset/Map3/Map3_paletools.png", dst="Stages/S4_IceBase/icebase_tiles.png", role="tiles",
         mode="checker", native=5.73,
         erase=[(0.0, 0.0, 1.0, 0.155),     # tieu de
                (0.0, 0.365, 1.0, 0.425),   # nhan hang 1
                (0.0, 0.64, 1.0, 0.70),     # nhan hang 2
                (0.0, 0.925, 1.0, 1.0)],    # nhan hang 3
         extra_levels=[118.0, 170.0]),  # ca-ro trong long ong nuoc: 118/170 (nen ngoai 127/184)

    # ---- Man 5: Phe tich (Duy) ---- tile nguon ~160px -> 32px, chu ky chung 5
    dict(src="Duy/asset/Map4/Map4.1_paletools.png", dst="Stages/S5_Ruins/ruins_tiles_a.png", role="tiles",
         mode="checker", period=5.0),
    dict(src="Duy/asset/Map4/Map4.2_paletools.png", dst="Stages/S5_Ruins/ruins_tiles_b.png", role="tiles",
         mode="checker", period=5.0),

    # ---- Man 6: Sao Hoa (Dat) ---- tile nguon ~170px -> 32px, chu ky chung 170/32
    dict(src="Đat/Map+Boss/Map/Map_2/dia_hinh.png", dst="Stages/S6_Mars/mars_terrain.png", role="tiles",
         mode="checker", period=170 / 32),
    dict(src="Đat/Map+Boss/Map/Map_2/Căn Cứ Quân Sự & Bệ Nhảy.png", dst="Stages/S6_Mars/mars_base.png", role="tiles",
         mode="checker", period=170 / 32),
    dict(src="Đat/Map+Boss/Map/Map_2/(Trang Trí & Bầu Trời).png", dst="Stages/S6_Mars/mars_sky_decor.png", role="tiles",
         mode="checker", period=170 / 32),
    dict(src="Đat/Map+Boss/Map/Map_2/Mối Nguy Hiểm & Sinh Vật.png", dst="Stages/S6_Mars/mars_hazards.png", role="tiles",
         mode="checker", period=170 / 32),
    # Giang Map 1: pixel art 16px THAT, phong to x4 -> tra ve dung 16px
    dict(src="Giang/Map 1/Địa hình.png", dst="Stages/S6_Mars/lava_terrain.png", role="tiles",
         mode="alpha", period=4, exact=True),
    dict(src="Giang/Map 1/Căn cứ.png", dst="Stages/S6_Mars/lava_base.png", role="tiles",
         mode="alpha", period=4, exact=True),
    dict(src="Giang/Map 1/Chướng ngại vật.png", dst="Stages/S6_Mars/lava_obstacles.png", role="tiles",
         mode="alpha", period=4, exact=True),
    dict(src="Giang/Map 1/Trang trí.png", dst="Stages/S6_Mars/lava_decor.png", role="tiles",
         mode="alpha", period=4, exact=True),

    # ---- Man 7: Tram vu tru (Dat) ---- tile nguon ~220px -> 32px, chu ky chung 220/32
    dict(src="Đat/Map+Boss/Map/Map_1/map1_san_thep_16x16.png", dst="Stages/S7_Space/space_floor.png", role="tiles",
         mode="checker", period=220 / 32,
         extra_levels=[77.0]),  # o ca-ro TOI (77/90) ve ben trong khung tile, khac nen ngoai 92/122
    dict(src="Đat/Map+Boss/Map/Map_1/map1_cau_nang_luong_16x16.png", dst="Stages/S7_Space/space_bridge.png", role="tiles",
         mode="checker", period=220 / 32),
    dict(src="Đat/Map+Boss/Map/Map_1/map1_he_thong_phong_thu_16x16.png", dst="Stages/S7_Space/space_defense.png", role="tiles",
         mode="checker", period=220 / 32),
    dict(src="Đat/Map+Boss/Map/Map_1/map1_vat_can_quan_su_16x16.png", dst="Stages/S7_Space/space_obstacles.png", role="tiles",
         mode="checker", period=220 / 32),
]

# Asset nho hon thang chuan, khong the dat chuan neu khong phong to pixel (vi pham "dung pixel").
# Giu kich thuoc goc va ghi ro de nhom ve lai.
KNOWN_UNDERSIZED = {
    "Bosses/ice_king.png": "Sheet goc chi cao ~148px/khung (40 khung trong 1536x1024): toi da ~59px "
                           "o 2.5px/khoi. Can ve lai sheet lon hon de lam boss.",
    "Stages/S2_Neon/bg_far.png": "Nen goc 480x320 la pixel x3 -> 160x107px; can ve lai >= 480x270 de phu man hinh.",
    "Stages/S2_Neon/bg_mid.png": "Nhu bg_far.",
    "Stages/S2_Neon/bg_near.png": "Nhu bg_far.",
}

MIN_SMOOTH_PERIOD = 2.5   # anh mem (khong co luoi): toi thieu 2.5px nguon / 1 pixel -> net pixel ro

# Anh "full map" chi de tham khao bo cuc, khong dua vao game.
REFERENCE_ONLY = [
    "Phi/assets/charactor/map/map1(1).png",  # anh concept man hinh choi
    "Minh/asset/map1/full map1.png",
    "Giang/Map 1/Map_Full (1).png",
    "Giang/Map 2/Mapfull.png",
    "Đat/Map+Boss/Map/Map_1/map full__1.png",
    "Đat/Map+Boss/Map/Map_2/Map Full _2.png",
]
