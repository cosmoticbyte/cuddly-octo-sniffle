using UnityEngine;

namespace SheruBhai.Interaction
{
    public sealed class DoorInteractable : Interactable
    {
        public Transform leaf;
        public float swingClearance = 1.65f;
        private Quaternion closedRotation;
        private Transform operatorActor;
        public bool IsOpen { get; private set; }
        public override string Prompt => (IsOpen ? "Close " : "Open ") + displayName;
        private void Start() { if (leaf != null) closedRotation = leaf.localRotation; }
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context) || leaf == null) return false;
            bool inSweep = Vector3.Distance(context.Actor.position, transform.position) < swingClearance;
            if (inSweep && (IsOpen || transform.InverseTransformPoint(context.Actor.position).z > -0.35f))
            { context.Notify?.Invoke("Step back from the door swing."); return false; }
            operatorActor = context.Actor;
            IsOpen = !IsOpen;
            context.Notify?.Invoke(IsOpen ? "Door opened." : "Door closed."); return true;
        }
        private void Update()
        {
            if (leaf == null || Time.deltaTime <= 0f) return;
            var desired = closedRotation * Quaternion.Euler(0, IsOpen ? -100f : 0f, 0);
            if (Quaternion.Angle(leaf.localRotation, desired) < 0.01f) return;
            if (operatorActor != null && Vector3.Distance(operatorActor.position, transform.position) < swingClearance
                && (!IsOpen || transform.InverseTransformPoint(operatorActor.position).z > -0.35f)) return;
            leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, desired, 180f * Time.deltaTime);
            Physics.SyncTransforms(); // Only while this prototype door moves, not every world query.
        }
    }
}
