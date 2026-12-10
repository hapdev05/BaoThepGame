using UnityEngine;

namespace BaoThep
{
    /// <summary>Linh giap: chay ve phia nguoi choi, thinh thoang dung lai ban ngang. 1 mau.</summary>
    public class SoldierRunner : EnemyBase
    {
        const float Speed = 4.6f;
        Sprite[] run, roll, shoot, death;
        enum St { Run, Shoot, Dead }
        St st;
        float t, animT;
        bool willShoot, shot;

        public static SoldierRunner Spawn(Transform parent, Vector2 pos, int dir)
        {
            var e = Create<SoldierRunner>("Runner", parent, pos, Art.Get(SpriteDefs.ArmorRun[0]), new Vector2(1.4f, 2.1f));
            e.run = Art.Get(SpriteDefs.ArmorRun);
            e.roll = Art.Get(SpriteDefs.ArmorRoll);
            e.shoot = Art.Get(SpriteDefs.ArmorShoot);
            e.death = Art.Get(SpriteDefs.ArmorDeath);
            e.facing = dir;
            e.hp = 1;
            e.score = 100;
            e.willShoot = Random.value < 0.45f;
            return e;
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (dt <= 0 || !this)
                return;
            animT += dt;
            t += dt;
            switch (st)
            {
                case St.Run:
                    velocity.x = facing * Speed;
                    if (grounded && WallAhead())
                    {
                        facing = -facing;
                        velocity.x = facing * Speed;
                    }
                    MoveWithGravity(dt);
                    sr.sprite = grounded ? run[(int)(animT * 14f) % run.Length] : roll[(int)(animT * 16f) % roll.Length];
                    if (willShoot && grounded && PlayerAlive && OnScreen && t > 0.4f)
                    {
                        float dx = Player.transform.position.x - transform.position.x;
                        if (Mathf.Abs(dx) < 11f && Mathf.Abs(dx) > 3f)
                        {
                            willShoot = false;
                            st = St.Shoot;
                            t = 0;
                            shot = false;
                            FacePlayer();
                        }
                    }
                    break;
                case St.Shoot:
                    velocity.x = 0;
                    MoveWithGravity(dt);
                    int f = Mathf.Min((int)(t * 12f), shoot.Length - 1);
                    sr.sprite = shoot[f];
                    if (!shot && f >= 2)
                    {
                        shot = true;
                        Shoot((Vector2)transform.position + new Vector2(facing * 1.6f, 1.35f), new Vector2(facing, 0), 9f);
                    }
                    if (t > 0.75f)
                    {
                        st = St.Run;
                        t = 0;
                    }
                    break;
                case St.Dead:
                    int k = (int)(t * 14f);
                    if (k < death.Length)
                        sr.sprite = death[k];
                    else
                    {
                        sr.enabled = ((int)(t * 20f) % 2) == 0;
                        if (t > 0.95f)
                            Destroy(gameObject);
                    }
                    break;
            }
            if (st != St.Dead)
                sr.flipX = facing < 0;
        }

        protected override void OnKilled()
        {
            st = St.Dead;
            t = 0;
            Fx.Spark(Center);
            Sfx.Play("boom", 0.4f);
        }
    }

    /// <summary>Linh ao phao: dung gac, ngam roi ban loat 3 vien. 2 mau.</summary>
    public class SoldierGunner : EnemyBase
    {
        Sprite[] idle;
        Sprite aim, shoot, dead;
        float t, nextShot;
        int burst;
        bool aiming;
        Vector2 aimDir;

        public static SoldierGunner Spawn(Transform parent, Vector2 pos)
        {
            var e = Create<SoldierGunner>("Gunner", parent, pos, Art.Get(SpriteDefs.ParkaIdle[0]), new Vector2(1.6f, 2.6f));
            e.idle = Art.Get(SpriteDefs.ParkaIdle);
            e.aim = Art.Get(SpriteDefs.ParkaAim);
            e.shoot = Art.Get(SpriteDefs.ParkaShoot);
            e.dead = Art.Get(SpriteDefs.ParkaDeath);
            e.hp = 2;
            e.score = 200;
            e.nextShot = Random.Range(0.6f, 1.4f);
            return e;
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (dt <= 0 || !this)
                return;
            t += dt;
            if (dying)
            {
                sr.sprite = dead;
                sr.enabled = t < 0.5f || ((int)(t * 20f) % 2) == 0;
                if (t > 1f)
                    Destroy(gameObject);
                return;
            }
            velocity.x = 0;
            MoveWithGravity(dt);
            FacePlayer();
            Vector2 muzzle = (Vector2)transform.position + new Vector2(facing * 1.5f, 1.3f);
            if (!aiming)
            {
                sr.sprite = idle[(int)(t * 3f) % idle.Length];
                if (t > nextShot && PlayerAlive && OnScreen)
                {
                    aiming = true;
                    burst = 0;
                    t = 0;
                    aimDir = Snap16(AimAtPlayer(muzzle));
                }
            }
            else
            {
                sr.sprite = t < 0.45f ? aim : shoot;
                if (t >= 0.45f + burst * 0.18f && burst < 3)
                {
                    Shoot(muzzle, aimDir, 8.5f);
                    burst++;
                }
                if (t > 1.2f)
                {
                    aiming = false;
                    t = 0;
                    nextShot = Random.Range(1.6f, 2.6f);
                }
            }
        }

        static Vector2 Snap16(Vector2 d)
        {
            float a = Mathf.Round(Mathf.Atan2(d.y, d.x) / (Mathf.PI / 8f)) * (Mathf.PI / 8f);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        protected override void OnKilled()
        {
            t = 0;
            Fx.Spark(Center);
            Sfx.Play("boom", 0.4f);
        }
    }

