using SheruBhai.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public enum TouchControlKind
    {
        Joystick, Look, Jump, Run, Sprint, Interact,
        VehicleGas, VehicleBrake, VehicleSteerLeft, VehicleSteerRight, VehicleExit, VehicleEngine
    }

    public sealed class TouchControlSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler
    {
        private const int Unowned = int.MinValue;
        private const float PinchZoomGain = 5f;
        private InputManager input;
        private TouchControlKind kind;
        private RectTransform knob, area;
        private Vector2 previous, pinchPrevious;
        private int pinchPointerId = Unowned;
        private Image image;
        private Color restingColor;
        public int OwnerId { get; private set; } = Unowned;
        public void Bind(InputManager source, TouchControlKind control, RectTransform joystickKnob = null)
        {
            input = source; kind = control; knob = joystickKnob;
            area = GetComponent<RectTransform>(); image = GetComponent<Image>();
            if (image != null) restingColor = image.color;
        }
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (input == null || !input.GameplayEnabled) return;
            if (OwnerId == Unowned)
            {
                OwnerId = eventData.pointerId; previous = eventData.position;
                if (kind != TouchControlKind.Look && image != null) image.color = Color.Lerp(restingColor, Color.white, 0.22f);
                switch (kind)
                {
                    case TouchControlKind.Joystick: UpdateJoystick(eventData); break;
                    case TouchControlKind.Jump: input.QueueMobileJump(); break;
                    case TouchControlKind.Run: input.SetMobileRun(true); break;
                    case TouchControlKind.Sprint: input.SetMobileSprint(true); break;
                    case TouchControlKind.Interact: input.QueueMobileInteraction(); break;
                    case TouchControlKind.VehicleGas: input.SetMobileThrottle(true); break;
                    case TouchControlKind.VehicleBrake: input.SetMobileBrake(true); break;
                    case TouchControlKind.VehicleSteerLeft: input.SetMobileSteerLeft(true); break;
                    case TouchControlKind.VehicleSteerRight: input.SetMobileSteerRight(true); break;
                    case TouchControlKind.VehicleExit: input.QueueMobileVehicleExit(); break;
                    case TouchControlKind.VehicleEngine: input.QueueMobileVehicleEngine(); break;
                }
                return;
            }
            // A second finger on the look surface pinches to adjust the orbit distance.
            if (kind == TouchControlKind.Look && pinchPointerId == Unowned)
            {
                pinchPointerId = eventData.pointerId; pinchPrevious = eventData.position;
            }
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (input == null || !input.GameplayEnabled) return;
            if (eventData.pointerId == pinchPointerId && kind == TouchControlKind.Look)
            {
                float before = Vector2.Distance(previous, pinchPrevious);
                float after = Vector2.Distance(previous, eventData.position);
                pinchPrevious = eventData.position;
                if (before > 1f || after > 1f)
                    input.AddMobileZoom((after - before) / Mathf.Max(1, Screen.height) * PinchZoomGain);
                return;
            }
            if (eventData.pointerId != OwnerId) return;
            if (kind == TouchControlKind.Joystick) UpdateJoystick(eventData);
            else if (kind == TouchControlKind.Look)
            {
                input.AddMobileLook((eventData.position - previous) * (115.2f / Mathf.Max(1, Screen.height)));
                previous = eventData.position;
            }
        }
        private void UpdateJoystick(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var local)) return;
            float radius = Mathf.Max(1f, area.rect.width * 0.34f);
            Vector2 normalized = Vector2.ClampMagnitude(local / radius, 1f);
            float magnitude = normalized.magnitude;
            input.SetMobileMove(magnitude <= 0.12f ? Vector2.zero : normalized.normalized * ((magnitude - 0.12f) / 0.88f));
            if (knob != null) knob.anchoredPosition = normalized * radius;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == pinchPointerId) { pinchPointerId = Unowned; return; }
            if (eventData.pointerId == OwnerId) Release();
        }
        private void Release()
        {
            OwnerId = Unowned; pinchPointerId = Unowned;
            if (input != null)
            {
                switch (kind)
                {
                    case TouchControlKind.Joystick: input.SetMobileMove(Vector2.zero); break;
                    case TouchControlKind.Run: input.SetMobileRun(false); break;
                    case TouchControlKind.Sprint: input.SetMobileSprint(false); break;
                    case TouchControlKind.Look: input.ClearMobileLook(); break;
                    case TouchControlKind.VehicleGas: input.SetMobileThrottle(false); break;
                    case TouchControlKind.VehicleBrake: input.SetMobileBrake(false); break;
                    case TouchControlKind.VehicleSteerLeft: input.SetMobileSteerLeft(false); break;
                    case TouchControlKind.VehicleSteerRight: input.SetMobileSteerRight(false); break;
                }
            }
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (image != null) image.color = restingColor;
        }
        private void OnDisable() => Release();
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void OnApplicationPause(bool paused) { if (paused) Release(); }
    }
}
