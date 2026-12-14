using System;
using System.Collections.Generic;
using SheruBhai.Economy;

namespace SheruBhai.Mission
{
    [Serializable]
    public sealed class MissionProgress
    {
        public string id;
        public int progress;
        public bool completed;
        public MissionProgress Copy() => new MissionProgress { id = id, progress = progress, completed = completed };
    }

    public sealed class MissionManager
    {
        private readonly Dictionary<string, MissionDefinition> definitions = new Dictionary<string, MissionDefinition>();
        private readonly Dictionary<string, MissionProgress> states = new Dictionary<string, MissionProgress>();
        private readonly EconomyManager economy;
        public event Action Changed;
        public MissionManager(EconomyManager economy) => this.economy = economy ?? throw new ArgumentNullException(nameof(economy));
        public void Register(MissionDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.id) || definition.requiredProgress < 1 || definition.reward < 0)
                throw new ArgumentException("Invalid mission definition.");
            if (definitions.TryGetValue(definition.id, out var old) && old != definition)
                throw new InvalidOperationException("Duplicate mission ID: " + definition.id);
            definitions[definition.id] = definition;
        }
        public bool Start(string id)
        {
            if (id == null || !definitions.ContainsKey(id) || states.ContainsKey(id)) return false;
            states.Add(id, new MissionProgress { id = id });
            Changed?.Invoke();
            return true;
        }
        public bool Advance(string id, int amount = 1)
        {
            if (id == null || amount <= 0 || !definitions.TryGetValue(id, out var definition)
                || !states.TryGetValue(id, out var state) || state.completed) return false;
            int next = (int)Math.Min((long)state.progress + amount, definition.requiredProgress);
            bool completing = next == definition.requiredProgress;
            // Do not partially complete a mission if its reward cannot fit in the wallet.
            if (completing && definition.reward > int.MaxValue - economy.Balance) return false;
            state.progress = next;
            state.completed = completing;
            if (completing && definition.reward > 0) economy.TryCredit(definition.reward);
            Changed?.Invoke();
            return true;
        }
        public bool TryGetState(string id, out MissionProgress state)
        {
            if (id != null && states.TryGetValue(id, out var existing))
            {
                state = existing.Copy();
                return true;
            }
            state = null;
            return false;
        }
        public List<MissionProgress> Capture()
        {
            var result = new List<MissionProgress>();
            foreach (var value in states.Values) result.Add(value.Copy());
            result.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return result;
        }
        public void Restore(List<MissionProgress> values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            var replacement = new Dictionary<string, MissionProgress>();
            foreach (var value in values)
            {
                if (value == null || string.IsNullOrWhiteSpace(value.id) || value.progress < 0 || replacement.ContainsKey(value.id))
                    throw new ArgumentException("Invalid or duplicate saved mission.");
                replacement.Add(value.id, value.Copy());
            }
            states.Clear();
            foreach (var pair in replacement) states.Add(pair.Key, pair.Value);
            Changed?.Invoke();
        }
    }
}