    /// <summary>Thap sung: quay theo nguoi choi, nhay do roi ban moi 1,6 giay. 6 mau.</summary>
    public class Turret : EnemyBase
    {
        float t;

        /// <param name="skin">hinh rieng cua map (vd. linh da o Phe tich); null = thap sung mac dinh</param>
        public static Turret Spawn(Transform parent, Vector2 pos, Frame? skin = null)
        {
            var body = skin.HasValue ? new Vector2(3f, 4.2f) : new Vector2(2.4f, 2.2f);
            var e = Create<Turret>("Turret", parent, pos, Art.Get(skin ?? SpriteDefs.Turret), body);
            e.hp = 6;
            e.score = 300;
            e.t = Random.Range(0f, 0.8f);
            return e;
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (dt <= 0 || !this)
                return;
            FacePlayer();
            if (!OnScreen || !PlayerAlive)
                return;
            t += dt;
            if (t > 1.3f && t < 1.6f && ((int)(t * 20f) % 2 == 0))
                sr.color = new Color(1f, 0.6f, 0.3f);
            if (t >= 1.6f)
            {
                t = 0;
                Vector2 muzzle = (Vector2)transform.position + new Vector2(facing * 1.3f, box.size.y * 0.72f);
                Shoot(muzzle, AimAtPlayer(muzzle), 8f);
            }
        }
    }

    /// <summary>Diem tha linh: khi con trong tam nhin, cu ~2,2 giay tha 1 linh chay tu mep phai man hinh.</summary>
    public class RunnerSpawner : MonoBehaviour
    {
        float t;
        int left = 6;

        public static RunnerSpawner Spawn(Transform parent, Vector2 pos)
        {
            var go = new GameObject("RunnerSpawner");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.AddComponent<RunnerSpawner>();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || !gm.Rig || Time.deltaTime <= 0)
                return;
            if (gm.Rig.Left > transform.position.x + 8f || left <= 0 || gm.BossFight)
            {
                Destroy(gameObject);
                return;
            }
            t += Time.deltaTime;
            if (t < 2.2f)
                return;
            t = 0;
            int alive = 0;
            foreach (var e in EnemyBase.All)
                if (e is SoldierRunner && e.Alive)
                    alive++;
            if (alive >= 3)
                return;
            float x = gm.Rig.Right + 1f;
            var y = Phys.GroundBelow(x, gm.Level.Height + 2f, gm.Level.Height + 6f);
            if (!y.HasValue)
                return;
            SoldierRunner.Spawn(gm.Level.Actors, new Vector2(x, y.Value), -1);
            left--;
        }
    }

    /// <summary>Hop bay chua vat pham: bay ngang hinh sin qua man hinh, ban trung thi roi vat pham.</summary>
    public class WeaponPod : EnemyBase
    {
        PickupKind kind;
        float baseY, t;

        public static WeaponPod Spawn(Transform parent, PickupKind kind, Vector2 pos)
        {
            var e = Create<WeaponPod>("Pod", parent, pos, PixelSprites.Pod, new Vector2(1.3f, 0.7f), Order.Pickup);
            e.box.offset = Vector2.zero;
            e.kind = kind;
            e.baseY = pos.y;
            e.hp = 1;
            e.score = 100;
            e.contactDamage = false;
            return e;
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (dt <= 0 || !this)
                return;
            t += dt;
            transform.position = new Vector3(transform.position.x + 4.5f * dt, baseY + Mathf.Sin(t * 3f) * 1.1f, 0);
            if (transform.position.x > Rig.Right + 2f)
                Destroy(gameObject);
        }

        protected override void OnKilled()
        {
            Fx.Explosion(Center, 1f);
            Pickup.Spawn(transform.parent, kind, Center);
            Destroy(gameObject);
        }
    }

    /// <summary>Vat pham: nay len roi roi xuong dat, cham vao de nhat.</summary>
    public class Pickup : MonoBehaviour
    {
        PickupKind kind;
        Vector2 vel;
        float t;
        SpriteRenderer sr;

        public static Pickup Spawn(Transform parent, PickupKind kind, Vector2 pos)
        {
            var sr = GameManager.I.Art.Spawn("Pickup_" + kind, parent, PixelSprites.Badge(Weapons.BadgeLetter(kind)), pos, Order.Pickup);
            var p = sr.gameObject.AddComponent<Pickup>();
            p.sr = sr;
            p.kind = kind;
            p.vel = new Vector2(1.2f, 9f);
            return p;
        }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (!gm || dt <= 0)
                return;
            t += dt;
            Vector2 p = transform.position;
            vel.y = Mathf.Max(vel.y - 25f * dt, -14f);
            Vector2 next = p + vel * dt;
            if (vel.y <= 0)
            {
                var hit = Physics2D.Raycast(new Vector2(next.x, p.y + 0.1f), Vector2.down, 0.5f + (p.y - next.y), Layers.TerrainMask);
                if (hit.collider && hit.point.y + 0.4f <= p.y + 0.15f)
                {
                    next.y = hit.point.y + 0.4f;
                    vel = Vector2.zero;
                }
            }
            transform.position = next;
            sr.color = ((int)(t * 6f) % 2 == 0) ? Color.white : new Color(1f, 1f, 0.7f);

            var pl = gm.Player;
            if (pl && pl.Alive && Vector2.Distance(pl.Center, next) < 1.5f)
            {
                gm.Collect(kind);
                Destroy(gameObject);
                return;
            }
            if (next.x < gm.Rig.Left - 3f || next.y < -6f)
                Destroy(gameObject);
        }
    }
}
