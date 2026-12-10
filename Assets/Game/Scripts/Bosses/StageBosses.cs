using System.Collections;
using UnityEngine;

namespace BaoThep
{
    /// <summary>Chon frame hoat hinh theo thoi gian (vong lap).</summary>
    static class Anim
    {
        public static Sprite Pick(Sprite[] frames, float t, float fps) => frames[(int)(t * fps) % frames.Length];

        public static Sprite[] Load(ArtLibrary art, Frame[] frames)
        {
            var s = new Sprite[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                s[i] = art.Get(frames[i]);
            return s;
        }
    }

    /// <summary>
    /// Man 2 - Dia bay UFO: luon lo tren dau, ban quat 3 vien nham nguoi choi, tha bom roi.
    /// Duoi 50% mau them tia sang chieu thang xuong (vach do bao truoc).
    /// </summary>
    public class UfoBoss : BossBase
    {
        BossPart body;
        Sprite[] idle, attack;
        SpriteRenderer beam;
        Vector2 home;
        float groundY, hoverT, animT;
        bool attacking;

        float Speed => HpFraction > 0.5f ? 1f : 1.35f;

        protected override void Build()
        {
            idle = Anim.Load(Art, SpriteDefs.UfoIdle);
            attack = Anim.Load(Art, SpriteDefs.UfoAttack);
            groundY = Phys.GroundBelow(anchor.x, anchor.y + 0.5f, 30f) ?? 0f;
            home = new Vector2(anchor.x - 4f, groundY + 9f);
            body = AddPart("Ufo", transform, idle[0], home + Vector2.up * 14f, 90, new Vector2(5f, 2.6f), new Vector2(0, -0.2f));
            body.sr.flipX = true;
            beam = Art.Spawn("Beam", transform, PixelSprites.White, home, Order.Fx - 1);
            beam.enabled = false;
        }

        public override void PreviewPose() => Pos = HoverPos(0);

        Vector2 HoverPos(float t) => home + new Vector2(Mathf.Sin(t * 0.8f) * 8f, Mathf.Sin(t * 1.6f) * 1.5f);

        Vector2 Pos
        {
            get => body.transform.position;
            set => body.transform.position = new Vector3(value.x, Mathf.Max(value.y, groundY + 4f), 0);
        }

        void Update()
        {
            if (!Active || Defeated)
                return;
            animT += Time.deltaTime;
            body.sr.sprite = Anim.Pick(attacking ? attack : idle, animT, 10f);
        }

        protected override IEnumerator Fight()
        {
            Vector2 from = Pos;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                Pos = Vector2.Lerp(from, HoverPos(0), Mathf.SmoothStep(0, 1, t / 1.5f));
                yield return null;
            }
            int n = 0;
            while (true)
            {
                yield return Hover(2f / Speed);
                switch (n++ % 3)
                {
                    case 0: yield return Fan(); break;
                    case 1: yield return Bombs(); break;
                    default:
                        if (HpFraction < 0.5f)
                            yield return Beam();
                        else
                            yield return Fan();
                        break;
                }
            }
        }

