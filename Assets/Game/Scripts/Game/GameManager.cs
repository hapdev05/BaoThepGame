using UnityEngine;
using UnityEngine.SceneManagement;

namespace BaoThep
{
    /// <summary>
    /// Dieu khien ca game: man hinh tieu de -> 3 map -> chien thang. Giu mang, diem, checkpoint.
    /// Moi scene co 1 Camera + 1 GameObject "Game" co component nay (menu BAO THEP > Dung lai cac scene).
    /// Scene Menu: stage = -1 (man hinh tieu de). Scene Map1/2/3: stage = 0/1/2, bam Play la vao choi luon map do.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum Mode { Title, Playing, StageClear, GameOver, Victory }

        public static GameManager I { get; private set; }

        [SerializeField] ArtLibrary art;
        [Tooltip("Map cua scene nay: 0 = Rung, 1 = Can cu bang, 2 = Tram vu tru. -1 = scene Menu (man hinh tieu de).")]
        public int stage = -1;
        [Tooltip("Qua map / ve menu bang cach nap scene (Map1_Rung, ...). Tat: dung map moi ngay trong scene hien tai.")]
        public bool useScenes;
        [Tooltip("Bat tu de test (cung bat/tat bang phim F1 khi dang choi trong Editor/ban Development)")]
        public bool godMode;
        bool lastGodMode;

        /// <summary>Phim test chi co trong Editor va ban build Development, khong co trong ban phat hanh.</summary>
        public static bool CheatsAllowed => Application.isEditor || Debug.isDebugBuild;

        public ArtLibrary Art => art;
        public Mode CurrentMode { get; private set; }
        public bool Paused { get; private set; }
        public ScoreKeeper Score => GameSession.Score;   // giu qua cac scene
        public int StageIndex { get; private set; }
        public StageDef Stage => Stages.All[StageIndex];
        public LevelRuntime Level { get; private set; }
        public PlayerController Player { get; private set; }
        public CameraRig Rig { get; private set; }
        public BossBase Boss { get; private set; }
        public bool BossFight => Boss && Boss.Active && !Boss.Defeated;
        public bool InputEnabled => CurrentMode == Mode.Playing && !Paused;

        public string Banner { get; private set; }
        public float BannerTime { get; private set; }
        public float ModeTime { get; private set; }

        float checkpointX = -1f;

        public void SetArt(ArtLibrary lib) => art = lib;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            if (!art)
                Debug.LogError("[BAO THEP] GameManager chua co ArtLibrary. Chay menu BAO THEP > Dung lai scene game.");

