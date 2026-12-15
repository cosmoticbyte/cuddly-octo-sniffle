using SheruBhai.Interaction;
using UnityEngine;

namespace SheruBhai.Vehicle
{
    [RequireComponent(typeof(MotorcycleController))]
    public sealed class MotorcycleInteractable : Interactable
    {
        private MotorcycleController controller;

        private void Awake()
        {
            controller = GetComponent<MotorcycleController>();
            if (string.IsNullOrEmpty(displayName) || displayName == "Object")
                displayName = controller != null && controller.Definition != null ? controller.Definition.vehicleName : "Motorcycle";
        }

        public override string Prompt => "Ride " + displayName;

        public override bool CanInteract(InteractionContext context)
        {
            if (!base.CanInteract(context)) return false;
            if (controller == null) controller = GetComponent<MotorcycleController>();
            return controller != null && controller.Rider == RiderState.Vacant;
        }

        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            return controller.TryMount(context.Actor, context.Notify);
        }
    }
}
