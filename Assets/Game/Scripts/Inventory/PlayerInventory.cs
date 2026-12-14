using System;
using System.Collections.Generic;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.Inventory
{
    [Serializable]
    public sealed class InventorySlotData
    {
        public string id;
        public int quantity;
    }

    public sealed class PlayerInventory : MonoBehaviour
    {
        public const int MaxStack = 99;
        private readonly Dictionary<string, int> items = new Dictionary<string, int>();
        public event Action Changed;

        public int DistinctItemCount
        {
            get
            {
                int count = 0;
                foreach (var pair in items) if (pair.Value > 0) count++;
                return count;
            }
        }

        public int Count(string id) => id != null && items.TryGetValue(id, out int count) ? count : 0;

        public bool TryAdd(string id) => TryAdd(id, 1);

        public bool TryAdd(string id, int quantity)
        {
            if (string.IsNullOrWhiteSpace(id) || quantity <= 0) return false;
            int current = Count(id);
            if (current + quantity > MaxStack) return false;
            items[id] = current + quantity;
            Changed?.Invoke();
            return true;
        }

        public bool TryRemove(string id) => TryRemove(id, 1);

        public bool TryRemove(string id, int quantity)
        {
            if (string.IsNullOrWhiteSpace(id) || quantity <= 0 || Count(id) < quantity) return false;
            int next = Count(id) - quantity;
            if (next <= 0) items.Remove(id);
            else items[id] = next;
            Changed?.Invoke();
            return true;
        }

        public bool TryUse(string id, PlayerNeeds needs, out string feedback)
        {
            if (string.IsNullOrWhiteSpace(id) || Count(id) <= 0)
            {
                feedback = "Item is not in your bag.";
                return false;
            }
            var meta = ItemCatalog.Get(id);
            if (!meta.Usable)
            {
                feedback = meta.DisplayName + " cannot be consumed directly.";
                return false;
            }
            if (!TryRemove(id, 1))
            {
                feedback = "Could not use " + meta.DisplayName + ".";
                return false;
            }
            if (needs != null)
                needs.Consume(meta.EnergyRestore, meta.HungerRestore, meta.ThirstRestore);

            feedback = "Used " + meta.DisplayName + ". Remaining: " + Count(id) + ".";
            return true;
        }

        public List<InventorySlotData> Capture()
        {
            var result = new List<InventorySlotData>();
            foreach (var pair in items)
            {
                if (pair.Value > 0)
                    result.Add(new InventorySlotData { id = pair.Key, quantity = pair.Value });
            }
            result.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return result;
        }

        public void Restore(List<InventorySlotData> saved)
        {
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            var replacement = new Dictionary<string, int>();
            foreach (var slot in saved)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.id)
                    || slot.quantity <= 0 || slot.quantity > MaxStack
                    || replacement.ContainsKey(slot.id))
                    throw new ArgumentException("Invalid or duplicate saved inventory slot.");
                replacement.Add(slot.id, slot.quantity);
            }
            items.Clear();
            foreach (var pair in replacement) items.Add(pair.Key, pair.Value);
            Changed?.Invoke();
        }

        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            Changed?.Invoke();
        }
    }
}
