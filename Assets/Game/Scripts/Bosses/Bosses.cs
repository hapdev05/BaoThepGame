using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Man 1 - Cong phao dai: buc tuong thep chan duong, 3 thap sung ban xen ke.
    /// Pha het thap thi loi giua mo ra, ban vo loi la thang.
    /// </summary>
    public class FortressBoss : BossBase
    {
        readonly List<BossPart> turrets = new List<BossPart>();
        BossPart core;
        float wallLeft, groundY;

        protected override void Build()
        {
            var st = level.Stage;
            groundY = anchor.y;
            wallLeft = anchor.x - st.CellW * 0.5f;
            float wallRight = Mathf.Max(level.Width, wallLeft + st.CellW * 2f);
            float top = level.Height;

            var wall = new GameObject("Wall") { layer = Layers.Terrain };
            wall.transform.SetParent(transform, false);
            var col = wall.AddComponent<BoxCollider2D>();
            col.offset = new Vector2((wallLeft + wallRight) * 0.5f, (groundY + top) * 0.5f) - (Vector2)transform.position;
            col.size = new Vector2(wallRight - wallLeft, top - groundY);
            var block = Art.Get(SpriteDefs.WallBlock);
            for (float x = wallLeft; x < wallRight - 0.01f; x += st.CellW)
                for (float y = top; y > groundY + 0.01f; y -= st.CellH)
                    Art.Spawn("block", wall.transform, block, new Vector2(x, y), Order.Boss - 2);
            // khung toi quanh loi
            var frame = Art.Spawn("coreFrame", wall.transform, PixelSprites.White, new Vector2(wallLeft - 0.2f, groundY + 1.5f), Order.Boss - 1);
            frame.transform.localScale = new Vector3(2.4f, 3f, 1f);
            frame.color = new Color(0.12f, 0.12f, 0.16f);

            var turretSprite = Art.Get(SpriteDefs.Turret);
            float[] heights = { 3.4f, 6.4f, 9.4f };
            foreach (float h in heights)
            {
                var t = AddPart("Turret", transform, turretSprite, new Vector2(wallLeft - 1.1f, groundY + h), 10,
                    new Vector2(2.4f, 2.2f), new Vector2(0, 1.1f));
                t.sr.flipX = true;
                // giá đỡ
                var ledge = Art.Spawn("ledge", t.transform, PixelSprites.White, new Vector2(wallLeft - 0.9f, groundY + h - 0.2f), Order.Boss - 1);
                ledge.transform.localScale = new Vector3(2.2f, 0.4f, 1f);
                ledge.color = new Color(0.3f, 0.33f, 0.38f);
                turrets.Add(t);
            }
            core = AddPart("Core", transform, Art.Get(SpriteDefs.Core), new Vector2(wallLeft - 0.5f, groundY + 1.5f), 24,
                new Vector2(1.6f, 2f), Vector2.zero);
            core.vulnerable = false;
            core.baseColor = new Color(0.45f, 0.45f, 0.5f);
            core.contactDamage = false;
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(1.0f);
            int i = 0;
            while (true)
            {
                var alive = turrets.FindAll(t => t.hp > 0);
                if (alive.Count > 0)
                {
                    var t = alive[i++ % alive.Count];
                    Vector2 m = (Vector2)t.transform.position + new Vector2(-1.3f, 1.6f);
                    t.baseColor = new Color(1f, 0.7f, 0.4f);
                    yield return Wait(0.25f);
                    t.baseColor = Color.white;
                    if (t.hp > 0 && PlayerAlive)
                        Shoot(m, AimAt(m), 8.5f);
                    yield return Wait(alive.Count == 1 ? 0.45f : 0.6f);
                }
                else
                {
                    // loi mo: ban quat 3 vien sat dat (nam sap hoac nhay de ne)
                    for (int k = 0; k < 6; k++)
                    {
                        core.baseColor = k % 2 == 0 ? Color.white : new Color(1f, 0.6f, 0.6f);
                        yield return Wait(0.12f);
                    }
                    Vector2 m = (Vector2)core.transform.position + new Vector2(-0.8f, -0.1f);
                    if (PlayerAlive)
                    {
                        foreach (float a in new[] { 0f, -14f, -28f })
                            Shoot(m, Phys.Rotate(Vector2.left, a), 9f);
                    }
                    yield return Wait(0.6f);
                }
            }
        }

        protected override void OnPartDestroyed(BossPart part)
        {
            if (part == core)
                return;
            Fx.Explosion((Vector2)part.transform.position + Vector2.up, 2f);
            Gm.AddScore(300);
            part.baseColor = new Color(0.25f, 0.25f, 0.25f);
            part.contactDamage = false;
            if (turrets.TrueForAll(t => t.hp <= 0))
            {
                core.vulnerable = true;
                core.baseColor = Color.white;
                Sfx.Play("alarm");
                Gm.ShowBanner("LÕI ĐÃ MỞ — BẮN VỠ LÕI!", 2f);
            }
        }
    }

    /// <summary>
    /// Man 2 - Xe tang bang: ngam (hien tam ngam) roi ban dan phao vong cung, xen ke loat sung may thap/cao.
    /// Duoi 30% mau: ban nhanh hon, nha khoi, ban 2 qua phao.
    /// </summary>
    public class IceTankBoss : BossBase
    {
        BossPart body;
        Sprite idle, charge, fire, damaged;
        SpriteRenderer cross, cross2;
        float smokeT;
        bool Enraged => HpFraction < 0.3f;

        protected override void Build()
        {
            idle = Art.Get(SpriteDefs.TankIdle);
            charge = Art.Get(SpriteDefs.TankCharge);
            fire = Art.Get(SpriteDefs.TankFire);
            damaged = Art.Get(SpriteDefs.TankDamaged);
            body = AddPart("Tank", transform, idle, anchor, 70, new Vector2(5.2f, 4.6f), new Vector2(0.2f, 2.3f));
            body.sr.flipX = true;
            cross = Art.Spawn("Crosshair", transform, PixelSprites.Crosshair, anchor, Order.Fx);
            cross.enabled = false;
            cross2 = Art.Spawn("Crosshair2", transform, PixelSprites.Crosshair, anchor, Order.Fx);
            cross2.enabled = false;
        }

        void Update()
        {
            if (!Active || Defeated || !Enraged)
                return;
            smokeT -= Time.deltaTime;
            if (smokeT <= 0)
            {
                smokeT = 0.25f;
                Fx.Smoke(anchor + new Vector2(Random.Range(-1.5f, 2.5f), Random.Range(3.5f, 5f)));
            }
        }

        Vector2 Muzzle => anchor + new Vector2(-4.3f, 4.6f);

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            bool low = true;
            while (true)
            {
                float k = Enraged ? 0.6f : 1f;
                var rest = Enraged ? damaged : idle;

                // ngam
                body.sr.sprite = charge;
                float tx = Player ? Player.transform.position.x : anchor.x - 10f;
                tx = Mathf.Clamp(tx, Gm.Rig.Left + 1f, anchor.x - 5f);
                float ty = Phys.GroundBelow(tx, level.Height + 2f, level.Height + 6f) ?? anchor.y;
                cross.transform.position = new Vector2(tx, ty + 0.5f);
                float tx2 = Mathf.Clamp(tx + (tx > Gm.Rig.Left + 6f ? -3.5f : 3.5f), Gm.Rig.Left + 1f, anchor.x - 5f);
                cross2.transform.position = new Vector2(tx2, ty + 0.5f);
                for (float t = 0; t < 0.9f * k; t += Time.deltaTime)
                {
                    cross.enabled = ((int)(t * 12f) % 2) == 0;
                    cross2.enabled = Enraged && cross.enabled;
                    yield return null;
                }

                // ban phao
                body.sr.sprite = fire;
                Sfx.Play("cannon");
                Gm.Rig.Shake(0.35f);
                FireShell(new Vector2(tx, ty));
                if (Enraged)
                    FireShell(new Vector2(tx2, ty));
                yield return Wait(0.35f);
                cross.enabled = cross2.enabled = false;
                body.sr.sprite = rest;
                yield return Wait(0.6f * k);

                // sung may: thap (phai nhay) / cao (phai nam)
                float h = low ? 0.9f : 2.0f;
                low = !low;
                for (int i = 0; i < 4; i++)
                {
                    Shoot(anchor + new Vector2(-3.2f, h), Vector2.left, 10f);
                    yield return Wait(0.2f * k);
                }
                yield return Wait(1.0f * k);
            }
        }

        void FireShell(Vector2 target)
        {
            var spec = BulletSpec.Shell();
            Vector2 m = Muzzle;
            float dx = target.x - m.x, dy = target.y - m.y;
            float T = Mathf.Clamp(Mathf.Abs(dx) / 9f, 0.7f, 1.4f);
            var v = new Vector2(dx / T, (dy + 0.5f * spec.gravity * T * T) / T);
            Bullet.Fire(spec, m, v);
            Fx.Spark(m);
        }
    }

    /// <summary>
    /// Man 3 - Robot AI: bay quanh khu dau, doi net mat theo don.
    /// Mat tron = ban dan xoay, mat gian = lao vao nguoi choi, mat ngang = tia laser quet xuong.
    /// 3 giai doan theo mau, toc do tang dan.
    /// </summary>
    public class RoboBoss : BossBase
    {
        BossPart body;
        Sprite smug, smile, angry, round, flat;
        SpriteRenderer beam;
        Vector2 home;
        float groundY, hoverT;

        float Speed => HpFraction > 0.66f ? 1f : HpFraction > 0.33f ? 1.3f : 1.6f;

        protected override void Build()
        {
            smug = Art.Get(SpriteDefs.RoboSmug);
            smile = Art.Get(SpriteDefs.RoboSmile);
            angry = Art.Get(SpriteDefs.RoboAngry);
            round = Art.Get(SpriteDefs.RoboRound);
            flat = Art.Get(SpriteDefs.RoboFlat);
            groundY = Phys.GroundBelow(anchor.x, anchor.y + 0.5f, 30f) ?? 0f;
            home = new Vector2(anchor.x, groundY + 8.5f);
            body = AddPart("Robo", transform, smug, home + Vector2.up * 14f, 100, new Vector2(4.6f, 4.4f), new Vector2(0, 0.3f));
            beam = Art.Spawn("Beam", transform, PixelSprites.White, home, Order.Fx - 1);
            beam.enabled = false;
        }

        public override void PreviewPose() => Pos = HoverPos(0);

        Vector2 HoverPos(float t) => home + new Vector2(Mathf.Sin(t * 0.7f) * 9f, Mathf.Sin(t * 1.4f) * 2f);

        Vector2 Pos
        {
            get => body.transform.position;
            set => body.transform.position = new Vector3(value.x, Mathf.Max(value.y, groundY + 2.4f), 0);
        }

        protected override IEnumerator Fight()
        {
            // bay xuong
            Vector2 from = Pos;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                Pos = Vector2.Lerp(from, HoverPos(0), Mathf.SmoothStep(0, 1, t / 1.5f));
                yield return null;
            }
            int n = 0;
            while (true)
            {
                yield return Hover(2.2f / Speed);
                switch (n++ % 3)
                {
                    case 0: yield return Spiral(); break;
                    case 1: yield return Dash(); break;
                    default: yield return Laser(); break;
                }
            }
        }

        IEnumerator Hover(float dur)
        {
            float shot = 0.6f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                hoverT += Time.deltaTime * Speed;
                Pos = Vector2.MoveTowards(Pos, HoverPos(hoverT), 14f * Time.deltaTime);
                body.sr.sprite = ((int)(t * 2f) % 2 == 0) ? smug : smile;
                shot -= Time.deltaTime;
                if (shot <= 0 && PlayerAlive)
                {
                    shot = 1.1f / Speed;
                    Shoot(Pos + Vector2.down * 1.5f, AimAt(Pos), 7f, PixelSprites.EnemyOrb);
                }
                yield return null;
            }
        }

        IEnumerator Spiral()
        {
            body.sr.sprite = round;
            float a = Random.Range(0f, 360f), shot = 0;
            for (float t = 0; t < 2f; t += Time.deltaTime)
            {
                hoverT += Time.deltaTime * 0.3f;
                Pos = Vector2.MoveTowards(Pos, HoverPos(hoverT), 6f * Time.deltaTime);
                shot -= Time.deltaTime;
                if (shot <= 0)
                {
                    shot = 0.11f / Speed;
                    for (int k = 0; k < 3; k++)
                        Shoot(Pos, Phys.Rotate(Vector2.right, a + k * 120f), 6f, PixelSprites.EnemyOrb);
                    a += 17f;
                }
                yield return null;
            }
        }

        IEnumerator Dash()
        {
            body.sr.sprite = angry;
            Vector2 start = Pos;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                Pos = start + Random.insideUnitCircle * 0.15f;
                yield return null;
            }
            Vector2 target = Player ? Player.Center : start + Vector2.down * 4f;
            for (float t = 0; t < 1.1f && Vector2.Distance(Pos, target) > 0.4f; t += Time.deltaTime)
            {
                Pos = Vector2.MoveTowards(Pos, target, 21f * Speed * Time.deltaTime);
                yield return null;
            }
            Gm.Rig.Shake(0.4f);
            yield return Wait(0.35f);
            Vector2 back = Pos;
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                Pos = Vector2.Lerp(back, HoverPos(hoverT), Mathf.SmoothStep(0, 1, t / 0.8f));
                yield return null;
            }
        }

        IEnumerator Laser()
        {
            body.sr.sprite = flat;
            Vector2 start = Pos;
            float px = Player ? Player.transform.position.x : home.x;
            Vector2 over = new Vector2(Mathf.Clamp(px, Gm.Rig.Left + 3f, Gm.Rig.Right - 3f), home.y + 1f);
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                Pos = Vector2.Lerp(start, over, Mathf.SmoothStep(0, 1, t / 0.6f));
                yield return null;
            }
            // bao truoc: vach do mong
            for (float t = 0; t < 0.75f; t += Time.deltaTime)
            {
                SetBeam(0.15f, ((int)(t * 14f) % 2 == 0) ? new Color(1f, 0.2f, 0.2f) : new Color(1f, 0.6f, 0.6f));
                yield return null;
            }
            Sfx.Play("beam");
            Gm.Rig.Shake(0.25f);
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                if (Player)
                {
                    float x = Mathf.MoveTowards(Pos.x, Player.transform.position.x, 2.6f * Speed * Time.deltaTime);
                    Pos = new Vector2(x, Pos.y);
                }
                SetBeam(1.4f, ((int)(t * 20f) % 2 == 0) ? new Color(0.6f, 1f, 1f) : Color.white);
                var r = new Rect(Pos.x - 0.6f, groundY, 1.2f, Pos.y - groundY);
                if (PlayerAlive && !Player.Invulnerable)
                {
                    var pb = Player.GetComponent<Collider2D>().bounds;
                    if (r.Overlaps(new Rect(pb.min, pb.size)))
                        Player.Die();
                }
                yield return null;
            }
            beam.enabled = false;
        }

        void SetBeam(float width, Color c)
        {
            float top = Pos.y - 1.8f;
            beam.enabled = true;
            beam.color = c;
            beam.transform.position = new Vector2(Pos.x, (top + groundY) * 0.5f);
            beam.transform.localScale = new Vector3(width, Mathf.Max(0.1f, top - groundY), 1f);
        }

        protected override IEnumerator DeathSequence()
        {
            beam.enabled = false;
            body.sr.sprite = round;
            return base.DeathSequence();
        }
    }
}
