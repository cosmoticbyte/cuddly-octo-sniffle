using System;
using System.Collections.Generic;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.Player;

namespace SheruBhai.Mission
{
    public enum MissionStatus { Active, Completed, Failed }

    [Serializable]
    public sealed class MissionProgress
    {
        public string id;
        public int progress;
        public bool completed;
        public MissionStatus status = MissionStatus.Active;
        public bool rewardPaid;
        public int paidReward;
        public float elapsedGameHours;
        public string failureReason;
        public int attemptCount = 1;

        public MissionProgress Copy() => new MissionProgress
        {
            id = id,
            progress = progress,
            completed = completed,
            status = status,
            rewardPaid = rewardPaid,
            paidReward = paidReward,
            elapsedGameHours = elapsedGameHours,
            failureReason = failureReason,
            attemptCount = attemptCount
        };
    }

    public sealed class MissionCompletionRecord
    {
        public MissionDefinition Definition { get; }
        public int RewardPaid { get; }
        public int WalletBalanceAfter { get; }
        public string UnlockedActivityTitle { get; }

        public MissionCompletionRecord(MissionDefinition definition, int rewardPaid, int balanceAfter)
        {
            Definition = definition;
            RewardPaid = rewardPaid;
            WalletBalanceAfter = balanceAfter;
            UnlockedActivityTitle = definition != null ? definition.unlockActivityTitle : "";
        }
    }

    public sealed class MissionManager
    {
        private readonly Dictionary<string, MissionDefinition> definitions = new Dictionary<string, MissionDefinition>();
        private readonly List<MissionDefinition> orderedDefinitions = new List<MissionDefinition>();
        private readonly Dictionary<string, MissionProgress> states = new Dictionary<string, MissionProgress>();
        private readonly List<MissionCompletionRecord> history = new List<MissionCompletionRecord>();
        private readonly EconomyManager economy;

        public string TrackedMissionId { get; private set; }
        public IReadOnlyList<MissionDefinition> AllDefinitions => orderedDefinitions;
        public IReadOnlyList<MissionCompletionRecord> History => history;

        public event Action Changed;
        public event Action<MissionDefinition> MissionStarted;
        public event Action<MissionCompletionRecord> MissionCompleted;
        public event Action<MissionDefinition, string> MissionFailed;

        public Func<MissionDefinition, int> RewardCalculator { get; set; }

        public MissionManager(EconomyManager economy) => this.economy = economy ?? throw new ArgumentNullException(nameof(economy));

