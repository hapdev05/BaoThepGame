using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Lop nen boss: tong mau = tong mau cac bo phan (BossPart), thanh mau tren HUD, chuoi don chay bang coroutine,
    /// chuoi no khi chet roi bao GameManager qua man. Boss chi bat dau khi camera toi man hinh cuoi (khoa khung).
    /// </summary>
    public abstract class BossBase : MonoBehaviour
    {
        public string DisplayName = "BOSS";
        public bool Active { get; private set; }
        public bool Defeated { get; private set; }
        public int MaxHp { get; private set; }
        public int Hp
        {
            get
            {
                int s = 0;
                foreach (var p in parts)
                    s += Mathf.Max(0, p.hp);
                return s;
            }
        }
        public float HpFraction => MaxHp > 0 ? Hp / (float)MaxHp : 0f;

        protected readonly List<BossPart> parts = new List<BossPart>();
        protected Vector2 anchor;
        protected LevelRuntime level;

        protected static GameManager Gm => GameManager.I;
        protected ArtLibrary Art => art;
        ArtLibrary art;
        protected static PlayerController Player => GameManager.I.Player;
        protected static bool PlayerAlive => Player && Player.Alive;

        public static BossBase Create(BossKind kind, LevelRuntime level, Vector2 anchor, string name, ArtLibrary art)
        {
            var go = new GameObject("Boss_" + kind);
            go.transform.SetParent(level.Actors, false);
            go.transform.position = anchor;
            BossBase b;
            switch (kind)
            {
                case BossKind.IceTank: b = go.AddComponent<IceTankBoss>(); break;
                case BossKind.RoboAI: b = go.AddComponent<RoboBoss>(); break;
                case BossKind.Ufo: b = go.AddComponent<UfoBoss>(); break;
                case BossKind.IceKing: b = go.AddComponent<IceKingBoss>(); break;
                case BossKind.RuinsGolem: b = go.AddComponent<RuinsGolemBoss>(); break;
                case BossKind.LavaGolem: b = go.AddComponent<LavaGolemBoss>(); break;
                default: b = go.AddComponent<FortressBoss>(); break;
            }
            b.DisplayName = name;
            b.art = art;
            b.level = level;
            b.anchor = anchor;
            b.Build();
            foreach (var p in b.parts)
                b.MaxHp += p.hp;
            return b;
        }

        protected abstract void Build();
        protected abstract IEnumerator Fight();

        /// <summary>Tu the dung yen de xem truoc trong Editor (vd. robot dang bay o ngoai man hinh thi keo xuong).</summary>
        public virtual void PreviewPose() { }

        public void Activate()
        {
            if (Active)
                return;
            Active = true;
            StartCoroutine(Fight());
        }

        protected BossPart AddPart(string name, Transform parent, Sprite sprite, Vector2 pos, int hp, Vector2 size, Vector2 offset, int order = Order.Boss)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var part = go.AddComponent<BossPart>();
            part.boss = this;
            part.hp = hp;
            part.sr = sprite ? Art.AddRenderer(go, sprite, order) : null;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            box.offset = offset;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            parts.Add(part);
            return part;
        }

        public virtual void OnPartDamaged(BossPart part)
        {
            if (part.hp <= 0)
                OnPartDestroyed(part);
            if (Hp <= 0 && !Defeated)
            {
                Defeated = true;
                StopAllCoroutines();
                StartCoroutine(DeathSequence());
            }
        }

        protected virtual void OnPartDestroyed(BossPart part) { }

        protected virtual IEnumerator DeathSequence()
        {
            Sfx.StopMusic();
            var bounds = Bounds();
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector2(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y));
                Fx.Explosion(p, i % 3 == 0 ? 2f : 1f, i % 2 == 0);
                Gm.Rig.Shake(0.5f);
                yield return new WaitForSeconds(0.13f);
            }
            Fx.Explosion(bounds.center, 3f);
            OnDefeatedVisual();
            Gm.AddScore(5000);
            yield return new WaitForSeconds(1.2f);
            Gm.OnBossDefeated();
        }

        /// <summary>An boss (khong tat GameObject: coroutine DeathSequence dang chay tren no).</summary>
        protected virtual void OnDefeatedVisual()
        {
            foreach (var r in GetComponentsInChildren<SpriteRenderer>())
                r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider2D>())
                c.enabled = false;
        }

        protected Bounds Bounds()
        {
            var b = new Bounds(transform.position, Vector3.one);
            bool first = true;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        protected Vector2 AimAt(Vector2 from) =>
            Player ? (Player.Center - from).normalized : Vector2.left;

        protected static void Shoot(Vector2 pos, Vector2 dir, float speed, Sprite sprite = null)
        {
            Bullet.Fire(BulletSpec.Enemy(sprite), pos, dir.normalized * speed);
            Sfx.Play("eshoot", 0.5f);
        }

        /// <summary>Giet nguoi choi neu cham vung r (tia, cot bang, cot lua...).</summary>
        protected static void HurtPlayerIn(Rect r)
        {
            if (!PlayerAlive || Player.Invulnerable)
                return;
            var pb = Player.GetComponent<Collider2D>().bounds;
            if (r.Overlaps(new Rect(pb.min, pb.size)))
                Player.Die();
        }

        protected float GroundAt(float x) => Phys.GroundBelow(x, level.Height + 2f, level.Height + 6f) ?? anchor.y;

        /// <summary>
        /// Cot tu dat phut len tai x: nhap nhay vach bao truoc roi moi gay sat thuong.
        /// sprite = null thi ve cot mau (vd. lua), nguoc lai dung hinh (vd. cot bang).
        /// </summary>
        protected IEnumerator Eruption(float x, Sprite sprite, float width, float height, Color warn, Color hot, float warnTime = 0.8f, float hold = 0.7f)
        {
            float gy = GroundAt(x);
            var mark = Art.Spawn("Warn", transform, PixelSprites.White, new Vector2(x, gy + 0.1f), Order.Fx);
            mark.transform.localScale = new Vector3(width, 0.25f, 1f);
            mark.color = warn;
            for (float t = 0; t < warnTime; t += Time.deltaTime)
            {
                mark.enabled = ((int)(t * 12f) % 2) == 0;
                yield return null;
            }
            Destroy(mark.gameObject);
            SpriteRenderer col;
            if (sprite)
                col = Art.Spawn("Pillar", transform, sprite, new Vector2(x, gy), Order.Fx - 1);
            else
            {
                col = Art.Spawn("Pillar", transform, PixelSprites.White, new Vector2(x, gy + height * 0.5f), Order.Fx - 1);
                col.transform.localScale = new Vector3(width, height, 1f);
            }
            Sfx.Play("boom", 0.4f);
            Gm.Rig.Shake(0.2f);
            var r = new Rect(x - width * 0.5f, gy, width, height);
            for (float t = 0; t < hold; t += Time.deltaTime)
            {
                if (!sprite)
                    col.color = ((int)(t * 20f) % 2 == 0) ? hot : Color.Lerp(hot, Color.white, 0.5f);
                HurtPlayerIn(r);
                yield return null;
            }
            Destroy(col.gameObject);
        }

        /// <summary>Mua da/bang roi tu tren troi xuong quanh nguoi choi.</summary>
        protected void RockRain(int count, float spread)
        {
            float px = Player ? Player.transform.position.x : anchor.x - 10f;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Clamp(px + Random.Range(-spread, spread), Gm.Rig.Left + 1f, Gm.Rig.Right - 1f);
                Bullet.Fire(BulletSpec.Shell(), new Vector2(x, Gm.Rig.Top + 1f + Random.Range(0f, 3f)), Vector2.down * 2f);
            }
            Sfx.Play("cannon", 0.5f);
        }

        protected static IEnumerator Wait(float s)
        {
            float t = 0;
            while (t < s)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
    }

    /// <summary>1 bo phan nhan dan cua boss (than, thap sung, loi...). Khi khong vulnerable thi chan dan nhung khong mat mau.</summary>
    public class BossPart : MonoBehaviour, IDamageable
    {
        public BossBase boss;
        public int hp;
        public bool vulnerable = true;
        public bool contactDamage = true;
        public SpriteRenderer sr;
        float flash;

        public Team Team => Team.Enemy;
        public bool Alive => hp > 0 && boss && !boss.Defeated;

        public bool TakeHit(int damage, Vector2 from)
        {
            if (!Alive)
                return false;
            if (!boss.Active || !vulnerable)
            {
                Fx.Spark(from);
                Sfx.Play("tink", 0.5f);
                return true;
            }
            hp -= damage;
            flash = 0.07f;
            Sfx.Play("hit", 0.6f);
            boss.OnPartDamaged(this);
            return true;
        }

        /// <summary>Mau binh thuong (boss doi mau de bao trang thai, vd. loi dong = xam).</summary>
        public Color baseColor = Color.white;

        void LateUpdate()
        {
            if (!sr)
                return;
            flash -= Time.deltaTime;
            sr.color = flash > 0 ? new Color(1f, 0.45f, 0.45f) : baseColor;
        }
    }
}
