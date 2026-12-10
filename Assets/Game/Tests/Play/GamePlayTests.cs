using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BaoThep.PlayTests
{
    /// <summary>
    /// Choi thu that trong Play Mode (Test Runner > PlayMode): nap tung man, bot tu chay het man toi boss,
    /// trung dan mat mang roi hoi sinh, nhat vu khi, ha boss thi qua man.
    /// </summary>
    public class GamePlayTests
    {
        GameManager gm;
        GameObject camGo, gmGo;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ArtLibrary lib = null;
#if UNITY_EDITOR
            lib = UnityEditor.AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/Game/ArtLibrary.asset");
#endif
            Assert.That(lib, Is.Not.Null, "thieu Assets/Game/ArtLibrary.asset (menu BAO THEP > Dung lai scene game)");
            camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            gmGo = new GameObject("Game");
            gmGo.SetActive(false);
            gm = gmGo.AddComponent<GameManager>();
            gm.SetArt(lib);
            gmGo.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameInput.Override = null;
            PlayerController.GodMode = false;
            Time.timeScale = 1f;
            Object.Destroy(gmGo);
            Object.Destroy(camGo);
            foreach (var b in Object.FindObjectsByType<Bullet>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.Destroy(b.transform.root.gameObject);
            yield return null;
        }

        static IEnumerator WaitGame(float seconds)
        {
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator StageLoadsAndPlayerLandsOnGround([Values(0, 1, 2, 3, 4, 5, 6)] int stage)
        {
            GameInput.Override = () => default;
            gm.StartStage(stage);
            Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.Playing));
            yield return WaitGame(1.5f);
            Assert.That(gm.Player, Is.Not.Null);
            Assert.That(gm.Player.Alive, Is.True, "nhan vat chet ngay khi vao man");
            Assert.That(gm.Player.Grounded, Is.True, "nhan vat khong dung tren dat");
            Assert.That(gm.Player.transform.position.y, Is.GreaterThan(1f));
            Assert.That(gm.Boss, Is.Not.Null, "man khong co boss");
            Assert.That(gm.Boss.Active, Is.False, "boss khong duoc hoat dong truoc khi toi khu dau");
        }

        [UnityTest]
        public IEnumerator BotRunsThroughStageAndBeatsBoss([Values(0, 1, 2, 3, 4, 5, 6)] int stage)
        {
            PlayerController.GodMode = true;
            int frame = 0;
            GameInput.Override = () =>
            {
                frame++;
                var f = new InputFrame { fire = true, x = 1f };
                bool boss = gm.Boss && gm.Boss.Active;
                if (boss && gm.Player && gm.Player.transform.position.x > gm.Rig.Left + 8f)
                    f.x = 0f;
                f.jumpPressed = frame % 28 == 0;
                int phase = (frame / 50) % 3;
                f.up = boss && phase != 2;
                if (boss && phase == 1)
                    f.x = gm.Player.transform.position.x > gm.Rig.Left + 8f ? -0f : 1f;
                return f;
            };
            Time.timeScale = 3f;
            gm.StartStage(stage);

            float t = 0;
            while (!(gm.Boss && gm.Boss.Active) && t < 150f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(gm.Boss.Active, Is.True, $"bot khong toi duoc khu boss sau {t:0}s (x = {gm.Player.transform.position.x:0.0} / {gm.Level.Width:0})");
            Assert.That(gm.Rig.AtEnd, Is.True);

            gm.Player.Weapon = WeaponKind.Laser;
            var boss = gm.Boss;   // giu tham chieu: bot co the ha boss trong luc cho va game sang map sau
            yield return WaitGame(25f);
            Assert.That(boss.Defeated || boss.Hp < boss.MaxHp, Is.True,
                $"bot ban khong trung boss {boss.GetType().Name} (nguoi choi {gm.Player.transform.position}, camera {gm.Rig.Left:0.0}..{gm.Rig.Right:0.0})");

            if (!boss.Defeated)
            {
                // ket lieu boss de kiem tra chuoi no + qua man
                foreach (var part in boss.GetComponentsInChildren<BossPart>())
                    part.vulnerable = true;
                int guard = 0;
                while (!boss.Defeated && guard++ < 500)
                {
                    foreach (var part in boss.GetComponentsInChildren<BossPart>())
                        if (part.Alive)
                            part.TakeHit(5, part.transform.position);
                    yield return null;
                }
                Assert.That(boss.Defeated, Is.True);
                t = 0;
                while (gm.CurrentMode == GameManager.Mode.Playing && t < 10f)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
                Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.StageClear));
            }
            Assert.That(gm.Score.Score, Is.GreaterThanOrEqualTo(5000));
            yield return WaitGame(5f);
            if (stage < Stages.All.Length - 1)
            {
                Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.Playing), "khong sang man tiep");
                Assert.That(gm.StageIndex, Is.EqualTo(stage + 1));
            }
            else
                Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.Victory));
        }

        [UnityTest]
        public IEnumerator PlayerShowsPoseForEachAction()
        {
            PlayerController.GodMode = true;
            var input = new InputFrame();
            GameInput.Override = () => input;
            gm.StartStage(0);
            yield return WaitGame(1.2f);
            var p = gm.Player;
            var sr = p.GetComponentInChildren<SpriteRenderer>();

            IEnumerator Check(InputFrame f, PlayerController.Pose pose, Sheet sheet, float t = 0.15f)
            {
                input = f;
                yield return WaitGame(t);
                Assert.That(p.CurrentPose, Is.EqualTo(pose), $"phim {f.x}/{f.up}/{f.down}");
                Assert.That(sr.sprite.texture, Is.SameAs(gm.Art.Tex(sheet)), $"{pose}: sai sheet hinh");
            }

            yield return Check(new InputFrame(), PlayerController.Pose.Stand, Sheet.Hero);
            yield return Check(new InputFrame { fire = true }, PlayerController.Pose.Shoot, Sheet.HeroStandShoot);
            yield return Check(new InputFrame(), PlayerController.Pose.Stand, Sheet.Hero, 0.6f);
            yield return Check(new InputFrame { up = true }, PlayerController.Pose.Up90, Sheet.HeroAim90);
            yield return Check(new InputFrame { down = true }, PlayerController.Pose.Crouch, Sheet.HeroCrouchShoot);
            yield return Check(new InputFrame { x = 1f, up = true }, PlayerController.Pose.Up45, Sheet.HeroAim45);
            yield return Check(new InputFrame { x = 1f }, PlayerController.Pose.Run, Sheet.HeroRun);
            input = new InputFrame { jumpPressed = true };
            yield return null;
            yield return Check(new InputFrame(), PlayerController.Pose.Spin, Sheet.HeroJump, 0.25f);

            // ngoi ban: dan bay ra o do cao nong sung trong hinh (thap hon dung ~0.6)
            input = new InputFrame();
            yield return WaitGame(1.2f);
            input = new InputFrame { down = true, fire = true };
            yield return WaitGame(0.2f);
            var shot = System.Array.FindAll(Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None), b => b.isActiveAndEnabled && b.Team == Team.Player);
            Assert.That(shot.Length, Is.GreaterThan(0), "ngoi ban khong ra dan");
            float y = p.transform.position.y;
            foreach (var b in shot)
                Assert.That(b.transform.position.y - y, Is.InRange(1.1f, 1.8f), "dan khong ra tu nong sung khi ngoi");
        }

        [UnityTest]
        public IEnumerator EnemyBulletKillsPlayerWhoRespawnsWithLessLives()
        {
            GameInput.Override = () => default;
            gm.StartStage(0);
            yield return WaitGame(1f);
            gm.Player.Weapon = WeaponKind.Spread;
            Bullet.Fire(BulletSpec.Enemy(), gm.Player.Center + Vector2.right * 3f, Vector2.left * 10f);
            yield return WaitGame(0.6f);
            Assert.That(gm.Player.Alive, Is.False, "dan quai khong giet duoc nguoi choi");
            yield return WaitGame(2.5f);
            Assert.That(gm.Score.Lives, Is.EqualTo(ScoreKeeper.StartLives - 1));
            Assert.That(gm.Player.Alive, Is.True, "khong hoi sinh");
            Assert.That(gm.Player.Weapon, Is.EqualTo(WeaponKind.Normal), "chet phai mat vu khi");
            Assert.That(gm.Player.Invulnerable, Is.True, "phai co bat tu sau khi hoi sinh");
        }

        [UnityTest]
        public IEnumerator LosingAllLivesIsGameOverAndContinueRestarts()
        {
            GameInput.Override = () => default;
            gm.StartStage(1);
            yield return WaitGame(1f);
            for (int i = 0; i < ScoreKeeper.StartLives; i++)
            {
                yield return WaitGame(2.2f);
                gm.Player.Die();
                yield return WaitGame(2f);
            }
            Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.GameOver));
            yield return WaitGame(1f);
            GameInput.Override = () => new InputFrame { startPressed = true };
            yield return null;
            yield return null;
            GameInput.Override = () => default;
            Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.Playing));
            Assert.That(gm.StageIndex, Is.EqualTo(1));
            Assert.That(gm.Score.Lives, Is.EqualTo(ScoreKeeper.StartLives));
        }

        [UnityTest]
        public IEnumerator ShootingEnemiesScoresAndPodDropsWeapon()
        {
            GameInput.Override = () => default;
            gm.StartStage(0);
            yield return WaitGame(0.5f);
            var p = (Vector2)gm.Player.transform.position;
            // hop vat pham no ngay tren dau -> vat pham roi trung nguoi choi
            var pod = WeaponPod.Spawn(gm.Level.Actors, PickupKind.Machine, p + new Vector2(0.3f, 1.4f));
            yield return null;
            pod.TakeHit(1, pod.transform.position);
            yield return WaitGame(0.5f);
            Assert.That(gm.Player.Weapon, Is.EqualTo(WeaponKind.Machine), "nhat vat pham khong doi sung");

            var runner = SoldierRunner.Spawn(gm.Level.Actors, p + new Vector2(6f, 0.2f), -1);
            yield return null;
            GameInput.Override = () => new InputFrame { fire = true };
            yield return WaitGame(1.2f);
            GameInput.Override = () => default;
            Assert.That(runner == null || !runner.Alive, Is.True, "ban khong chet linh");
            Assert.That(gm.Score.Score, Is.GreaterThanOrEqualTo(200), "100 diem hop + 100 diem linh");
        }
    }
}