            var cam = Camera.main;
            if (!cam)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Rig = cam.GetComponent<CameraRig>();
            if (!Rig)
                Rig = cam.gameObject.AddComponent<CameraRig>();
            Rig.Init(cam);
            Sfx.Init(gameObject);
            if (!GetComponent<Hud>())
                gameObject.AddComponent<Hud>();
            StagePreview.ClearAll();      // ban xem truoc trong Editor khong dung khi choi
            SetMode(Mode.Title);
        }

        void Start()
        {
            if (stage < 0 || stage >= Stages.All.Length)
                return;
            // den tu menu / map truoc: giu diem va mang; mo thang scene map: choi moi
            if (GameSession.PendingStage == stage)
            {
                checkpointX = -1;
                LoadStage(stage);
            }
            else
                StartStage(stage);
            GameSession.PendingStage = -1;
        }

        static bool CanLoad(string sceneName) => Application.CanStreamedLevelBeLoaded(sceneName);

        /// <summary>Sang map i: nap scene cua map do (neu dung scene) hoac dung lai ngay trong scene nay.</summary>
        void GoToStage(int i)
        {
            checkpointX = -1;
            if (useScenes && CanLoad(GameScenes.Maps[i]))
            {
                ClearStage();
                GameSession.PendingStage = i;
                SceneManager.LoadScene(GameScenes.Maps[i]);
            }
            else
                LoadStage(i);
        }

        void OnDestroy()
        {
            if (I == this)
                I = null;
        }

        void SetMode(Mode m)
        {
            CurrentMode = m;
            ModeTime = 0;
        }

        public void ShowBanner(string text, float seconds)
        {
            Banner = text;
            BannerTime = seconds;
        }

        void Update()
        {
            UpdateCheats();
            var inp = GameInput.Read();
            ModeTime += Time.unscaledDeltaTime;
            BannerTime -= Time.deltaTime;
            bool ready = ModeTime > 0.8f;

            switch (CurrentMode)
            {
                case Mode.Title:
                    UpdateMapSelect(inp);
                    if (ready && inp.startPressed)
                    {
                        Sfx.Play("start");
                        Score.Reset();
                        GoToStage(SelectedStage);
                    }
                    break;

                case Mode.Playing:
                    if (inp.pausePressed)
                    {
                        Paused = !Paused;
                        Time.timeScale = Paused ? 0f : 1f;
                    }
                    if (Paused)
                        break;
                    TickPlaying();
                    break;

                case Mode.StageClear:
                    if (ModeTime > 4.5f)
                    {
                        if (StageIndex + 1 < Stages.All.Length)
                            GoToStage(StageIndex + 1);
                        else
                        {
                            ClearStage();
                            SetMode(Mode.Victory);
                            Sfx.Play("clear");
                        }
                    }
                    else if (Player && Player.Alive)
                        Rig.Follow(Player.transform.position, Time.deltaTime);
                    break;

                case Mode.GameOver:
                    if (ready && inp.startPressed)
                    {
                        // choi tiep tu checkpoint: mang day lai, diem ve 0
                        Score.Reset();
                        LoadStage(StageIndex);
                    }
                    else if (ready && inp.backPressed)
                        ToTitle();
                    break;

                case Mode.Victory:
                    if (ModeTime > 2f && inp.startPressed)
                        ToTitle();
                    break;
            }
        }

        /// <summary>F1 = bat/tat bat tu. O tick "God Mode" trong Inspector cung doi duoc luc dang Play.</summary>
        void UpdateCheats()
        {
            if (!CheatsAllowed)
                return;
            if (godMode != lastGodMode)
                PlayerController.GodMode = godMode;      // tick trong Inspector
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f1Key.wasPressedThisFrame)
            {
                PlayerController.GodMode = !PlayerController.GodMode;
                ShowBanner(PlayerController.GodMode ? "BẤT TỬ: BẬT" : "BẤT TỬ: TẮT", 1.2f);
            }
            godMode = lastGodMode = PlayerController.GodMode;
        }

        /// <summary>Map dang chon o man hinh tieu de (W/S hoac phim so 1..7).</summary>
        public int SelectedStage { get; private set; }
        bool prevUp, prevDown;

        void UpdateMapSelect(InputFrame inp)
        {
            int n = Stages.All.Length;
            if (inp.up && !prevUp)
                SelectedStage = (SelectedStage + n - 1) % n;
            if (inp.down && !prevDown)
                SelectedStage = (SelectedStage + 1) % n;
            prevUp = inp.up;
            prevDown = inp.down;
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && GameInput.Override == null)
            {
                for (int i = 0; i < n && i < 9; i++)
                {
                    var digit = k[UnityEngine.InputSystem.Key.Digit1 + i] as UnityEngine.InputSystem.Controls.KeyControl;
                    var pad = k[UnityEngine.InputSystem.Key.Numpad1 + i] as UnityEngine.InputSystem.Controls.KeyControl;
                    if ((digit != null && digit.wasPressedThisFrame) || (pad != null && pad.wasPressedThisFrame))
                        SelectedStage = i;
                }
            }
        }

        /// <summary>The gioi thieu map (ten map, boss) hien luc moi vao map: dang hien neu IntroAlpha > 0.</summary>
        public const float IntroSeconds = 3f;
        public float IntroAlpha => CurrentMode == Mode.Playing && ModeTime < IntroSeconds
            ? Mathf.Clamp01((IntroSeconds - ModeTime) / 0.7f) : 0f;

        void TickPlaying()
        {
            if (!Player || !Level)
                return;
            if (Player.Alive)
                Rig.Follow(Player.transform.position, Time.deltaTime);
            Level.Tick(Rig, Boss && Boss.Active);

            foreach (float cp in Level.checkpoints)
            {
                if (Player.transform.position.x >= cp && cp > checkpointX)
                {
                    checkpointX = cp;
                    ShowBanner("CHECKPOINT", 1.5f);
                }
            }

            if (Boss && !Boss.Active && Rig.AtEnd)
            {
                Boss.Activate();
                Sfx.Play("alarm");
                ShowBanner("CẢNH BÁO: " + Boss.DisplayName, 2.5f);
            }
        }

        /// <summary>Vao thang 1 man (bo qua man hinh tieu de) - dung cho test va thu man.</summary>
        public void StartStage(int index)
        {
            Score.Reset();
            checkpointX = -1;
            LoadStage(Mathf.Clamp(index, 0, Stages.All.Length - 1));
        }

        void LoadStage(int index)
        {
            ClearStage();
            Paused = false;
            Time.timeScale = 1f;
            StageIndex = index;
            var st = Stages.All[index];
            Level = LevelBuilder.Build(st, art, transform);
            if (Level.hasBoss)
                Boss = BossBase.Create(st.boss, Level, Level.bossAnchor, st.bossName, art);

            // cho camera dung dung vi tri truoc khi tim mat dat
            Physics2D.SyncTransforms();
            Vector2 start = Level.playerStart;
            if (checkpointX > 0)
            {
                start = Level.FindSafeGround(checkpointX, checkpointX + 12f);
                Level.SkipBefore(checkpointX + CameraRig.HalfW);
            }
            Player = PlayerController.Create(art, Level.Actors, start + Vector2.up * 0.1f);
            Rig.Setup(Level.Width, Level.Height, start);
            SetMode(Mode.Playing);
            Sfx.PlayMusic(index);
            Banner = null;          // the gioi thieu map (Hud) thay cho banner
            BannerTime = 0;
        }

        void ClearStage()
        {
            Bullet.DespawnAll();
            if (Level)
            {
                Level.gameObject.SetActive(false);
                Destroy(Level.gameObject);
            }
            Level = null;
            Player = null;
            Boss = null;
        }

        void ToTitle()
        {
            ClearStage();
            Sfx.StopMusic();
            if (useScenes && CanLoad(GameScenes.Menu) && SceneManager.GetActiveScene().name != GameScenes.Menu)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(GameScenes.Menu);
                return;
            }
            Time.timeScale = 1f;
            Paused = false;
            SetMode(Mode.Title);
        }

        // ------------------------------------------------------------------ su kien tu gameplay
        public void AddScore(int points)
        {
            if (Score.Add(points) > 0)
            {
                Sfx.Play("1up");
                ShowBanner("+1 MẠNG", 1.5f);
            }
        }

        public void Collect(PickupKind kind)
        {
            Sfx.Play("pickup");
            if (kind == PickupKind.Life)
            {
                Score.AddLife();
                ShowBanner("+1 MẠNG", 1.5f);
                return;
            }
            var w = Weapons.ToWeapon(kind);
            if (Player)
                Player.Weapon = w;
            ShowBanner(Weapons.Name(w), 1.2f);
        }

        public void OnPlayerDeathFinished()
        {
            if (CurrentMode != Mode.Playing)
                return;
            if (Score.LoseLife())
            {
                var p = Level.FindSafeGround(Rig.Left + 3f, Rig.Right - 3f);
                Player.Respawn(new Vector2(p.x, Mathf.Min(Rig.Top - 1f, p.y + 6f)));
            }
            else
            {
                SetMode(Mode.GameOver);
                Sfx.StopMusic();
                Sfx.Play("gameover");
            }
        }

        public void OnBossDefeated()
        {
            if (CurrentMode != Mode.Playing)
                return;
            Bullet.DespawnAll();
            SetMode(Mode.StageClear);
            Sfx.Play("clear");
        }
    }
}
