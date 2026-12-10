using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>Thong so 1 kieu dan.</summary>
    public struct BulletSpec
    {
        public Team team;
        public Sprite sprite;
        public int damage;
        public float radius;
        public bool pierce;
        public float explodeRadius;
        public float accel;
        public float gravity;
        public bool hitsTerrain;
        public bool rotate;
        public float life;

        public static BulletSpec Player(WeaponKind k, WeaponSpec w)
        {
            var s = new BulletSpec
            {
                team = Team.Player, damage = w.damage, radius = 0.25f, pierce = w.pierce, explodeRadius = w.explodeRadius,
                accel = w.accel, life = 2.2f, rotate = true, sprite = PixelSprites.PlayerBullet,
            };
            switch (k)
            {
                case WeaponKind.Spread: s.sprite = PixelSprites.SpreadBullet; s.radius = 0.3f; break;
                case WeaponKind.Laser: s.sprite = PixelSprites.LaserBolt; s.radius = 0.35f; break;
                case WeaponKind.Rocket: s.sprite = PixelSprites.Rocket; s.radius = 0.3f; s.hitsTerrain = true; break;
            }
            return s;
        }

        public static BulletSpec Enemy(Sprite sprite = null) => new BulletSpec
        {
            team = Team.Enemy, damage = 1, radius = 0.18f, life = 6f, sprite = sprite ? sprite : PixelSprites.EnemyBullet,
        };

        public static BulletSpec Shell() => new BulletSpec
        {
            team = Team.Enemy, damage = 1, radius = 0.3f, life = 6f, gravity = 25f, hitsTerrain = true, explodeRadius = 1.5f,
            sprite = PixelSprites.Shell,
        };
    }

    /// <summary>Dan dung chung cho nguoi choi va quai, co pool. Va cham bang truy van vat ly (khong can Layer Matrix).</summary>
    public class Bullet : MonoBehaviour
    {
        static readonly Stack<Bullet> pool = new Stack<Bullet>();
        static readonly List<Bullet> active = new List<Bullet>();
        static Transform poolRoot;

        BulletSpec spec;
        public Team Team => spec.team;
        Vector2 vel;
        float age;
        SpriteRenderer sr;
        readonly HashSet<IDamageable> pierced = new HashSet<IDamageable>();

        public static int ActiveCount => active.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            pool.Clear();
            active.Clear();
            poolRoot = null;
        }

        public static Bullet Fire(BulletSpec spec, Vector2 pos, Vector2 velocity)
        {
            Bullet b = null;
            while (pool.Count > 0 && !b)
                b = pool.Pop();     // bo qua vien da bi huy (doi scene)
            if (!b)
            {
                if (!poolRoot)
                    poolRoot = new GameObject("Bullets").transform;
                var go = new GameObject("Bullet");
                go.transform.SetParent(poolRoot, false);
                b = go.AddComponent<Bullet>();
                b.sr = GameManager.I.Art.AddRenderer(go, null, Order.Bullet);
            }
            b.spec = spec;
            b.vel = velocity;
            b.age = 0;
            b.pierced.Clear();
            b.sr.sprite = spec.sprite;
            b.transform.position = pos;
            b.Orient();
            b.gameObject.SetActive(true);
            active.Add(b);
            return b;
        }

        public static void DespawnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i])
                    active[i].Despawn();
            active.Clear();
        }

        void Despawn()
        {
            gameObject.SetActive(false);
            active.Remove(this);
            pool.Push(this);
        }

        void Orient()
        {
            if (spec.rotate && vel.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            else
                transform.rotation = Quaternion.identity;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0)
                return;
            age += dt;
            if (spec.accel > 0)
                vel += vel.normalized * spec.accel * dt;
            if (spec.gravity > 0)
                vel.y -= spec.gravity * dt;
            Vector2 pos = (Vector2)transform.position + vel * dt;
            transform.position = pos;
            Orient();

            foreach (var col in Phys.Circle(pos, spec.radius, Layers.ActorMask))
            {
                var d = col.GetComponentInParent<IDamageable>();
                if (d == null || d.Team == spec.team || !d.Alive || pierced.Contains(d))
                    continue;
                if (spec.explodeRadius > 0)
                {
                    Explode(pos);
                    return;
                }
                if (d.TakeHit(spec.damage, pos))
                {
                    if (spec.pierce)
                        pierced.Add(d);
                    else
                    {
                        Fx.Spark(pos);
                        Despawn();
                        return;
                    }
                }
            }

            if (spec.hitsTerrain && Physics2D.OverlapPoint(pos, Layers.TerrainMask))
            {
                if (spec.explodeRadius > 0)
                    Explode(pos);
                else
                    Despawn();
                return;
            }

            var rig = GameManager.I ? GameManager.I.Rig : null;
            if (age > spec.life || (rig && !rig.OnScreen(pos, spec.gravity > 0 ? 12f : 2f)))
                Despawn();
        }

        void Explode(Vector2 pos)
        {
            Fx.Explosion(pos, spec.explodeRadius / 1.5f);
            var hit = new List<IDamageable>();
            foreach (var col in Phys.Circle(pos, spec.explodeRadius, Layers.ActorMask))
            {
                var d = col.GetComponentInParent<IDamageable>();
                if (d != null && d.Team != spec.team && d.Alive && !hit.Contains(d))
                    hit.Add(d);
            }
            foreach (var d in hit)
                d.TakeHit(spec.damage, pos);
            Despawn();
        }
    }
}
