using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Sprite ve bang code cho nhung thu nhom chua co asset: dan, no, hop vu khi, tia laser...
    /// Moi sprite la pixel art PPU 16 nhu asset that. Thay bang asset ve tay sau cung duoc.
    /// </summary>
    public static class PixelSprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Make(string key, int w, int h, System.Func<int, int, Color32> px, Vector2 pivot, float ppu = ArtLibrary.PPU)
        {
            if (cache.TryGetValue(key, out var s) && s)
                return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = key };
            var data = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    data[y * w + x] = px(x, h - 1 - y);   // px(x, y) voi y tinh tu tren xuong
            tex.SetPixels32(data);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect);
            s.name = key;
            cache[key] = s;
            return s;
        }

        /// <summary>Ve tu chuoi ky tu: moi ky tu tra bang mau, '.' = trong suot.</summary>
        static Sprite Pattern(string key, string[] rows, Dictionary<char, Color32> pal, Vector2 pivot)
        {
            int h = rows.Length, w = rows[0].Length;
            return Make(key, w, h, (x, y) =>
            {
                char c = x < rows[y].Length ? rows[y][x] : '.';
                return pal.TryGetValue(c, out var col) ? col : new Color32(0, 0, 0, 0);
            }, pivot);
        }

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static Sprite Placeholder(int w, int h, Vector2 pivot) =>
            Make($"ph{w}x{h}", Mathf.Max(1, w), Mathf.Max(1, h), (x, y) => ((x / 4 + y / 4) % 2 == 0) ? C(255, 0, 255) : C(40, 0, 40), pivot);

        /// <summary>O vuong trang 1x1 don vi (16 px) pivot giua: dung de to mau, tia laser, thanh mau.</summary>
        public static Sprite White => Make("white", 16, 16, (x, y) => C(255, 255, 255), new Vector2(0.5f, 0.5f));

        /// <summary>Hinh vuong trang 1x1 pivot goc duoi-trai.</summary>
        public static Sprite WhiteCorner => Make("whiteCorner", 16, 16, (x, y) => C(255, 255, 255), Vector2.zero);

        public static Sprite Gradient(Color top, Color bottom) =>
            Make($"grad{ColorUtility.ToHtmlStringRGB(top)}{ColorUtility.ToHtmlStringRGB(bottom)}", 4, 64, (x, y) =>
            {
                float t = Mathf.Floor(y / 4f) / 15f;              // 16 dai mau (kieu retro)
                return (Color32)Color.Lerp(top, bottom, t);
            }, new Vector2(0.5f, 0.5f), 64);

        public static Sprite PlayerBullet => Pattern("pbullet", new[]
        {
            ".oo.",
            "oyyo",
            "oyyo",
            ".oo.",
        }, new Dictionary<char, Color32> { { 'o', C(255, 170, 40) }, { 'y', C(255, 255, 210) } }, new Vector2(0.5f, 0.5f));

        public static Sprite SpreadBullet => Pattern("sbullet", new[]
        {
            ".rr.",
            "rwwr",
            "rwwr",
            ".rr.",
        }, new Dictionary<char, Color32> { { 'r', C(255, 60, 60) }, { 'w', C(255, 230, 230) } }, new Vector2(0.5f, 0.5f));

        public static Sprite LaserBolt => Pattern("laser", new[]
        {
            ".bbbbbbbbbbbb.",
            "bcccccccccccwb",
            "bcccccccccccwb",
            ".bbbbbbbbbbbb.",
        }, new Dictionary<char, Color32> { { 'b', C(40, 140, 255) }, { 'c', C(140, 230, 255) }, { 'w', C(255, 255, 255) } }, new Vector2(0.5f, 0.5f));

        public static Sprite Rocket => Pattern("rocket", new[]
        {
            "f.ggggg.",
            "ffgggggr",
            "f.ggggg.",
        }, new Dictionary<char, Color32> { { 'f', C(255, 180, 40) }, { 'g', C(120, 140, 120) }, { 'r', C(230, 50, 40) } }, new Vector2(0.5f, 0.5f));

        public static Sprite EnemyBullet => Pattern("ebullet", new[]
        {
            ".rrr.",
            "rrwrr",
            "rwwwr",
            "rrwrr",
            ".rrr.",
        }, new Dictionary<char, Color32> { { 'r', C(255, 70, 50) }, { 'w', C(255, 230, 150) } }, new Vector2(0.5f, 0.5f));

        public static Sprite EnemyOrb => Pattern("eorb", new[]
        {
            "..mmm..",
            ".mpppm.",
            "mppwppm",
            "mpwwwpm",
            "mppwppm",
            ".mpppm.",
            "..mmm..",
        }, new Dictionary<char, Color32> { { 'm', C(150, 40, 200) }, { 'p', C(230, 90, 255) }, { 'w', C(255, 230, 255) } }, new Vector2(0.5f, 0.5f));

        public static Sprite Shell => Pattern("shell", new[]
        {
            "..ddd..",
            ".dgggd.",
            "dggoggd",
            "dgooogd",
            "dggoggd",
            ".dgggd.",
            "..ddd..",
        }, new Dictionary<char, Color32> { { 'd', C(30, 40, 50) }, { 'g', C(90, 110, 130) }, { 'o', C(255, 150, 40) } }, new Vector2(0.5f, 0.5f));

        public static Sprite Muzzle => Pattern("muzzle", new[]
        {
            "...y....",
            ".y.yy.y.",
            "..yww...",
            "yywwwwyy",
            "..yww...",
            ".y.yy.y.",
            "...y....",
        }, new Dictionary<char, Color32> { { 'y', C(255, 200, 60) }, { 'w', C(255, 255, 220) } }, new Vector2(0.2f, 0.5f));

        public static Sprite Crosshair => Pattern("cross", new[]
        {
            "......r......",
            "......r......",
            "...rrrrrrr...",
            "..r...r...r..",
            "..r.......r..",
            "..r.......r..",
            "rrrr..w..rrrr",
            "..r.......r..",
            "..r.......r..",
            "..r...r...r..",
            "...rrrrrrr...",
            "......r......",
            "......r......",
        }, new Dictionary<char, Color32> { { 'r', C(255, 40, 40) }, { 'w', C(255, 255, 255) } }, new Vector2(0.5f, 0.5f));

        public static Sprite Pod => Pattern("pod", new[]
        {
            "..........dd........",
            "...dddddddrrddddd...",
            ".ddgggggggrrgggggdd.",
            "dwwgllllllllllllgwwd",
            "dwwgllllllllllllgwwd",
            ".ddgggggggggggggggd.",
            "...dddddddddddddd...",
            "....y..........y....",
        }, new Dictionary<char, Color32>
        {
            { 'd', C(40, 45, 60) }, { 'g', C(140, 150, 170) }, { 'l', C(200, 210, 225) },
            { 'r', C(255, 50, 50) }, { 'w', C(90, 100, 120) }, { 'y', C(255, 210, 60) },
        }, new Vector2(0.5f, 0.5f));

        public static Sprite Star(int i) => Make("star" + (i % 3), i % 3 == 2 ? 2 : 1, i % 3 == 2 ? 2 : 1,
            (x, y) => i % 3 == 0 ? C(160, 170, 220) : C(255, 255, 255), new Vector2(0.5f, 0.5f));

        // ---------- Hieu ung no / khoi / tia lua ----------
        public static Sprite[] Explosion
        {
            get
            {
                var arr = new Sprite[7];
                for (int i = 0; i < arr.Length; i++)
                {
                    int k = i;
                    arr[i] = Make("boom" + k, 32, 32, (x, y) => BoomPixel(k, x, y), new Vector2(0.5f, 0.5f));
                }
                return arr;
            }
        }

        static Color32 BoomPixel(int frame, int x, int y)
        {
            float dx = x - 15.5f, dy = y - 15.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float r = 4f + frame * 2.2f;
            // nhieu co dinh theo vi tri => vien no loi lom kieu pixel art
            float n = ((x * 73856093) ^ (y * 19349663) ^ (frame * 83492791)) & 7;
            r += n * 0.35f;
            if (d > r)
                return Clear;
            if (frame >= 5)
                return d > r - 2.5f ? C(90, 80, 80) : (d > r - 6 ? C(60, 55, 55) : Clear);
            float t = d / r;
            if (frame <= 1)
                return t < 0.6f ? C(255, 255, 230) : C(255, 220, 90);
            if (t < 0.35f && frame < 4)
                return C(255, 240, 160);
            if (t < 0.7f)
                return frame < 4 ? C(255, 160, 40) : C(200, 70, 30);
            return frame < 4 ? C(220, 60, 30) : C(110, 60, 50);
        }

        public static Sprite[] Spark
        {
            get
            {
                return new[]
                {
                    Pattern("spark0", new[] { "..w..", ".www.", "wwwww", ".www.", "..w.." },
                        new Dictionary<char, Color32> { { 'w', C(255, 255, 200) } }, new Vector2(0.5f, 0.5f)),
                    Pattern("spark1", new[] { "y...y", ".y.y.", "..o..", ".y.y.", "y...y" },
                        new Dictionary<char, Color32> { { 'y', C(255, 210, 80) }, { 'o', C(255, 140, 40) } }, new Vector2(0.5f, 0.5f)),
                    Pattern("spark2", new[] { "o...o", ".....", ".....", ".....", "o...o" },
                        new Dictionary<char, Color32> { { 'o', C(200, 90, 40) } }, new Vector2(0.5f, 0.5f)),
                };
            }
        }

        public static Sprite Smoke => Make("smoke", 10, 10, (x, y) =>
        {
            float dx = x - 4.5f, dy = y - 4.5f;
            float d = dx * dx + dy * dy;
            return d < 12 ? C(150, 150, 160) : d < 22 ? C(105, 105, 115) : Clear;
        }, new Vector2(0.5f, 0.5f));

        // ---------- Huy hieu vu khi (chu cai 3x5) ----------
        static readonly Dictionary<char, string[]> Glyph = new Dictionary<char, string[]>
        {
            { 'N', new[] { "#.#", "###", "###", "#.#", "#.#" } },
            { 'S', new[] { "###", "#..", "###", "..#", "###" } },
            { 'M', new[] { "#.#", "###", "###", "#.#", "#.#" } },
            { 'L', new[] { "#..", "#..", "#..", "#..", "###" } },
            { 'H', new[] { "#.#", "#.#", "###", "#.#", "#.#" } },
            { 'R', new[] { "##.", "#.#", "##.", "#.#", "#.#" } },
            { 'T', new[] { "###", ".#.", ".#.", ".#.", ".#." } },
            { '+', new[] { "...", ".#.", "###", ".#.", "..." } },
        };

        public static Sprite Badge(char letter)
        {
            var g = Glyph.TryGetValue(letter, out var rows) ? rows : Glyph['+'];
            bool life = letter == '+';
            Color32 rim = life ? C(40, 120, 40) : C(120, 40, 30), body = life ? C(90, 220, 90) : C(240, 70, 50),
                hi = life ? C(200, 255, 200) : C(255, 200, 150), ink = C(255, 255, 255);
            const int W = 15, H = 11;
            return Make("badge" + letter, W, H, (x, y) =>
            {
                // hinh con nhong co canh
                bool inBody = (x >= 3 && x <= 11 && y >= 1 && y <= 9) || (x >= 2 && x <= 12 && y >= 2 && y <= 8);
                bool wing = (y >= 3 && y <= 6) && (x <= 2 || x >= 12) && (x >= 0 && x <= 14) && !(y == 3 && (x == 0 || x == 14));
                int gx = x - 6, gy = y - 3;
                if (gx >= 0 && gx < 3 && gy >= 0 && gy < 5 && g[gy][gx] == '#')
                    return ink;
                if (inBody)
                {
                    bool edge = !((x >= 4 && x <= 10 && y >= 2 && y <= 8) || (x >= 3 && x <= 11 && y >= 3 && y <= 7));
                    return edge ? rim : (y <= 2 ? hi : body);
                }
                return wing ? C(200, 200, 210) : Clear;
            }, new Vector2(0.5f, 0.5f));
        }
    }
}
