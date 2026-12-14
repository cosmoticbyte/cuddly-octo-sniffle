using System;
using UnityEngine;

namespace SheruBhai.Player
{
    // Scene actors register here; the persistent foundation never owns duplicate players.
    public sealed class PlayerManager
    {
        public Transform Current { get; private set; }
        public Component ActiveVehicle { get; private set; }
        public event Action<Transform> Changed;
        public event Action<Component> VehicleChanged;
        public bool Register(Transform actor)
        {
            if (actor == null || (Current != null && Current != actor)) return false;
            Current = actor;
            ActiveVehicle = null;
            Changed?.Invoke(Current);
            return true;
        }
        public void Unregister(Transform actor)
        {
            if (Current != actor) return;
            Current = null;
            SetActiveVehicle(null);
            Changed?.Invoke(null);
        }
        public void SetActiveVehicle(Component vehicle)
        {
            if (ActiveVehicle == vehicle) return;
            ActiveVehicle = vehicle;
            VehicleChanged?.Invoke(ActiveVehicle);
        }
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (Current == null) throw new InvalidOperationException("No registered player.");
            var controller = Current.GetComponent<CharacterController>();
            bool enabled = controller != null && controller.enabled;
            if (enabled) controller.enabled = false;
            Current.SetPositionAndRotation(position, rotation);
            if (enabled) controller.enabled = true;
            var motor = Current.GetComponent<PlayerMotor>();
            motor?.ResetMotion();
            motor?.NotifyTeleported();
        }
    }
}
