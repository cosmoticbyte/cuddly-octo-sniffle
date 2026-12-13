using UnityEngine;

namespace ApnaShehar.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused
    }

    /// <summary>
    /// Owns the high-level game state. Deliberately small: individual systems
    /// (missions, economy, save) subscribe to events instead of living here.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameState _initialState = GameState.Playing;

        public GameState State { get; private set; } = GameState.MainMenu;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            SetState(_initialState);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetState(GameState next)
        {
            if (State == next) return;

            State = next;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            EventManager.Publish(GameEvents.GameStateChanged, next);
        }

        public void Pause()
        {
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            SetState(GameState.Playing);
        }

        public void GoToMainMenu()
        {
            SetState(GameState.MainMenu);
        }
    }
}