        IEnumerator Hover(float dur)
        {
            attacking = false;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                hoverT += Time.deltaTime * Speed;
                Pos = Vector2.MoveTowards(Pos, HoverPos(hoverT), 12f * Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator Fan()
        {
            attacking = true;
            for (int k = 0; k < 3; k++)
            {
                Vector2 m = Pos + Vector2.down * 1.3f;
                Vector2 dir = AimAt(m);
                for (int i = -1; i <= 1; i++)
                    Shoot(m, Phys.Rotate(dir, i * 16f), 7.5f, PixelSprites.EnemyOrb);
                yield return Wait(0.45f / Speed);
            }
            attacking = false;
        }

        IEnumerator Bombs()
        {
            attacking = true;
            float dir = Player && Player.transform.position.x < Pos.x ? -1f : 1f;
            for (int i = 0; i < 4; i++)
            {
                Bullet.Fire(BulletSpec.Shell(), Pos + Vector2.down * 1.4f, new Vector2(dir * Random.Range(2f, 6f), 1f));
                Sfx.Play("cannon", 0.4f);
                hoverT += 0.25f;
                yield return Wait(0.3f);
            }
            attacking = false;
        }

        IEnumerator Beam()
        {
            attacking = true;
            Vector2 start = Pos;
            float px = Player ? Player.transform.position.x : home.x;
            Vector2 over = new Vector2(Mathf.Clamp(px, Gm.Rig.Left + 3f, Gm.Rig.Right - 3f), home.y + 1f);
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                Pos = Vector2.Lerp(start, over, Mathf.SmoothStep(0, 1, t / 0.6f));
                yield return null;
            }
            for (float t = 0; t < 0.75f; t += Time.deltaTime)
            {
                SetBeam(0.15f, ((int)(t * 14f) % 2 == 0) ? new Color(1f, 0.2f, 0.8f) : new Color(1f, 0.6f, 0.9f));
                yield return null;
            }
            Sfx.Play("beam");
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                if (Player)
                    Pos = new Vector2(Mathf.MoveTowards(Pos.x, Player.transform.position.x, 2.4f * Time.deltaTime), Pos.y);
                SetBeam(1.6f, ((int)(t * 20f) % 2 == 0) ? new Color(0.9f, 0.5f, 1f) : Color.white);
                HurtPlayerIn(new Rect(Pos.x - 0.7f, groundY, 1.4f, Pos.y - groundY));
                yield return null;
            }
            beam.enabled = false;
            attacking = false;
        }

        void SetBeam(float width, Color c)
        {
            float top = Pos.y - 1.4f;
            beam.enabled = true;
            beam.color = c;
            beam.transform.position = new Vector2(Pos.x, (top + groundY) * 0.5f);
            beam.transform.localScale = new Vector3(width, Mathf.Max(0.1f, top - groundY), 1f);
        }

        protected override IEnumerator DeathSequence()
        {
            beam.enabled = false;
            return base.DeathSequence();
        }
    }

    /// <summary>
    /// Man 3 - Vua Bang: dung o mep phai. Phong giao bang (dan thang, thap/cao xen ke),
    /// goi cot bang moc len duoi chan nguoi choi (vach xanh bao truoc), ban quat vien bang.
    /// Duoi 40% mau doi sang mat gian va ra don nhanh hon, nhieu cot hon.
    /// </summary>
    public class IceKingBoss : BossBase
    {
        const float Scale = 1.6f;
        BossPart body;
        Sprite[] idle, angry;
        Sprite cast, lance, pillar;
        Sprite pose;
        float animT;
        bool Enraged => HpFraction < 0.4f;

        protected override void Build()
        {
            idle = Anim.Load(Art, SpriteDefs.IceKingIdle);
            angry = Anim.Load(Art, SpriteDefs.IceKingAngry);
            cast = Art.Get(SpriteDefs.IceKingCast);
            lance = Art.Get(SpriteDefs.IceKingLance);
            pillar = Art.Get(SpriteDefs.IcePillar);
            body = AddPart("IceKing", transform, idle[0], anchor + Vector2.left * 1.5f, 80, new Vector2(2.6f, 3.4f), new Vector2(0, 1.7f));
            body.transform.localScale = new Vector3(Scale, Scale, 1f);
            body.sr.flipX = true;
        }

        void Update()
        {
            if (Defeated)
                return;
            animT += Time.deltaTime;
            body.sr.sprite = pose ? pose : Anim.Pick(Enraged ? angry : idle, animT, 6f);
        }

        Vector2 Hand => (Vector2)body.transform.position + new Vector2(-1.8f, 3.2f);

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            int n = 0;
            while (true)
            {
                float k = Enraged ? 0.65f : 1f;
                switch (n++ % 3)
                {
                    case 0: yield return Lances(k); break;
                    case 1: yield return Pillars(k); break;
                    default: yield return Shards(k); break;
                }
                pose = null;
                yield return Wait(1.1f * k);
            }
        }

        IEnumerator Lances(float k)
        {
            pose = cast;
            yield return Wait(0.5f * k);
            pose = lance;
            bool low = Random.value < 0.5f;
            Vector2 foot = body.transform.position;
            for (int i = 0; i < 4; i++)
            {
                float h = low ? 0.9f : 2.1f;
                low = !low;
                Shoot(foot + new Vector2(-2.6f, h), Vector2.left, 11f);
                yield return Wait(0.35f * k);
            }
        }

