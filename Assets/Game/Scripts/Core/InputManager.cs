using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SheruBhai.Core
{
    public sealed class InputManager : IDisposable
    {
        private readonly InputActionMap gameplay = new InputActionMap("Gameplay");
        private readonly InputActionMap system = new InputActionMap("System");
        private readonly InputAction move, look, jump, interact, run, pause;
        private Vector2 mobileMove, mobileLook;
        private bool mobileRun, mobileJump, mobileInteract;
        public bool GameplayEnabled { get; private set; }
        public Vector2 Move => GameplayEnabled ? Vector2.ClampMagnitude(move.ReadValue<Vector2>() + mobileMove, 1f) : Vector2.zero;
        public Vector2 Look => GameplayEnabled ? look.ReadValue<Vector2>() + mobileLook : Vector2.zero;
        public bool RunHeld => GameplayEnabled && (run.IsPressed() || mobileRun);
        public bool JumpPressed => GameplayEnabled && (jump.WasPressedThisFrame() || mobileJump);
        public bool InteractPressed => GameplayEnabled && (interact.WasPressedThisFrame() || mobileInteract);
        public bool PausePressed => pause.WasPressedThisFrame();

        public InputManager()
        {
            move = gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            look = gameplay.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            jump = gameplay.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            interact = gameplay.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            run = gameplay.AddAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
            pause = system.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            system.Enable();
        }
        public void SetGameplayEnabled(bool enabled)
        {
            GameplayEnabled = enabled;
            if (enabled) gameplay.Enable(); else gameplay.Disable();
            ResetMobile();
        }
        // Touch UI adapters use this boundary; movement controls arrive in Phase 2.
        public void SetMobileMove(Vector2 value) => mobileMove = Vector2.ClampMagnitude(value, 1f);
        public void AddMobileLook(Vector2 delta) => mobileLook += delta;
        public void SetMobileRun(bool held) => mobileRun = held;
        public void QueueMobileJump() => mobileJump = true;
        public void QueueMobileInteraction() => mobileInteract = true;
        public void EndFrame() { mobileLook = Vector2.zero; mobileJump = mobileInteract = false; }
        public void ResetMobile() { mobileMove = mobileLook = Vector2.zero; mobileRun = mobileJump = mobileInteract = false; }
        public void Dispose() { gameplay.Dispose(); system.Dispose(); }
    }
}