        public void Register(MissionDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.id) || definition.requiredProgress < 1 || definition.reward < 0)
                throw new ArgumentException("Invalid mission definition.");
            definition.Validate();
            if (definitions.TryGetValue(definition.id, out var old) && old != definition)
                throw new InvalidOperationException("Duplicate mission ID: " + definition.id);
            if (!definitions.ContainsKey(definition.id)) orderedDefinitions.Add(definition);
            definitions[definition.id] = definition;
        }

        public MissionDefinition GetDefinition(string id) => id != null && definitions.TryGetValue(id, out var def) ? def : null;

        public bool Start(string id) => Start(id, null);

        public bool Start(string id, PlayerInventory inventory)
        {
            if (id == null || !definitions.TryGetValue(id, out var definition)) return false;
            if (states.TryGetValue(id, out var existing))
            {
                if (existing.completed || existing.rewardPaid || existing.status == MissionStatus.Active) return false;
                // Restarting a previously failed mission cleanly.
                existing.progress = 0;
                existing.completed = false;
                existing.status = MissionStatus.Active;
                existing.elapsedGameHours = 0f;
                existing.failureReason = null;
                existing.attemptCount++;
            }
            else
            {
                states.Add(id, new MissionProgress
                {
                    id = id,
                    progress = 0,
                    completed = false,
                    status = MissionStatus.Active,
                    rewardPaid = false,
                    paidReward = 0,
                    elapsedGameHours = 0f,
                    attemptCount = 1
                });
            }

            if (inventory != null && !string.IsNullOrWhiteSpace(definition.startGrantItemId)
                && inventory.Count(definition.startGrantItemId) == 0)
            {
                inventory.TryAdd(definition.startGrantItemId);
            }

            TrackedMissionId = id;
            MissionStarted?.Invoke(definition);
            Changed?.Invoke();
            return true;
        }

        public bool Retry(string id, PlayerInventory inventory = null)
        {
            if (id == null || !states.TryGetValue(id, out var state)) return false;
            if (state.status != MissionStatus.Failed || state.completed || state.rewardPaid) return false;
            return Start(id, inventory);
        }

        public bool Track(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TrackedMissionId = null;
                Changed?.Invoke();
                return true;
            }
            if (!states.TryGetValue(id, out var state) || state.status != MissionStatus.Active || state.completed) return false;
            TrackedMissionId = id;
            Changed?.Invoke();
            return true;
        }

        public MissionObjectiveDefinition GetCurrentObjective(string id)
        {
            if (id == null || !definitions.TryGetValue(id, out var def)
                || !states.TryGetValue(id, out var state)
                || state.completed || state.status != MissionStatus.Active)
                return null;
            return def.ObjectiveAt(state.progress);
        }

        public MissionObjectiveDefinition GetTrackedObjective() => GetCurrentObjective(TrackedMissionId);

        public bool TryCompleteObjective(
            string missionId,
            string objectiveId,
            PlayerInventory inventory,
            out MissionCompletionRecord completedRecord,
            out string feedback)
        {
            completedRecord = null;
            feedback = null;

            if (string.IsNullOrWhiteSpace(missionId) || string.IsNullOrWhiteSpace(objectiveId)
                || !definitions.TryGetValue(missionId, out var def)
                || !states.TryGetValue(missionId, out var state)
                || state.completed || state.status != MissionStatus.Active)
                return false;

            var objective = def.ObjectiveAt(state.progress);
            if (objective == null || !string.Equals(objective.objectiveId, objectiveId, StringComparison.Ordinal))
                return false;

            if (!string.IsNullOrWhiteSpace(objective.requiredItemId))
            {
                if (inventory == null || inventory.Count(objective.requiredItemId) <= 0)
                {
                    feedback = "Required item missing for this objective.";
                    return false;
                }
            }

            int next = state.progress + 1;
            bool completing = next >= def.EffectiveStepCount;
            int payout = completing ? ComputePayout(def, state) : 0;
            if (completing && payout > 0 && payout > int.MaxValue - economy.Balance)
            {
                feedback = "Wallet limit reached.";
                return false;
            }

            if (objective.consumeRequiredItem && !string.IsNullOrWhiteSpace(objective.requiredItemId) && inventory != null)
                inventory.TryRemove(objective.requiredItemId);

            if (!string.IsNullOrWhiteSpace(objective.grantItemId) && inventory != null)
                inventory.TryAdd(objective.grantItemId);

            state.progress = next;
            if (completing)
            {
                completedRecord = CompleteState(def, state, payout);
                feedback = def.title + " completed! Earned " + EconomyManager.FormatRupees(completedRecord.RewardPaid) + ".";
            }
            else
            {
                var nextObj = def.ObjectiveAt(state.progress);
                feedback = nextObj != null ? "Next objective: " + nextObj.description : "Objective updated.";
            }

            Changed?.Invoke();
            if (completedRecord != null) MissionCompleted?.Invoke(completedRecord);
            return true;
        }

        public bool Advance(string id, int amount = 1)
        {
            if (id == null || amount <= 0 || !definitions.TryGetValue(id, out var definition)
                || !states.TryGetValue(id, out var state) || state.completed || state.status != MissionStatus.Active) return false;
            int stepCount = definition.EffectiveStepCount;
            int next = (int)Math.Min((long)state.progress + amount, stepCount);
            bool completing = next == stepCount;
            int payout = completing ? ComputePayout(definition, state) : 0;
            // Do not partially complete a mission if its reward cannot fit in the wallet.
            if (completing && payout > 0 && payout > int.MaxValue - economy.Balance) return false;
            state.progress = next;
            MissionCompletionRecord record = null;
            if (completing) record = CompleteState(definition, state, payout);
            Changed?.Invoke();
            if (record != null) MissionCompleted?.Invoke(record);
            return true;
        }

        public bool Fail(string id, string reason)
        {
            if (id == null || !definitions.TryGetValue(id, out var def)
                || !states.TryGetValue(id, out var state)
                || state.completed || state.status != MissionStatus.Active)
                return false;
            state.status = MissionStatus.Failed;
            state.failureReason = string.IsNullOrWhiteSpace(reason) ? "Mission failed." : reason;
            if (TrackedMissionId == id) SelectNextTrackedMission();
            Changed?.Invoke();
            MissionFailed?.Invoke(def, state.failureReason);
            return true;
        }

        public void Tick(float deltaGameHours, PlayerNeeds needs = null)
        {
            if (float.IsNaN(deltaGameHours) || float.IsInfinity(deltaGameHours) || deltaGameHours <= 0f) return;
            List<string> expired = null;
            foreach (var pair in states)
            {
                var state = pair.Value;
                if (state.completed || state.status != MissionStatus.Active) continue;
                if (!definitions.TryGetValue(pair.Key, out var def)) continue;
                state.elapsedGameHours += deltaGameHours;
                if (def.timeLimitGameHours > 0f && state.elapsedGameHours >= def.timeLimitGameHours)
                {
                    if (expired == null) expired = new List<string>();
                    expired.Add(pair.Key);
                }
            }
            if (expired != null)
            {
                foreach (var id in expired) Fail(id, "Time limit expired before completion.");
            }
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
                var copy = value.Copy();
                if (copy.completed)
                {
                    copy.status = MissionStatus.Completed;
                    copy.rewardPaid = true;
                }
                else if (copy.status == MissionStatus.Completed)
                {
                    copy.completed = true;
                    copy.rewardPaid = true;
                }
                if (copy.attemptCount < 1) copy.attemptCount = 1;
                replacement.Add(copy.id, copy);
            }
            states.Clear();
            history.Clear();
            foreach (var pair in replacement)
            {
                states.Add(pair.Key, pair.Value);
                if (pair.Value.completed && definitions.TryGetValue(pair.Key, out var def))
                {
                    int recordedReward = pair.Value.paidReward > 0 ? pair.Value.paidReward : def.reward;
                    history.Add(new MissionCompletionRecord(def, recordedReward, economy.Balance));
                }
            }
            SelectNextTrackedMission();
            Changed?.Invoke();
        }

        private int ComputePayout(MissionDefinition definition, MissionProgress state)
        {
            if (state.rewardPaid || state.completed) return 0;
            if (RewardCalculator != null) return Math.Max(0, RewardCalculator(definition));
            return EconomyManager.CalculateReward(definition.reward, definition.bonusReward, 1f);
        }

        private MissionCompletionRecord CompleteState(MissionDefinition definition, MissionProgress state, int payout)
        {
            state.completed = true;
            state.status = MissionStatus.Completed;
            int actualPaid = 0;
            if (!state.rewardPaid && payout > 0)
            {
                if (economy.TryCredit(payout, "Mission: " + (string.IsNullOrWhiteSpace(definition.title) ? definition.id : definition.title)))
                {
                    actualPaid = payout;
                    state.rewardPaid = true;
                    state.paidReward = actualPaid;
                }
            }
            else
            {
                state.rewardPaid = true;
            }
            if (TrackedMissionId == definition.id) SelectNextTrackedMission();
            var record = new MissionCompletionRecord(definition, actualPaid, economy.Balance);
            history.Add(record);
            return record;
        }

        private void SelectNextTrackedMission()
        {
            TrackedMissionId = null;
            foreach (var def in orderedDefinitions)
            {
                if (states.TryGetValue(def.id, out var st) && !st.completed && st.status == MissionStatus.Active)
                {
                    TrackedMissionId = def.id;
                    return;
                }
            }
            foreach (var pair in states)
            {
                if (!pair.Value.completed && pair.Value.status == MissionStatus.Active)
                {
                    TrackedMissionId = pair.Key;
                    return;
                }
            }
        }
    }
}
