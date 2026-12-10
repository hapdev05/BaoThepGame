using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BaoThep.EditorTools
{
    /// <summary>
    /// Tao san moi thu game can:
    /// - Assets/Game/ArtLibrary.asset (tro toi anh trong Assets/Art)
    /// - 8 scene trong Assets/Scenes: Menu (man hinh tieu de), Map1_Rung ... Map7_TramVuTru.
    ///   Moi scene map co object "Map" hien san map trong Editor (StagePreview) - mo scene la thay, khong can Play.
    /// - Build Settings: Menu dau tien, roi 7 map theo thu tu choi.
    /// - Build ban chay Windows: menu BAO THEP > Build Windows.
    /// Tu chay khi mo project ma thieu scene; chay lai bang menu BAO THEP > Dung lai cac scene.
    /// </summary>
    [InitializeOnLoad]
    public static class BaoThepSetup
    {
        public const string LibraryPath = "Assets/Game/ArtLibrary.asset";
        /// <summary>
        /// Scene cu tu xoa khi dung lai: BaoThep.unity (1 scene chung cho ca game) va
        /// Map2_CanCuBang / Map3_TramVuTru (ban 3 map, nay la Map4 / Map7).
        /// </summary>
        public static readonly string[] LegacyScenePaths =
        {
            "Assets/Scenes/BaoThep.unity", "Assets/Scenes/Map2_CanCuBang.unity", "Assets/Scenes/Map3_TramVuTru.unity",
        };

        static bool IsLegacy(string path) => LegacyScenePaths.Contains(path) && !AllScenePaths.Contains(path);
        static bool AnyLegacyLeft => LegacyScenePaths.Any(p => IsLegacy(p) && File.Exists(p));
        const string UnlitMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        public static string MenuPath => GameScenes.PathOf(GameScenes.Menu);
        public static string MapPath(int i) => GameScenes.PathOf(GameScenes.Maps[i]);

        /// <summary>Thu tu trong Build Settings: Menu, Map1 ... Map7.</summary>
        public static string[] AllScenePaths =>
            new[] { MenuPath }.Concat(Enumerable.Range(0, GameScenes.Maps.Length).Select(MapPath)).ToArray();

        static BaoThepSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            PruneMissingBuildScenes();
            // them sheet moi vao ArtLibrary.SheetPaths (vd. dong tac nhan vat) -> nap lai thu vien anh
            var lib = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            if (lib && (lib.sheets == null || lib.sheets.Length != ArtLibrary.SheetPaths.Length || lib.sheets.Any(t => !t)))
                EnsureLibrary();
            bool missing = !File.Exists(LibraryPath) || AllScenePaths.Any(p => !File.Exists(p));
            if (missing || AnyLegacyLeft)
                Build(interactive: false, onlyMissing: true);
        }

        /// <summary>Bo cac scene da bi xoa khoi Build Settings.</summary>
        static void PruneMissingBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            var kept = scenes.Where(s => File.Exists(s.path)).ToArray();
            if (kept.Length != scenes.Length)
                EditorBuildSettings.scenes = kept;
        }

        // ------------------------------------------------------------------ menu
        [MenuItem("BAO THEP/Choi tu dau (Menu + Play)", priority = 0)]
        public static void PlayNow() => OpenAndPlay(MenuPath);

        [MenuItem("BAO THEP/Mo Map 1 - Rung", priority = 20)]
        static void OpenMap1() => Open(MapPath(0));

        [MenuItem("BAO THEP/Mo Map 2 - Thanh pho Neon", priority = 21)]
        static void OpenMap2() => Open(MapPath(1));

        [MenuItem("BAO THEP/Mo Map 3 - Nui bang", priority = 22)]
        static void OpenMap3() => Open(MapPath(2));

        [MenuItem("BAO THEP/Mo Map 4 - Can cu bang", priority = 23)]
        static void OpenMap4() => Open(MapPath(3));

        [MenuItem("BAO THEP/Mo Map 5 - Phe tich", priority = 24)]
        static void OpenMap5() => Open(MapPath(4));

        [MenuItem("BAO THEP/Mo Map 6 - Sao Hoa", priority = 25)]
        static void OpenMap6() => Open(MapPath(5));

        [MenuItem("BAO THEP/Mo Map 7 - Tram vu tru", priority = 26)]
        static void OpenMap7() => Open(MapPath(6));

        [MenuItem("BAO THEP/Mo Menu (man hinh tieu de)", priority = 40)]
        static void OpenMenu() => Open(MenuPath);

        [MenuItem("BAO THEP/Dung lai cac scene", priority = 100)]
        public static void Rebuild() => Build(interactive: true, onlyMissing: false);

        // ------------------------------------------------------------------ build ban chay
        public const string BuildFolder = "Builds/Windows";
        public const string ProductName = "BAO THEP";

        [MenuItem("BAO THEP/Build Windows (ban demo)", priority = 60)]
        static void BuildDemo() => BuildWindows(development: false);

        [MenuItem("BAO THEP/Build Windows (ban test - co F1 bat tu)", priority = 61)]
        static void BuildDev() => BuildWindows(development: true);

        /// <summary>Cho dong lenh: Unity -batchmode -quit -projectPath ... -executeMethod BaoThep.EditorTools.BaoThepSetup.BuildWindowsBatch</summary>
        public static void BuildWindowsBatch() => BuildWindows(development: false);

        /// <summary>
        /// Build 8 scene (dung thu tu Build Settings) ra Builds/Windows/BAO THEP.exe (ngoai Assets).
        /// Ban demo: tat phim F1 bat tu. Ban test: Development Build, giu F1 + log loi tren man hinh.
        /// </summary>
        public static bool BuildWindows(bool development)
        {
            // dam bao thu vien anh + scene day du truoc khi build
            Build(interactive: false, onlyMissing: true);
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(BuildFolder)));
            if (drive.AvailableFreeSpace < 1L << 30)
            {
                string msg = $"Ổ {drive.Name} chỉ còn {drive.AvailableFreeSpace / (1 << 20)} MB trống. Build cần khoảng 1 GB (bản game + bộ nhớ đệm). Giải phóng ổ đĩa rồi thử lại.";
                if (Application.isBatchMode || !EditorUtility.DisplayDialog("BÃO THÉP", msg, "Vẫn build", "Hủy"))
                {
                    Debug.LogError("[BAO THEP] " + msg);
                    return false;
                }
            }

            // ten cua so / ten file exe (mac dinh cua Unity la "My project")
            if (PlayerSettings.productName == "My project")
                PlayerSettings.productName = ProductName;

            string exe = Path.Combine(BuildFolder, PlayerSettings.productName + ".exe");
            var options = new BuildPlayerOptions
            {
                scenes = AllScenePaths,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;
            bool ok = sum.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            string text = ok
                ? $"Build xong: {Path.GetFullPath(exe)}\n{sum.totalSize / (1 << 20)} MB, {sum.totalTime.TotalSeconds:0} giây."
                : $"Build lỗi ({sum.result}, {sum.totalErrors} lỗi). Xem cửa sổ Console.";
            Debug.Log("[BAO THEP] " + text);
            if (!Application.isBatchMode)
            {
                if (ok && EditorUtility.DisplayDialog("BÃO THÉP", text, "Mở thư mục", "Đóng"))
                    EditorUtility.RevealInFinder(exe);
                else if (!ok)
                    EditorUtility.DisplayDialog("BÃO THÉP", text, "Đóng");
            }
            if (Application.isBatchMode && !ok)
                EditorApplication.Exit(1);
            return ok;
        }

        /// <summary>Cho dong lenh: Unity -batchmode -executeMethod BaoThep.EditorTools.BaoThepSetup.BuildNonInteractive -quit</summary>
        public static void BuildNonInteractive() => Build(interactive: false, onlyMissing: false);

        static void Open(string path)
        {
            if (!File.Exists(path))
                Build(interactive: false, onlyMissing: true);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            for (int i = 0; i < GameScenes.Maps.Length; i++)
                if (MapPath(i) == path)
                    FrameStart(i);
        }

        /// <summary>Dua Scene view (2D) ve khung dau cua map, rong gap ~2 man hinh.</summary>
        static void FrameStart(int stage)
        {
            var sv = SceneView.lastActiveSceneView;
            if (!sv)
                return;
            var v = StartView(Stages.All[stage]);
            sv.in2DMode = true;
            sv.Frame(new Bounds(new Vector3(v.x + CameraRig.HalfW, v.y, 0), new Vector3(4 * CameraRig.HalfW, 2 * CameraRig.HalfH + 6f, 1f)), false);
        }

        static void OpenAndPlay(string path)
        {
            if (!File.Exists(path))
                Build(interactive: false, onlyMissing: true);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        // ------------------------------------------------------------------ tao asset
        public static ArtLibrary EnsureLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            bool created = false;
            if (!lib)
            {
                lib = ScriptableObject.CreateInstance<ArtLibrary>();
                created = true;
            }
            lib.sheets = ArtLibrary.SheetPaths.Select(p => AssetDatabase.LoadAssetAtPath<Texture2D>(p)).ToArray();
            for (int i = 0; i < lib.sheets.Length; i++)
                if (!lib.sheets[i])
                    Debug.LogWarning($"[BAO THEP] Khong tim thay {ArtLibrary.SheetPaths[i]} (chay Tools/AssetPipeline/run_pipeline.py)");
            lib.spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterial);
            if (!lib.spriteMaterial)
            {
                var guid = AssetDatabase.FindAssets("Sprite-Unlit-Default t:Material").FirstOrDefault();
                if (guid != null)
                    lib.spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            }
            if (created)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            else
                EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        static void Build(bool interactive, bool onlyMissing)
        {
            var lib = EnsureLibrary();
            if (interactive && AllScenePaths.Any(File.Exists) &&
                !EditorUtility.DisplayDialog("BÃO THÉP", $"Tạo lại {AllScenePaths.Length} scene Menu, Map1 … Map{GameScenes.Maps.Length}? (thay đổi tay trong các scene này sẽ mất)", "Tạo lại", "Hủy"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string previous = SceneManager.GetActiveScene().path;
            Directory.CreateDirectory(GameScenes.Folder);
            var built = new List<string>();
            for (int i = -1; i < GameScenes.Maps.Length; i++)
            {
                string path = i < 0 ? MenuPath : MapPath(i);
                if (onlyMissing && File.Exists(path))
                    continue;
                CreateScene(path, i, lib);
                built.Add(path);
            }

            // Build Settings: cac scene cua game truoc, giu cac scene khac (neu co) phia sau
            var list = AllScenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            list.AddRange(EditorBuildSettings.scenes.Where(s => !AllScenePaths.Contains(s.path) && !IsLegacy(s.path) && File.Exists(s.path)));
            EditorBuildSettings.scenes = list.ToArray();

            foreach (var old in LegacyScenePaths)
                if (IsLegacy(old) && File.Exists(old))
                    AssetDatabase.DeleteAsset(old);
            AssetDatabase.SaveAssets();

            // mo lai scene dang lam (hoac Map 1 neu truoc do la scene cu / scene trong)
            if (!Application.isBatchMode && built.Count > 0)
            {
                string reopen = !string.IsNullOrEmpty(previous) && !IsLegacy(previous) && File.Exists(previous) ? previous : MapPath(0);
                EditorSceneManager.OpenScene(reopen, OpenSceneMode.Single);
                if (reopen == MapPath(0))
                    FrameStart(0);
            }
            if (built.Count > 0)
                Debug.Log($"[BAO THEP] Da tao {string.Join(", ", built)}. Mo scene Map1..Map7 de xem map, bam Play de choi (menu BAO THEP).");
        }

        static void CreateScene(string path, int stage, ArtLibrary lib)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraRig.HalfH;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = stage >= 0 ? StartView(Stages.All[stage]) : new Vector3(CameraRig.HalfW, CameraRig.HalfH, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraRig>();
            AddPixelPerfect(camGo);

            var gmGo = new GameObject("Game");
            var gm = gmGo.AddComponent<GameManager>();
            gm.SetArt(lib);
            gm.stage = stage;
            gm.useScenes = true;
            gmGo.AddComponent<Hud>();

            if (stage >= 0)
            {
                var st = Stages.All[stage];
                var mapGo = new GameObject($"Map {stage + 1} - {st.Name}");
                mapGo.AddComponent<StagePreview>().Setup(stage, lib);
            }

            EditorSceneManager.SaveScene(scene, path);
        }

        /// <summary>Vi tri camera luc vao man (de Game view trong Editor thay dung khung dau tien).</summary>
        static Vector3 StartView(StageDef st)
        {
            Vector2 start = new Vector2(3f, st.Height);
            for (int r = 0; r < st.Rows; r++)
                for (int c = 0; c < st.Cols; c++)
                    if (st.At(c, r) == Legend.PlayerStart)
                        start = st.CellBottomCenter(c, r);
            float x = Mathf.Clamp(start.x, CameraRig.HalfW, Mathf.Max(CameraRig.HalfW, st.Width - CameraRig.HalfW));
            float y = Mathf.Clamp(start.y + 2.5f, CameraRig.HalfH, Mathf.Max(CameraRig.HalfH, st.Height - CameraRig.HalfH));
            return new Vector3(Mathf.Round(x * ArtLibrary.PPU) / ArtLibrary.PPU, Mathf.Round(y * ArtLibrary.PPU) / ArtLibrary.PPU, -10f);
        }

        /// <summary>PixelPerfectCamera cua URP (qua reflection de khong phu thuoc phien ban): 480x270, PPU 16, upscale render texture.</summary>
        static void AddPixelPerfect(GameObject camGo)
        {
            var type = System.AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEngine.Rendering.Universal.PixelPerfectCamera", false))
                .FirstOrDefault(t => t != null && typeof(Component).IsAssignableFrom(t));
            if (type == null)
            {
                Debug.LogWarning("[BAO THEP] Khong tim thay PixelPerfectCamera (URP). Camera van chay nhung khong khoa luoi pixel.");
                return;
            }
            var comp = camGo.AddComponent(type);
            var so = new SerializedObject(comp);
            SetInt(so, "m_AssetsPPU", ArtLibrary.PPU);
            SetInt(so, "m_RefResolutionX", 480);
            SetInt(so, "m_RefResolutionY", 270);
            SetInt(so, "m_GridSnapping", 2);   // UpscaleRenderTexture
            SetInt(so, "m_CropFrame", 4);      // StretchFill: luon thay dung 480x270
            SetBool(so, "m_UpscaleRT", true);  // ten truong o ban URP cu
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInt(SerializedObject so, string name, int v)
        {
            var p = so.FindProperty(name);
            if (p == null)
                return;
            if (p.propertyType == SerializedPropertyType.Enum)
                p.enumValueIndex = v;
            else
                p.intValue = v;
        }

        static void SetBool(SerializedObject so, string name, bool v)
        {
            var p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean)
                p.boolValue = v;
        }
    }
}
