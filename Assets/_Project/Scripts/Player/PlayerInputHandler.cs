using ApnaShehar.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ApnaShehar.Player
{
    /// <summary>
    /// Single source of truth for player input.
    ///
    /// Editor testing : WASD / arrows to move, hold right mouse to look,
    ///                  Space = jump, Shift = run, E = interact.
    /// Android        : on-screen joystick + buttons (see <see cref="MobileControls"/>).
    ///
    /// Keyboard/mouse wins whenever it is actively used so the two devices
    /// never fight over the same frame.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [Header("Mouse look (Editor)")]
        [SerializeField] private float _mouseLookSensitivity = 0.12f;
        [SerializeField] private bool _holdRightMouseToLook = true;

        private Vector2 _kbMove;
        private Vector2 _kbLook;
        private bool _kbRun;
        private bool _kbJump;
        private bool _kbInteract;

        /// <summary>Normalized movement vector, magnitude 0..1.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Look delta for this frame, in degrees-ish units (sensitivity applied).</summary>
        public Vector2 LookDelta { get; private set; }

        /// <summary>True while the run button / Shift is held.</summary>
        public bool RunHeld { get; private set; }

        /// <summary>True for a single frame after a jump was requested (consumed).</summary>
        public bool JumpPressed { get; private set; }

        /// <summary>True for a single frame after an interact was requested (consumed).</summary>
        public bool InteractPressed { get; private set; }

        private void Update()
        {
            ReadKeyboardMouse();

            var mobile = MobileControls.Instance;
            bool mobileJump = mobile != null && mobile.ConsumeJump();
            bool mobileInteract = mobile != null && mobile.ConsumeInteract();

            Move = _kbMove.sqrMagnitude > 0.01f
                ? _kbMove
                : (mobile != null ? mobile.MoveVector : Vector2.zero);

            LookDelta = _kbLook + (mobile != null ? mobile.LookDelta : Vector2.zero);

            RunHeld = _kbRun || (mobile != null && mobile.RunHeld);
            JumpPressed = _kbJump || mobileJump;
            InteractPressed = _kbInteract || mobileInteract;
        }

        private void ReadKeyboardMouse()
        {
            _kbMove = Vector2.zero;
            _kbLook = Vector2.zero;
            _kbRun = false;
            _kbJump = false;
            _kbInteract = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) _kbMove.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) _kbMove.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) _kbMove.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) _kbMove.x -= 1f;

                _kbMove = Vector2.ClampMagnitude(_kbMove, 1f);
                _kbRun = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                _kbJump = keyboard.spaceKey.wasPressedThisFrame;
                _kbInteract = keyboard.eKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null && (!_holdRightMouseToLook || mouse.rightButton.isPressed))
                _kbLook = mouse.delta.ReadValue() * _mouseLookSensitivity;
        }
    }
}
