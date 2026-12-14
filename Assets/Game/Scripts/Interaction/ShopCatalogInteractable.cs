using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Inventory;

namespace SheruBhai.Interaction
{
    public sealed class ShopCatalogInteractable : Interactable
    {
        public ShopCatalog catalog;

        public override string Prompt => catalog != null ? "Open " + catalog.shopName + " Shop" : "Open " + displayName;

        public override bool CanInteract(InteractionContext context)
        {
            return base.CanInteract(context) && catalog != null && GameManager.Instance != null && GameManager.Instance.UI != null;
        }

        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var inventory = context.Actor.GetComponent<PlayerInventory>();
            GameManager.Instance.UI.OpenShop(catalog, inventory);
            return true;
        }
    }
}
