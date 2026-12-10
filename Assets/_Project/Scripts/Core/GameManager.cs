using System.Collections;
using CockpitRacer.Audio;
using CockpitRacer.Data;
using CockpitRacer.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CockpitRacer.Core
{
    /// <summary>
    /// Top-level race state machine & auto-bootstrapper.
    /// Ensures the full playable 3D cockpit bridge racer runs out of the box on first Play click.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static GameState State { get; private set; } = GameState.Menu;
        public static GameMode CurrentMode { get; private set; } = GameMode.TimeAttack;

        [Header("Catalogs")]
        [SerializeField] private CarConfig[] carCatalog;
        [SerializeField] private EnvironmentConfig[] envCatalog;

        public CarConfig[] CarCatalog => carCatalog;
        public EnvironmentConfig[] EnvCatalog => envCatalog;

        public PlayerCarController Player { get; private set; }
        public BridgeRoadScroller Road { get; private set; }
        public TrafficSpawner Traffic { get; private set; }
        public ScoringAndRaceRules Scoring { get; private set; }
        public SteerInputManager InputMgr { get; private set; }
        public ProceduralAudioController Audio { get; private set; }
        public IAdService Ads { get; private set; }

        public int LastRunCoinsEarned { get; private set; }
        public bool LastRunWasCrash { get; private set; }
        public bool LastRunCoinsDoubled { get; private set; }
        public int CountdownDigit { get; private set; }

        private int _selectedCarIndex;
        private int _selectedEnvIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapIfMissing()
        {
            if (FindAnyObjectByType<GameManager>() == null)
            {
                var boot = new GameObject("GameManager_AutoBootstrap");
                boot.AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;

            SaveService.Load();
            Ads = new MockAdService();

            EnsureCatalogs();
            SetupWorldSystems();
            RestoreSavedSelections();
            SetState(GameState.Menu);
        }

        private void EnsureCatalogs()
        {
            if (carCatalog == null || carCatalog.Length == 0 || carCatalog[0] == null)
            {
                carCatalog = new CarConfig[]
                {
                    CarConfig.CreateRuntimePreset(0),
                    CarConfig.CreateRuntimePreset(1),
                    CarConfig.CreateRuntimePreset(2)
                };
            }

            if (envCatalog == null || envCatalog.Length == 0 || envCatalog[0] == null)
            {
                envCatalog = new EnvironmentConfig[]
                {
                    EnvironmentConfig.CreateRuntimePreset(0),
                    EnvironmentConfig.CreateRuntimePreset(1),
                    EnvironmentConfig.CreateRuntimePreset(2)
                };
            }
        }

        private void SetupWorldSystems()
        {
            // Ensure EventSystem with Unity 6 InputSystemUIInputModule
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            // Ensure Main Camera & Directional Sun Light
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            if (mainCam.GetComponent<AudioListener>() == null)
                mainCam.gameObject.AddComponent<AudioListener>();

            Light sunLight = null;
            var lights = FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { sunLight = lights[i]; break; }
            }
            if (sunLight == null)
            {
                var lightGo = new GameObject("Directional Light");
                sunLight = lightGo.AddComponent<Light>();
                sunLight.type = LightType.Directional;
            }

            InputMgr = GetOrAddChild<SteerInputManager>("SteerInputManager");
            Player = GetOrAddChild<PlayerCarController>("PlayerCar");
            Road = GetOrAddChild<BridgeRoadScroller>("BridgeEnvironment");
            Traffic = GetOrAddChild<TrafficSpawner>("TrafficSpawner");
            Scoring = GetOrAddChild<ScoringAndRaceRules>("ScoringAndRules");
            Audio = GetOrAddChild<ProceduralAudioController>("AudioController");

            Player.Initialize(InputMgr, mainCam);
            Road.Initialize(Player, mainCam, sunLight);
            Traffic.Initialize(Player, Road);
            Scoring.Initialize(Player, Road, Traffic);
            Audio.Initialize(Player);

            InputMgr.CameraSwitchPressed += () =>
            {
                if (State == GameState.Playing || State == GameState.Countdown || State == GameState.Menu)
                    Player.CycleCameraMode();
            };
            InputMgr.HeadlightTogglePressed += () => Player.ToggleHeadlights();
            InputMgr.PauseTogglePressed += TogglePause;

            // Ensure UI Controller exists
            if (FindAnyObjectByType<UI.GameUIController>() == null)
            {
                var uiGo = new GameObject("GameUI");
                uiGo.AddComponent<UI.GameUIController>();
            }
        }

        private T GetOrAddChild<T>(string childName) where T : Component
        {
            T existing = FindAnyObjectByType<T>();
            if (existing != null) return existing;
            var go = new GameObject(childName);
            return go.AddComponent<T>();
        }

        private void RestoreSavedSelections()
        {
            CurrentMode = (GameMode)Mathf.Clamp(SaveService.Data.selectedMode, 0, 2);

            _selectedCarIndex = 0;
            for (int i = 0; i < carCatalog.Length; i++)
            {
                if (carCatalog[i].carId == SaveService.Data.selectedCarId)
                {
                    _selectedCarIndex = i;
                    break;
                }
            }

            _selectedEnvIndex = 0;
            for (int i = 0; i < envCatalog.Length; i++)
            {
                if (envCatalog[i].envId == SaveService.Data.selectedEnvId)
                {
                    _selectedEnvIndex = i;
                    break;
                }
            }

            Player.ApplyCarConfig(carCatalog[_selectedCarIndex]);
            Road.ApplyEnvironment(envCatalog[_selectedEnvIndex]);
        }

        public int SelectedCarIndex => _selectedCarIndex;
        public int SelectedEnvIndex => _selectedEnvIndex;
        public CarConfig CurrentCar => carCatalog[_selectedCarIndex];
        public EnvironmentConfig CurrentEnv => envCatalog[_selectedEnvIndex];

        public void PreviewCarIndex(int index)
        {
            _selectedCarIndex = (index + carCatalog.Length) % carCatalog.Length;
            var cfg = carCatalog[_selectedCarIndex];
            if (SaveService.IsCarOwned(cfg.carId))
            {
                SaveService.Data.selectedCarId = cfg.carId;
                SaveService.Save();
            }
            Player.ApplyCarConfig(cfg);
        }

        public void SelectEnvironmentIndex(int index)
        {
            _selectedEnvIndex = (index + envCatalog.Length) % envCatalog.Length;
            var env = envCatalog[_selectedEnvIndex];
            if (SaveService.IsEnvOwned(env.envId))
            {
                SaveService.Data.selectedEnvId = env.envId;
                SaveService.Save();
            }
            Road.ApplyEnvironment(env);
        }

        public void SetGameMode(GameMode mode)
        {
            CurrentMode = mode;
            SaveService.Data.selectedMode = (int)mode;
            SaveService.Save();
            Traffic.ResetAndSeed();
        }

        public void StartRace()
        {
            // Fall back to owned car/env if previewing locked item
            if (!SaveService.IsCarOwned(CurrentCar.carId))
            {
                for (int i = 0; i < carCatalog.Length; i++)
                    if (SaveService.IsCarOwned(carCatalog[i].carId)) { PreviewCarIndex(i); break; }
            }
            if (!SaveService.IsEnvOwned(CurrentEnv.envId))
            {
                for (int i = 0; i < envCatalog.Length; i++)
                    if (SaveService.IsEnvOwned(envCatalog[i].envId)) { SelectEnvironmentIndex(i); break; }
            }

            StopAllCoroutines();
            Time.timeScale = 1f;
            InputMgr.ResetTouches();
            Road.ResetDistance();
            Scoring.ResetRun();
            Player.ApplyCarConfig(CurrentCar);
            Player.ResetForRace(idlePreview: false);
            Road.ApplyEnvironment(CurrentEnv);
            Traffic.ResetAndSeed();

            StartCoroutine(CountdownRoutine());
        }

        private IEnumerator CountdownRoutine()
        {
            SetState(GameState.Countdown);
            for (int c = 3; c >= 1; c--)
            {
                CountdownDigit = c;
                Audio.PlayCountdownBeep(isGo: false);
                GameEvents.RaiseState(GameState.Countdown);
                yield return new WaitForSeconds(0.72f);
            }
            CountdownDigit = 0;
            Audio.PlayCountdownBeep(isGo: true);
            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (Ads != null && Ads.IsShowingAd) return;
            if (State == GameState.Playing) PauseGame();
            else if (State == GameState.Paused) ResumeGame();
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            InputMgr.ResetTouches();
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void ReturnToMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            InputMgr.ResetTouches();
            Player.ResetForRace(idlePreview: true);
            Traffic.ResetAndSeed();
            SetState(GameState.Menu);
        }

        public void TriggerCrash()
        {
            if (State != GameState.Playing) return;
            LastRunWasCrash = true;
            Player.ShowCrashDamage(true);
            Player.AddCameraTrauma(1.0f);
            GameEvents.RaiseCrash();
            StartCoroutine(EndSequenceRoutine(GameState.Crashed, slowMo: true));
        }

        public void TriggerTimeUp()
        {
            if (State != GameState.Playing) return;
            LastRunWasCrash = false;
            StartCoroutine(EndSequenceRoutine(GameState.TimeUp, slowMo: false));
        }

        private IEnumerator EndSequenceRoutine(GameState interState, bool slowMo)
        {
            SetState(interState);
            InputMgr.ResetTouches();

            if (slowMo)
            {
                Time.timeScale = 0.28f;
                yield return new WaitForSecondsRealtime(1.05f);
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.65f);
            }

            Time.timeScale = 1f;
            int distCoins = Mathf.RoundToInt(Road.DistanceKm * 45f);
            int scoreCoins = Scoring.Score / 8;
            int nearCoins = Scoring.NearMissCount * 6;
            LastRunCoinsEarned = Mathf.Max(15, distCoins + scoreCoins + nearCoins);
            LastRunCoinsDoubled = false;

            SaveService.AddCoins(LastRunCoinsEarned);
            SaveService.RecordRunStats(Scoring.Score, Road.DistanceKm);
            SetState(GameState.Result);
        }

        public void WatchAdForNitro()
        {
            if (State != GameState.Playing || Ads == null || !Ads.IsRewardedReady) return;
            Time.timeScale = 0f;
            InputMgr.ResetTouches();
            Ads.ShowRewarded(this,
                onRewarded: () =>
                {
                    Player.RefillFullNitro();
                    if (State == GameState.Playing) Time.timeScale = 1f;
                },
                onFailed: () =>
                {
                    if (State == GameState.Playing) Time.timeScale = 1f;
                });
        }

        public void WatchAdForDoubleCoins(System.Action onDone)
        {
            if (State != GameState.Result || LastRunCoinsDoubled || Ads == null || !Ads.IsRewardedReady) return;
            Ads.ShowRewarded(this,
                onRewarded: () =>
                {
                    LastRunCoinsDoubled = true;
                    SaveService.AddCoins(LastRunCoinsEarned);
                    onDone?.Invoke();
                });
        }

        private void SetState(GameState next)
        {
            State = next;
            GameEvents.RaiseState(next);
        }
    }
}

