using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>Dung 1 man tu StageDef: sprite tung o, collider gop khoi, bục 1 chieu, vung nguy hiem, nen parallax.</summary>
    public static class LevelBuilder
    {
        public static LevelRuntime Build(StageDef st, ArtLibrary art, Transform parent)
        {
            var root = new GameObject("Level_" + st.id);
            root.transform.SetParent(parent, false);
            var level = root.AddComponent<LevelRuntime>();
            level.Init(st);

            var terrain = Child(root.transform, "Terrain");
            var decor = Child(root.transform, "Decor");
            int rows = st.Rows, cols = st.Cols;
            var solid = new bool[cols, rows];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    char ch = st.At(c, r);
                    if (ch == Legend.Empty)
                        continue;
                    if (st.tiles.TryGetValue(ch, out var td))
                    {
                        Vector2 p = st.CellTopLeft(c, r) + new Vector2(td.offX, -td.offY) / ArtLibrary.PPU;
                        bool isDecor = td.kind == TileKind.Decor;
                        var sr = art.Spawn(ch.ToString(), isDecor ? decor : terrain, art.Get(td.frame), p, isDecor ? Order.Decor : Order.Terrain);
                        sr.color = td.tint;
                        if (td.kind == TileKind.Solid)
                            solid[c, r] = true;
                        else if (td.kind == TileKind.Hazard)
                        {
                            var rect = new Rect(p.x, p.y - td.frame.h / 16f, td.frame.w / 16f, td.frame.h / 16f);
                            level.hazards.Add(Inset(rect, 0.2f));
                        }
                    }
                    else
                        level.AddMarker(ch, c, r);
                }
            }

            // collider dia hinh: gop o dac thanh it hinh chu nhat lon (khong vap mep giua cac o)
            foreach (var rc in MergeRects(solid))
            {
                Vector2 tl = st.CellTopLeft(rc.x, rc.y);
                var size = new Vector2(rc.width * st.CellW, rc.height * st.CellH);
                var center = tl + new Vector2(size.x * 0.5f, -size.y * 0.5f);
                var box = terrain.gameObject.AddComponent<BoxCollider2D>();
                box.offset = center;
                box.size = size;
                // mau nen lap khe ho giua cac tile
                var fill = art.Spawn("fill", terrain, PixelSprites.White, center, Order.Fill);
                fill.transform.localScale = new Vector3(size.x - 0.25f, size.y - 0.25f, 1f);
                fill.color = st.fill;
            }

            // buc 1 chieu: moi doan lien tiep 1 object (de nhan S+K roi xuong)
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!st.IsKind(c, r, TileKind.OneWay))
                        continue;
                    int c1 = c;
                    while (c1 + 1 < cols && st.IsKind(c1 + 1, r, TileKind.OneWay))
                        c1++;
                    Vector2 tl = st.CellTopLeft(c, r);
                    float w = (c1 - c + 1) * st.CellW;
                    var go = new GameObject("OneWay");
                    go.transform.SetParent(terrain, false);
                    go.transform.position = new Vector2(tl.x + w * 0.5f, tl.y - 0.25f);
                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(w, 0.5f);
                    box.usedByEffector = true;
                    var eff = go.AddComponent<PlatformEffector2D>();
                    eff.useOneWay = true;
                    eff.surfaceArc = 160f;
                    c = c1;
                }
            }

            Backdrops.Build(st, art, root.transform);
            return level;
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, Mathf.Max(0.05f, r.width - 2 * d), Mathf.Max(0.05f, r.height - 2 * d));

        /// <summary>
        /// Gop cac o dac thanh hinh chu nhat (tham lam: keo ngang roi keo xuong).
        /// Ket qua: RectInt(x = cot, y = hang tren cung, width, height) - hang tinh tu tren xuong.
        /// </summary>
        public static List<RectInt> MergeRects(bool[,] solid)
        {
            int cols = solid.GetLength(0), rows = solid.GetLength(1);
            var used = new bool[cols, rows];
            var result = new List<RectInt>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!solid[c, r] || used[c, r])
                        continue;
                    int c1 = c;
                    while (c1 + 1 < cols && solid[c1 + 1, r] && !used[c1 + 1, r])
                        c1++;
                    int r1 = r;
                    while (r1 + 1 < rows && RowFull(solid, used, c, c1, r1 + 1))
                        r1++;
                    for (int y = r; y <= r1; y++)
                        for (int x = c; x <= c1; x++)
                            used[x, y] = true;
                    result.Add(new RectInt(c, r, c1 - c + 1, r1 - r + 1));
                    c = c1;
                }
            }
            return result;
        }

        static bool RowFull(bool[,] solid, bool[,] used, int c0, int c1, int r)
        {
            for (int x = c0; x <= c1; x++)
                if (!solid[x, r] || used[x, r])
                    return false;
            return true;
        }
    }

    /// <summary>Camera dang nhin man: CameraRig khi choi, Main Camera khi xem truoc trong Editor.</summary>
    public static class ViewCamera
    {
        public static Transform Get()
        {
            var rig = GameManager.I ? GameManager.I.Rig : null;
            if (rig)
                return rig.transform;
            var cam = Camera.main;
            return cam ? cam.transform : null;
        }
    }

    /// <summary>Lop nen troi theo camera cham hon (parallax). Chay ca trong Editor de xem truoc dung nhu khi choi.</summary>
    [ExecuteAlways]
    public class Parallax : MonoBehaviour
    {
        public float factor;          // 0 = dung yen theo the gioi, 1 = dinh theo camera
        public float baseY;

        void LateUpdate() => Apply();

        public void Apply()
        {
            var cam = ViewCamera.Get();
            if (!cam)
                return;
            var p = cam.position;
            transform.position = new Vector3(p.x * factor, baseY + (p.y - CameraRig.HalfH) * factor, 0f);
        }
    }

    public static class Backdrops
    {
        public static void Build(StageDef st, ArtLibrary art, Transform root)
        {
            var bg = new GameObject("Backdrop").transform;
            bg.SetParent(root, false);

            // bau troi: dinh theo camera (xem CameraRig.SetSky)
            var sky = art.Spawn("Sky", bg, PixelSprites.Gradient(st.skyTop, st.skyBottom), Vector2.zero, Order.Sky);
            sky.gameObject.AddComponent<SkyFollow>();

            float span = st.Width + 2 * CameraRig.HalfW;
            switch (st.backdrop)
            {
                case Backdrop.Jungle:
                {
                    var far = Layer(bg, "Far", 0.75f, 0f);
                    var leaf = art.Get(st.tiles['&'].frame);
                    var leaf2 = art.Get(st.tiles['*'].frame);
                    for (float x = -CameraRig.HalfW; x < span * 0.3f + 2 * CameraRig.HalfW; x += 3f)
                    {
                        for (int k = 0; k < 4; k++)
                        {
                            float h = 7f + 2.8f * k + Mathf.Sin(x * 0.37f) * 1.2f;
                            Tint(art.Spawn("leaf", far, (k % 2 == 0) ? leaf : leaf2, new Vector2(x, h), Order.Far), 0.28f, 0.42f, 0.36f);
                        }
                    }
                    var mid = Layer(bg, "Mid", 0.45f, 0f);
                    var trunk = art.Get(st.tiles['|'].frame);
                    for (float x = 0; x < span * 0.6f + 2 * CameraRig.HalfW; x += 10.5f)
                    {
                        for (int k = 0; k < 3; k++)
                            Tint(art.Spawn("trunk", mid, trunk, new Vector2(x, 5.75f + 2.875f * k), Order.Mid), 0.42f, 0.45f, 0.42f);
                        for (int k = -1; k <= 1; k++)
                            Tint(art.Spawn("crown", mid, leaf2, new Vector2(x + 3f * k, 14.4f + (k == 0 ? 1.4f : 0f)), Order.Mid), 0.42f, 0.55f, 0.45f);
                    }
                    break;
                }
                case Backdrop.IceBase:
                {
                    var far = Layer(bg, "Far", 0.7f, 0f);
                    var panel = art.Get(st.tiles['D'].frame);
                    var pipe = art.Get(st.tiles['p'].frame);
                    for (float x = -CameraRig.HalfW; x < span * 0.35f + 2 * CameraRig.HalfW; x += 3f)
                    {
                        int tall = 3 + (int)(Mathf.PerlinNoise(x * 0.11f, 0.5f) * 3);
                        for (int k = 0; k < tall; k++)
                            Tint(art.Spawn("tower", far, k == tall - 1 ? pipe : panel, new Vector2(x, 3f + 3f * k), Order.Far), 0.25f, 0.33f, 0.45f);
                    }
                    var mid = Layer(bg, "Mid", 0.4f, 0f);
                    var cube = art.Get(st.tiles['B'].frame);
                    for (float x = 0; x < span * 0.65f + 2 * CameraRig.HalfW; x += 13f)
                        for (int k = 0; k < 2; k++)
                            Tint(art.Spawn("ice", mid, cube, new Vector2(x + 3f * k, 9f + 3f * (k % 2)), Order.Mid), 0.45f, 0.55f, 0.7f);
                    break;
                }
                case Backdrop.Neon:
                {
                    // anh nen Giang ve chi 160x107 -> phong to x3 / x2.5 (tam, cho ban 480x270)
                    var far = Layer(bg, "Far", 0.8f, 0f);
                    var farS = art.Get(SpriteDefs.NeonFar);
                    for (float x = -CameraRig.HalfW; x < Cover(span, 0.8f); x += 30f)
                        art.Spawn("city far", far, farS, new Vector2(x, -2f), Order.Far).transform.localScale = new Vector3(3f, 3f, 1f);
                    var mid = Layer(bg, "Mid", 0.5f, 0f);
                    var midS = art.Get(SpriteDefs.NeonMid);
                    for (float x = -CameraRig.HalfW; x < Cover(span, 0.5f); x += 25f)
                        Tint(Scaled(art.Spawn("city mid", mid, midS, new Vector2(x, 0f), Order.Mid), 2.5f), 0.75f, 0.7f, 0.9f);
                    break;
                }
                case Backdrop.IceMountain:
                {
                    var far = Layer(bg, "Far", 0.7f, 0f);
                    var pine = art.Get(st.tiles['&'].frame);
                    var pine2 = art.Get(st.tiles['%'].frame);
                    for (float x = -CameraRig.HalfW; x < Cover(span, 0.7f); x += 4.5f)
                    {
                        float h = 5f + Mathf.PerlinNoise(x * 0.13f, 0.3f) * 4f;
                        Tint(art.Spawn("pine", far, pine, new Vector2(x, h), Order.Far), 0.45f, 0.58f, 0.75f);
                    }
                    var mid = Layer(bg, "Mid", 0.4f, 0f);
                    for (float x = 0; x < Cover(span, 0.4f); x += 7f)
                        Tint(Scaled(art.Spawn("pine", mid, pine2, new Vector2(x, 3f + (x % 3f)), Order.Mid), 1.5f), 0.55f, 0.66f, 0.8f);
                    break;
                }
                case Backdrop.Ruins:
                {
                    var far = Layer(bg, "Far", 0.75f, 0f);
                    var tree = art.Get(st.tiles['&'].frame);
                    var arch = art.Get(st.tiles['H'].frame);
                    for (float x = -CameraRig.HalfW; x < Cover(span, 0.75f); x += 5f)
                        Tint(Scaled(art.Spawn("tree", far, tree, new Vector2(x, 6f + Mathf.Sin(x * 0.5f) * 1.5f), Order.Far), 1.5f), 0.25f, 0.3f, 0.42f);
                    var mid = Layer(bg, "Mid", 0.45f, 0f);
                    var col = art.Get(st.tiles['|'].frame);
                    for (float x = 0; x < Cover(span, 0.45f); x += 11f)
                    {
                        Tint(Scaled(art.Spawn("arch", mid, arch, new Vector2(x, 3.5f), Order.Mid), 2f), 0.4f, 0.4f, 0.55f);
                        Tint(Scaled(art.Spawn("column", mid, col, new Vector2(x + 6.5f, 3.5f), Order.Mid), 2f), 0.4f, 0.4f, 0.55f);
                    }
                    break;
                }
                case Backdrop.Mars:
                {
                    var far = Layer(bg, "Stars", 0.9f, 0f);
                    var rnd = new System.Random(11);
                    for (int i = 0; i < 120; i++)
                    {
                        float x = (float)rnd.NextDouble() * (span * 0.1f + 4 * CameraRig.HalfW) - CameraRig.HalfW;
                        float y = 9f + (float)rnd.NextDouble() * 9f;
                        art.Spawn("star", far, PixelSprites.Star(i), new Vector2(x, y), Order.Far);
                    }
                    var mid = Layer(bg, "Mid", 0.55f, 0f);
                    var rock = art.Get(st.tiles['o'].frame);
                    var mast = art.Get(st.tiles['T'].frame);
                    for (float x = -CameraRig.HalfW; x < Cover(span, 0.55f); x += 6f)
                    {
                        float s = 2f + Mathf.PerlinNoise(x * 0.2f, 0.7f) * 1.5f;
                        Tint(Scaled(art.Spawn("mesa", mid, rock, new Vector2(x, 2f), Order.Mid), s), 0.45f, 0.22f, 0.18f);
                        if (((int)x / 6) % 4 == 1)
                            Tint(Scaled(art.Spawn("mast", mid, mast, new Vector2(x + 3f, 4f), Order.Mid), 1.5f), 0.4f, 0.22f, 0.2f);
                    }
                    break;
                }
                default:
                {
                    var far = Layer(bg, "Stars", 0.9f, 0f);
                    var rnd = new System.Random(7);
                    for (int i = 0; i < 260; i++)
                    {
                        float x = (float)rnd.NextDouble() * (span * 0.1f + 4 * CameraRig.HalfW) - CameraRig.HalfW;
                        float y = (float)rnd.NextDouble() * 18f;
                        art.Spawn("star", far, PixelSprites.Star(i), new Vector2(x, y), Order.Far);
                    }
                    var neb = Layer(bg, "Nebula", 0.8f, 0f);
                    var strip = art.Get(SpriteDefs.Nebula);
                    float w = SpriteDefs.Nebula.w / 16f;
                    for (float x = -CameraRig.HalfW; x < span * 0.2f + 2 * CameraRig.HalfW; x += w)
                    {
                        Tint(art.Spawn("nebula", neb, strip, new Vector2(x, 15.5f), Order.Far + 1), 0.8f, 0.8f, 0.9f);
                        var lower = art.Spawn("nebula", neb, strip, new Vector2(x, 9.5f), Order.Far + 1);
                        lower.flipY = true;
                        Tint(lower, 0.55f, 0.55f, 0.7f);
                    }
                    break;
                }
            }
        }

        static Transform Layer(Transform parent, string name, float factor, float baseY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Parallax>();
            p.factor = factor;
            p.baseY = baseY;
            return go.transform;
        }

        static void Tint(SpriteRenderer sr, float r, float g, float b) => sr.color = new Color(r, g, b);

        static SpriteRenderer Scaled(SpriteRenderer sr, float s)
        {
            sr.transform.localScale = new Vector3(s, s, 1f);
            return sr;
        }

        // lop cuon theo camera voi he so f chi can phu quang duong camera di qua * (1 - f)
        static float Cover(float span, float factor) => span * (1f - factor + 0.05f) + 2 * CameraRig.HalfW;
    }

    /// <summary>Bau troi luon phu kin man hinh.</summary>
    [ExecuteAlways]
    public class SkyFollow : MonoBehaviour
    {
        void LateUpdate() => Apply();

        public void Apply()
        {
            var cam = ViewCamera.Get();
            if (!cam)
                return;
            var p = cam.position;
            transform.position = new Vector3(p.x, p.y, 0f);
            transform.localScale = new Vector3(CameraRig.HalfW * 2f / 0.0625f + 8f, CameraRig.HalfH * 2f + 1f, 1f);
        }
    }
}
