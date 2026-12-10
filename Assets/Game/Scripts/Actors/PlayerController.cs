using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Nhan vat chinh: chay, nhay lon vong, ngoi ban, ban 8 huong, roi xuong buc mong (S + K).
    /// Trung 1 vien la mat 1 mang. Hinh: dung (5 khung), chay, nhay, ngoi ban, ban cheo 45, ban thang len 90,
    /// chi sung xuong 270 (6 khung moi loai) - xem SpriteDefs.Hero*. Dan bay ra tu dau nong cua khung dang hien.
    /// </summary>
    public class PlayerController : MonoBehaviour, IDamageable
    {
        public const float RunSpeed = 7f;
        public const float JumpSpeed = 17.5f;
        public const float GravityScale = 4f;
        static readonly Vector2 StandSize = new Vector2(0.9f, 2.6f), ProneSize = new Vector2(1.3f, 1.5f), SpinSize = new Vector2(1.1f, 1.6f);

        /// <summary>Bat tu (de test/thiet ke man): khong chet, roi vuc thi dat lai len dat phia truoc.</summary>
        public static bool GodMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => GodMode = false;   // khi tat Domain Reload, khong mang bat tu sang lan Play sau

        public Team Team => Team.Player;
        public bool Alive => !dead;
        public bool Invulnerable => dead || invuln > 0 || GodMode;
        public WeaponKind Weapon { get; set; }
        public Vector2 Center => col ? (Vector2)col.bounds.center : (Vector2)transform.position + Vector2.up * 1.3f;
        public bool Grounded => grounded;
        public bool Prone => prone;

        Rigidbody2D rb;
        CapsuleCollider2D col;
        Transform visual;
        SpriteRenderer sr, muzzle;
        Sprite[] idle, run, jump, crouch, aim45, aim90, aim270, standShoot;
        bool fireHeld;
        float shotT = 9f;

        const float Px = 1f / ArtLibrary.PPU;

        /// <summary>Tu the dang ve (chon theo trang thai + huong ngam).</summary>
        public enum Pose { Stand, Shoot, Run, Crouch, Up45, Up90, Down, Leap, Spin, Fall }
        public Pose CurrentPose { get; private set; }
        int facing = 1;
        bool grounded, prone, spinning, dead;
        float fireCd, invuln, animT, deadT, muzzleT, spinAngle, airT;
        Vector2 aim = Vector2.right;
        Collider2D ground, dropped;
        float dropT;

        public static PlayerController Create(ArtLibrary art, Transform parent, Vector2 pos)
        {
            var go = new GameObject("Player") { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<PlayerController>();
            p.rb = go.AddComponent<Rigidbody2D>();
            p.rb.gravityScale = GravityScale;
            p.rb.freezeRotation = true;
            p.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            p.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            p.col = go.AddComponent<CapsuleCollider2D>();
            p.col.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            p.SetShape(StandSize);

            p.visual = new GameObject("Visual").transform;
            p.visual.SetParent(go.transform, false);
            p.idle = art.Get(SpriteDefs.HeroIdle);
            p.run = art.Get(SpriteDefs.HeroRun);
            p.jump = art.Get(SpriteDefs.HeroJump);
            p.crouch = art.Get(SpriteDefs.HeroCrouchShoot);
            p.aim45 = art.Get(SpriteDefs.HeroAim45);
            p.aim90 = art.Get(SpriteDefs.HeroAim90);
            p.aim270 = art.Get(SpriteDefs.HeroAim270);
            p.standShoot = art.Get(SpriteDefs.HeroStandShoot);
            p.sr = art.Spawn("Sprite", p.visual, p.idle[0], Vector2.zero, Order.Player);
            p.muzzle = art.Spawn("Muzzle", go.transform, PixelSprites.Muzzle, pos, Order.Player + 1);
            p.muzzle.enabled = false;
            p.SetVisualPose(0f, 1.4f);
            return p;
        }

        void SetShape(Vector2 size)
        {
            col.direction = size.x > size.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            col.size = size;
            col.offset = new Vector2(0, size.y * 0.5f);
        }

        /// <summary>
        /// Visual xoay quanh tam than (cao pivotY). spriteY = vi tri pivot cua sprite trong visual:
        /// sheet dat chan o pivot -> -1.4 (chan cham dat); sheet nhay pivot o tam -> 0.
        /// </summary>
        void SetVisualPose(float angle, float pivotY, float spriteY = -1.4f)
        {
            visual.localPosition = new Vector3(0, pivotY, 0);
            visual.localRotation = Quaternion.Euler(0, 0, angle);
            sr.transform.localPosition = new Vector3(0, spriteY, 0);
        }

        /// <summary>Tu the theo trang thai hien tai (dung chung cho hinh va vi tri dau nong).</summary>
        Pose ChoosePose()
        {
            if (spinning)
                return airT < 0.12f ? Pose.Leap : Pose.Spin;
            if (prone)
                return Pose.Crouch;
            if (aim.y < -0.1f)
                return Pose.Down;
            if (aim.y > 0.9f)
                return Pose.Up90;
            if (aim.y > 0.1f)
                return Pose.Up45;
            if (!grounded)
                return Pose.Fall;
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
                return Pose.Run;
            // dung yen: dang giu ban hoac vua ban xong -> tu the gio sung ngang
            return fireHeld || shotT < 0.4f ? Pose.Shoot : Pose.Stand;
        }

        /// <summary>Cac sheet ban co san lua nong trong hinh -> khong ve them sprite lua rieng.</summary>
        static bool HasDrawnFlash(Pose p) => p == Pose.Shoot || p == Pose.Crouch || p == Pose.Up45 || p == Pose.Up90 || p == Pose.Down;

        /// <summary>Khung ban sau moi phat: 1 lua nong, 2 khoi, 3 ha sung, roi ve 0.</summary>
        int ShotFrame => shotT < 0.05f ? 1 : shotT < 0.1f ? 2 : shotT < 0.15f ? 3 : 0;

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (!gm || dt <= 0)
                return;
            if (dead)
            {
                UpdateDead(dt, gm);
                return;
            }

            var inp = gm.InputEnabled ? GameInput.Read() : default;
            invuln -= dt;
            dropT -= dt;
            if (dropT <= 0 && dropped)
            {
                Physics2D.IgnoreCollision(col, dropped, false);
                dropped = null;
            }
            GroundCheck();
            if (!grounded)
                airT += dt;
            else
                airT = 0;

            if (inp.x != 0)
                facing = inp.x > 0 ? 1 : -1;
            bool lockAim = inp.lockAim && grounded;
            prone = grounded && inp.down && inp.x == 0;
            float vx = (prone || lockAim || (grounded && inp.up && inp.x == 0)) ? 0f : inp.x * RunSpeed;
            float vy = rb.linearVelocity.y;

            if (inp.jumpPressed && grounded)
            {
                if (inp.down && ground && ground.usedByEffector)
                {
                    // roi xuong tang duoi
                    dropped = ground;
                    dropT = 0.35f;
                    Physics2D.IgnoreCollision(col, dropped, true);
                    grounded = false;
                    prone = false;
                }
                else
                {
                    vy = JumpSpeed;
                    spinning = true;
                    grounded = false;
                    prone = false;
                }
            }
            rb.linearVelocity = new Vector2(vx, Mathf.Max(vy, -26f));

            // khong cho lui ra khoi man hinh (camera chi tien)
            var rig = gm.Rig;
            var pos = rb.position;
            float minX = rig.Left + 0.6f, maxX = rig.Right - 0.6f;
            if (pos.x < minX || pos.x > maxX)
            {
                rb.position = new Vector2(Mathf.Clamp(pos.x, minX, maxX), pos.y);
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            }

            if (grounded && rb.linearVelocity.y <= 0.01f)
                spinning = false;
            SetShape(prone ? ProneSize : spinning ? SpinSize : StandSize);

            aim = ComputeAim(inp);
            fireHeld = inp.fire;
            fireCd -= dt;
            if (inp.fire && fireCd <= 0)
                Fire();

            CheckDanger(gm);
            Animate(dt, inp);
        }

        void GroundCheck()
        {
            grounded = false;
            ground = null;
            if (rb.linearVelocity.y > 0.1f)
                return;
            Vector2 origin = rb.position + new Vector2(0, 0.25f);
            var hit = Physics2D.BoxCast(origin, new Vector2(0.75f, 0.1f), 0f, Vector2.down, 0.3f, Layers.TerrainMask);
            if (hit.collider && hit.collider != dropped && hit.normal.y > 0.5f && hit.point.y <= rb.position.y + 0.12f)
            {
                grounded = true;
                ground = hit.collider;
            }
        }

        Vector2 ComputeAim(InputFrame inp)
        {
            float hx = inp.x != 0 ? Mathf.Sign(inp.x) : 0;
            const float d = 0.70710678f;
            if (inp.up)
                return hx != 0 ? new Vector2(hx * d, d) : Vector2.up;
            if (inp.down)
            {
                if (!grounded)
                    return hx != 0 ? new Vector2(hx * d, -d) : Vector2.down;
                if (hx != 0)
                    return new Vector2(hx * d, -d);
            }
            return new Vector2(facing, 0);
        }

        Vector2 MuzzlePos()
        {
            Vector2 p = rb.position;
            switch (ChoosePose())
            {
                case Pose.Shoot: return p + Tip(SpriteDefs.MuzzleStand);
                case Pose.Crouch: return p + Tip(SpriteDefs.MuzzleCrouch);
                case Pose.Up45: return p + Tip(SpriteDefs.Muzzle45);
                case Pose.Up90: return p + Tip(SpriteDefs.Muzzle90);
                case Pose.Down: return p + Tip(SpriteDefs.Muzzle270);
                case Pose.Leap:
                case Pose.Spin: return p + new Vector2(0, 0.9f) + aim * 0.8f;
                default: return p + new Vector2(0, 1.55f) + aim * 1.05f + (aim.y == 0 ? new Vector2(0, 0.05f) : Vector2.zero);
            }
        }

        Vector2 Tip(Vector2 px) => new Vector2(facing * px.x * Px, px.y * Px);

        void Fire()
        {
            var w = Weapons.Get(Weapon);
            fireCd = w.cooldown;
            var spec = BulletSpec.Player(Weapon, w);
            Vector2 origin = MuzzlePos();
            for (int i = 0; i < w.count; i++)
            {
                float off = (i - (w.count - 1) * 0.5f) * w.spreadDeg;
                Vector2 dir = Phys.Rotate(aim, off);
                Bullet.Fire(spec, origin, dir * w.speed);
            }
            muzzle.transform.position = origin;
            muzzle.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            shotT = 0;
            muzzleT = HasDrawnFlash(ChoosePose()) ? 0f : 0.05f;
            Sfx.Play(Weapon == WeaponKind.Laser ? "laser" : Weapon == WeaponKind.Rocket ? "rocket" : "shoot", 0.5f);
        }

        void CheckDanger(GameManager gm)
        {
            if (GodMode && rb.position.y < -3f)
            {
                var p = gm.Level.FindSafeGround(rb.position.x + 1f, rb.position.x + 20f);
                Respawn(p + Vector2.up * 0.5f);
                return;
            }
            if (Invulnerable)
                return;
            var b = col.bounds;
            if (rb.position.y < -3f || gm.Level.InHazard(new Rect(b.min.x + 0.15f, b.min.y, b.size.x - 0.3f, b.size.y - 0.2f)))
            {
                Die();
                return;
            }
            foreach (var c in Phys.Box(b.center, b.size * 0.75f, Layers.ActorMask))
            {
                if (c.attachedRigidbody == rb)
                    continue;
                var e = c.GetComponentInParent<EnemyBase>();
                if (e && e.Alive && e.contactDamage)
                {
                    Die();
                    return;
                }
                var part = c.GetComponentInParent<BossPart>();
                if (part && part.Alive && part.contactDamage)
                {
                    Die();
                    return;
                }
            }
        }

        public bool TakeHit(int damage, Vector2 from)
        {
            if (Invulnerable)
                return false;
            Die();
            return true;
        }

        /// <summary>Chet ngay (dan, quai, vuc, gai). Mat vu khi dang cam.</summary>
        public void Die()
        {
            if (Invulnerable)
                return;
            dead = true;
            deadT = 0;
            prone = spinning = false;
            Weapon = WeaponKind.Normal;
            col.enabled = false;
            rb.linearVelocity = new Vector2(-facing * 4f, 11f);
            muzzle.enabled = false;
            Sfx.Play("die");
            if (GameManager.I)
                GameManager.I.Rig.Shake(0.4f);
        }

        void UpdateDead(float dt, GameManager gm)
        {
            deadT += dt;
            spinAngle += facing * 720f * dt;
            SetVisualPose(deadT < 0.6f ? spinAngle : (facing > 0 ? 90f : -90f), deadT < 0.6f ? 1.4f : 0.7f);
            sr.sprite = idle[0];
            if (deadT > 0.6f && rb.linearVelocity.y < 0)
            {
                // nam xuong dat (neu con dat ben duoi)
                var y = Phys.GroundBelow(rb.position.x, rb.position.y + 2f, 3f);
                if (y.HasValue && rb.position.y <= y.Value + 0.05f)
                {
                    rb.position = new Vector2(rb.position.x, y.Value);
                    rb.linearVelocity = Vector2.zero;
                    rb.gravityScale = 0;
                }
            }
            sr.enabled = deadT < 0.9f || ((int)(deadT * 12f) % 2 == 0);
            if (deadT > 1.6f)
                gm.OnPlayerDeathFinished();
        }

        /// <summary>Hoi sinh tai cho (tha tu tren xuong), bat tu 2 giay.</summary>
        public void Respawn(Vector2 pos)
        {
            dead = false;
            col.enabled = true;
            rb.gravityScale = GravityScale;
            rb.position = pos;
            transform.position = pos;
            rb.linearVelocity = Vector2.zero;
            invuln = 2f;
            spinning = false;
            sr.enabled = true;
            SetShape(StandSize);
            SetVisualPose(0, 1.4f);
        }

        void Animate(float dt, InputFrame inp)
        {
            animT += dt;
            shotT += dt;
            sr.flipX = facing < 0;
            var pose = ChoosePose();
            if (pose != CurrentPose && pose != Pose.Spin)
                spinAngle = 0;
            CurrentPose = pose;
            switch (pose)
            {
                case Pose.Leap:
                    SetVisualPose(0, 1.25f, 0f);
                    sr.sprite = jump[1];
                    break;
                case Pose.Spin:
                    spinAngle -= facing * 1000f * dt;
                    SetVisualPose(spinAngle, 0.9f, 0f);
                    sr.sprite = jump[2];
                    break;
                case Pose.Fall:
                    SetVisualPose(0, 1.2f, 0f);
                    sr.sprite = jump[4];
                    break;
                case Pose.Shoot:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = standShoot[ShotFrame];
                    break;
                case Pose.Crouch:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = crouch[ShotFrame];
                    break;
                case Pose.Up45:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = aim45[ShotFrame];
                    break;
                case Pose.Up90:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = aim90[ShotFrame];
                    break;
                case Pose.Down:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = aim270[ShotFrame];
                    break;
                case Pose.Run:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = run[(int)(animT * 12f) % run.Length];
                    break;
                default:
                    SetVisualPose(0, 1.4f);
                    sr.sprite = idle[(int)(animT * 6f) % idle.Length];
                    break;
            }
            sr.enabled = invuln <= 0 || ((int)(invuln * 15f) % 2 == 0);

            muzzleT -= dt;
            muzzle.enabled = muzzleT > 0;
        }
    }
}
