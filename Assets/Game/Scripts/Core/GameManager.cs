using System;
using System.Collections.Generic;
using SheruBhai.Audio;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using SheruBhai.Player;
using SheruBhai.SaveSystem;
using SheruBhai.UI;
using SheruBhai.Vehicle;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SheruBhai.Core
{
    public enum GameState { MainMenu, Playing, Paused, Loading }

    [DefaultExecutionOrder(-1000)]
    public sealed class GameManager : MonoBehaviour
    {
        // The only global entry point. Services receive explicit dependencies.
        public static GameManager Instance { get; private set; }
        public bool IsInitialized { get; private set; }
        public GameState State => States.State;
        public event Action<GameState> StateChanged;
        public FoundationSettings Settings { get; private set; }
        public GameSettings UserSettings { get; private set; }
        public SceneManagerController Scenes { get; private set; }
        public GameStateController States { get; private set; }
        public PlayerManager Players { get; private set; }
        public InputManager Input { get; private set; }
        public AudioManager Audio { get; private set; }
        public UIManager UI { get; private set; }
        public SaveManager Saves { get; private set; }
        public MissionManager Missions { get; private set; }
        public ProgressionManager Progression { get; private set; }
        public EconomyManager Economy { get; private set; }
        public WorldManager World { get; private set; }
        public PlayerNeeds Needs { get; private set; }
        public PerformanceMonitor Performance { get; private set; }
        private bool hasSession;
        private SaveData pendingLoadData;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrap()
        {
            if (Instance == null) new GameObject("Sheru Bhai Systems").AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            try
            {
                Settings = Resources.Load<FoundationSettings>("FoundationSettings");
                if (Settings == null) throw new InvalidOperationException("Missing Resources/FoundationSettings asset.");
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = Settings.targetFrameRate;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                Scenes = new SceneManagerController(Settings);
                Players = new PlayerManager();
                Players.Changed += OnPlayerRegistered;
                Input = new InputManager();
                gameObject.AddComponent<InputFrameEnd>().Bind(Input);
                Economy = new EconomyManager(Settings.startingMoney);
                Missions = new MissionManager(Economy);
                foreach (var mission in Resources.LoadAll<MissionDefinition>("Missions")) Missions.Register(mission);
                Progression = new ProgressionManager(Missions, Economy);
                World = new WorldManager(Settings.startingHour, Settings.dayLengthMinutes);
                Needs = new PlayerNeeds(Resources.Load<LifeSimulationSettings>("LifeSimulationSettings"));
                Performance = new PerformanceMonitor();
                Saves = new SaveManager(Application.persistentDataPath);
                Audio = new AudioManager(transform, Settings.masterVolume);
                UserSettings = new GameSettings();
                UserSettings.Load(Settings.masterVolume);
                UserSettings.ApplyAll(Audio, Input);
                States = new GameStateController(Input, Audio);
                States.Changed += state => StateChanged?.Invoke(state);
                UI = new UIManager(this, transform);
                IsInitialized = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
                string activeScene = SceneManager.GetActiveScene().name;
                hasSession = IsPlayableScene(activeScene);
                States.Set(hasSession ? GameState.Playing : GameState.MainMenu);
                Debug.Log("[Sheru Bhai] All foundation systems initialized.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                enabled = false;
                Destroy(gameObject);
            }
        }

        // Called by GameBootstrap when the Bootstrap scene becomes active.
        public void BootInitial()
        {
            if (!IsInitialized || Scenes.IsLoading) return;
            StartCoroutine(Scenes.Load(Settings.mainMenuScene));
        }

        private bool IsPlayableScene(string scene) => scene == Settings.worldScene || scene == "TestArea";

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Scenes.LoadingSceneName)
            {
                States.Set(GameState.Loading);
                return;
            }
            if (scene.name == Settings.mainMenuScene) States.Set(GameState.MainMenu);
            else if (IsPlayableScene(scene.name))
            {
                hasSession = true;
                States.Set(GameState.Playing);
                UserSettings?.ApplySceneGraphics();
            }
        }

        private void OnPlayerRegistered(Transform actor)
        {
            if (actor == null || pendingLoadData == null) return;
            var data = pendingLoadData;
            pendingLoadData = null;
            ApplySceneSaveState(data, actor);
        }

        private void Update()
        {
            if (!IsInitialized) return;
            Performance?.RecordFrame(Time.unscaledDeltaTime);
            if (Input.PausePressed && !Scenes.IsLoading)
            {
                if (UI.IsOverlayOpen) UI.CloseOverlays();
                else TogglePause();
            }
            if (State == GameState.Playing)
            {
                float previousHour = World.Hour;
                World.Tick(Time.unscaledDeltaTime);
                float deltaHours = World.Hour >= previousHour ? World.Hour - previousHour : (24f - previousHour) + World.Hour;
                var motor = Players.Current != null ? Players.Current.GetComponent<PlayerMotor>() : null;
                Needs.Tick(deltaHours, motor != null && motor.IsSprinting, Time.deltaTime);
                Missions.Tick(deltaHours, Needs);
            }
            UI.Tick();
        }

        public void SetState(GameState next) => States.Set(next);

        public void TogglePause()
        {
            if (Scenes.IsLoading || State == GameState.Loading) return;
            States.TogglePause();
        }

        public bool HasSave() => Saves != null && Saves.HasValidSave();

        public void NewGame() => NewGame(false);

        public void NewGame(bool clearExistingSave)
        {
            if (Scenes.IsLoading || State == GameState.Loading) return;
            pendingLoadData = null;
            if (clearExistingSave) Saves.DeleteSave();
            Economy.Restore(Settings.startingMoney, 0, 0);
            Missions.Restore(new List<MissionProgress>());
            World.Restore(Settings.startingHour);
            Needs.Reset();
            hasSession = true;
            StartCoroutine(Scenes.Load(Settings.worldScene));
        }

        public void ContinueGame() => LoadGame();

        public bool LoadGame()
        {
            if (Scenes.IsLoading || State == GameState.Loading) return false;
            if (!Saves.TryLoad(out var data, out var error))
            {
                UI.ShowMessage("Load failed: " + error);
                return false;
            }
            ApplyCoreSaveState(data);
            hasSession = true;

            if (IsPlayableScene(SceneManager.GetActiveScene().name) && Players.Current != null)
            {
                pendingLoadData = null;
                ApplySceneSaveState(data, Players.Current);
                if (State == GameState.Paused) States.Set(GameState.Playing);
                UI.ShowMessage(error != null ? error : "Saved progress loaded.");
                return true;
            }

            pendingLoadData = data;
            StartCoroutine(Scenes.Load(Settings.worldScene));
            if (error != null) UI.ShowMessage(error);
            return true;
        }

        public SaveData CaptureSaveData()
        {
            var data = new SaveData
            {
                version = 1,
                balance = Economy.Balance,
                totalEarned = Economy.TotalEarned,
                totalSpent = Economy.TotalSpent,
                hour = World.Hour,
                volume = Audio.MasterVolume,
                energy = Needs.Energy,
                hunger = Needs.Hunger,
                thirst = Needs.Thirst,
                trackedMissionId = Missions.TrackedMissionId,
                savedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                missions = Missions.Capture(),
                inventory = new List<InventorySlotData>()
            };

            if (Players.Current != null)
            {
                var bike = Players.ActiveVehicle as MotorcycleController;
                Transform posSource = bike != null ? bike.transform : Players.Current;
                data.hasPlayerTransform = true;
                data.playerPosition = posSource.position + (bike != null ? Vector3.up * 0.25f : Vector3.zero);
                data.playerYaw = Mathf.Repeat(posSource.eulerAngles.y, 360f);

                var inv = Players.Current.GetComponent<PlayerInventory>();
                if (inv != null) data.inventory = inv.Capture();
            }

            var worldBike = FindFirstObjectByType<MotorcycleController>();
            if (worldBike != null)
            {
                data.hasBikeTransform = true;
                data.bikePosition = worldBike.transform.position;
                data.bikeYaw = Mathf.Repeat(worldBike.transform.eulerAngles.y, 360f);
            }

            return data;
        }

        public bool SaveGame()
        {
            if (!hasSession || Scenes.IsLoading) return false;
            bool ok = Saves.Save(CaptureSaveData(), out var error);
            UI.ShowMessage(ok ? "Progress saved cleanly." : "Save failed: " + error);
            UI.RefreshMenuSaveState();
            return ok;
        }

        public void ReturnToMenu()
        {
            if (Scenes.IsLoading) return;
            SaveGame();
            StartCoroutine(Scenes.Load(Settings.mainMenuScene));
        }

        public void ExitApplication()
        {
            if (hasSession && State != GameState.MainMenu) SaveGame();
            #if UNITY_EDITOR
            UI?.ShowMessage("Exit is supported in built Android/Desktop builds.");
            #else
            Application.Quit();
            #endif
        }

        private void ApplyCoreSaveState(SaveData data)
        {
            Economy.Restore(data.balance, data.totalEarned, data.totalSpent);
            Missions.Restore(data.missions);
            if (!string.IsNullOrWhiteSpace(data.trackedMissionId))
                Missions.Track(data.trackedMissionId);
            World.Restore(data.hour);
            Needs.Restore(data.energy, data.hunger, data.thirst);
            Audio.SetVolume(data.volume);
        }

        private void ApplySceneSaveState(SaveData data, Transform actor)
        {
            if (actor == null || data == null) return;
            if (Players.ActiveVehicle is MotorcycleController mounted)
                mounted.TryDismount();

            var inv = actor.GetComponent<PlayerInventory>();
            if (inv != null)
            {
                if (data.inventory != null && data.inventory.Count > 0) inv.Restore(data.inventory);
                else inv.Clear();
            }

            if (data.hasBikeTransform)
            {
                var bike = FindFirstObjectByType<MotorcycleController>();
                if (bike != null)
                {
                    var rb = bike.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    bike.transform.SetPositionAndRotation(data.bikePosition, Quaternion.Euler(0f, data.bikeYaw, 0f));
                }
            }

            if (data.hasPlayerTransform)
                Players.Teleport(data.playerPosition, Quaternion.Euler(0f, data.playerYaw, 0f));

            Physics.SyncTransforms();
            var env = FindFirstObjectByType<WorldEnvironment>();
            if (env != null) env.Apply(World.Hour);
            var marker = FindFirstObjectByType<MissionMarkerHost>();
            if (marker != null) marker.RefreshTarget();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!IsInitialized || focused) return;
            Input.ResetMobile();
            if (State == GameState.Playing) States.Set(GameState.Paused);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!IsInitialized || !paused) return;
            if (State == GameState.Playing) States.Set(GameState.Paused);
            SaveGame();
        }

        private void OnApplicationQuit() { if (IsInitialized) SaveGame(); }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Players != null) Players.Changed -= OnPlayerRegistered;
            UI?.Dispose();
            Input?.Dispose();
            Audio?.Dispose();
            IsInitialized = false;
            Time.timeScale = 1f;
            Instance = null;
        }
    }
}
