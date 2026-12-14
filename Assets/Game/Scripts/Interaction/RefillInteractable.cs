using SheruBhai.Inventory;

namespace SheruBhai.Interaction
{
    public sealed class RefillInteractable : Interactable
    {
        public override string Prompt => "Collect drinking water";
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var inventory = context.Actor.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.TryAdd("water")) return false;
            context.Notify?.Invoke("Water collected. Carrying: " + inventory.Count("water")); return true;
        }
    }
}
