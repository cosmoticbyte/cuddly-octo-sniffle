using System;
using SheruBhai.Audio;
using UnityEngine;

namespace SheruBhai.Core
{
    // Owns the game-state machine and the side effects each state implies
    // (time scale, gameplay input, audio pause). Pause management lives here.
    public sealed class GameStateController
    {
        private readonly InputManager input;
        private readonly AudioManager audio;

        public GameState State { get; private set; } = GameState.MainMenu;
        public bool IsPlaying => State == GameState.Playing;
        public bool IsPaused => State == GameState.Paused;
        public bool IsLoading => State == GameState.Loading;
        public event Action<GameState> Changed;

        public GameStateController(InputManager input, AudioManager audio)
        {
            this.input = input ?? throw new ArgumentNullException(nameof(input));
            this.audio = audio ?? throw new ArgumentNullException(nameof(audio));
        }

        public void Set(GameState next)
        {
            State = next;
            Time.timeScale = next == GameState.Paused ? 0f : 1f;
            input.SetGameplayEnabled(next == GameState.Playing);
            audio.SetPaused(next == GameState.Paused);
            Changed?.Invoke(next);
        }

        // Only a live session can pause or resume. Main menu and loading refuse.
        public bool TogglePause()
        {
            if (State == GameState.Playing) { Set(GameState.Paused); return true; }
            if (State == GameState.Paused) { Set(GameState.Playing); return true; }
            return false;
        }
    }
}
