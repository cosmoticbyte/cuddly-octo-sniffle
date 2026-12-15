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
        private readonly InputAction vehicleThrottle, vehicleBrake, vehicleSteer, vehicleEngine;
        private Vector2 mobileMove, mobileLook;
        private float mobileZoom;
        private bool mobileRun, mobileSprint, mobileJump, mobileInteract;
        private bool mobileGas, mobileBrake, mobileSteerLeft, mobileSteerRight, mobileVehicleExit, mobileVehicleEngine;

        public bool GameplayEnabled { get; private set; }
        public bool InVehicle { get; private set; }
        public bool UiOverlayOpen { get; private set; }
        private bool CanControl => GameplayEnabled && !UiOverlayOpen;

        // On-foot inputs are strictly suppressed while InVehicle or UiOverlayOpen is true.
        public Vector2 Move => CanControl && !InVehicle ? Vector2.ClampMagnitude(move.ReadValue<Vector2>() + mobileMove * controlSensitivity, 1f) : Vector2.zero;
        private float lookSensitivity = 1f;
        private float controlSensitivity = 1f;
        public float LookSensitivity
        {
            get => lookSensitivity;
            set => lookSensitivity = float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp(value, 0.3f, 3f);
        }
        public float ControlSensitivity
        {
            get => controlSensitivity;
            set => controlSensitivity = float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp(value, 0.5f, 2f);
        }
        public Vector2 Look => CanControl
            ? (Mouse.current != null && Mouse.current.rightButton.isPressed ? look.ReadValue<Vector2>() * 0.12f : Vector2.zero) + mobileLook
            : Vector2.zero;
        // Positive zoom means "zoom in" (camera gets closer). Negative means "zoom out".
        // Desktop mouse wheel and UI pinch (AddMobileZoom) feed the same boundary.
        public float Zoom
        {
            get
            {
                if (!CanControl || InVehicle) return 0f;
                float wheel = 0f;
                if (Mouse.current != null)
                {
                    float raw = Mouse.current.scroll.ReadValue().y;
                    if (Mathf.Abs(raw) > 0.0001f)
                    {
                        // Windows reports 120 per wheel notch; some platforms report ~1.0 per notch.
                        wheel = Mathf.Abs(raw) >= 10f ? raw / 120f : raw;
                        wheel = Mathf.Clamp(wheel, -1f, 1f);
                    }
                }
                return wheel + mobileZoom;
            }
        }
        public bool RunHeld => CanControl && !InVehicle && (run.IsPressed() || mobileRun || mobileMove.sqrMagnitude > 0.4225f);
        public bool SprintHeld => CanControl && !InVehicle && (sprint.IsPressed() || mobileSprint);
        public bool JumpPressed => CanControl && !InVehicle && (jump.WasPressedThisFrame() || mobileJump);
        public bool InteractPressed => CanControl && !InVehicle && (interact.WasPressedThisFrame() || mobileInteract);
        public bool PausePressed => pause.WasPressedThisFrame();

        // Vehicle inputs are active ONLY while CanControl && InVehicle.
        public float VehicleThrottle => CanControl && InVehicle
            ? Mathf.Clamp01(Mathf.Max(vehicleThrottle.ReadValue<float>(), mobileGas ? 1f : 0f))
            : 0f;
        public float VehicleBrake => CanControl && InVehicle
            ? Mathf.Clamp01(Mathf.Max(vehicleBrake.ReadValue<float>(), mobileBrake ? 1f : 0f))
            : 0f;
        public float VehicleSteer
        {
            get
            {
                if (!CanControl || !InVehicle) return 0f;
                float mobile = ((mobileSteerRight ? 1f : 0f) - (mobileSteerLeft ? 1f : 0f)) * Mathf.Clamp(controlSensitivity, 0.5f, 1.5f);
                return Mathf.Clamp(vehicleSteer.ReadValue<float>() + mobile, -1f, 1f);
            }
        }
        public bool VehicleExitPressed => CanControl && InVehicle && (interact.WasPressedThisFrame() || mobileVehicleExit);
        public bool VehicleEnginePressed => CanControl && InVehicle && (vehicleEngine.WasPressedThisFrame() || mobileVehicleEngine);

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

            vehicleThrottle = gameplay.AddAction("VehicleThrottle", InputActionType.Value, expectedControlLayout: "Axis");
            vehicleThrottle.AddBinding("<Keyboard>/w");
            vehicleThrottle.AddBinding("<Keyboard>/upArrow");
            vehicleThrottle.AddBinding("<Gamepad>/rightTrigger");

            vehicleBrake = gameplay.AddAction("VehicleBrake", InputActionType.Value, expectedControlLayout: "Axis");
            vehicleBrake.AddBinding("<Keyboard>/s");
            vehicleBrake.AddBinding("<Keyboard>/downArrow");
            vehicleBrake.AddBinding("<Keyboard>/space");
            vehicleBrake.AddBinding("<Gamepad>/leftTrigger");

            vehicleSteer = gameplay.AddAction("VehicleSteer", InputActionType.Value, expectedControlLayout: "Axis");
            vehicleSteer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            vehicleSteer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            vehicleSteer.AddBinding("<Gamepad>/leftStick/x");

            vehicleEngine = gameplay.AddAction("VehicleEngine", InputActionType.Button, "<Keyboard>/f");
            vehicleEngine.AddBinding("<Gamepad>/buttonNorth");

            pause = system.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            system.Enable();
        }
        public void SetGameplayEnabled(bool enabled)
        {
            GameplayEnabled = enabled;
            if (enabled) gameplay.Enable(); else gameplay.Disable();
            ResetMobile();
        }
        public void SetVehicleMode(bool inVehicle)
        {
            if (InVehicle == inVehicle) return;
            InVehicle = inVehicle;
            ResetMobile();
        }
        public void SetUiOverlayOpen(bool open)
        {
            if (UiOverlayOpen == open) return;
            UiOverlayOpen = open;
            ResetMobile();
        }
        // Owned touch UI pointers feed this boundary before PlayerMotor / MotorcycleController update.
        public void SetMobileMove(Vector2 value) => mobileMove = Vector2.ClampMagnitude(value, 1f);
        public void AddMobileLook(Vector2 delta) => mobileLook += delta;
        public void ClearMobileLook() => mobileLook = Vector2.zero;
        public void SetMobileRun(bool held) => mobileRun = held;
        public void AddMobileZoom(float delta) => mobileZoom += delta;
        public void SetMobileSprint(bool held) => mobileSprint = held;
        public void QueueMobileJump() => mobileJump = true;
        public void QueueMobileInteraction() => mobileInteract = true;

        public void SetMobileThrottle(bool held) => mobileGas = held;
        public void SetMobileBrake(bool held) => mobileBrake = held;
        public void SetMobileSteerLeft(bool held) => mobileSteerLeft = held;
        public void SetMobileSteerRight(bool held) => mobileSteerRight = held;
        public void QueueMobileVehicleExit() => mobileVehicleExit = true;
        public void QueueMobileVehicleEngine() => mobileVehicleEngine = true;

        public void EndFrame()
        {
            mobileLook = Vector2.zero;
            mobileZoom = 0f;
            mobileJump = mobileInteract = mobileVehicleExit = mobileVehicleEngine = false;
        }
        public void ResetMobile()
        {
            mobileMove = mobileLook = Vector2.zero;
            mobileZoom = 0f;
            mobileRun = mobileSprint = mobileJump = mobileInteract = false;
            mobileGas = mobileBrake = mobileSteerLeft = mobileSteerRight = mobileVehicleExit = mobileVehicleEngine = false;
        }
        public void Dispose() { gameplay.Dispose(); system.Dispose(); }
    }
}
