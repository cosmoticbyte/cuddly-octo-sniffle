using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Inventory
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        private readonly Dictionary<string, int> items = new Dictionary<string, int>();
        public int Count(string id) => id != null && items.TryGetValue(id, out int count) ? count : 0;
        public bool TryAdd(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Count(id) >= 99) return false;
            items[id] = Count(id) + 1; return true;
        }
        public bool TryRemove(string id)
        {
            if (Count(id) <= 0) return false;
            items[id]--; return true;
        }
    }
}
