using System;
using System.Collections.Generic;
using SheruBhai.Inventory;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.Economy
{
    [Serializable]
    public sealed class ShopItem
    {
        public string id;
        public string displayName;
        public string description;
        public int price;
        public float energyRestore;
        public float hungerRestore;
        public float thirstRestore;
    }

    [CreateAssetMenu(menuName = "Sheru Bhai/Shop Catalog")]
    public sealed class ShopCatalog : ScriptableObject
    {
        public string shopId = "peepalgaon.kirana";
        public string shopName = "Peepalgaon Kirana";
        public ShopItem[] items;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(shopId) || string.IsNullOrWhiteSpace(shopName) || items == null || items.Length == 0)
                throw new InvalidOperationException("ShopCatalog requires a valid ID, name and at least one item.");
            var ids = new HashSet<string>();
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id) || string.IsNullOrWhiteSpace(item.displayName)
                    || item.price <= 0 || !ids.Add(item.id)
                    || item.energyRestore < 0f || item.hungerRestore < 0f || item.thirstRestore < 0f)
                    throw new InvalidOperationException("ShopCatalog contains invalid or duplicate item definitions.");
            }
        }

        public static int EffectivePrice(ShopItem item, float discountFraction = 0f)
        {
            if (item == null || item.price <= 0) return 0;
            float clamped = Mathf.Clamp(discountFraction, 0f, 0.5f);
            return Mathf.Max(1, Mathf.RoundToInt(item.price * (1f - clamped)));
        }

        public static bool TryPurchase(
            ShopItem item,
            EconomyManager economy,
            PlayerInventory inventory,
            PlayerNeeds needs,
            out string confirmation,
            float discountFraction = 0f)
        {
            if (item == null || economy == null || item.price <= 0)
            {
                confirmation = "Item unavailable.";
                return false;
            }
            int finalPrice = EffectivePrice(item, discountFraction);
            if (!economy.CanAfford(finalPrice))
            {
                confirmation = "Not enough money for " + item.displayName + " (Need " + EconomyManager.FormatRupees(finalPrice) + ").";
                return false;
            }
            if (inventory != null && !inventory.TryAdd(item.id))
            {
                confirmation = "Inventory limit reached for " + item.displayName + ".";
                return false;
            }
            if (!economy.TrySpend(finalPrice, "Shop: " + item.displayName))
            {
                inventory?.TryRemove(item.id);
                confirmation = "Purchase could not be completed.";
                return false;
            }

            if (needs != null && (item.energyRestore > 0f || item.hungerRestore > 0f || item.thirstRestore > 0f))
                needs.Consume(item.energyRestore, item.hungerRestore, item.thirstRestore);

            string carried = inventory != null ? " Carrying: " + inventory.Count(item.id) + "." : "";
            string boost = FormatBoost(item);
            confirmation = "Bought " + item.displayName + " for " + EconomyManager.FormatRupees(finalPrice) + "." + boost + carried;
            return true;
        }

        private static string FormatBoost(ShopItem item)
        {
            var parts = new List<string>();
            if (item.energyRestore > 0f) parts.Add("Energy +" + Mathf.RoundToInt(item.energyRestore));
            if (item.hungerRestore > 0f) parts.Add("Food +" + Mathf.RoundToInt(item.hungerRestore));
            if (item.thirstRestore > 0f) parts.Add("Water +" + Mathf.RoundToInt(item.thirstRestore));
            return parts.Count > 0 ? " (" + string.Join(", ", parts) + ")" : "";
        }
    }
}
