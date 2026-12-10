using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BaoThep.PlayTests
{
    /// <summary>
    /// Choi qua cac scene that (Menu, Map1_Rung ... Map7_TramVuTru):
    /// mo scene map la vao choi map do, menu bam Enter sang Map 1, ha boss thi nap scene map ke tiep va giu diem.
    /// </summary>
    public class SceneFlowTests
    {
        static int emptyCount;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameInput.Override = null;
            PlayerController.GodMode = false;
            Time.timeScale = 1f;
            // ve 1 scene trong de khong de GameManager cua scene game chay tiep sang test khac
            var empty = SceneManager.CreateScene("TestEmpty" + (++emptyCount));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(s);
            }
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

        static IEnumerator WaitForScene(string name, float timeout)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name), "khong nap duoc scene " + name);
        }

        [UnityTest]
        public IEnumerator MapSceneStartsItsOwnMap([Values(0, 1, 2, 3, 4, 5, 6)] int stage)
        {
            GameInput.Override = () => default;
            yield return SceneManager.LoadSceneAsync(GameScenes.Maps[stage]);
            yield return WaitGame(1.2f);
            var gm = GameManager.I;
            Assert.That(gm, Is.Not.Null);
            Assert.That(gm.CurrentMode, Is.EqualTo(GameManager.Mode.Playing), "mo scene map phai vao choi luon");
            Assert.That(gm.StageIndex, Is.EqualTo(stage));
            Assert.That(gm.Player && gm.Player.Alive && gm.Player.Grounded, Is.True, "nhan vat khong dung tren dat");
            Assert.That(Object.FindObjectsByType<LevelRuntime>(FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "ban xem truoc trong Editor con sot lai khi choi (2 map chong nhau)");
            Assert.That(GameObject.Find(StagePreview.RootName), Is.Null);
        }

        [UnityTest]
        public IEnumerator MenuEnterLoadsMap1()
        {
            GameInput.Override = () => default;
            yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
            yield return WaitGame(1f);
            Assert.That(GameManager.I.CurrentMode, Is.EqualTo(GameManager.Mode.Title));
            GameInput.Override = () => new InputFrame { startPressed = true };
            yield return null;
            yield return null;
            GameInput.Override = () => default;
            yield return WaitForScene(GameScenes.Maps[0], 5f);
            yield return WaitGame(0.5f);
            Assert.That(GameManager.I.StageIndex, Is.EqualTo(0));
            Assert.That(GameManager.I.CurrentMode, Is.EqualTo(GameManager.Mode.Playing));
            Assert.That(GameManager.I.Score.Lives, Is.EqualTo(ScoreKeeper.StartLives));
        }

        [UnityTest]
        public IEnumerator MenuCanPickLastMapDirectly()
        {
            int last = Stages.All.Length - 1;
            GameInput.Override = () => default;
            yield return SceneManager.LoadSceneAsync(GameScenes.Menu);
            yield return WaitGame(1f);
            // W (len) tu map 1 vong xuong map cuoi
            GameInput.Override = () => new InputFrame { up = true };
            yield return null;
            GameInput.Override = () => default;
            yield return null;
            Assert.That(GameManager.I.SelectedStage, Is.EqualTo(last));
            // S (xuong) 2 lan: vong ve map 1 roi sang map 2
            for (int i = 0; i < 2; i++)
            {
                GameInput.Override = () => new InputFrame { down = true };
                yield return null;
                GameInput.Override = () => default;
                yield return null;
            }
            Assert.That(GameManager.I.SelectedStage, Is.EqualTo(1));
            GameInput.Override = () => new InputFrame { up = true };
            yield return null;
            GameInput.Override = () => default;
            yield return null;
            GameInput.Override = () => new InputFrame { up = true };
            yield return null;
            GameInput.Override = () => default;
            yield return null;
            Assert.That(GameManager.I.SelectedStage, Is.EqualTo(last));
            GameInput.Override = () => new InputFrame { startPressed = true };
            yield return null;
            GameInput.Override = () => default;
            yield return WaitForScene(GameScenes.Maps[last], 5f);
            yield return WaitGame(0.5f);
            Assert.That(GameManager.I.StageIndex, Is.EqualTo(last));
            Assert.That(GameManager.I.IntroAlpha, Is.GreaterThan(0f), "phai hien the gioi thieu map khi moi vao");
            yield return WaitGame(GameManager.IntroSeconds);
            Assert.That(GameManager.I.IntroAlpha, Is.EqualTo(0f), "the gioi thieu phai tat sau vai giay");
        }

        [UnityTest]
        public IEnumerator BeatingBossLoadsNextMapSceneAndKeepsScore()
        {
            GameInput.Override = () => default;
            PlayerController.GodMode = true;
            yield return SceneManager.LoadSceneAsync(GameScenes.Maps[0]);
            yield return WaitGame(0.5f);
            var gm = GameManager.I;
            gm.Boss.Activate();
            foreach (var part in gm.Boss.GetComponentsInChildren<BossPart>())
                part.vulnerable = true;
            int guard = 0;
            while (!gm.Boss.Defeated && guard++ < 500)
            {
                foreach (var part in gm.Boss.GetComponentsInChildren<BossPart>())
                    if (part.Alive)
                        part.TakeHit(5, part.transform.position);
                yield return null;
            }
            Assert.That(gm.Boss.Defeated, Is.True);
            int score = 0;
            float t = 0;
            while (GameManager.I == gm && t < 12f)
            {
                score = gm.Score.Score;
                t += Time.deltaTime;
                yield return null;
            }
            yield return WaitForScene(GameScenes.Maps[1], 2f);
            yield return WaitGame(0.5f);
            Assert.That(GameManager.I.StageIndex, Is.EqualTo(1));
            Assert.That(GameManager.I.CurrentMode, Is.EqualTo(GameManager.Mode.Playing));
            Assert.That(score, Is.GreaterThanOrEqualTo(5000));
            Assert.That(GameManager.I.Score.Score, Is.EqualTo(score), "diem phai giu khi sang map moi");
        }
    }
}
