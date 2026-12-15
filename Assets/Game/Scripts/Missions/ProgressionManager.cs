using System;
using System.Collections.Generic;
using SheruBhai.Economy;

namespace SheruBhai.Mission
{
    public sealed class UnlockedActivity
    {
        public string Id { get; }
        public string Title { get; }
        public string SourceMissionTitle { get; }

        public UnlockedActivity(string id, string title, string sourceMissionTitle)
        {
            Id = id;
            Title = title;
            SourceMissionTitle = sourceMissionTitle;
        }
    }

    public sealed class ProgressionManager
    {
        public const string KiranaDiscountUnlockId = "unlock.kirana_discount";
        public const string GarageTuningUnlockId = "unlock.garage_tuning";
        public const string TrustedCourierUnlockId = "unlock.bazaar_courier";

        private static readonly string[] Phase6CoreMissionIds =
        {
            "saanjh.mission.village_delivery",
            "saanjh.mission.mechanic_job",
            "saanjh.mission.town_errand"
        };

        private readonly MissionManager missions;
        private readonly EconomyManager economy;
        private readonly List<UnlockedActivity> unlocks = new List<UnlockedActivity>();
        private readonly HashSet<string> unlockIds = new HashSet<string>();

        public int CompletedCount { get; private set; }
        public int ActiveCount { get; private set; }
        public int FailedCount { get; private set; }
        public int CoreMissionsCompleted { get; private set; }
        public int TotalRegisteredMissions => missions.AllDefinitions.Count;
        public int TotalMissionRewardsEarned { get; private set; }
        public float OverallProgress => TotalRegisteredMissions > 0 ? (float)CompletedCount / TotalRegisteredMissions : 0f;
        public int PlayerLevel { get; private set; } = 1;
        public string PlayerRank { get; private set; } = "Newcomer";
        public IReadOnlyList<UnlockedActivity> UnlockedActivities => unlocks;

        public float KiranaDiscountFraction => IsUnlocked(KiranaDiscountUnlockId) ? 0.10f : 0f;
        public float BikeTuningMultiplier => IsUnlocked(GarageTuningUnlockId) ? 1.10f : 1f;
        public int TrustedCourierBonusRupees => IsUnlocked(TrustedCourierUnlockId) ? 25 : 0;

        public event Action Changed;

        public ProgressionManager(MissionManager missionManager, EconomyManager economyManager)
        {
            missions = missionManager ?? throw new ArgumentNullException(nameof(missionManager));
            economy = economyManager ?? throw new ArgumentNullException(nameof(economyManager));
            missions.RewardCalculator = CalculateMissionReward;
            missions.Changed += Recalculate;
            Recalculate();
        }

        public bool IsUnlocked(string activityId) => !string.IsNullOrWhiteSpace(activityId) && unlockIds.Contains(activityId);

        public int CalculateMissionReward(MissionDefinition definition)
        {
            if (definition == null) return 0;
            // Apply Trusted Courier bonus only to delivery/errand/mechanic jobs after it is unlocked,
            // leaving earlier Phase 1-5 missions at their exact base reward.
            bool eligibleForCourierBonus = IsUnlocked(TrustedCourierUnlockId)
                && (definition.category == MissionCategory.Delivery
                    || definition.category == MissionCategory.Mechanic
                    || definition.category == MissionCategory.Errand);
            int extra = definition.bonusReward + (eligibleForCourierBonus ? TrustedCourierBonusRupees : 0);
            return EconomyManager.CalculateReward(definition.reward, extra, 1f);
        }

        public void Recalculate()
        {
            CompletedCount = 0;
            ActiveCount = 0;
            FailedCount = 0;
            CoreMissionsCompleted = 0;
            TotalMissionRewardsEarned = 0;
            unlocks.Clear();
            unlockIds.Clear();

            var coreSet = new HashSet<string>(Phase6CoreMissionIds);
            foreach (var state in missions.Capture())
            {
                if (state.completed || state.status == MissionStatus.Completed)
                {
                    CompletedCount++;
                    if (coreSet.Contains(state.id)) CoreMissionsCompleted++;
                    var def = missions.GetDefinition(state.id);
                    int earned = state.paidReward > 0 ? state.paidReward : (def != null ? def.reward : 0);
                    TotalMissionRewardsEarned += earned;
                    if (def != null && !string.IsNullOrWhiteSpace(def.unlockActivityId) && unlockIds.Add(def.unlockActivityId))
                    {
                        string label = string.IsNullOrWhiteSpace(def.unlockActivityTitle) ? def.unlockActivityId : def.unlockActivityTitle;
                        unlocks.Add(new UnlockedActivity(def.unlockActivityId, label, def.title));
                    }
                }
                else if (state.status == MissionStatus.Failed)
                {
                    FailedCount++;
                }
                else
                {
                    ActiveCount++;
                }
            }

            if (CompletedCount >= 5) { PlayerLevel = 5; PlayerRank = "Valley Legend"; }
            else if (CompletedCount >= 3) { PlayerLevel = 4; PlayerRank = "Saanjh Trusted"; }
            else if (CompletedCount >= 2) { PlayerLevel = 3; PlayerRank = "Reliable Rider"; }
            else if (CompletedCount >= 1) { PlayerLevel = 2; PlayerRank = "Village Helper"; }
            else { PlayerLevel = 1; PlayerRank = "Newcomer"; }

            Changed?.Invoke();
        }
    }
}
