using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Camera kieu run-and-gun: chi tien, khong lui; khung nhin 480x270 px (30 x 16.875 don vi).
    /// Khi toi man hinh cuoi cua man thi dung lai (dau boss).
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public const float HalfH = 270f / 2f / ArtLibrary.PPU;   // 8.4375
        public const float HalfW = 480f / 2f / ArtLibrary.PPU;   // 15

        public Camera Cam { get; private set; }
        float levelW, levelH, shake, x, y;

        public float Left => transform.position.x - HalfW;
        public float Right => transform.position.x + HalfW;
        public float Bottom => transform.position.y - HalfH;
        public float Top => transform.position.y + HalfH;
        public float MaxX => Mathf.Max(HalfW, levelW - HalfW);
        public bool AtEnd => x >= MaxX - 0.01f;

        public void Init(Camera cam)
        {
            Cam = cam;
            cam.orthographic = true;
            cam.orthographicSize = HalfH;
            cam.backgroundColor = Color.black;
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        public void Setup(float levelWidth, float levelHeight, Vector2 focus)
        {
            levelW = levelWidth;
            levelH = levelHeight;
            x = Mathf.Clamp(focus.x, HalfW, MaxX);
            y = TargetY(focus.y);
            shake = 0;
            Apply();
        }

        float TargetY(float py) => Mathf.Clamp(py + 2.5f, HalfH, Mathf.Max(HalfH, levelH - HalfH));

        public void Follow(Vector2 target, float dt)
        {
            x = Mathf.Clamp(Mathf.Max(x, target.x), HalfW, MaxX);
            y = Mathf.MoveTowards(y, TargetY(target.y), 12f * dt);
            shake = Mathf.Max(0, shake - dt * 2.5f);
            Apply();
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        void Apply()
        {
            Vector2 s = shake > 0 ? Random.insideUnitCircle * shake * 0.5f : Vector2.zero;
            // lam tron theo luoi pixel (1/16 don vi) cho anh sac
            float px = Mathf.Round((x + s.x) * ArtLibrary.PPU) / ArtLibrary.PPU;
            float py = Mathf.Round((y + s.y) * ArtLibrary.PPU) / ArtLibrary.PPU;
            transform.position = new Vector3(px, py, -10f);
        }

        public bool OnScreen(Vector2 p, float margin = 0f) =>
            p.x > Left - margin && p.x < Right + margin && p.y > Bottom - margin && p.y < Top + margin;
    }
}
