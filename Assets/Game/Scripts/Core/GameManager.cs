using System;
using SheruBhai.Audio;
using SheruBhai.Economy;
using SheruBhai.Mission;
using SheruBhai.Player;
using SheruBhai.SaveSystem;
using SheruBhai.UI;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SheruBhai.Core
{
    public enum GameState { MainMenu, Playing, Paused }

    [DefaultExecutionOrder(-1000)]
    public sealed class GameManager : MonoBehaviour
    {
        // The only global entry point. Services receive explicit dependencies.
        public static GameManager Instance { get; private set; }
        public bool IsInitialized { get; private set; }
        public GameState State { get; private set; }
        public event Action<GameState> StateChanged;
        public FoundationSettings Settings { get; private set; }
        public SceneManagerController Scenes { get; private set; }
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
        private bool hasSession;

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
                Scenes = new SceneManagerController();
                Players = new PlayerManager();
                Input = new InputManager();
                Input.LookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("CameraSensitivity", 1f), 0.3f, 3f);
                gameObject.AddComponent<InputFrameEnd>().Bind(Input);
                Economy = new EconomyManager(Settings.startingMoney);
                Missions = new MissionManager(Economy);
                foreach (var mission in Resources.LoadAll<MissionDefinition>("Missions")) Missions.Register(mission);
                Progression = new ProgressionManager(Missions, Economy);
                World = new WorldManager(Settings.startingHour, Settings.dayLengthMinutes);
                Needs = new PlayerNeeds(Resources.Load<LifeSimulationSettings>("LifeSimulationSettings"));
                Saves = new SaveManager(Application.persistentDataPath);
                Audio = new AudioManager(transform, Settings.masterVolume);
                UI = new UIManager(this, transform);
                IsInitialized = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
                SetState(IsPlayableScene(SceneManager.GetActiveScene().name) ? GameState.Playing : GameState.MainMenu);
                hasSession = State == GameState.Playing;
                Debug.Log("[Sheru Bhai] All 10 foundation systems initialized.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                enabled = false;
                Destroy(gameObject);
            }
        }
        private void Start()
        {
            if (!IsInitialized) return;
            if (SceneManager.GetActiveScene().name == "Bootstrap")
                StartCoroutine(Scenes.Load(Settings.mainMenuScene));
        }
        private bool IsPlayableScene(string scene) => scene == Settings.worldScene || scene == "TestArea";
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Settings.mainMenuScene) SetState(GameState.MainMenu);
            else if (IsPlayableScene(scene.name)) { hasSession = true; SetState(GameState.Playing); }
        }
        private void Update()
        {
            if (!IsInitialized) return;
            if (Input.PausePressed)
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
        public void SetState(GameState next)
        {
            State = next;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            Input.SetGameplayEnabled(next == GameState.Playing);
            Audio.SetPaused(next == GameState.Paused);
            StateChanged?.Invoke(next);
        }
        public void TogglePause()
        {
            if (Scenes.IsLoading || State == GameState.MainMenu) return;
            SetState(State == GameState.Paused ? GameState.Playing : GameState.Paused);
        }
        public void NewGame()
        {
            if (Scenes.IsLoading) return;
            Economy.Restore(Settings.startingMoney);
            Missions.Restore(new System.Collections.Generic.List<MissionProgress>());
            World.Restore(Settings.startingHour);
            Needs.Reset();
            hasSession = true;
            StartCoroutine(Scenes.Load(Settings.worldScene));
        }
        public void ContinueGame()
        {
            if (Scenes.IsLoading) return;
            if (!Saves.TryLoad(out var data, out var error)) { UI.ShowMessage(error); return; }
            Economy.Restore(data.balance, data.totalEarned, data.totalSpent);
            Missions.Restore(data.missions);
            World.Restore(data.hour);
            Needs.Restore(data.energy, data.hunger, data.thirst);
            Audio.SetVolume(data.volume);
            hasSession = true;
            StartCoroutine(Scenes.Load(Settings.worldScene));
            if (error != null) UI.ShowMessage(error);
        }
        public bool SaveGame()
        {
            if (!hasSession || Scenes.IsLoading) return false;
            bool ok = Saves.Save(new SaveData { balance = Economy.Balance, totalEarned = Economy.TotalEarned,
                totalSpent = Economy.TotalSpent, hour = World.Hour,
                volume = Audio.MasterVolume, energy = Needs.Energy, hunger = Needs.Hunger, thirst = Needs.Thirst,
                missions = Missions.Capture() }, out var error);
            UI.ShowMessage(ok ? "Foundation progress saved." : "Save failed: " + error);
            return ok;
        }
        public void ReturnToMenu()
        {
            if (Scenes.IsLoading) return;
            SaveGame();
            StartCoroutine(Scenes.Load(Settings.mainMenuScene));
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!IsInitialized || focused) return;
            Input.ResetMobile();
            if (State == GameState.Playing) SetState(GameState.Paused);
        }
        private void OnApplicationPause(bool paused)
        {
            if (!IsInitialized || !paused) return;
            if (State == GameState.Playing) SetState(GameState.Paused);
            SaveGame();
        }
        private void OnApplicationQuit() { if (IsInitialized) SaveGame(); }
        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            UI?.Dispose();
            Input?.Dispose();
            Audio?.Dispose();
            IsInitialized = false;
            Time.timeScale = 1f;
            Instance = null;
        }
    }
}
