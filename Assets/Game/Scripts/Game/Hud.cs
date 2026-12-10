using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Giao dien ve bang IMGUI (khong can Canvas/prefab): mang, diem, vu khi, thanh mau boss,
    /// man hinh tieu de, tam dung, game over, chien thang. Toa do ao 480x270 nhan theo ti le man hinh.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        GUIStyle style;
        Texture2D white;
        float s, ox, oy;

        void Ensure()
        {
            if (style != null)
                return;
            style = new GUIStyle { fontStyle = FontStyle.Bold, richText = false };
            white = Texture2D.whiteTexture;
        }

        void OnGUI()
        {
            var gm = GameManager.I;
            if (!gm)
                return;
            Ensure();
            // khung 16:9 o giua man hinh
            s = Mathf.Min(Screen.width / 480f, Screen.height / 270f);
            ox = (Screen.width - 480f * s) * 0.5f;
            oy = (Screen.height - 270f * s) * 0.5f;

            switch (gm.CurrentMode)
            {
                case GameManager.Mode.Title: DrawTitle(gm); break;
                case GameManager.Mode.Victory: DrawVictory(gm); break;
                default: DrawPlaying(gm); break;
            }
        }

        // ------------------------------------------------------------------
        void DrawPlaying(GameManager gm)
        {
            // mang
            Text(8, 6, "1P", 9, new Color(1f, 0.85f, 0.3f));
            int lives = Mathf.Max(0, gm.Score.Lives);
            for (int i = 0; i < Mathf.Min(lives, 8); i++)
                Medal(26 + i * 9, 6);
            if (lives > 8)
                Text(26 + 8 * 9 + 2, 6, "x" + lives, 9, Color.white);
            Text(8, 18, "ĐIỂM " + gm.Score.Score.ToString("000000"), 9, Color.white);
            if (gm.Player)
            {
                var w = gm.Player.Weapon;
                Rect(8, 31, 13, 11, new Color(0.7f, 0.2f, 0.15f));
                Text(10.5f, 31.5f, Weapons.Get(w).letter.ToString(), 9, Color.white);
                Text(25, 32, Weapons.Name(w), 8, new Color(0.8f, 0.9f, 1f));
            }
            Text(0, 6, gm.Stage.title, 8, new Color(1f, 1f, 1f, 0.8f), TextAnchor.UpperRight, 472);
            if (PlayerController.GodMode)
                Text(0, 18, "BẤT TỬ (F1)", 8, new Color(0.4f, 1f, 0.5f), TextAnchor.UpperRight, 472);

            var boss = gm.Boss;
            if (boss && boss.Active && !boss.Defeated)
            {
                float bw = 220, bx = (480 - bw) / 2, by = 250;
                Text(0, by - 12, boss.DisplayName, 8, new Color(1f, 0.5f, 0.4f), TextAnchor.UpperCenter, 480);
                Rect(bx - 1, by - 1, bw + 2, 8, Color.black);
                Rect(bx, by, bw, 6, new Color(0.3f, 0.05f, 0.05f));
                Rect(bx, by, bw * boss.HpFraction, 6, new Color(0.95f, 0.25f, 0.2f));
            }

            if (gm.BannerTime > 0 && !string.IsNullOrEmpty(gm.Banner))
            {
                var lines = gm.Banner.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                    Text(0, 96 + i * 18, lines[i], i == 0 ? 14 : 9, i == 0 ? new Color(1f, 0.9f, 0.4f) : Color.white, TextAnchor.UpperCenter, 480);
            }

            if (gm.IntroAlpha > 0)
                DrawIntro(gm, gm.IntroAlpha);

            switch (gm.CurrentMode)
            {
                case GameManager.Mode.StageClear:
                    Shade(0.35f);
                    Text(0, 100, "HOÀN THÀNH " + gm.Stage.Number, 16, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperCenter, 480);
                    Text(0, 126, "ĐIỂM " + gm.Score.Score, 10, Color.white, TextAnchor.UpperCenter, 480);
                    break;
                case GameManager.Mode.GameOver:
                    Shade(0.6f);
                    Text(0, 92, "GAME OVER", 22, new Color(1f, 0.3f, 0.25f), TextAnchor.UpperCenter, 480);
                    Text(0, 132, "ENTER: chơi tiếp từ checkpoint (điểm về 0)", 9, Color.white, TextAnchor.UpperCenter, 480);
                    Text(0, 146, "ESC: về màn hình chính", 9, new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperCenter, 480);
                    break;
            }
            if (gm.Paused)
            {
                Shade(0.5f);
                Text(0, 110, "TẠM DỪNG", 18, Color.white, TextAnchor.UpperCenter, 480);
                Text(0, 138, "Esc để chơi tiếp", 9, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter, 480);
            }
        }

        /// <summary>The gioi thieu khi vao map: so man, ten map, nhiem vu, boss. Mo dan vao game.</summary>
        void DrawIntro(GameManager gm, float a)
        {
            var st = gm.Stage;
            Rect(0, 0, 480, 270, new Color(0f, 0f, 0f, 0.82f * a));
            Color accent = StageColor(gm.StageIndex);
            Rect(0, 82, 480, 2, new Color(accent.r, accent.g, accent.b, a));
            Rect(0, 186, 480, 2, new Color(accent.r, accent.g, accent.b, a));
            Text(0, 92, st.Number, 12, new Color(1f, 1f, 1f, 0.85f * a), TextAnchor.UpperCenter, 480);
            Text(0, 108, st.Name, 30, new Color(accent.r, accent.g, accent.b, a), TextAnchor.UpperCenter, 480);
            Text(0, 148, st.subtitle, 10, new Color(1f, 1f, 1f, a), TextAnchor.UpperCenter, 480);
            Text(0, 166, "BOSS: " + st.bossName, 9, new Color(1f, 0.5f, 0.4f, a), TextAnchor.UpperCenter, 480);
        }

        static Color StageColor(int i) => i switch
        {
            0 => new Color(0.55f, 0.95f, 0.45f),   // rung: xanh la
            1 => new Color(1f, 0.45f, 0.85f),      // neon: hong
            2 => new Color(0.8f, 0.92f, 1f),       // nui bang: trang xanh
            3 => new Color(0.55f, 0.85f, 1f),      // can cu bang: xanh bang
            4 => new Color(0.95f, 0.8f, 0.45f),    // phe tich: vang da
            5 => new Color(1f, 0.5f, 0.3f),        // sao hoa: cam
            _ => new Color(0.85f, 0.6f, 1f),       // vu tru: tim
        };

        void DrawTitle(GameManager gm)
        {
            Rect(0, 0, 480, 270, new Color(0.04f, 0.05f, 0.1f));
            for (int i = 0; i < 18; i++)
                Rect(0, 150 + i * 6, 480, 3, new Color(0.25f + i * 0.02f, 0.08f, 0.05f, 0.35f));
            Hero(gm, 30, 112, 3f);
            Text(0, 22, "BÃO THÉP", 40, new Color(1f, 0.75f, 0.2f), TextAnchor.UpperCenter, 480);
            Text(0, 68, "RUN & GUN", 8, new Color(0.85f, 0.9f, 1f), TextAnchor.UpperCenter, 480);

            // chon map
            int n = Stages.All.Length;
            float mx = 190, my = 80, row = 12;
            Rect(mx - 8, my - 4, 290, 18 + n * row, new Color(0f, 0f, 0f, 0.55f));
            Text(mx, my, "CHỌN MÀN (W/S hoặc phím số 1 → " + n + ")", 7, new Color(0.7f, 0.75f, 0.8f));
            for (int i = 0; i < n; i++)
            {
                var st = Stages.All[i];
                bool sel = i == gm.SelectedStage;
                float y = my + 12 + i * row;
                if (sel)
                    Rect(mx - 6, y - 2, 286, row, new Color(1f, 0.75f, 0.2f, 0.18f));
                Color c = sel ? StageColor(i) : new Color(0.75f, 0.75f, 0.8f);
                Text(mx, y, (sel ? "> " : "   ") + st.Number, 8, c);
                Text(mx + 52, y, st.Name, 8, c);
                Text(mx + 150, y, "boss: " + st.bossName, 7, sel ? new Color(1f, 0.6f, 0.5f) : new Color(0.6f, 0.6f, 0.65f));
            }
            if (((int)(Time.unscaledTime * 2f)) % 2 == 0)
                Text(mx, my + 16 + n * row, "Nhấn ENTER hoặc J để vào " + Stages.All[gm.SelectedStage].Number, 8, Color.white);

            float x = 190, y0 = 192, line = 9;
            string[,] keys =
            {
                { "A / D", "chạy trái / phải" },
                { "W", "ngắm lên (A/D + W: chéo lên)" },
                { "S", "nằm sấp · trên không: ngắm xuống" },
                { "J", "bắn (giữ để bắn liên tục)" },
                { "K", "nhảy · S + K: rơi xuống bục mỏng" },
                { "L", "khóa chân để xoay hướng ngắm" },
                { "Esc", "tạm dừng · F1: bất tử (test)" },
            };
            Rect(x - 8, y0 - 4, 290, keys.GetLength(0) * line + 6, new Color(0f, 0f, 0f, 0.55f));
            for (int i = 0; i < keys.GetLength(0); i++)
            {
                Text(x, y0 + i * line, keys[i, 0], 7, new Color(1f, 0.85f, 0.3f));
                Text(x + 44, y0 + i * line, keys[i, 1], 7, Color.white);
            }
            Text(0, 258, "Trúng 1 viên là mất 1 mạng · bắn hộp bay để nhặt vũ khí: T tỏa · H liên thanh · L laser · R tên lửa · + mạng", 7,
                new Color(0.7f, 0.75f, 0.8f), TextAnchor.UpperCenter, 480);
        }

        void DrawVictory(GameManager gm)
        {
            Rect(0, 0, 480, 270, new Color(0.03f, 0.06f, 0.12f));
            Hero(gm, 188, 104, 2.2f);
            Text(0, 50, "CHIẾN THẮNG!", 30, new Color(1f, 0.85f, 0.3f), TextAnchor.UpperCenter, 480);
            Text(0, 92, "Robot AI đã bị tiêu diệt. Trái Đất được giải phóng.", 10, Color.white, TextAnchor.UpperCenter, 480);
            Text(0, 220, "TỔNG ĐIỂM " + gm.Score.Score, 12, new Color(1f, 0.9f, 0.5f), TextAnchor.UpperCenter, 480);
            if (gm.ModeTime > 2f)
                Text(0, 244, "ENTER: về màn hình chính", 9, new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperCenter, 480);
        }

        // ------------------------------------------------------------------ ve co ban (toa do ao 480x270)
        void Rect(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(ox + x * s, oy + y * s, w * s, h * s), white);
            GUI.color = old;
        }

        void Shade(float a) => Rect(0, 0, 480, 270, new Color(0, 0, 0, a));

        void Text(float x, float y, string t, int size, Color c, TextAnchor anchor = TextAnchor.UpperLeft, float width = 0)
        {
            style.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * s));
            style.alignment = anchor;
            var r = new Rect(ox + x * s, oy + y * s, (width > 0 ? width : 400) * s, (size + 8) * s);
            var sh = r;
            sh.x += Mathf.Max(1, s * 0.75f);
            sh.y += Mathf.Max(1, s * 0.75f);
            style.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
            GUI.Label(sh, t, style);
            style.normal.textColor = c;
            GUI.Label(r, t, style);
        }

        void Medal(float x, float y)
        {
            Rect(x + 2, y, 3, 3, new Color(0.3f, 0.5f, 1f));
            Rect(x, y + 3, 7, 6, new Color(1f, 0.8f, 0.2f));
            Rect(x + 2, y + 5, 3, 2, new Color(0.8f, 0.5f, 0.1f));
        }

        void Hero(GameManager gm, float x, float y, float scale)
        {
            var tex = gm.Art ? gm.Art.Tex(Sheet.Hero) : null;
            if (!tex)
                return;
            int f = (int)(Time.unscaledTime * 6f) % SpriteDefs.HeroIdle.Length;
            var fr = SpriteDefs.HeroIdle[f];
            var uv = new Rect(fr.x / (float)tex.width, 1f - (fr.y + fr.h) / (float)tex.height, fr.w / (float)tex.width, fr.h / (float)tex.height);
            GUI.DrawTextureWithTexCoords(new Rect(ox + x * s, oy + y * s, fr.w * scale * s, fr.h * scale * s), tex, uv);
        }
    }
}