        IEnumerator Pillars(float k)
        {
            pose = cast;
            float px = Player ? Player.transform.position.x : anchor.x - 10f;
            int count = Enraged ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Clamp(px + (i - (count - 1) * 0.5f) * 3.6f, Gm.Rig.Left + 1.5f, anchor.x - 5f);
                StartCoroutine(Eruption(x, pillar, 2.4f, 3.8f, new Color(0.5f, 0.9f, 1f), Color.white, 0.9f * k + 0.2f, 0.8f));
            }
            yield return Wait(1.6f);
        }

        IEnumerator Shards(float k)
        {
            pose = cast;
            yield return Wait(0.3f * k);
            for (int w = 0; w < (Enraged ? 3 : 2); w++)
            {
                Vector2 dir = AimAt(Hand);
                for (int i = -2; i <= 2; i++)
                    Shoot(Hand, Phys.Rotate(dir, i * 12f), 6.5f, PixelSprites.EnemyOrb);
                yield return Wait(0.5f * k);
            }
        }

        protected override IEnumerator DeathSequence()
        {
            var frames = Anim.Load(Art, SpriteDefs.IceKingDeath);
            pose = frames[0];
            StartCoroutine(PlayDeath(frames));
            return base.DeathSequence();
        }

        IEnumerator PlayDeath(Sprite[] frames)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                pose = frames[i];
                yield return new WaitForSeconds(0.3f);
            }
        }
    }

    /// <summary>
    /// Man 5 - Golem phe tich: khoi da khong lo, 3 hinh theo mau (nut vo dan).
    /// Giai doan 1 ban thang nhanh, giai doan 2 them dan quat, giai doan 3 them mua da.
    /// </summary>
    public class RuinsGolemBoss : BossBase
    {
        const float Scale = 0.6f;
        BossPart body;
        Sprite[] phases;
        int phase;

        protected override void Build()
        {
            phases = new[] { Art.Get(SpriteDefs.RuinsGolem1), Art.Get(SpriteDefs.RuinsGolem2), Art.Get(SpriteDefs.RuinsGolem3) };
            body = AddPart("Golem", transform, phases[0], anchor + Vector2.left * 2.5f, 110, new Vector2(9f, 9f), new Vector2(0, 4.5f));
            body.transform.localScale = new Vector3(Scale, Scale, 1f);
            body.sr.flipX = true;
        }

        int PhaseNow => HpFraction > 0.66f ? 0 : HpFraction > 0.33f ? 1 : 2;

        Vector2 Chest => (Vector2)body.transform.position + new Vector2(-2.2f, 3.6f);

        public override void OnPartDamaged(BossPart part)
        {
            base.OnPartDamaged(part);
            if (!Defeated && PhaseNow != phase)
            {
                phase = PhaseNow;
                body.sr.sprite = phases[phase];
                Gm.Rig.Shake(0.6f);
                Fx.Explosion(Chest, 1.5f);
            }
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            int n = 0;
            while (true)
            {
                float k = 1f - phase * 0.15f;
                yield return Burst(k);
                yield return Wait(0.9f * k);
                if (phase >= 1)
                {
                    yield return Spread();
                    yield return Wait(0.8f * k);
                }
                if (phase >= 2 || n % 3 == 2)
                {
                    RockRain(phase >= 2 ? 5 : 3, 6f);
                    yield return Wait(1.2f);
                }
                n++;
            }
        }

        IEnumerator Burst(float k)
        {
            for (int i = 0; i < 3; i++)
            {
                Shoot(Chest, AimAt(Chest), 10f);
                yield return Wait(0.18f);
            }
            yield return Wait(0.3f * k);
            // dan thap sat dat - phai nhay qua
            Vector2 foot = (Vector2)body.transform.position + new Vector2(-3f, 0.8f);
            for (int i = 0; i < 3; i++)
            {
                Shoot(foot, Vector2.left, 9f);
                yield return Wait(0.25f * k);
            }
        }

        IEnumerator Spread()
        {
            for (int w = 0; w < 2; w++)
            {
                Vector2 dir = AimAt(Chest);
                for (int i = -3; i <= 3; i++)
                    Shoot(Chest, Phys.Rotate(dir, i * 11f), 6f, PixelSprites.EnemyOrb);
                yield return Wait(0.6f);
            }
        }
    }

    /// <summary>
    /// Man 6 - Golem dung nham: dap dat lam cot lua chay ve phia nguoi choi, phun nham goi mua da,
    /// gong khien (dan doi lai) vai giay. Duoi 40% mau don nhanh hon.
    /// </summary>
    public class LavaGolemBoss : BossBase
    {
        const float Scale = 1.6f;
        BossPart body;
        Sprite[] idle;
        Sprite slam, erupt, shield;
        Sprite pose;
        float animT;
        bool Enraged => HpFraction < 0.4f;

        static readonly Color Fire = new Color(1f, 0.55f, 0.15f);
        static readonly Color FireWarn = new Color(1f, 0.3f, 0.1f);

        protected override void Build()
        {
            idle = Anim.Load(Art, SpriteDefs.LavaIdle);
            slam = Art.Get(SpriteDefs.LavaSlam);
            erupt = Art.Get(SpriteDefs.LavaErupt);
            shield = Art.Get(SpriteDefs.LavaShield);
            body = AddPart("LavaGolem", transform, idle[0], anchor + Vector2.left * 1.5f, 100, new Vector2(3.4f, 3.8f), new Vector2(0, 1.9f));
            body.transform.localScale = new Vector3(Scale, Scale, 1f);
            body.sr.flipX = true;
        }

        void Update()
        {
            if (Defeated)
                return;
            animT += Time.deltaTime;
            body.sr.sprite = pose ? pose : Anim.Pick(idle, animT, 7f);
        }

        protected override IEnumerator Fight()
        {
            yield return Wait(0.8f);
            int n = 0;
            while (true)
            {
                float k = Enraged ? 0.7f : 1f;
                switch (n++ % 4)
                {
                    case 0: yield return Slam(k); break;
                    case 1: yield return Erupt(k); break;
                    case 2: yield return Fireballs(k); break;
                    default: yield return Shield(k); break;
                }
                pose = null;
                yield return Wait(1f * k);
            }
        }

        IEnumerator Slam(float k)
        {
            pose = slam;
            Gm.Rig.Shake(0.5f);
            Sfx.Play("cannon");
            float x = body.transform.position.x - 4f;
            int count = Enraged ? 6 : 5;
            for (int i = 0; i < count && x > Gm.Rig.Left + 1f; i++)
            {
                StartCoroutine(Eruption(x, null, 1.6f, 4.5f, FireWarn, Fire, 0.5f * k, 0.5f));
                x -= 3.2f;
                yield return Wait(0.22f * k);
            }
            yield return Wait(0.6f);
        }

        IEnumerator Erupt(float k)
        {
            pose = erupt;
            yield return Wait(0.4f * k);
            RockRain(Enraged ? 6 : 4, 7f);
            yield return Wait(0.5f);
            RockRain(Enraged ? 4 : 2, 4f);
            yield return Wait(0.8f * k);
        }

        IEnumerator Fireballs(float k)
        {
            Vector2 mouth = (Vector2)body.transform.position + new Vector2(-1.8f, 4.4f);
            for (int i = 0; i < (Enraged ? 5 : 3); i++)
            {
                Shoot(mouth, AimAt(mouth), 8.5f, PixelSprites.EnemyOrb);
                yield return Wait(0.35f * k);
            }
        }

        IEnumerator Shield(float k)
        {
            pose = shield;
            body.vulnerable = false;
            body.baseColor = new Color(1f, 0.75f, 0.55f);
            yield return Wait(1.6f * k);
            body.vulnerable = true;
            body.baseColor = Color.white;
        }

        protected override IEnumerator DeathSequence()
        {
            pose = Art.Get(SpriteDefs.LavaDeath[0]);
            body.baseColor = Color.white;
            return base.DeathSequence();
        }
    }
}
