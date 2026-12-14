using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Core
{
    /// <summary>
    /// Bounded, allocation-conscious object pool for reusable runtime or UI objects.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> available;
        private readonly Func<T> factory;
        private readonly Action<T> onAcquire;
        private readonly Action<T> onRelease;
        private readonly Action<T> onDestroy;
        private readonly int maxCapacity;

        public int AvailableCount => available.Count;
        public int CreatedCount { get; private set; }
        public int ActiveCount { get; private set; }

        public ObjectPool(
            Func<T> factory,
            Action<T> onAcquire = null,
            Action<T> onRelease = null,
            Action<T> onDestroy = null,
            int maxCapacity = 32)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            this.onAcquire = onAcquire;
            this.onRelease = onRelease;
            this.onDestroy = onDestroy;
            this.maxCapacity = Math.Max(1, maxCapacity);
            available = new Stack<T>(Math.Min(16, this.maxCapacity));
        }

        public T Acquire()
        {
            T item;
            if (available.Count > 0)
            {
                item = available.Pop();
            }
            else
            {
                item = factory();
                CreatedCount++;
            }
            ActiveCount++;
            onAcquire?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            if (ActiveCount > 0) ActiveCount--;
            onRelease?.Invoke(item);
            if (available.Count < maxCapacity) available.Push(item);
            else onDestroy?.Invoke(item);
        }

        public void Clear()
        {
            while (available.Count > 0)
            {
                var item = available.Pop();
                onDestroy?.Invoke(item);
            }
            ActiveCount = 0;
        }
    }
}
