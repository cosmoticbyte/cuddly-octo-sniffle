using SheruBhai.Inventory;

namespace SheruBhai.Interaction
{
    public sealed class PickupInteractable : Interactable
    {
        public string itemId = "notebook";
        public override string Prompt => "Pick up " + displayName;
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var inventory = context.Actor.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.TryAdd(itemId)) return false;
            context.Notify?.Invoke("Picked up " + displayName + ".");
            gameObject.SetActive(false); return true;
        }
    }
}
