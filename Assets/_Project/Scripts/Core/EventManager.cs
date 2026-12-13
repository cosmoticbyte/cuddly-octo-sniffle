using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApnaShehar.Core
{
    /// <summary>
    /// Lightweight static event hub. Systems communicate through named events
    /// to avoid direct references between modules.
    /// </summary>
    public static class EventManager
    {
        private static readonly Dictionary<string, Delegate> Listeners = new Dictionary<string, Delegate>();

        public static void Subscribe<T>(string eventName, Action<T> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;

            if (Listeners.TryGetValue(eventName, out var existing))
                Listeners[eventName] = Delegate.Combine(existing, listener);
            else
                Listeners[eventName] = listener;
        }

        public static void Unsubscribe<T>(string eventName, Action<T> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;
            if (!Listeners.TryGetValue(eventName, out var existing)) return;

            existing = Delegate.Remove(existing, listener);
            if (existing == null)
                Listeners.Remove(eventName);
            else
                Listeners[eventName] = existing;
        }

        public static void Publish<T>(string eventName, T data)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            if (!Listeners.TryGetValue(eventName, out var existing)) return;

            if (existing is Action<T> typed)
            {
                typed.Invoke(data);
            }
            else
            {
                Debug.LogWarning($"[EventManager] Type mismatch for event '{eventName}'. " +
                                 "A subscriber was registered with a different payload type.");
            }
        }

        /// <summary>Clears all listeners. Called on full game restarts only.</summary>
        public static void Clear()
        {
            Listeners.Clear();
        }

        // With "Enter Play Mode → Reload Domain" disabled, statics survive between
        // plays; wipe stale subscribers before any Awake runs.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlayModeLoad()
        {
            Listeners.Clear();
        }
    }

    /// <summary>Central names for built-in game events.</summary>
    public static class GameEvents
    {
        public const string GameStateChanged = "Game.StateChanged";
        public const string CurrencyChanged = "Economy.CurrencyChanged";
        public const string MissionStarted = "Mission.Started";
        public const string MissionObjectiveUpdated = "Mission.ObjectiveUpdated";
        public const string MissionCompleted = "Mission.Completed";
        public const string PropertyPurchased = "Property.Purchased";
    }
}
