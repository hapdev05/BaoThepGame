using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    public enum TileKind { Solid, OneWay, Hazard, Decor }
    public enum BossKind { FortressGate, IceTank, RoboAI, Ufo, IceKing, RuinsGolem, LavaGolem }
    public enum Backdrop { Jungle, IceBase, Space, Neon, IceMountain, Ruins, Mars }

    /// <summary>1 loai o tren ban do: cat tu sheet nao, dat lech bao nhieu pixel so voi goc tren-trai cua o.</summary>
    public readonly struct TileDef
    {
        public readonly Frame frame;
        public readonly TileKind kind;
        public readonly int offX, offY;     // pixel, offY duong = dich xuong
        public readonly Color tint;

        public TileDef(Sheet sheet, int x, int y, int w, int h, TileKind kind, int offX = 0, int offY = 0, Color? tint = null)
        {
            frame = Frame.TopLeft(sheet, x, y, w, h);
            this.kind = kind; this.offX = offX; this.offY = offY;
            this.tint = tint ?? Color.white;
        }
    }

    /// <summary>Ky hieu dung chung cho moi man (ngoai cac o dia hinh khai bao rieng trong tung man).</summary>
    public static class Legend
    {
        public const char Empty = '.';
        public const char PlayerStart = 'P';
        public const char Runner = 'r';       // linh giap chay toi
        public const char Spawner = 's';      // diem lien tuc tha linh chay tu mep phai man hinh
        public const char Gunner = 'k';       // linh ao phao dung ban loat 3 vien
        public const char Turret = 't';       // thap sung
        public const char Checkpoint = 'C';
        public const char Boss = 'Z';         // vi tri boss (man hinh cuoi cua man)
        // '1'..'5' = hop bay chua vat pham: 1 Toa, 2 Lien thanh, 3 Laser, 4 Ten lua, 5 Them mang

        public static bool IsSpawn(char c) =>
            c == PlayerStart || c == Runner || c == Spawner || c == Gunner || c == Turret || c == Checkpoint || c == Boss || (c >= '1' && c <= '5');
    }

    public class StageDef
    {
        public string id, title, subtitle, bossName;
        public int cellW, cellH;            // kich thuoc o (pixel)
        public string[] map;
        public Dictionary<char, TileDef> tiles;
        public Color skyTop, skyBottom, fill;
        public Backdrop backdrop;
        public BossKind boss;
        /// <summary>Hinh thap sung rieng cua man (vd. linh da o Phe tich). null = thap sung mac dinh.</summary>
        public Frame? turret;
        /// <summary>Boss bay (khong can dung tren dat).</summary>
        public bool FlyingBoss => boss == BossKind.RoboAI || boss == BossKind.Ufo;

        /// <summary>"MÀN 1" (phan truoc dau — cua title).</summary>
        public string Number => title.Split('—')[0].Trim();
        /// <summary>"RỪNG RẬM" (phan sau dau — cua title).</summary>
        public string Name => title.Contains("—") ? title.Substring(title.IndexOf('—') + 1).Trim() : title;

        public int Rows => map.Length;
        public int Cols
        {
            get
            {
                int m = 0;
                foreach (var r in map) m = Mathf.Max(m, r.Length);
                return m;
            }
        }
        public float CellW => cellW / (float)ArtLibrary.PPU;
        public float CellH => cellH / (float)ArtLibrary.PPU;
        public float Width => Cols * CellW;
        public float Height => Rows * CellH;

        public char At(int c, int r) => r >= 0 && r < map.Length && c >= 0 && c < map[r].Length ? map[r][c] : Legend.Empty;

        /// <summary>Goc tren-trai cua o (c, r) trong the gioi. Hang 0 o tren cung, day ban do o y = 0.</summary>
        public Vector2 CellTopLeft(int c, int r) => new Vector2(c * CellW, (Rows - r) * CellH);
        public Vector2 CellBottomCenter(int c, int r) => new Vector2((c + 0.5f) * CellW, (Rows - r - 1) * CellH);

        public bool IsKind(int c, int r, TileKind k) => tiles.TryGetValue(At(c, r), out var t) && t.kind == k;
    }

    public static class Stages
    {
        /// <summary>7 man theo thu tu choi trong plan.</summary>
        public static readonly StageDef[] All = { Jungle(), Neon(), IceMountain(), IceBase(), Ruins(), Mars(), Space() };

        static readonly Color DecorTint = new Color(0.78f, 0.82f, 0.78f);

        static StageDef Jungle() => new StageDef
        {
            id = "S1", title = "MÀN 1 — RỪNG RẬM", subtitle = "Phá cổng pháo đài của quân xâm lược",
            bossName = "CỔNG PHÁO ĐÀI", boss = BossKind.FortressGate, backdrop = Backdrop.Jungle,
            cellW = 48, cellH = 46, map = StageMaps.Jungle,
            skyTop = new Color32(36, 70, 120, 255), skyBottom = new Color32(150, 200, 190, 255), fill = new Color32(70, 42, 24, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.JungleTiles, 15, 47, 48, 46, TileKind.Solid) },
                { 'g', new TileDef(Sheet.JungleTiles, 70, 47, 48, 46, TileKind.Solid) },
                { 'D', new TileDef(Sheet.JungleTiles, 128, 47, 48, 46, TileKind.Solid) },
                { 'B', new TileDef(Sheet.JungleTiles, 353, 119, 48, 46, TileKind.Solid) },
                { 'M', new TileDef(Sheet.JungleTiles, 410, 189, 48, 46, TileKind.Solid) },
                { '=', new TileDef(Sheet.JungleTiles, 185, 69, 48, 24, TileKind.OneWay) },
                { 'b', new TileDef(Sheet.JungleTiles, 70, 193, 48, 38, TileKind.OneWay, 0, -26) },
                { 'w', new TileDef(Sheet.JungleTiles, 242, 47, 48, 46, TileKind.Hazard) },
                { 'W', new TileDef(Sheet.JungleTiles, 15, 197, 48, 46, TileKind.Hazard) },
                { '|', new TileDef(Sheet.JungleTiles, 297, 119, 48, 46, TileKind.Decor, tint: DecorTint) },
                { '*', new TileDef(Sheet.JungleTiles, 297, 47, 48, 46, TileKind.Decor, tint: DecorTint) },
                { '&', new TileDef(Sheet.JungleTiles, 354, 47, 48, 46, TileKind.Decor, tint: DecorTint) },
            },
        };

        static StageDef IceBase() => new StageDef
        {
            id = "S4", title = "MÀN 4 — CĂN CỨ BĂNG", subtitle = "Cẩn thận hố gai băng",
            bossName = "XE TĂNG BĂNG", boss = BossKind.IceTank, backdrop = Backdrop.IceBase,
            cellW = 48, cellH = 48, map = StageMaps.IceBase,
            skyTop = new Color32(10, 18, 42, 255), skyBottom = new Color32(70, 110, 150, 255), fill = new Color32(38, 50, 66, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.IceBaseTiles, 15, 46, 48, 48, TileKind.Solid) },
                { 'g', new TileDef(Sheet.IceBaseTiles, 70, 46, 48, 48, TileKind.Solid) },
                { 'D', new TileDef(Sheet.IceBaseTiles, 15, 120, 48, 48, TileKind.Solid) },
                { 'B', new TileDef(Sheet.IceBaseTiles, 296, 190, 48, 48, TileKind.Solid) },
                { 'M', new TileDef(Sheet.IceBaseTiles, 184, 46, 48, 48, TileKind.Solid) },
                { '=', new TileDef(Sheet.IceBaseTiles, 70, 193, 48, 24, TileKind.OneWay) },
                { '^', new TileDef(Sheet.IceBaseTiles, 355, 216, 48, 28, TileKind.Hazard, 0, 20) },
                { 'l', new TileDef(Sheet.IceBaseTiles, 129, 190, 19, 54, TileKind.Decor, 14, -6) },
                { 'a', new TileDef(Sheet.IceBaseTiles, 242, 191, 19, 26, TileKind.Decor, 14, 22) },
                { 'p', new TileDef(Sheet.IceBaseTiles, 296, 121, 48, 47, TileKind.Decor, tint: DecorTint) },
                { 'i', new TileDef(Sheet.IceBaseTiles, 355, 190, 48, 27, TileKind.Decor) },
            },
        };

        static StageDef Space() => new StageDef
        {
            id = "S7", title = "MÀN 7 — TRẠM VŨ TRỤ", subtitle = "Tiêu diệt Robot AI đầu não",
            bossName = "ROBOT AI", boss = BossKind.RoboAI, backdrop = Backdrop.Space,
            cellW = 34, cellH = 34, map = StageMaps.Space,
            skyTop = new Color32(4, 4, 14, 255), skyBottom = new Color32(26, 14, 48, 255), fill = new Color32(34, 34, 52, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.SpaceFloor, 10, 199, 34, 34, TileKind.Solid) },
                { 'g', new TileDef(Sheet.SpaceFloor, 45, 199, 34, 34, TileKind.Solid) },
                { 'D', new TileDef(Sheet.SpaceFloor, 45, 5, 34, 34, TileKind.Solid) },
                { 'd', new TileDef(Sheet.SpaceFloor, 45, 116, 34, 34, TileKind.Solid) },
                { 'B', new TileDef(Sheet.SpaceObstacles, 6, 45, 30, 33, TileKind.Solid, 2, 1) },
                { '=', new TileDef(Sheet.SpaceBridge, 180, 88, 34, 23, TileKind.OneWay) },
                { 'm', new TileDef(Sheet.SpaceDefense, 114, 206, 33, 32, TileKind.Decor, 0, 2) },
                { 'i', new TileDef(Sheet.SpaceDefense, 259, 81, 33, 49, TileKind.Decor, 0, -15) },
                { 'o', new TileDef(Sheet.SpaceDefense, 5, 16, 98, 53, TileKind.Decor, tint: new Color(0.55f, 0.6f, 0.7f)) },
                { '!', new TileDef(Sheet.SpaceDefense, 15, 175, 18, 20, TileKind.Decor, 8, 14) },
            },
        };

        // ------------------------------------------------------------------ map 2, 3, 5, 6
        static StageDef Neon() => new StageDef
        {
            id = "S2", title = "MÀN 2 — THÀNH PHỐ NEON", subtitle = "Đuổi đĩa bay ra khỏi thành phố",
            bossName = "ĐĨA BAY UFO", boss = BossKind.Ufo, backdrop = Backdrop.Neon,
            cellW = 28, cellH = 28, map = StageMaps.Neon,
            skyTop = new Color32(10, 6, 28, 255), skyBottom = new Color32(60, 24, 80, 255), fill = new Color32(42, 34, 66, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.NeonTiles, 4, 13, 28, 29, TileKind.Solid) },
                { 'g', new TileDef(Sheet.NeonTiles, 68, 13, 27, 29, TileKind.Solid) },
                { 'D', new TileDef(Sheet.NeonTiles, 4, 83, 27, 25, TileKind.Solid) },
                { 'd', new TileDef(Sheet.NeonTiles, 68, 83, 26, 26, TileKind.Solid) },
                { 'B', new TileDef(Sheet.NeonTiles, 5, 181, 27, 21, TileKind.Solid, 0, 7) },
                { '=', new TileDef(Sheet.NeonTiles, 3, 51, 28, 23, TileKind.OneWay) },
                { 'x', new TileDef(Sheet.NeonTiles, 131, 213, 26, 9, TileKind.Hazard, 1, 19) },
                { '|', new TileDef(Sheet.NeonTiles, 6, 207, 26, 37, TileKind.Decor, 0, -9) },
                { '*', new TileDef(Sheet.NeonTiles, 432, 209, 35, 37, TileKind.Decor, -4, -9) },
                { 'p', new TileDef(Sheet.NeonTiles, 4, 249, 29, 23, TileKind.Decor, 0, 5) },
                { 'n', new TileDef(Sheet.NeonTiles, 295, 210, 46, 31, TileKind.Decor, -9, -3) },
                { 'b', new TileDef(Sheet.NeonTiles, 244, 210, 46, 34, TileKind.Decor, -9, -6) },
                { 'a', new TileDef(Sheet.NeonTiles, 366, 180, 30, 23, TileKind.Decor, -1, 5) },
            },
        };

        static StageDef IceMountain() => new StageDef
        {
            id = "S3", title = "MÀN 3 — NÚI BĂNG", subtitle = "Vượt đỉnh núi, hạ Vua Băng",
            bossName = "VUA BĂNG", boss = BossKind.IceKing, backdrop = Backdrop.IceMountain,
            cellW = 48, cellH = 48, map = StageMaps.IceMountain,
            skyTop = new Color32(52, 84, 140, 255), skyBottom = new Color32(186, 212, 236, 255), fill = new Color32(46, 60, 84, 255),
            tiles = new Dictionary<char, TileDef>
            {
                // dat: tam muon bo o cua Can cu bang (Giang chua co tileset dat tuyet)
                { 'G', new TileDef(Sheet.IceBaseTiles, 15, 46, 48, 48, TileKind.Solid) },
                { 'g', new TileDef(Sheet.IceBaseTiles, 70, 46, 48, 48, TileKind.Solid) },
                { 'D', new TileDef(Sheet.IceBaseTiles, 15, 120, 48, 48, TileKind.Solid) },
                { 'M', new TileDef(Sheet.IceBaseTiles, 184, 46, 48, 48, TileKind.Solid) },
                { '=', new TileDef(Sheet.IceBaseTiles, 70, 193, 48, 24, TileKind.OneWay) },
                { '^', new TileDef(Sheet.IceObstacles, 243, 77, 45, 28, TileKind.Hazard, 1, 20) },
                { 'v', new TileDef(Sheet.IceObstacles, 60, 20, 37, 34, TileKind.Hazard, 5, 14) },
                { '&', new TileDef(Sheet.IceDecor, 5, 4, 90, 75, TileKind.Decor, -21, -27) },
                { '%', new TileDef(Sheet.IceDecor, 96, 19, 39, 61, TileKind.Decor, 4, -13) },
                { 'c', new TileDef(Sheet.IceDecor, 270, 4, 38, 43, TileKind.Decor, 5, 5) },
                { 'm', new TileDef(Sheet.IceDecor, 329, 119, 39, 53, TileKind.Decor, 4, -5) },
                { 'l', new TileDef(Sheet.IceDecor, 211, 86, 39, 56, TileKind.Decor, 4, -8) },
                { 'o', new TileDef(Sheet.IceObstacles, 304, 206, 46, 35, TileKind.Decor, 1, 13) },
                { 'i', new TileDef(Sheet.IceObstacles, 150, 66, 40, 39, TileKind.Decor, 4, 0) },
                { 'h', new TileDef(Sheet.IceObstacles, 252, 2, 30, 57, TileKind.Decor, 9, -9) },
            },
        };

        static StageDef Ruins() => new StageDef
        {
            id = "S5", title = "MÀN 5 — PHẾ TÍCH", subtitle = "Đánh thức và tiêu diệt Golem cổ",
            bossName = "GOLEM PHẾ TÍCH", boss = BossKind.RuinsGolem, backdrop = Backdrop.Ruins,
            cellW = 34, cellH = 34, map = StageMaps.Ruins, turret = SpriteDefs.RockSoldier,
            skyTop = new Color32(14, 10, 34, 255), skyBottom = new Color32(44, 64, 86, 255), fill = new Color32(40, 30, 64, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.RuinsA, 7, 8, 34, 33, TileKind.Solid) },
                { 'g', new TileDef(Sheet.RuinsA, 47, 7, 34, 34, TileKind.Solid) },
                { 'e', new TileDef(Sheet.RuinsA, 170, 7, 34, 34, TileKind.Solid) },
                { 'D', new TileDef(Sheet.RuinsA, 216, 79, 34, 31, TileKind.Solid) },
                { 'd', new TileDef(Sheet.RuinsA, 258, 125, 34, 27, TileKind.Solid) },
                { 'B', new TileDef(Sheet.RuinsA, 8, 162, 26, 30, TileKind.Solid, 4, 4) },
                { '=', new TileDef(Sheet.RuinsA, 125, 88, 33, 22, TileKind.OneWay) },
                { 'w', new TileDef(Sheet.RuinsA, 195, 133, 34, 20, TileKind.Hazard, 0, 14) },
                { '^', new TileDef(Sheet.RuinsA, 453, 164, 34, 24, TileKind.Hazard, 0, 10) },
                { '|', new TileDef(Sheet.RuinsA, 150, 232, 22, 52, TileKind.Decor, 6, -18) },
                { '&', new TileDef(Sheet.RuinsA, 453, 193, 65, 41, TileKind.Decor, -15, -7) },
                { '*', new TileDef(Sheet.RuinsA, 7, 202, 33, 25, TileKind.Decor, 0, 9) },
                { '%', new TileDef(Sheet.RuinsA, 272, 249, 54, 34, TileKind.Decor, -10, 0) },
                { 'L', new TileDef(Sheet.RuinsA, 470, 237, 21, 49, TileKind.Decor, 6, -15) },
                { 'H', new TileDef(Sheet.RuinsA, 215, 236, 50, 48, TileKind.Decor, -8, -14) },
                { 'b', new TileDef(Sheet.RuinsA, 81, 160, 23, 33, TileKind.Decor, 5, 1) },
            },
        };

        static StageDef Mars() => new StageDef
        {
            id = "S6", title = "MÀN 6 — SAO HỎA", subtitle = "Băng qua biển dung nham",
            bossName = "GOLEM DUNG NHAM", boss = BossKind.LavaGolem, backdrop = Backdrop.Mars,
            cellW = 34, cellH = 34, map = StageMaps.Mars,
            skyTop = new Color32(30, 8, 12, 255), skyBottom = new Color32(150, 62, 36, 255), fill = new Color32(78, 34, 22, 255),
            tiles = new Dictionary<char, TileDef>
            {
                { 'G', new TileDef(Sheet.MarsTerrain, 0, 53, 34, 34, TileKind.Solid) },
                { 'g', new TileDef(Sheet.MarsTerrain, 41, 54, 34, 34, TileKind.Solid) },
                { 'D', new TileDef(Sheet.MarsTerrain, 396, 51, 34, 34, TileKind.Solid) },
                { 'd', new TileDef(Sheet.MarsTerrain, 437, 51, 34, 34, TileKind.Solid) },
                { 'B', new TileDef(Sheet.MarsTerrain, 397, 103, 33, 34, TileKind.Solid) },
                { '=', new TileDef(Sheet.MarsTerrain, 318, 218, 34, 26, TileKind.OneWay) },
                { 'L', new TileDef(Sheet.MarsHazards, 8, 11, 31, 30, TileKind.Hazard, 1, 4) },
                { '^', new TileDef(Sheet.MarsHazards, 287, 20, 30, 20, TileKind.Hazard, 2, 14) },
                { 'T', new TileDef(Sheet.MarsSky, 6, 185, 30, 39, TileKind.Decor, 2, -5) },
                { 'y', new TileDef(Sheet.MarsSky, 165, 185, 28, 40, TileKind.Decor, 3, -6) },
                { 'c', new TileDef(Sheet.MarsSky, 2, 276, 36, 36, TileKind.Decor, -1, -2) },
                { '%', new TileDef(Sheet.MarsTerrain, 273, 256, 27, 20, TileKind.Decor, 3, 14) },
                { 'o', new TileDef(Sheet.MarsTerrain, 238, 210, 45, 34, TileKind.Decor, -5, 0) },
            },
        };
    }
}
