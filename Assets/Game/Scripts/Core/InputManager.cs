using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SheruBhai.Core
{
    public sealed class InputManager : IDisposable
    {
        private readonly InputActionMap gameplay = new InputActionMap("Gameplay");
        private readonly InputActionMap system = new InputActionMap("System");
        private readonly InputAction move, look, jump, interact, run, sprint, pause;
        private Vector2 mobileMove, mobileLook;
        private bool mobileRun, mobileSprint, mobileJump, mobileInteract;
        public bool GameplayEnabled { get; private set; }
        public Vector2 Move => GameplayEnabled ? Vector2.ClampMagnitude(move.ReadValue<Vector2>() + mobileMove, 1f) : Vector2.zero;
        private float lookSensitivity = 1f;
        public float LookSensitivity
        {
            get => lookSensitivity;
            set => lookSensitivity = float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp(value, 0.3f, 3f);
        }
        public Vector2 Look => GameplayEnabled
            ? (Mouse.current != null && Mouse.current.rightButton.isPressed ? look.ReadValue<Vector2>() * 0.12f : Vector2.zero) + mobileLook
            : Vector2.zero;
        public bool RunHeld => GameplayEnabled && (run.IsPressed() || mobileRun || mobileMove.sqrMagnitude > 0.4225f);
        public bool SprintHeld => GameplayEnabled && (sprint.IsPressed() || mobileSprint);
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
            sprint = gameplay.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftCtrl");
            pause = system.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            system.Enable();
        }
        public void SetGameplayEnabled(bool enabled)
        {
            GameplayEnabled = enabled;
            if (enabled) gameplay.Enable(); else gameplay.Disable();
            ResetMobile();
        }
        // Owned touch UI pointers feed this boundary before PlayerMotor.Update (order 100).
        public void SetMobileMove(Vector2 value) => mobileMove = Vector2.ClampMagnitude(value, 1f);
        public void AddMobileLook(Vector2 delta) => mobileLook += delta;
        public void ClearMobileLook() => mobileLook = Vector2.zero;
        public void SetMobileRun(bool held) => mobileRun = held;
        public void SetMobileSprint(bool held) => mobileSprint = held;
        public void QueueMobileJump() => mobileJump = true;
        public void QueueMobileInteraction() => mobileInteract = true;
        public void EndFrame() { mobileLook = Vector2.zero; mobileJump = mobileInteract = false; }
        public void ResetMobile() { mobileMove = mobileLook = Vector2.zero; mobileRun = mobileSprint = mobileJump = mobileInteract = false; }
        public void Dispose() { gameplay.Dispose(); system.Dispose(); }
    }
}
