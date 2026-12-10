using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BaoThep
{
    /// <summary>
    /// Hien san map trong Editor (khong can bam Play): dia hinh, nen, quai, hop vu khi, checkpoint, boss.
    /// Ban xem truoc duoc dung lai tu StageMaps.cs moi khi mo scene / sua code, KHONG luu vao scene
    /// va tu bien mat khi bam Play (luc do GameManager dung map that).
    /// Muon sua map: sua chuoi ky tu trong Assets/Game/Scripts/Level/StageMaps.cs.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class StagePreview : MonoBehaviour
    {
        public const string RootName = "[Xem trước] sửa map trong StageMaps.cs";

        [Tooltip("0 = Rung, 1 = Can cu bang, 2 = Tram vu tru")]
        public int stage;
        public ArtLibrary art;
        [Tooltip("Hien quai, hop vu khi, checkpoint va boss o dung cho xuat hien")]
        public bool showActors = true;

        public void Setup(int stageIndex, ArtLibrary lib)
        {
            stage = stageIndex;
            art = lib;
            Rebuild();
        }

        void OnEnable()
        {
            if (Application.isPlaying)
                Clear();
            else
                RebuildLater();
        }

        /// <summary>Dung lai o nhip Editor ke tiep (khong tao object giua luc Unity dang nap scene).</summary>
        void RebuildLater()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall += () =>
            {
                if (this && isActiveAndEnabled && !EditorApplication.isPlayingOrWillChangePlaymode)
                    Rebuild();
            };
#endif
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            // khong xoa ngay giua luc Unity dang tat object: doi nhip ke tiep
            if (Application.isPlaying)
                return;
            var host = transform;
            EditorApplication.delayCall += () =>
            {
                if (host && (!this || !isActiveAndEnabled))
                    ClearChildren(host);
            };
#endif
        }

        public static void ClearAll()
        {
            foreach (var p in FindObjectsByType<StagePreview>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                p.Clear();
        }

        public void Clear() => ClearChildren(transform);

        static void ClearChildren(Transform host)
        {
            for (int i = host.childCount - 1; i >= 0; i--)
            {
                var c = host.GetChild(i).gameObject;
                if (c.name != RootName)
                    continue;
                if (Application.isPlaying)
                    Destroy(c);         // map that cung hinh dang, trung 1 khung hinh khong sao
                else
                    DestroyImmediate(c);
            }
        }

        public void Rebuild()
        {
            Clear();
            if (Application.isPlaying || !art || stage < 0 || stage >= Stages.All.Length)
                return;
            var st = Stages.All[stage];
            var root = new GameObject(RootName);
            root.transform.SetParent(transform, false);
            var level = LevelBuilder.Build(st, art, root.transform);
            if (showActors)
                PlaceActors(st, level);

            foreach (var p in root.GetComponentsInChildren<Parallax>(true))
                p.Apply();
            foreach (var s in root.GetComponentsInChildren<SkyFollow>(true))
                s.Apply();

            // khong luu vao scene, khong cho sua tay (sua trong StageMaps.cs)
            const HideFlags flags = HideFlags.DontSave | HideFlags.NotEditable;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.hideFlags = flags;
                foreach (var c in t.GetComponents<Component>())
                    c.hideFlags = flags;
            }
        }

        void PlaceActors(StageDef st, LevelRuntime level)
        {
            var actors = level.Actors;
            Put(actors, "Nhân vật (P)", art.Get(SpriteDefs.HeroIdle[0]), level.playerStart, Order.Player, false);

            foreach (var m in level.markers)
            {
                switch (m.ch)
                {
                    case Legend.Runner:
                        Put(actors, "Lính chạy (r)", art.Get(SpriteDefs.ArmorIdle[0]), m.pos, Order.Enemy, true);
                        break;
                    case Legend.Spawner:
                        // diem tha linh: 3 bong linh mo dan
                        for (int i = 0; i < 3; i++)
                        {
                            var sr = Put(actors, "Điểm thả lính (s)", art.Get(SpriteDefs.ArmorIdle[0]), m.pos + Vector2.right * (i * 0.8f), Order.Enemy - i, true);
                            sr.color = new Color(1f, 1f, 1f, 0.9f - i * 0.3f);
                        }
                        break;
                    case Legend.Gunner:
                        Put(actors, "Lính bắn loạt (k)", art.Get(SpriteDefs.ParkaIdle[0]), m.pos, Order.Enemy, true);
                        break;
                    case Legend.Turret:
                        Put(actors, "Tháp súng (t)", art.Get(st.turret ?? SpriteDefs.Turret), m.pos, Order.Enemy, false);
                        break;
                    default:
                        if (Weapons.TryPodKind(m.ch, out var kind))
                        {
                            var p = m.pos + Vector2.up * (st.CellH * 0.5f);
                            Put(actors, $"Hộp vũ khí {Weapons.BadgeLetter(kind)} ({m.ch})", PixelSprites.Pod, p, Order.Pickup, false);
                            Put(actors, "badge", PixelSprites.Badge(Weapons.BadgeLetter(kind)), p + Vector2.up * 1.3f, Order.Pickup + 1, false);
                        }
                        break;
                }
            }

            // checkpoint: cot co
            for (int r = 0; r < st.Rows; r++)
                for (int c = 0; c < st.Cols; c++)
                    if (st.At(c, r) == Legend.Checkpoint)
                    {
                        var b = st.CellBottomCenter(c, r);
                        var pole = Put(actors, "Checkpoint (C)", PixelSprites.WhiteCorner, b, Order.Pickup, false);
                        pole.transform.localScale = new Vector3(0.15f, 3f, 1f);
                        pole.color = new Color(0.85f, 0.85f, 0.9f);
                        var flag = Put(actors, "flag", PixelSprites.WhiteCorner, b + new Vector2(0.15f, 2.1f), Order.Pickup, false);
                        flag.transform.localScale = new Vector3(1.2f, 0.8f, 1f);
                        flag.color = new Color(0.2f, 0.9f, 0.4f);
                    }

            if (level.hasBoss)
            {
                Physics2D.SyncTransforms();
                var boss = BossBase.Create(st.boss, level, level.bossAnchor, st.bossName, art);
                boss.PreviewPose();
            }
        }

        SpriteRenderer Put(Transform parent, string name, Sprite sprite, Vector2 pos, int order, bool faceLeft)
        {
            var sr = art.Spawn(name, parent, sprite, pos, order);
            sr.flipX = faceLeft;
            return sr;
        }

#if UNITY_EDITOR
        // doi so map / bat tat quai trong Inspector -> dung lai (khong duoc tao object ngay trong OnValidate)
        void OnValidate() => RebuildLater();

        static GUIStyle titleStyle, labelStyle;

        /// <summary>Ten map + cac moc (bat dau, checkpoint, boss) ghi ngay trong Scene view.</summary>
        void OnDrawGizmos()
        {
            if (Application.isPlaying || stage < 0 || stage >= Stages.All.Length)
                return;
            var st = Stages.All[stage];
            titleStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 22, normal = { textColor = new Color(1f, 0.8f, 0.25f) } };
            labelStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 12, normal = { textColor = Color.white } };
            Handles.Label(new Vector3(0.5f, st.Height + 4.5f), st.title, titleStyle);
            Handles.Label(new Vector3(0.5f, st.Height + 2.6f),
                $"{st.subtitle}   ·   dài {st.Width:0} ô Unity (~{st.Width / (2 * CameraRig.HalfW):0} màn hình)   ·   boss: {st.bossName}", labelStyle);

            // khung camera 480x270 luc vao man
            Gizmos.color = new Color(1f, 0.8f, 0.25f, 0.6f);
            var cam = Camera.main;
            if (cam)
                Gizmos.DrawWireCube(new Vector3(cam.transform.position.x, cam.transform.position.y), new Vector3(2 * CameraRig.HalfW, 2 * CameraRig.HalfH));

            for (int r = 0; r < st.Rows; r++)
                for (int c = 0; c < st.Cols; c++)
                {
                    char ch = st.At(c, r);
                    var p = (Vector3)st.CellBottomCenter(c, r);
                    if (ch == Legend.PlayerStart)
                        Handles.Label(p + Vector3.up * 3.6f, "BẮT ĐẦU", labelStyle);
                    else if (ch == Legend.Checkpoint)
                        Handles.Label(p + Vector3.up * 3.6f, "CHECKPOINT", labelStyle);
                    else if (ch == Legend.Boss)
                        Handles.Label(p + new Vector3(-3f, 12f), "BOSS: " + st.bossName, titleStyle);
                }
        }

        [InitializeOnLoadMethod]
        static void HookEditorEvents()
        {
            // don ban xem truoc o nhung luc an toan: truoc khi nap lai code, truoc khi dong scene
            AssemblyReloadEvents.beforeAssemblyReload += ClearAll;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosing += (scene, removing) =>
            {
                foreach (var go in scene.GetRootGameObjects())
                    foreach (var p in go.GetComponentsInChildren<StagePreview>(true))
                        p.Clear();
            };
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.ExitingEditMode)
                    ClearAll();     // khong mang ban xem truoc vao luc choi
                else if (s == PlayModeStateChange.EnteredEditMode)
                    foreach (var p in FindObjectsByType<StagePreview>(FindObjectsSortMode.None))
                        if (p.isActiveAndEnabled && p.transform.Find(RootName) == null)
                            p.Rebuild();
            };
        }
#endif
    }
}
