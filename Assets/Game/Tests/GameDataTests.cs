using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BaoThep.Tests
{
    /// <summary>Kiem tra du lieu man choi va logic thuan cua game BAO THEP (Test Runner > EditMode).</summary>
    public class GameDataTests
    {
        static IEnumerable<TestCaseData> StageCases() =>
            Stages.All.Select((s, i) => new TestCaseData(i).SetName("Stage_" + s.id));

        [TestCaseSource(nameof(StageCases))]
        public void MapRowsHaveSameLengthAndKnownSymbols(int i)
        {
            var st = Stages.All[i];
            Assert.That(st.map.Select(r => r.Length).Distinct().Count(), Is.EqualTo(1), "cac dong ban do phai dai bang nhau");
            for (int r = 0; r < st.Rows; r++)
                for (int c = 0; c < st.Cols; c++)
                {
                    char ch = st.At(c, r);
                    Assert.That(ch == Legend.Empty || st.tiles.ContainsKey(ch) || Legend.IsSpawn(ch), Is.True,
                        $"ky tu la '{ch}' o cot {c} hang {r}");
                }
        }

        [TestCaseSource(nameof(StageCases))]
        public void StageHasOnePlayerStartAndBossAtTheEnd(int i)
        {
            var st = Stages.All[i];
            var starts = Find(st, Legend.PlayerStart);
            var bosses = Find(st, Legend.Boss);
            Assert.That(starts.Count, Is.EqualTo(1), "can dung 1 'P'");
            Assert.That(bosses.Count, Is.EqualTo(1), "can dung 1 'Z'");
            float bossX = (bosses[0].x + 0.5f) * st.CellW;
            Assert.That(bossX, Is.GreaterThan(st.Width - 2 * CameraRig.HalfW), "boss phai nam trong man hinh cuoi (khung dau boss)");
            Assert.That(st.Width, Is.GreaterThan(4 * 2 * CameraRig.HalfW), "man qua ngan");
        }

        [TestCaseSource(nameof(StageCases))]
        public void SpawnsStandOnGroundAndStartIsSafe(int i)
        {
            var st = Stages.All[i];
            foreach (char k in new[] { Legend.PlayerStart, Legend.Runner, Legend.Gunner, Legend.Turret, Legend.Boss })
            {
                if (k == Legend.Boss && st.FlyingBoss)
                    continue;   // boss bay (robot, dia bay)
                foreach (var p in Find(st, k))
                {
                    int r = p.y + 1;
                    while (r < st.Rows && !st.IsKind(p.x, r, TileKind.Solid) && !st.IsKind(p.x, r, TileKind.OneWay) && (st.At(p.x, r) == Legend.Empty || Legend.IsSpawn(st.At(p.x, r)) || st.IsKind(p.x, r, TileKind.Decor)))
                        r++;
                    Assert.That(r < st.Rows && (st.IsKind(p.x, r, TileKind.Solid) || st.IsKind(p.x, r, TileKind.OneWay)), Is.True,
                        $"'{k}' o cot {p.x} hang {p.y} khong co dat ben duoi");
                }
            }
        }

        [TestCaseSource(nameof(StageCases))]
        public void GapsAreJumpable(int i)
        {
            // khoang trong (khong dat, khong buc) tren duong di chinh khong qua tam nhay ~6 don vi
            var st = Stages.All[i];
            int gap = 0;
            for (int c = 0; c < st.Cols; c++)
            {
                bool support = false;
                for (int r = 0; r < st.Rows; r++)
                    support |= st.IsKind(c, r, TileKind.Solid) || st.IsKind(c, r, TileKind.OneWay);
                gap = support ? 0 : gap + 1;
                Assert.That(gap * st.CellW, Is.LessThanOrEqualTo(6.4f), $"vuc qua rong o cot {c}");
            }
        }

        [TestCaseSource(nameof(StageCases))]
        public void GroundStepsAreClimbable(int i)
        {
            // mat dat dac (khong tinh buc 1 chieu) giua 2 cot canh nhau khong duoc cao hon tam nhay
            var st = Stages.All[i];
            float g = -Physics2D.gravity.y * PlayerController.GravityScale;
            float jump = PlayerController.JumpSpeed * PlayerController.JumpSpeed / (2f * g);
            float? prev = null;
            for (int c = 0; c < st.Cols; c++)
            {
                float? top = null;
                for (int r = 0; r < st.Rows && top == null; r++)
                    if (st.IsKind(c, r, TileKind.Solid))
                        top = (st.Rows - r) * st.CellH;
                if (prev.HasValue && top.HasValue)
                    Assert.That(top.Value - prev.Value, Is.LessThan(jump - 0.4f), $"bac o cot {c} cao {top - prev:0.00} > tam nhay {jump:0.00}");
                prev = top;
            }
        }

        [Test]
        public void JumpClearsOneTileStep()
        {
            float g = -Physics2D.gravity.y * PlayerController.GravityScale;
            float height = PlayerController.JumpSpeed * PlayerController.JumpSpeed / (2f * g);
            foreach (var st in Stages.All)
                Assert.That(height, Is.GreaterThan(st.CellH + 0.3f), $"nhay khong qua bac 1 o cua {st.id}");
        }

        [Test]
        public void AllFramesFitInsideTheirSheets()
        {
            var lib = AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/Game/ArtLibrary.asset");
            if (!lib)
                lib = BaoThep.EditorTools.BaoThepSetup.EnsureLibrary();
            var frames = SpriteDefs.AllActorFrames().ToList();
            foreach (var st in Stages.All)
                frames.AddRange(st.tiles.Values.Select(t => t.frame));
            foreach (var f in frames)
            {
                var tex = lib.Tex(f.sheet);
                Assert.That(tex, Is.Not.Null, $"thieu texture {f.sheet}");
                Assert.That(f.x >= 0 && f.y >= 0 && f.x + f.w <= tex.width && f.y + f.h <= tex.height, Is.True,
                    $"{f} nam ngoai anh {tex.width}x{tex.height}");
            }
            Assert.That(lib.spriteMaterial, Is.Not.Null, "chua gan Sprite-Unlit-Default");
        }

        [Test]
        public void MergeRectsCoversEverySolidCellExactlyOnce()
        {
            var rnd = new System.Random(3);
            var grid = new bool[17, 9];
            for (int x = 0; x < 17; x++)
                for (int y = 0; y < 9; y++)
                    grid[x, y] = rnd.NextDouble() < 0.55;
            var count = new int[17, 9];
            foreach (var r in LevelBuilder.MergeRects(grid))
                for (int x = r.x; x < r.xMax; x++)
                    for (int y = r.y; y < r.yMax; y++)
                        count[x, y]++;
            for (int x = 0; x < 17; x++)
                for (int y = 0; y < 9; y++)
                    Assert.That(count[x, y], Is.EqualTo(grid[x, y] ? 1 : 0), $"o ({x},{y})");
        }

        [Test]
        public void MergeRectsMakesFewCollidersForFlatGround()
        {
            var st = Stages.All[0];
            var grid = new bool[st.Cols, st.Rows];
            for (int c = 0; c < st.Cols; c++)
                for (int r = 0; r < st.Rows; r++)
                    grid[c, r] = st.IsKind(c, r, TileKind.Solid);
            int solid = grid.Cast<bool>().Count(b => b);
            Assert.That(LevelBuilder.MergeRects(grid).Count, Is.LessThan(solid / 5));
        }

        [Test]
        public void ScoreGivesExtraLifeEvery20000()
        {
            var s = new ScoreKeeper();
            Assert.That(s.Lives, Is.EqualTo(3));
            Assert.That(s.Add(19900), Is.EqualTo(0));
            Assert.That(s.Add(100), Is.EqualTo(1));
            Assert.That(s.Lives, Is.EqualTo(4));
            Assert.That(s.Add(45000), Is.EqualTo(2));
            Assert.That(s.Lives, Is.EqualTo(6));
        }

        [Test]
        public void LosingLastLifeIsGameOver()
        {
            var s = new ScoreKeeper();
            Assert.That(s.LoseLife(), Is.True);
            Assert.That(s.LoseLife(), Is.True);
            Assert.That(s.LoseLife(), Is.False);
            Assert.That(s.Lives, Is.EqualTo(0));
            s.Reset();
            Assert.That(s.Lives, Is.EqualTo(3));
            Assert.That(s.Score, Is.EqualTo(0));
        }

        [Test]
        public void WeaponsMatchDesign()
        {
            Assert.That(Weapons.Get(WeaponKind.Spread).count, Is.EqualTo(5), "sung toa 5 vien");
            Assert.That(Weapons.Get(WeaponKind.Machine).cooldown, Is.LessThanOrEqualTo(Weapons.Get(WeaponKind.Normal).cooldown / 2f), "lien thanh x2");
            Assert.That(Weapons.Get(WeaponKind.Laser).pierce, Is.True);
            Assert.That(Weapons.Get(WeaponKind.Rocket).explodeRadius, Is.GreaterThan(0));
            for (char c = '1'; c <= '5'; c++)
                Assert.That(Weapons.TryPodKind(c, out _), Is.True);
            Assert.That(Weapons.TryPodKind('6', out _), Is.False);
            Weapons.TryPodKind('5', out var life);
            Assert.That(life, Is.EqualTo(PickupKind.Life));
        }

        [Test]
        public void EachMapHasItsOwnScene()
        {
            Assert.That(GameScenes.Maps.Length, Is.EqualTo(Stages.All.Length), "moi map 1 scene");
            Assert.That(GameScenes.Maps.Distinct().Count(), Is.EqualTo(GameScenes.Maps.Length));
        }

        [Test]
        public void ScenesAreInBuildSettingsInPlayOrder()
        {
            var expected = BaoThep.EditorTools.BaoThepSetup.AllScenePaths;
            foreach (var p in expected)
                Assert.That(System.IO.File.Exists(p), Is.True, $"thieu {p} (chay menu BAO THEP > Dung lai cac scene)");
            Assert.That(EditorBuildSettings.scenes.Length, Is.GreaterThanOrEqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(EditorBuildSettings.scenes[i].path, Is.EqualTo(expected[i]), $"vi tri {i} trong Build Settings");
                Assert.That(EditorBuildSettings.scenes[i].enabled, Is.True);
            }
            foreach (var old in BaoThep.EditorTools.BaoThepSetup.LegacyScenePaths.Except(expected))
                Assert.That(System.IO.File.Exists(old), Is.False, $"scene cu {old} phai duoc xoa");
        }

        static IEnumerable<TestCaseData> MapSceneCases() =>
            GameScenes.Maps.Select((s, i) => new TestCaseData(i).SetName("MapScene_" + s));

        [TestCaseSource(nameof(MapSceneCases))]
        public void MapSceneShowsTheMapInEditorWithoutSavingIt(int i)
        {
            string path = BaoThep.EditorTools.BaoThepSetup.MapPath(i);
            // scene trong (untitled) khong mo them scene khac duoc: thay the no, xong tao lai scene trong
            bool single = string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,
                single ? UnityEditor.SceneManagement.OpenSceneMode.Single : UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var gm = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameManager>(true)).Single();
                Assert.That(gm.stage, Is.EqualTo(i), "GameManager.stage cua scene");
                Assert.That(gm.useScenes, Is.True);
                Assert.That(gm.Art, Is.Not.Null);

                var preview = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<StagePreview>(true)).Single();
                Assert.That(preview.stage, Is.EqualTo(i));
                preview.Rebuild();
                var root = preview.transform.Find(StagePreview.RootName);
                Assert.That(root, Is.Not.Null, "khong dung ban xem truoc");
                Assert.That((root.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True, "ban xem truoc khong duoc luu vao scene");
                Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Length, Is.GreaterThan(100), "it sprite qua: map khong hien");
                Assert.That(root.GetComponentsInChildren<BoxCollider2D>().Length, Is.GreaterThan(0));
                Assert.That(root.GetComponentInChildren<BossBase>(), Is.Not.Null, "khong thay boss trong ban xem truoc");
                int enemies = root.GetComponentsInChildren<SpriteRenderer>().Count(r => r.name.StartsWith("Lính") || r.name.StartsWith("Tháp"));
                Assert.That(enemies, Is.GreaterThan(3), "khong thay quai trong ban xem truoc");

                // trong file scene khong co object xem truoc
                string yaml = System.IO.File.ReadAllText(path);
                Assert.That(yaml.Contains("Level_"), Is.False, "map xem truoc bi luu vao scene");
                preview.Clear();
                Assert.That(preview.transform.Find(StagePreview.RootName), Is.Null);
            }
            finally
            {
                if (single)
                    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                else
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        static List<Vector2Int> Find(StageDef st, char ch)
        {
            var list = new List<Vector2Int>();
            for (int r = 0; r < st.Rows; r++)
                for (int c = 0; c < st.Cols; c++)
                    if (st.At(c, r) == ch)
                        list.Add(new Vector2Int(c, r));
            return list;
        }
    }
}
