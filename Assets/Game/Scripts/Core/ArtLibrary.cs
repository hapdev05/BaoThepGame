using System;
using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>Cac sheet trong Assets/Art ma game dung (thu tu = chi so trong ArtLibrary.sheets).</summary>
    public enum Sheet
    {
        Hero, SoldierArmor, SoldierParka, IceTank, RoboAI,
        JungleTiles, IceBaseTiles, SpaceFloor, SpaceBridge, SpaceDefense, SpaceObstacles,
        // map 2, 3, 5, 6 (them sau: giu thu tu cu o tren)
        NeonTiles, NeonBgFar, NeonBgMid, Ufo,
        IceObstacles, IceDecor, IceKing,
        RuinsA, RuinsB, RuinsGolem,
        MarsTerrain, MarsHazards, MarsSky, LavaGolem,
        // dong tac nhan vat chinh (Phi ve them): moi sheet 6 o 64x64
        HeroRun, HeroJump, HeroCrouchShoot, HeroAim45, HeroAim90, HeroAim270,
        HeroStandShoot,   // tam: ghep tu ngoi ban + chan dung (chua co dai ve that)
    }

    /// <summary>
    /// Mot khung hinh cat tu sheet. x, y, w, h tinh nhu khi xem file PNG (goc tren-trai).
    /// px, py = diem pivot tinh bang pixel tu goc DUOI-trai cua khung (quy uoc cua Unity).
    /// </summary>
    [Serializable]
    public struct Frame : IEquatable<Frame>
    {
        public Sheet sheet;
        public int x, y, w, h;
        public float px, py;

        public Frame(Sheet sheet, int x, int y, int w, int h, float px, float py)
        {
            this.sheet = sheet; this.x = x; this.y = y; this.w = w; this.h = h; this.px = px; this.py = py;
        }

        public static Frame BottomCenter(Sheet s, int x, int y, int w, int h) => new Frame(s, x, y, w, h, w * 0.5f, 0f);
        public static Frame TopLeft(Sheet s, int x, int y, int w, int h) => new Frame(s, x, y, w, h, 0f, h);
        public static Frame Center(Sheet s, int x, int y, int w, int h) => new Frame(s, x, y, w, h, w * 0.5f, h * 0.5f);

        public RectInt Rect => new RectInt(x, y, w, h);

        public bool Equals(Frame o) => sheet == o.sheet && x == o.x && y == o.y && w == o.w && h == o.h && px == o.px && py == o.py;
        public override bool Equals(object obj) => obj is Frame f && Equals(f);
        public override int GetHashCode() => HashCode.Combine((int)sheet, x, y, w, h, px, py);
        public override string ToString() => $"{sheet}({x},{y},{w}x{h})";
    }

    /// <summary>
    /// Tham chieu toi cac texture trong Assets/Art (gan san boi menu BAO THEP > Dung lai scene).
    /// Sprite duoc cat luc chay bang Sprite.Create: khong can slice tay trong Sprite Editor.
    /// </summary>
    [CreateAssetMenu(menuName = "BAO THEP/Art Library", fileName = "ArtLibrary")]
    public class ArtLibrary : ScriptableObject
    {
        public const int PPU = 16;

        public static readonly string[] SheetPaths =
        {
            "Assets/Art/Player/hero_idle.png",
            "Assets/Art/Enemies/soldier_armor.png",
            "Assets/Art/Enemies/soldier_parka.png",
            "Assets/Art/Bosses/ice_tank.png",
            "Assets/Art/Bosses/robo_ai.png",
            "Assets/Art/Stages/S1_Jungle/jungle_tiles.png",
            "Assets/Art/Stages/S4_IceBase/icebase_tiles.png",
            "Assets/Art/Stages/S7_Space/space_floor.png",
            "Assets/Art/Stages/S7_Space/space_bridge.png",
            "Assets/Art/Stages/S7_Space/space_defense.png",
            "Assets/Art/Stages/S7_Space/space_obstacles.png",
            "Assets/Art/Stages/S2_Neon/neon_tiles.png",
            "Assets/Art/Stages/S2_Neon/bg_far.png",
            "Assets/Art/Stages/S2_Neon/bg_mid.png",
            "Assets/Art/Bosses/ufo.png",
            "Assets/Art/Stages/S3_IceMountain/ice_obstacles.png",
            "Assets/Art/Stages/S3_IceMountain/ice_decor.png",
            "Assets/Art/Bosses/ice_king.png",
            "Assets/Art/Stages/S5_Ruins/ruins_tiles_a.png",
            "Assets/Art/Stages/S5_Ruins/ruins_tiles_b.png",
            "Assets/Art/Enemies/ruins_golem_and_mobs.png",
            "Assets/Art/Stages/S6_Mars/mars_terrain.png",
            "Assets/Art/Stages/S6_Mars/mars_hazards.png",
            "Assets/Art/Stages/S6_Mars/mars_sky_decor.png",
            "Assets/Art/Bosses/lava_golem.png",
            "Assets/Art/Player/hero_run.png",
            "Assets/Art/Player/hero_jump.png",
            "Assets/Art/Player/hero_crouch_shoot.png",
            "Assets/Art/Player/hero_aim_45.png",
            "Assets/Art/Player/hero_aim_90.png",
            "Assets/Art/Player/hero_aim_270.png",
            "Assets/Art/Player/hero_stand_shoot.png",
        };

        public Texture2D[] sheets = new Texture2D[0];
        [Tooltip("Sprite-Unlit-Default cua URP: pixel art khong can den 2D")]
        public Material spriteMaterial;

        [NonSerialized] Dictionary<Frame, Sprite> cache;

        public Texture2D Tex(Sheet s)
        {
            int i = (int)s;
            return sheets != null && i < sheets.Length ? sheets[i] : null;
        }

        public Sprite Get(Frame f)
        {
            cache ??= new Dictionary<Frame, Sprite>();
            if (cache.TryGetValue(f, out var sp) && sp)
                return sp;
            var tex = Tex(f.sheet);
            if (tex == null || f.x < 0 || f.y < 0 || f.x + f.w > tex.width || f.y + f.h > tex.height)
            {
                Debug.LogWarning($"[BAO THEP] Thieu texture hoac khung ngoai anh: {f}");
                sp = PixelSprites.Placeholder(f.w, f.h, new Vector2(f.px / f.w, f.py / f.h));
            }
            else
            {
                var rect = new Rect(f.x, tex.height - f.y - f.h, f.w, f.h);
                sp = Sprite.Create(tex, rect, new Vector2(f.px / f.w, f.py / f.h), PPU, 0, SpriteMeshType.FullRect);
                sp.name = f.ToString();
            }
            cache[f] = sp;
            return sp;
        }

        public Sprite[] Get(Frame[] frames)
        {
            var arr = new Sprite[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                arr[i] = Get(frames[i]);
            return arr;
        }

        public SpriteRenderer AddRenderer(GameObject go, Sprite sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (spriteMaterial)
                sr.sharedMaterial = spriteMaterial;
            return sr;
        }

        /// <summary>Tao GameObject con co SpriteRenderer.</summary>
        public SpriteRenderer Spawn(string name, Transform parent, Sprite sprite, Vector2 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return AddRenderer(go, sprite, order);
        }
    }
}
