using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Lop nen moi quai: mau, nhan sat thuong (nhay do), cong diem, no khi chet, tu huy khi ra khoi man hinh ben trai.
    /// Quai dung collider trigger + Rigidbody2D Kinematic tren layer Actor; tu di chuyen bang raycast (xem MoveWithGravity).
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        public static readonly List<EnemyBase> All = new List<EnemyBase>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public int hp = 1;
        public int score = 100;
        public bool contactDamage = true;

        public Team Team => Team.Enemy;
        public bool Alive => hp > 0 && !dying;

        protected SpriteRenderer sr;
        protected BoxCollider2D box;
        protected bool dying, grounded;
        protected Vector2 velocity;
        protected int facing = -1;
        float flash;

        protected static GameManager Gm => GameManager.I;
        protected static ArtLibrary Art => GameManager.I.Art;
        protected static PlayerController Player => GameManager.I ? GameManager.I.Player : null;
        protected static CameraRig Rig => GameManager.I.Rig;

        public Vector2 Center => box ? (Vector2)box.bounds.center : (Vector2)transform.position;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        protected static T Create<T>(string name, Transform parent, Vector2 pos, Sprite sprite, Vector2 bodySize, int order = Order.Enemy) where T : EnemyBase
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var e = go.AddComponent<T>();
            e.sr = Art.AddRenderer(go, sprite, order);
            e.box = go.AddComponent<BoxCollider2D>();
            e.box.isTrigger = true;
            e.box.size = bodySize;
            e.box.offset = new Vector2(0, bodySize.y * 0.5f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            return e;
        }

        public virtual bool TakeHit(int damage, Vector2 from)
        {
            if (!Alive)
                return false;
            hp -= damage;
            flash = 0.08f;
            Sfx.Play("hit", 0.6f);
            if (hp <= 0)
                Kill();
            return true;
        }

        public void Kill()
        {
            if (dying)
                return;
            dying = true;
            hp = 0;
            if (Gm)
                Gm.AddScore(score);
            OnKilled();
        }

        protected virtual void OnKilled()
        {
            Fx.Explosion(Center);
            Destroy(gameObject);
        }

        protected virtual void Update()
        {
            if (Time.deltaTime <= 0 || !Gm || !Rig)
                return;
            if (flash > 0)
                flash -= Time.deltaTime;
            if (sr)
                sr.color = flash > 0 ? new Color(1f, 0.45f, 0.45f) : Color.white;
            var p = transform.position;
            if (p.x < Rig.Left - 6f || p.y < -6f || p.x > Rig.Right + 40f)
                Destroy(gameObject);
        }

        protected void FacePlayer()
        {
            if (Player)
                facing = Player.transform.position.x < transform.position.x ? -1 : 1;
            if (sr)
                sr.flipX = facing < 0;
        }

        /// <summary>Roi theo trong luc, dung tren dia hinh (ke ca buc 1 chieu).</summary>
        protected void MoveWithGravity(float dt, float gravity = 40f)
        {
            velocity.y = Mathf.Max(velocity.y - gravity * dt, -25f);
            Vector2 p = transform.position;
            Vector2 next = p + velocity * dt;
            grounded = false;
            if (velocity.y <= 0)
            {
                float probe = 0.6f;
                var hit = Physics2D.Raycast(new Vector2(next.x, p.y + probe), Vector2.down, probe + Mathf.Max(0.05f, p.y - next.y), Layers.TerrainMask);
                if (hit.collider && hit.point.y <= p.y + 0.05f)
                {
                    next.y = hit.point.y;
                    velocity.y = 0;
                    grounded = true;
                }
            }
            transform.position = next;
        }

        protected bool WallAhead(float dist = 0.6f)
        {
            Vector2 p = transform.position;
            var hit = Physics2D.Raycast(p + new Vector2(0, 0.9f), new Vector2(facing, 0), dist, Layers.TerrainMask);
            return hit.collider && !hit.collider.usedByEffector;
        }

        protected Vector2 AimAtPlayer(Vector2 from)
        {
            if (!Player)
                return new Vector2(facing, 0);
            Vector2 d = Player.Center - from;
            return d.sqrMagnitude < 0.01f ? new Vector2(facing, 0) : d.normalized;
        }

        protected bool PlayerAlive => Player && Player.Alive;
        protected bool OnScreen => Rig && Rig.OnScreen(transform.position, 0.5f);

        protected static void Shoot(Vector2 pos, Vector2 dir, float speed, Sprite sprite = null)
        {
            Bullet.Fire(BulletSpec.Enemy(sprite), pos, dir.normalized * speed);
            Sfx.Play("eshoot", 0.5f);
        }
    }
}
