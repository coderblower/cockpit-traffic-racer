using CockpitRacer.Core;
using CockpitRacer.Data;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CockpitRacer.UI
{
    /// <summary>
    /// Complete responsive 1920x1080 Landscape UI:
    /// - Live 3D Background Garage, Car Upgrades, Mode & Bridge Theme Selector
    /// - Cockpit HUD (Score, Distance, 10-Segment KM Progress Bar, Timer, LAST KM, Gear S1..S5, Speed, N2O + Watch Ad)
    /// - Left Controls (Pause, Camera, Headlights) + Hold-to-Steer/Brake/Nitro Mobile Touch Controls
    /// - Screen-edge Nitro & Crash FX, Pause Modal, Result Modal, and Rewarded Ad Preview Modal
    /// </summary>
    public class GameUIController : MonoBehaviour
    {
        private Font _font;
        private Canvas _canvas;

        // Root panels
        private GameObject _menuPanel;
        private GameObject _hudPanel;
        private GameObject _pausePanel;
        private GameObject _resultPanel;
        private GameObject _adModal;
        private GameObject _touchControlsRoot;

        // Screen FX overlays
        private Image _nitroEdgeOverlay;
        private Image _crashFlashOverlay;
        private float _crashFlashAlpha;

        // Menu / Garage widgets
        private Text _menuCoinsTxt;
        private Text _menuBestTxt;
        private Text _carNameTxt;
        private Text _carLockStatusTxt;
        private Image _statSpeedFill;
        private Image _statAccelFill;
        private Image _statHandleFill;
        private Image _statNitroFill;
        private Button _btnUpgradeEngine;
        private Text _txtUpgradeEngine;
        private Button _btnUpgradeHandle;
        private Text _txtUpgradeHandle;
        private Button _btnUpgradeNitro;
        private Text _txtUpgradeNitro;
        private Button _btnUnlockCar;
        private Text _txtUnlockCar;

        private Image[] _modeBtnBgs = new Image[3];
        private Text _envNameTxt;
        private Button _btnUnlockEnv;
        private Text _txtUnlockEnv;
        private Text _btnMirrorsTxt;
        private Text _btnTouchPadsTxt;
        private Text _btnTiltTxt;
        private Text _btnStartRaceTxt;

        // HUD widgets
        private Text _hudScoreTxt;
        private Text _hudDistTxt;
        private Text _hudBonusBadgeTxt;
        private Image[] _kmSegments = new Image[10];
        private Text _centerBannerTxt;
        private float _bannerTimer;

        private Text _hudTimerTxt;
        private Text _hudLastKmTxt;
        private Text _hudGearTxt;
        private Text _hudSpeedTxt;
        private Image _hudNitroFill;
        private Button _btnWatchAdNitro;
        private Text _txtCamBtn;
        private Text _txtLightBtn;

        // Pause widgets
        private Text _pauseMirrorsTxt;
        private Text _pauseTouchTxt;

        // Result widgets
        private Text _resTitleTxt;
        private Text _resStatsTxt;
        private Text _resCoinsTxt;
        private Button _btnDoubleCoinsAd;

        // Ad modal
        private Image _adProgressFill;

        // Cached display values to minimize string allocations
        private int _lastScore = -1;
        private int _lastDistHundredths = -1;
        private int _lastTimeTenths = -1;
        private int _lastSpeedInt = -1;
        private int _lastGear = -1;

        private static readonly Color ColPanelDark = new Color(0.05f, 0.07f, 0.11f, 0.84f);
        private static readonly Color ColCardBg = new Color(0.08f, 0.11f, 0.17f, 0.90f);
        private static readonly Color ColGold = new Color(0.98f, 0.78f, 0.15f, 1f);
        private static readonly Color ColCyan = new Color(0.12f, 0.86f, 0.96f, 1f);
        private static readonly Color ColGreen = new Color(0.16f, 0.78f, 0.42f, 1f);
        private static readonly Color ColRed = new Color(0.94f, 0.24f, 0.22f, 1f);
        private static readonly Color ColBtnIdle = new Color(0.16f, 0.21f, 0.30f, 0.95f);

        private void Start()
        {
            _font = LoadSafeFont();
            BuildCanvasHierarchy();
            SubscribeEvents();
            RefreshMenuUI();
            OnStateChanged(GameManager.State);
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private static Font LoadSafeFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Sans", 24);
            return f;
        }

        private void SubscribeEvents()
        {
            GameEvents.StateChanged += OnStateChanged;
            GameEvents.ScoreChanged += OnScoreChanged;
            GameEvents.DistanceChanged += OnDistanceChanged;
            GameEvents.TimeChanged += OnTimeChanged;
            GameEvents.CheckpointReached += OnCheckpoint;
            GameEvents.SpeedChanged += OnSpeedChanged;
            GameEvents.NitroChanged += OnNitroChanged;
            GameEvents.NearMissTriggered += OnNearMiss;
            GameEvents.CoinsChanged += OnCoinsChanged;
            GameEvents.CameraModeChanged += OnCameraModeChanged;
            GameEvents.HeadlightsToggled += OnHeadlightsToggled;
            GameEvents.Crashed += OnCrashed;
        }

        private void UnsubscribeEvents()
        {
            GameEvents.StateChanged -= OnStateChanged;
            GameEvents.ScoreChanged -= OnScoreChanged;
            GameEvents.DistanceChanged -= OnDistanceChanged;
            GameEvents.TimeChanged -= OnTimeChanged;
            GameEvents.CheckpointReached -= OnCheckpoint;
            GameEvents.SpeedChanged -= OnSpeedChanged;
            GameEvents.NitroChanged -= OnNitroChanged;
            GameEvents.NearMissTriggered -= OnNearMiss;
            GameEvents.CoinsChanged -= OnCoinsChanged;
            GameEvents.CameraModeChanged -= OnCameraModeChanged;
            GameEvents.HeadlightsToggled -= OnHeadlightsToggled;
            GameEvents.Crashed -= OnCrashed;
        }

        private void BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject("RacingCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Screen FX overlays (non-raycast)
            _nitroEdgeOverlay = MakePanel("NitroScreenFX", canvasGo.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.08f, 0.78f, 1f, 0f));
            _nitroEdgeOverlay.raycastTarget = false;

            _crashFlashOverlay = MakePanel("CrashFlashFX", canvasGo.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(1f, 0.18f, 0.14f, 0f));
            _crashFlashOverlay.raycastTarget = false;

            BuildHudPanel(canvasGo.transform);
            BuildMenuGaragePanel(canvasGo.transform);
            BuildPausePanel(canvasGo.transform);
            BuildResultPanel(canvasGo.transform);
            BuildAdModal(canvasGo.transform);
        }

        // ==================== 1. IN-GAME HUD ====================
        private void BuildHudPanel(Transform root)
        {
            _hudPanel = MakeContainer("HUDPanel", root);

            // Top-Left: Score & Distance (matching video HUD)
            var tlBox = MakeAnchoredBox("TopLeftStats", _hudPanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(340f, 134f), ColPanelDark);
            MakeAnchoredBox("GoldAccent", tlBox.transform,
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(7f, 0f), ColGold);

            _hudScoreTxt = MakeText("ScoreTxt", tlBox.transform, "SCORE   0", 31, FontStyle.Bold, ColGold,
                TextAnchor.MiddleLeft, new Vector2(22f, -14f), new Vector2(305f, 48f), new Vector2(0f, 1f));
            _hudDistTxt = MakeText("DistTxt", tlBox.transform, "DIST    00.00 KM", 25, FontStyle.Bold, Color.white,
                TextAnchor.MiddleLeft, new Vector2(22f, -66f), new Vector2(305f, 44f), new Vector2(0f, 1f));

            _hudBonusBadgeTxt = MakeText("BonusBadge", _hudPanel.transform, "", 24, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleLeft, new Vector2(34f, -168f), new Vector2(340f, 38f), new Vector2(0f, 1f));

            // Top-Center: 10-Segment KM Progress Bar (Red/White segments matching video!)
            var progBox = MakeAnchoredBox("KmProgressBar", _hudPanel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(460f, 28f), ColPanelDark);
            progBox.rectTransform.pivot = new Vector2(0.5f, 1f);

            for (int i = 0; i < 10; i++)
            {
                float x = -202f + i * 45f;
                var seg = MakeAnchoredBox("Seg_" + i, progBox.transform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(39f, 14f),
                    new Color(1f, 1f, 1f, 0.22f));
                seg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _kmSegments[i] = seg;
            }

            _centerBannerTxt = MakeText("CenterBanner", _hudPanel.transform, "", 54, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0f, -125f), new Vector2(820f, 90f), new Vector2(0.5f, 1f));
            _centerBannerTxt.rectTransform.pivot = new Vector2(0.5f, 1f);

            // Top-Right: Countdown Timer, LAST KM, Gear S1..S5, Speed KMH, Nitro N2O + WATCH AD
            var trBox = MakeAnchoredBox("TopRightTelemetry", _hudPanel.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(390f, 232f), ColPanelDark);
            trBox.rectTransform.pivot = new Vector2(1f, 1f);

            _hudTimerTxt = MakeText("TimerTxt", trBox.transform, "0:50.0", 42, FontStyle.Bold, Color.white,
                TextAnchor.MiddleRight, new Vector2(-20f, -12f), new Vector2(210f, 52f), new Vector2(1f, 1f));
            _hudTimerTxt.rectTransform.pivot = new Vector2(1f, 1f);

            _hudLastKmTxt = MakeText("LastKmTxt", trBox.transform, "LAST KM  --.--", 20, FontStyle.Bold, new Color(0.82f, 0.86f, 0.92f),
                TextAnchor.MiddleLeft, new Vector2(18f, -22f), new Vector2(185f, 36f), new Vector2(0f, 1f));

            // Gear Box (S1..S5) + Digital KMH
            var gearBg = MakeAnchoredBox("GearBadge", trBox.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -76f), new Vector2(78f, 56f), ColGold);
            _hudGearTxt = MakeText("GearTxt", gearBg.transform, "S1", 30, FontStyle.Bold, new Color(0.06f, 0.07f, 0.1f),
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(78f, 56f), new Vector2(0.5f, 0.5f));
            _hudGearTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _hudSpeedTxt = MakeText("SpeedTxt", trBox.transform, "045 KMH", 38, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleRight, new Vector2(-20f, -76f), new Vector2(260f, 56f), new Vector2(1f, 1f));
            _hudSpeedTxt.rectTransform.pivot = new Vector2(1f, 1f);

            // Nitro Bar (N2O)
            MakeText("N2OLabel", trBox.transform, "N2O", 21, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleLeft, new Vector2(18f, -146f), new Vector2(65f, 30f), new Vector2(0f, 1f));
            var nitroBg = MakeAnchoredBox("NitroBarBg", trBox.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -152f), new Vector2(292f, 20f),
                new Color(1f, 1f, 1f, 0.16f));
            _hudNitroFill = MakeAnchoredBox("NitroBarFill", nitroBg.transform,
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(292f, 0f), ColCyan);
            _hudNitroFill.type = Image.Type.Filled;
            _hudNitroFill.fillMethod = Image.FillMethod.Horizontal;
            _hudNitroFill.fillOrigin = 0;
            _hudNitroFill.fillAmount = 0.65f;

            _btnWatchAdNitro = MakeButton("BtnWatchAdNitro", trBox.transform, "WATCH AD  +FULL N2O", 20,
                new Color(0.92f, 0.65f, 0.08f, 0.96f), new Color(0.06f, 0.06f, 0.08f),
                new Vector2(0.5f, 1f), new Vector2(0f, -184f), new Vector2(354f, 38f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.WatchAdForNitro();
                });

            // Left Side Control Buttons (Pause, Camera Switch, Headlights — matching video!)
            MakeButton("BtnPause", _hudPanel.transform, "II  PAUSE", 20, ColPanelDark, Color.white,
                new Vector2(0f, 0.5f), new Vector2(96f, 95f), new Vector2(148f, 52f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.TogglePause();
                });

            var camBtn = MakeButton("BtnCamera", _hudPanel.transform, "CAM: COCKPIT", 18, ColPanelDark, ColCyan,
                new Vector2(0f, 0.5f), new Vector2(96f, 32f), new Vector2(148f, 52f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.Player.CycleCameraMode();
                });
            _txtCamBtn = camBtn.GetComponentInChildren<Text>();

            var lightBtn = MakeButton("BtnHeadlights", _hudPanel.transform, "LIGHTS: OFF", 18, ColPanelDark, Color.white,
                new Vector2(0f, 0.5f), new Vector2(96f, -31f), new Vector2(148f, 52f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.Player.ToggleHeadlights();
                });
            _txtLightBtn = lightBtn.GetComponentInChildren<Text>();

            // Bottom Touch Controls (Hold buttons for Mobile & Mouse testing)
            _touchControlsRoot = MakeContainer("TouchControls", _hudPanel.transform);
            MakeHoldButton("BtnSteerLeft", _touchControlsRoot.transform, "<  LEFT", 28,
                new Color(0.10f, 0.14f, 0.22f, 0.65f), Color.white,
                new Vector2(0f, 0f), new Vector2(130f, 92f), new Vector2(190f, 118f),
                pressed => GameManager.Instance.InputMgr.SetTouchLeft(pressed));

            MakeHoldButton("BtnSteerRight", _touchControlsRoot.transform, "RIGHT  >", 28,
                new Color(0.10f, 0.14f, 0.22f, 0.65f), Color.white,
                new Vector2(0f, 0f), new Vector2(340f, 92f), new Vector2(190f, 118f),
                pressed => GameManager.Instance.InputMgr.SetTouchRight(pressed));

            MakeHoldButton("BtnBrake", _touchControlsRoot.transform, "BRAKE", 24,
                new Color(0.65f, 0.16f, 0.16f, 0.70f), Color.white,
                new Vector2(1f, 0f), new Vector2(-345f, 88f), new Vector2(175f, 108f),
                pressed => GameManager.Instance.InputMgr.SetTouchBrake(pressed));

            MakeHoldButton("BtnNitroHold", _touchControlsRoot.transform, "N2O\nBOOST", 26,
                new Color(0.08f, 0.56f, 0.78f, 0.78f), Color.white,
                new Vector2(1f, 0f), new Vector2(-135f, 96f), new Vector2(195f, 126f),
                pressed => GameManager.Instance.InputMgr.SetTouchNitro(pressed));

            // Desktop keyboard hint footer
            MakeText("ControlsHint", _hudPanel.transform,
                "KEYS: [A / D] Steer   |   [W / Space / Shift] N2O Nitro   |   [S] Brake   |   [C] Camera   |   [H] Headlights   |   [Esc] Pause",
                17, FontStyle.Normal, new Color(0.85f, 0.90f, 0.96f, 0.72f),
                TextAnchor.MiddleCenter, new Vector2(0f, 18f), new Vector2(1150f, 28f), new Vector2(0.5f, 0f))
                .rectTransform.pivot = new Vector2(0.5f, 0f);
        }

        // ==================== 2. MAIN MENU & 3D GARAGE ====================
        private void BuildMenuGaragePanel(Transform root)
        {
            _menuPanel = MakeContainer("MenuGaragePanel", root);

            // Top Header Bar
            var topBar = MakeAnchoredBox("TopHeader", _menuPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 88f), ColPanelDark);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);

            MakeText("GameTitle", topBar.transform, "BRIDGE RUSH : COCKPIT RACER 3D", 34, FontStyle.Bold, ColGold,
                TextAnchor.MiddleLeft, new Vector2(36f, -44f), new Vector2(760f, 64f), new Vector2(0f, 1f))
                .rectTransform.pivot = new Vector2(0f, 0.5f);

            _menuBestTxt = MakeText("BestStats", topBar.transform, "BEST: 0 PTS  |  0.00 KM", 22, FontStyle.Bold,
                new Color(0.80f, 0.86f, 0.95f), TextAnchor.MiddleRight, new Vector2(-320f, -44f), new Vector2(460f, 54f), new Vector2(1f, 1f));
            _menuBestTxt.rectTransform.pivot = new Vector2(1f, 0.5f);

            _menuCoinsTxt = MakeText("CoinsHeader", topBar.transform, "COINS: 300", 28, FontStyle.Bold, ColGold,
                TextAnchor.MiddleRight, new Vector2(-38f, -44f), new Vector2(260f, 54f), new Vector2(1f, 1f));
            _menuCoinsTxt.rectTransform.pivot = new Vector2(1f, 0.5f);

            // Left Card: Car Selector, Stats & Upgrades (leaves middle of screen open to see live 3D cockpit!)
            var leftCard = MakeAnchoredBox("GarageCard", _menuPanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, -24f), new Vector2(540f, 770f), ColCardBg);
            leftCard.rectTransform.pivot = new Vector2(0f, 0.5f);

            MakeText("GarageHeader", leftCard.transform, "GARAGE & TUNING", 24, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleCenter, new Vector2(0f, -32f), new Vector2(480f, 36f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeButton("BtnPrevCar", leftCard.transform, "<", 30, ColBtnIdle, Color.white,
                new Vector2(0f, 1f), new Vector2(58f, -92f), new Vector2(68f, 56f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.PreviewCarIndex(GameManager.Instance.SelectedCarIndex - 1);
                    RefreshMenuUI();
                });

            _carNameTxt = MakeText("CarName", leftCard.transform, "URBAN S-TURBO", 29, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0f, -92f), new Vector2(330f, 56f), new Vector2(0.5f, 1f));
            _carNameTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeButton("BtnNextCar", leftCard.transform, ">", 30, ColBtnIdle, Color.white,
                new Vector2(1f, 1f), new Vector2(-58f, -92f), new Vector2(68f, 56f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.PreviewCarIndex(GameManager.Instance.SelectedCarIndex + 1);
                    RefreshMenuUI();
                });

            _carLockStatusTxt = MakeText("CarStatus", leftCard.transform, "EQUIPPED", 20, FontStyle.Bold, ColGreen,
                TextAnchor.MiddleCenter, new Vector2(0f, -142f), new Vector2(420f, 30f), new Vector2(0.5f, 1f));
            _carLockStatusTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // 4 Stat Bars
            _statSpeedFill = MakeStatRow(leftCard.transform, "TOP SPEED", -195f, ColCyan);
            _statAccelFill = MakeStatRow(leftCard.transform, "ACCELERATION", -250f, ColGreen);
            _statHandleFill = MakeStatRow(leftCard.transform, "HANDLING", -305f, ColGold);
            _statNitroFill = MakeStatRow(leftCard.transform, "N2O CAPACITY", -360f, new Color(0.65f, 0.42f, 0.98f));

            // Upgrade Buttons
            _btnUpgradeEngine = MakeButton("BtnUpgEngine", leftCard.transform, "UPGRADE ENGINE", 21, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -445f), new Vector2(472f, 58f),
                () => TryUpgrade(UpgradeType.Engine));
            _txtUpgradeEngine = _btnUpgradeEngine.GetComponentInChildren<Text>();

            _btnUpgradeHandle = MakeButton("BtnUpgHandle", leftCard.transform, "UPGRADE HANDLING", 21, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -518f), new Vector2(472f, 58f),
                () => TryUpgrade(UpgradeType.Handling));
            _txtUpgradeHandle = _btnUpgradeHandle.GetComponentInChildren<Text>();

            _btnUpgradeNitro = MakeButton("BtnUpgNitro", leftCard.transform, "UPGRADE NITRO", 21, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -591f), new Vector2(472f, 58f),
                () => TryUpgrade(UpgradeType.Nitro));
            _txtUpgradeNitro = _btnUpgradeNitro.GetComponentInChildren<Text>();

            _btnUnlockCar = MakeButton("BtnUnlockCar", leftCard.transform, "BUY CAR (450 COINS)", 24, ColGold,
                new Color(0.06f, 0.07f, 0.1f), new Vector2(0.5f, 1f), new Vector2(0f, -685f), new Vector2(472f, 66f),
                () =>
                {
                    var car = GameManager.Instance.CurrentCar;
                    if (SaveService.TryUnlockCar(car.carId, car.unlockCost))
                    {
                        GameManager.Instance.Audio.PlayUiClick();
                        GameManager.Instance.PreviewCarIndex(GameManager.Instance.SelectedCarIndex);
                        RefreshMenuUI();
                    }
                });
            _txtUnlockCar = _btnUnlockCar.GetComponentInChildren<Text>();

            // Right Card: Game Mode, Bridge Track, Settings & START RACE
            var rightCard = MakeAnchoredBox("RaceSetupCard", _menuPanel.transform,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, -24f), new Vector2(540f, 770f), ColCardBg);
            rightCard.rectTransform.pivot = new Vector2(1f, 0.5f);

            MakeText("ModeHeader", rightCard.transform, "SELECT RACE MODE", 23, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleCenter, new Vector2(0f, -34f), new Vector2(480f, 34f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            string[] modeLabels = { "TIME ATTACK", "ENDLESS", "TWO-WAY (2X)" };
            for (int m = 0; m < 3; m++)
            {
                int captured = m;
                float xPos = (m - 1) * 160f;
                var b = MakeButton("BtnMode_" + m, rightCard.transform, modeLabels[m], 18, ColBtnIdle, Color.white,
                    new Vector2(0.5f, 1f), new Vector2(xPos, -92f), new Vector2(150f, 58f),
                    () =>
                    {
                        GameManager.Instance.Audio.PlayUiClick();
                        GameManager.Instance.SetGameMode((GameMode)captured);
                        RefreshMenuUI();
                    });
                _modeBtnBgs[m] = b.GetComponent<Image>();
            }

            MakeText("EnvHeader", rightCard.transform, "HIGHWAY ENVIRONMENT", 23, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleCenter, new Vector2(0f, -168f), new Vector2(480f, 34f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeButton("BtnPrevEnv", rightCard.transform, "<", 28, ColBtnIdle, Color.white,
                new Vector2(0f, 1f), new Vector2(58f, -225f), new Vector2(64f, 54f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.SelectEnvironmentIndex(GameManager.Instance.SelectedEnvIndex - 1);
                    RefreshMenuUI();
                });

            _envNameTxt = MakeText("EnvName", rightCard.transform, "SUSPENSION BRIDGE (DAY)", 21, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0f, -225f), new Vector2(335f, 54f), new Vector2(0.5f, 1f));
            _envNameTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeButton("BtnNextEnv", rightCard.transform, ">", 28, ColBtnIdle, Color.white,
                new Vector2(1f, 1f), new Vector2(-58f, -225f), new Vector2(64f, 54f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.SelectEnvironmentIndex(GameManager.Instance.SelectedEnvIndex + 1);
                    RefreshMenuUI();
                });

            _btnUnlockEnv = MakeButton("BtnUnlockEnv", rightCard.transform, "UNLOCK TRACK (300 COINS)", 20, ColGold,
                new Color(0.06f, 0.07f, 0.1f), new Vector2(0.5f, 1f), new Vector2(0f, -288f), new Vector2(472f, 50f),
                () =>
                {
                    var env = GameManager.Instance.CurrentEnv;
                    if (SaveService.TryUnlockEnv(env.envId, env.unlockCost))
                    {
                        GameManager.Instance.Audio.PlayUiClick();
                        GameManager.Instance.SelectEnvironmentIndex(GameManager.Instance.SelectedEnvIndex);
                        RefreshMenuUI();
                    }
                });
            _txtUnlockEnv = _btnUnlockEnv.GetComponentInChildren<Text>();

            // Settings Buttons
            MakeText("OptHeader", rightCard.transform, "SETTINGS & PERFORMANCE", 22, FontStyle.Bold, ColCyan,
                TextAnchor.MiddleCenter, new Vector2(0f, -358f), new Vector2(480f, 32f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var mirBtn = MakeButton("BtnToggleMirrors", rightCard.transform, "LIVE MIRRORS: ON", 20, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -415f), new Vector2(472f, 52f), ToggleMirrors);
            _btnMirrorsTxt = mirBtn.GetComponentInChildren<Text>();

            var tchBtn = MakeButton("BtnToggleTouch", rightCard.transform, "ON-SCREEN PEDALS: ON", 20, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -478f), new Vector2(472f, 52f), ToggleTouchControls);
            _btnTouchPadsTxt = tchBtn.GetComponentInChildren<Text>();

            var tiltBtn = MakeButton("BtnToggleTilt", rightCard.transform, "STEERING: KEYS / TOUCH", 20, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -541f), new Vector2(472f, 52f), ToggleTilt);
            _btnTiltTxt = tiltBtn.GetComponentInChildren<Text>();

            var startBtn = MakeButton("BtnStartRace", rightCard.transform, "RACE NOW   >>", 34, ColGreen, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -668f), new Vector2(472f, 96f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.StartRace();
                });
            _btnStartRaceTxt = startBtn.GetComponentInChildren<Text>();
        }

        // ==================== 3. PAUSE, RESULT & AD MODALS ====================
        private void BuildPausePanel(Transform root)
        {
            _pausePanel = MakePanel("PauseModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.03f, 0.06f, 0.78f)).gameObject;

            var box = MakeAnchoredBox("PauseCard", _pausePanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f), ColCardBg);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeText("PauseTitle", box.transform, "RACE PAUSED", 38, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0f, -52f), new Vector2(460f, 54f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeButton("BtnResume", box.transform, "RESUME RACE", 26, ColGreen, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(420f, 64f),
                () => { GameManager.Instance.Audio.PlayUiClick(); GameManager.Instance.ResumeGame(); });

            MakeButton("BtnRestart", box.transform, "RESTART", 24, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(420f, 58f),
                () => { GameManager.Instance.Audio.PlayUiClick(); GameManager.Instance.StartRace(); });

            var pm = MakeButton("BtnPauseMirrors", box.transform, "LIVE MIRRORS: ON", 21, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -292f), new Vector2(420f, 54f), ToggleMirrors);
            _pauseMirrorsTxt = pm.GetComponentInChildren<Text>();

            var pt = MakeButton("BtnPauseTouch", box.transform, "ON-SCREEN PEDALS: ON", 21, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(420f, 54f), ToggleTouchControls);
            _pauseTouchTxt = pt.GetComponentInChildren<Text>();

            MakeButton("BtnQuitMenu", box.transform, "GARAGE / MAIN MENU", 23, ColRed, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(420f, 60f),
                () => { GameManager.Instance.Audio.PlayUiClick(); GameManager.Instance.ReturnToMenu(); });
        }

        private void BuildResultPanel(Transform root)
        {
            _resultPanel = MakePanel("ResultModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.03f, 0.06f, 0.82f)).gameObject;

            var box = MakeAnchoredBox("ResultCard", _resultPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 580f), ColCardBg);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _resTitleTxt = MakeText("ResultTitle", box.transform, "TIME UP!", 44, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0f, -56f), new Vector2(560f, 62f), new Vector2(0.5f, 1f));
            _resTitleTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _resStatsTxt = MakeText("ResultStats", box.transform, "", 26, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0f, -185f), new Vector2(540f, 155f), new Vector2(0.5f, 1f));
            _resStatsTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _resCoinsTxt = MakeText("ResultCoins", box.transform, "+50 COINS EARNED", 32, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0f, -305f), new Vector2(540f, 50f), new Vector2(0.5f, 1f));
            _resCoinsTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _btnDoubleCoinsAd = MakeButton("BtnDoubleCoins", box.transform, "WATCH AD  (2X COINS!)", 25, ColGold,
                new Color(0.06f, 0.07f, 0.1f), new Vector2(0.5f, 1f), new Vector2(0f, -385f), new Vector2(490f, 64f),
                () =>
                {
                    GameManager.Instance.Audio.PlayUiClick();
                    GameManager.Instance.WatchAdForDoubleCoins(PopulateResultUI);
                });

            MakeButton("BtnRaceAgain", box.transform, "RACE AGAIN", 27, ColGreen, Color.white,
                new Vector2(0.5f, 1f), new Vector2(-128f, -485f), new Vector2(235f, 70f),
                () => { GameManager.Instance.Audio.PlayUiClick(); GameManager.Instance.StartRace(); });

            MakeButton("BtnBackGarage", box.transform, "GARAGE", 27, ColBtnIdle, Color.white,
                new Vector2(0.5f, 1f), new Vector2(128f, -485f), new Vector2(235f, 70f),
                () => { GameManager.Instance.Audio.PlayUiClick(); GameManager.Instance.ReturnToMenu(); });
        }

        private void BuildAdModal(Transform root)
        {
            _adModal = MakePanel("RewardedAdPreview", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.04f, 0.92f)).gameObject;

            var box = MakeAnchoredBox("AdBox", _adModal.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 220f), ColCardBg);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MakeText("AdTitle", box.transform, "SPONSORED REWARDED AD (MVP MOCK)", 25, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0f, -65f), new Vector2(520f, 44f), new Vector2(0.5f, 1f))
                .rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var barBg = MakeAnchoredBox("AdBarBg", box.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(460f, 26f),
                new Color(1f, 1f, 1f, 0.16f));
            barBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _adProgressFill = MakeAnchoredBox("AdBarFill", barBg.transform,
                new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, ColCyan);
            _adProgressFill.type = Image.Type.Filled;
            _adProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _adModal.SetActive(false);
        }

        // ==================== 4. LIVE UPDATES & EVENTS ====================
        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // Ad modal progress
            bool adActive = gm.Ads != null && gm.Ads.IsShowingAd;
            if (_adModal.activeSelf != adActive) _adModal.SetActive(adActive);
            if (adActive && _adProgressFill != null)
                _adProgressFill.fillAmount = 1f - gm.Ads.RemainingAdProgress01;

            // Crash flash decay
            if (_crashFlashAlpha > 0f)
            {
                _crashFlashAlpha = Mathf.MoveTowards(_crashFlashAlpha, 0f, Time.unscaledDeltaTime * 1.4f);
                _crashFlashOverlay.color = new Color(1f, 0.18f, 0.14f, _crashFlashAlpha);
            }

            // Nitro screen-edge glow
            bool nitroOn = GameManager.State == GameState.Playing && gm.Player != null && gm.Player.NitroActive;
            float targetNitroAlpha = nitroOn ? (0.14f + Mathf.Sin(Time.time * 18f) * 0.04f) : 0f;
            Color nc = _nitroEdgeOverlay.color;
            nc.a = Mathf.Lerp(nc.a, targetNitroAlpha, Time.unscaledDeltaTime * 10f);
            _nitroEdgeOverlay.color = nc;

            if (GameManager.State == GameState.Playing && gm.Scoring != null)
            {
                // Update 10-segment KM progress bar (Red/White segments matching reference video!)
                int litSegments = Mathf.Clamp(Mathf.FloorToInt(gm.Scoring.CurrentKmProgress01 * 10f), 0, 10);
                for (int i = 0; i < 10; i++)
                {
                    if (i < litSegments)
                        _kmSegments[i].color = (i % 2 == 0) ? ColRed : Color.white;
                    else
                        _kmSegments[i].color = new Color(1f, 1f, 1f, 0.18f);
                }

                // Wrong-way / Combo badge
                if (gm.Scoring.IsWrongWayLane && gm.Scoring.CurrentCombo > 1)
                    _hudBonusBadgeTxt.text = $"WRONG WAY 2X  |  COMBO x{gm.Scoring.CurrentCombo}";
                else if (gm.Scoring.IsWrongWayLane)
                    _hudBonusBadgeTxt.text = "WRONG WAY 2X POINTS!";
                else if (gm.Scoring.CurrentCombo > 1)
                    _hudBonusBadgeTxt.text = $"NEAR-MISS COMBO x{gm.Scoring.CurrentCombo}";
                else if (_hudBonusBadgeTxt.text.Length > 0)
                    _hudBonusBadgeTxt.text = "";
            }

            // Center floating banner timer
            if (_bannerTimer > 0f && GameManager.State == GameState.Playing)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f) _centerBannerTxt.text = "";
            }
        }

        private void OnStateChanged(GameState st)
        {
            var gm = GameManager.Instance;
            _menuPanel.SetActive(st == GameState.Menu);
            _hudPanel.SetActive(st == GameState.Countdown || st == GameState.Playing || st == GameState.Crashed || st == GameState.TimeUp);
            _pausePanel.SetActive(st == GameState.Paused);
            _resultPanel.SetActive(st == GameState.Result);

            if (_touchControlsRoot != null)
                _touchControlsRoot.SetActive(SaveService.Data.showTouchControls);

            if (st == GameState.Menu)
            {
                RefreshMenuUI();
            }
            else if (st == GameState.Countdown && gm != null)
            {
                _centerBannerTxt.color = ColGold;
                _centerBannerTxt.text = gm.CountdownDigit > 0 ? gm.CountdownDigit.ToString() : "GO!";
                _hudLastKmTxt.text = "LAST KM  --.--";
                if (GameManager.CurrentMode != GameMode.TimeAttack)
                {
                    _hudTimerTxt.color = ColCyan;
                    _hudTimerTxt.text = GameManager.CurrentMode == GameMode.TwoWay ? "TWO-WAY" : "ENDLESS";
                }
            }
            else if (st == GameState.Playing)
            {
                ShowBanner("GO!", ColGreen, 0.65f);
            }
            else if (st == GameState.Crashed)
            {
                ShowBanner("CRASHED!", ColRed, 2.0f);
            }
            else if (st == GameState.TimeUp)
            {
                ShowBanner("TIME UP!", ColGold, 2.0f);
            }
            else if (st == GameState.Result)
            {
                PopulateResultUI();
            }
        }

        private void PopulateResultUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            _resTitleTxt.text = gm.LastRunWasCrash ? "CRASHED!" : "TIME UP!";
            _resTitleTxt.color = gm.LastRunWasCrash ? ColRed : ColGold;

            _resStatsTxt.text =
                $"SCORE:  {gm.Scoring.Score}\n" +
                $"DISTANCE:  {gm.Road.DistanceKm:0.00} KM\n" +
                $"NEAR MISSES:  {gm.Scoring.NearMissCount}\n" +
                $"BEST SCORE:  {SaveService.Data.bestScore}";

            int shownCoins = gm.LastRunCoinsDoubled ? gm.LastRunCoinsEarned * 2 : gm.LastRunCoinsEarned;
            _resCoinsTxt.text = gm.LastRunCoinsDoubled
                ? $"+{shownCoins} COINS (2X BONUS APPLIED!)"
                : $"+{shownCoins} COINS EARNED";
            _btnDoubleCoinsAd.gameObject.SetActive(!gm.LastRunCoinsDoubled);
        }

        public void RefreshMenuUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || _menuCoinsTxt == null) return;

            _menuCoinsTxt.text = $"COINS: {SaveService.Data.coins}";
            _menuBestTxt.text = $"BEST: {SaveService.Data.bestScore} PTS  |  {SaveService.Data.bestDistanceKm:0.00} KM";

            CarConfig car = gm.CurrentCar;
            bool carOwned = SaveService.IsCarOwned(car.carId);
            _carNameTxt.text = car.displayName;
            _carLockStatusTxt.text = carOwned ? "OWNED & EQUIPPED" : $"LOCKED  ({car.unlockCost} COINS)";
            _carLockStatusTxt.color = carOwned ? ColGreen : ColGold;

            int engLvl = SaveService.GetUpgradeLevel(car.carId, UpgradeType.Engine);
            int hndLvl = SaveService.GetUpgradeLevel(car.carId, UpgradeType.Handling);
            int nitLvl = SaveService.GetUpgradeLevel(car.carId, UpgradeType.Nitro);

            _statSpeedFill.fillAmount = Mathf.Clamp01(car.GetEffectiveMaxSpeed(engLvl) / 280f);
            _statAccelFill.fillAmount = Mathf.Clamp01(car.GetEffectiveAccel(engLvl) / 24f);
            _statHandleFill.fillAmount = Mathf.Clamp01(car.GetEffectiveSteerSpeed(hndLvl) / 15f);
            _statNitroFill.fillAmount = Mathf.Clamp01(car.GetEffectiveNitroMax(nitLvl) / 240f);

            _btnUpgradeEngine.gameObject.SetActive(carOwned);
            _btnUpgradeHandle.gameObject.SetActive(carOwned);
            _btnUpgradeNitro.gameObject.SetActive(carOwned);
            _btnUnlockCar.gameObject.SetActive(!carOwned);

            if (carOwned)
            {
                FormatUpgradeBtn(_txtUpgradeEngine, "ENGINE", engLvl);
                FormatUpgradeBtn(_txtUpgradeHandle, "HANDLING", hndLvl);
                FormatUpgradeBtn(_txtUpgradeNitro, "N2O TANK", nitLvl);
            }
            else
            {
                _txtUnlockCar.text = $"UNLOCK CAR  ({car.unlockCost} COINS)";
            }

            // Mode highlight
            for (int m = 0; m < 3; m++)
                _modeBtnBgs[m].color = ((int)GameManager.CurrentMode == m) ? ColCyan : ColBtnIdle;

            // Environment
            EnvironmentConfig env = gm.CurrentEnv;
            bool envOwned = SaveService.IsEnvOwned(env.envId);
            _envNameTxt.text = env.displayName;
            _btnUnlockEnv.gameObject.SetActive(!envOwned);
            if (!envOwned) _txtUnlockEnv.text = $"UNLOCK TRACK  ({env.unlockCost} COINS)";

            // Settings labels
            string mirLabel = SaveService.Data.mirrorsEnabled ? "LIVE MIRRORS: ON" : "LIVE MIRRORS: OFF (FAST)";
            string tchLabel = SaveService.Data.showTouchControls ? "ON-SCREEN PEDALS: ON" : "ON-SCREEN PEDALS: OFF";
            _btnMirrorsTxt.text = mirLabel;
            _btnTouchPadsTxt.text = tchLabel;
            if (_pauseMirrorsTxt != null) _pauseMirrorsTxt.text = mirLabel;
            if (_pauseTouchTxt != null) _pauseTouchTxt.text = tchLabel;
            _btnTiltTxt.text = SaveService.Data.useTilt ? "STEERING: TILT + KEYS" : "STEERING: KEYS / TOUCH";

            _btnStartRaceTxt.text = (carOwned && envOwned) ? "RACE NOW   >>" : "RACE (AUTO-EQUIP OWNED)";
        }

        private static void FormatUpgradeBtn(Text txt, string label, int level)
        {
            if (level >= SaveService.MaxUpgradeLevel)
                txt.text = $"{label}  [MAX LV.{level}]";
            else
                txt.text = $"{label}  LV.{level} -> LV.{level + 1}   ({SaveService.GetUpgradeCost(level)} COINS)";
        }

        private void TryUpgrade(UpgradeType type)
        {
            var car = GameManager.Instance.CurrentCar;
            if (SaveService.TryUpgradeCar(car.carId, type))
            {
                GameManager.Instance.Audio.PlayUiClick();
                GameManager.Instance.Player.ApplyCarConfig(car);
                RefreshMenuUI();
            }
        }

        private void ToggleMirrors()
        {
            GameManager.Instance.Audio.PlayUiClick();
            SaveService.Data.mirrorsEnabled = !SaveService.Data.mirrorsEnabled;
            SaveService.Save();
            GameManager.Instance.Player.RefreshMirrorSetting();
            RefreshMenuUI();
        }

        private void ToggleTouchControls()
        {
            GameManager.Instance.Audio.PlayUiClick();
            SaveService.Data.showTouchControls = !SaveService.Data.showTouchControls;
            SaveService.Save();
            if (_touchControlsRoot != null)
                _touchControlsRoot.SetActive(SaveService.Data.showTouchControls);
            RefreshMenuUI();
        }

        private void ToggleTilt()
        {
            GameManager.Instance.Audio.PlayUiClick();
            SaveService.Data.useTilt = !SaveService.Data.useTilt;
            SaveService.Save();
            RefreshMenuUI();
        }

        private void OnScoreChanged(int score)
        {
            if (score == _lastScore || _hudScoreTxt == null) return;
            _lastScore = score;
            _hudScoreTxt.text = $"SCORE   {score}";
        }

        private void OnDistanceChanged(float km)
        {
            int h = Mathf.RoundToInt(km * 100f);
            if (h == _lastDistHundredths || _hudDistTxt == null) return;
            _lastDistHundredths = h;
            _hudDistTxt.text = $"DIST    {km:00.00} KM";
        }

        private void OnTimeChanged(float sec)
        {
            if (GameManager.CurrentMode != GameMode.TimeAttack || _hudTimerTxt == null) return;
            int tenths = Mathf.RoundToInt(sec * 10f);
            if (tenths == _lastTimeTenths) return;
            _lastTimeTenths = tenths;

            int mins = Mathf.FloorToInt(sec / 60f);
            float rem = sec - mins * 60f;
            _hudTimerTxt.text = $"{mins}:{rem:00.0}";
            _hudTimerTxt.color = sec < 10f ? ColRed : Color.white;
        }

        private void OnCheckpoint(int kmCount, float lastKmSec, float bonusSec)
        {
            if (_hudLastKmTxt != null)
            {
                int m = Mathf.FloorToInt(lastKmSec / 60f);
                float s = lastKmSec - m * 60f;
                _hudLastKmTxt.text = $"LAST KM  {m:00}.{Mathf.RoundToInt(s):00}";
            }
            string msg = bonusSec > 0f
                ? $"{kmCount} KM CHECKPOINT!  +{bonusSec:0}s"
                : $"{kmCount} KM CHECKPOINT!  +50 PTS";
            ShowBanner(msg, ColCyan, 1.5f);
        }

        private void OnSpeedChanged(int gear, float speedKmh)
        {
            if (_hudGearTxt != null && gear != _lastGear)
            {
                _lastGear = gear;
                _hudGearTxt.text = $"S{gear}";
            }
            int sp = Mathf.RoundToInt(speedKmh);
            if (_hudSpeedTxt != null && sp != _lastSpeedInt)
            {
                _lastSpeedInt = sp;
                _hudSpeedTxt.text = $"{sp:000} KMH";
            }
        }

        private void OnNitroChanged(float norm01, bool isActive)
        {
            if (_hudNitroFill != null)
            {
                _hudNitroFill.fillAmount = norm01;
                _hudNitroFill.color = isActive ? ColGold : ColCyan;
            }
        }

        private void OnNearMiss(int pts, int combo)
        {
            string suffix = combo > 1 ? $" (x{combo}!)" : "!";
            ShowBanner($"NEAR MISS +{pts}{suffix}", ColGold, 0.95f);
        }

        private void OnCoinsChanged(int coins)
        {
            if (_menuCoinsTxt != null) _menuCoinsTxt.text = $"COINS: {coins}";
        }

        private void OnCameraModeChanged(CameraViewMode mode)
        {
            if (_txtCamBtn != null) _txtCamBtn.text = $"CAM: {mode.ToString().ToUpper()}";
        }

        private void OnHeadlightsToggled(bool on)
        {
            if (_txtLightBtn != null)
            {
                _txtLightBtn.text = on ? "LIGHTS: ON" : "LIGHTS: OFF";
                _txtLightBtn.color = on ? ColGold : Color.white;
            }
        }

        private void OnCrashed()
        {
            _crashFlashAlpha = 0.65f;
            if (_crashFlashOverlay != null)
                _crashFlashOverlay.color = new Color(1f, 0.18f, 0.14f, _crashFlashAlpha);
        }

        private void ShowBanner(string text, Color col, float duration)
        {
            if (_centerBannerTxt == null) return;
            _centerBannerTxt.text = text;
            _centerBannerTxt.color = col;
            _bannerTimer = duration;
        }

        // ==================== UI BUILDER HELPERS ====================
        private static GameObject MakeContainer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Image MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Image MakeAnchoredBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private Text MakeText(string name, Transform parent, string content, int fontSize, FontStyle style,
            Color color, TextAnchor align, Vector2 anchoredPos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private Button MakeButton(string name, Transform parent, string label, int fontSize,
            Color bgCol, Color textCol, Vector2 anchor, Vector2 anchoredPos, Vector2 size, UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = bgCol;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var txt = MakeText("Label", go.transform, label, fontSize, FontStyle.Bold, textCol,
                TextAnchor.MiddleCenter, Vector2.zero, size, new Vector2(0.5f, 0.5f));
            txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return btn;
        }

        private void MakeHoldButton(string name, Transform parent, string label, int fontSize,
            Color bgCol, Color textCol, Vector2 anchor, Vector2 anchoredPos, Vector2 size, System.Action<bool> onHold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(EventTrigger));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = bgCol;

            var txt = MakeText("Label", go.transform, label, fontSize, FontStyle.Bold, textCol,
                TextAnchor.MiddleCenter, Vector2.zero, size, new Vector2(0.5f, 0.5f));
            txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var trig = go.GetComponent<EventTrigger>();
            AddTrigger(trig, EventTriggerType.PointerDown, () => { img.color = bgCol * 1.35f; onHold(true); });
            AddTrigger(trig, EventTriggerType.PointerUp, () => { img.color = bgCol; onHold(false); });
            AddTrigger(trig, EventTriggerType.PointerExit, () => { img.color = bgCol; onHold(false); });
        }

        private static void AddTrigger(EventTrigger trig, EventTriggerType type, UnityAction action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trig.triggers.Add(entry);
        }

        private Image MakeStatRow(Transform parent, string label, float yOffset, Color fillCol)
        {
            MakeText("Lbl_" + label, parent, label, 18, FontStyle.Bold, new Color(0.82f, 0.86f, 0.93f),
                TextAnchor.MiddleLeft, new Vector2(34f, yOffset), new Vector2(180f, 28f), new Vector2(0f, 1f));

            var bg = MakeAnchoredBox("BarBg_" + label, parent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215f, yOffset - 4f), new Vector2(290f, 20f),
                new Color(1f, 1f, 1f, 0.14f));

            var fill = MakeAnchoredBox("BarFill_" + label, bg.transform,
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(290f, 0f), fillCol);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0.5f;
            return fill;
        }
    }
}

