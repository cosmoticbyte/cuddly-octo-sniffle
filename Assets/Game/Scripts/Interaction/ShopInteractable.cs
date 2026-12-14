using SheruBhai.Inventory;

namespace SheruBhai.Interaction
{
    public sealed class ShopInteractable : Interactable
    {
        public string itemId = "water";
        public string itemName = "water";
        public int price = 20;
        public override string Prompt => "Buy " + itemName + "  |  Rs " + price;
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context) || price <= 0 || context.Economy == null) return false;
            var inventory = context.Actor.GetComponent<PlayerInventory>();
            if (inventory == null || context.Economy.Balance < price) { context.Notify?.Invoke("Not enough money."); return false; }
            if (!inventory.TryAdd(itemId)) { context.Notify?.Invoke("Inventory limit reached."); return false; }
            if (!context.Economy.TrySpend(price)) { inventory.TryRemove(itemId); return false; }
            context.Notify?.Invoke(itemName + " purchased. Carrying: " + inventory.Count(itemId)); return true;
        }
    }
}
