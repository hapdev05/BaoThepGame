using UnityEngine;

namespace BaoThep
{
    /// <summary>Hieu ung chay 1 lan roi tu huy (no, tia lua, khoi).</summary>
    public class FxAnim : MonoBehaviour
    {
        Sprite[] frames;
        float fps, t;
        Vector2 vel;
        SpriteRenderer sr;

        public static FxAnim Play(Sprite[] frames, Vector2 pos, float fps, float scale = 1f, Vector2 vel = default, int order = Order.Fx)
        {
            var gm = GameManager.I;
            if (!gm)
                return null;
            var parent = gm.Level ? gm.Level.Actors : gm.transform;
            var sr = gm.Art.Spawn("fx", parent, frames[0], pos, order);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            var fx = sr.gameObject.AddComponent<FxAnim>();
            fx.frames = frames;
            fx.fps = fps;
            fx.vel = vel;
            fx.sr = sr;
            return fx;
        }

        void Update()
        {
            t += Time.deltaTime;
            int i = (int)(t * fps);
            if (i >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }
            sr.sprite = frames[i];
            transform.position += (Vector3)(vel * Time.deltaTime);
        }
    }

    public static class Fx
    {
        static Sprite[] boom, spark, smoke;

        public static void Explosion(Vector2 pos, float scale = 1f, bool sound = true)
        {
            boom ??= PixelSprites.Explosion;
            // giu ti le nguyen de pixel khong meo
            float s = Mathf.Max(1f, Mathf.Round(scale));
            FxAnim.Play(boom, pos, 16f, s);
            if (sound)
                Sfx.Play(scale > 1.5f ? "bigboom" : "boom");
        }

        public static void Spark(Vector2 pos)
        {
            spark ??= PixelSprites.Spark;
            FxAnim.Play(spark, pos, 24f);
        }

        public static void Smoke(Vector2 pos)
        {
            smoke ??= new[] { PixelSprites.Smoke, PixelSprites.Smoke, PixelSprites.Smoke };
            FxAnim.Play(smoke, pos, 4f, 1f, new Vector2(Random.Range(-0.3f, 0.3f), 1.5f), Order.Boss + 1);
        }
    }
}
