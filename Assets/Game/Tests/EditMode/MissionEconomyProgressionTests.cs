using System;
using System.IO;
using NUnit.Framework;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using SheruBhai.SaveSystem;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class MissionEconomyProgressionTests
    {
        private string tempDir;

        [SetUp] public void Setup() => tempDir = Path.Combine(Path.GetTempPath(), "SheruBhaiPhase6-" + Guid.NewGuid());
        [TearDown] public void Cleanup() { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); }

        [Test]
        public void AllThreePhase6MissionsLoadValidateAndHaveObjectivesMarkersAndUnlocks()
        {
            var delivery = Resources.Load<MissionDefinition>("Missions/VillageDelivery");
            var mechanic = Resources.Load<MissionDefinition>("Missions/MechanicJob");
            var errand = Resources.Load<MissionDefinition>("Missions/TownErrand");

            Assert.NotNull(delivery);
            Assert.NotNull(mechanic);
            Assert.NotNull(errand);

            Assert.DoesNotThrow(delivery.Validate);
            Assert.DoesNotThrow(mechanic.Validate);
            Assert.DoesNotThrow(errand.Validate);

            Assert.AreEqual("saanjh.mission.village_delivery", delivery.id);
            Assert.AreEqual(1, delivery.objectives.Length);
            Assert.Greater(delivery.timeLimitGameHours, 0f);
            Assert.AreEqual("delivery_ration_pack", delivery.startGrantItemId);
            Assert.AreEqual(ProgressionManager.KiranaDiscountUnlockId, delivery.unlockActivityId);

            Assert.AreEqual("saanjh.mission.mechanic_job", mechanic.id);
            Assert.AreEqual(2, mechanic.objectives.Length);
            Assert.AreEqual(ProgressionManager.GarageTuningUnlockId, mechanic.unlockActivityId);

            Assert.AreEqual("saanjh.mission.town_errand", errand.id);
            Assert.AreEqual(2, errand.objectives.Length);
            Assert.AreEqual("npc.resident.kamla", errand.objectives[1].targetNpcId);
            Assert.AreEqual(ProgressionManager.TrustedCourierUnlockId, errand.unlockActivityId);
        }

        [Test]
        public void EconomyTracksRupeeFormattingTotalsLedgerAndRewardCalculation()
        {
            var wallet = new EconomyManager(100);
            Assert.AreEqual("\u20B9100", EconomyManager.FormatRupees(wallet.Balance));
            Assert.IsTrue(wallet.CanAfford(100));
            Assert.IsFalse(wallet.CanAfford(101));
            Assert.IsFalse(wallet.CanAfford(0));

            Assert.IsTrue(wallet.TryCredit(180, "Mission: Village Delivery"));
            Assert.IsTrue(wallet.TrySpend(45, "Shop: Rice Sack"));
            Assert.IsFalse(wallet.TrySpend(500, "Invalid"));

            Assert.AreEqual(235, wallet.Balance);
            Assert.AreEqual(180, wallet.TotalEarned);
            Assert.AreEqual(45, wallet.TotalSpent);
            Assert.AreEqual(2, wallet.Transactions.Count);

            Assert.AreEqual(205, EconomyManager.CalculateReward(180, 25, 1f));
            Assert.AreEqual(0, EconomyManager.CalculateReward(-10, 0, 1f));
            Assert.AreEqual(0, EconomyManager.CalculateReward(100, 0, float.NaN));
        }

        [Test]
        public void MissionObjectivesRequireExactOrderItemsAndPayRewardStrictlyOnce()
        {
            var wallet = new EconomyManager(50);
            var missions = new MissionManager(wallet);
            var mechanic = Resources.Load<MissionDefinition>("Missions/MechanicJob");
            missions.Register(mechanic);

            var invObj = new GameObject("TestInventory");
            try
            {
                var inventory = invObj.AddComponent<PlayerInventory>();
                Assert.IsTrue(missions.Start(mechanic.id, inventory));

                // Out-of-order second objective must fail cleanly without touching wallet
                Assert.IsFalse(missions.TryCompleteObjective(mechanic.id, "repair_workbench", inventory, out _, out _));
                Assert.AreEqual(50, wallet.Balance);

                // Step 1: collect parts grants garage_repair_kit
                Assert.IsTrue(missions.TryCompleteObjective(mechanic.id, "collect_parts", inventory, out var step1Rec, out _));
                Assert.IsNull(step1Rec);
                Assert.AreEqual(1, inventory.Count("garage_repair_kit"));
                Assert.AreEqual(50, wallet.Balance);

                // Repeating step 1 must fail
                Assert.IsFalse(missions.TryCompleteObjective(mechanic.id, "collect_parts", inventory, out _, out _));
                Assert.AreEqual(1, inventory.Count("garage_repair_kit"));

                // Step 2: complete repair consumes kit and pays reward once
                Assert.IsTrue(missions.TryCompleteObjective(mechanic.id, "repair_workbench", inventory, out var doneRec, out _));
                Assert.NotNull(doneRec);
                Assert.AreEqual(mechanic.reward, doneRec.RewardPaid);
                Assert.AreEqual(0, inventory.Count("garage_repair_kit"));
                Assert.AreEqual(50 + mechanic.reward, wallet.Balance);

                // Repeated completion, advance, or restart must NEVER pay again
                Assert.IsFalse(missions.TryCompleteObjective(mechanic.id, "repair_workbench", inventory, out _, out _));
                Assert.IsFalse(missions.Advance(mechanic.id, 1));
                Assert.IsFalse(missions.Start(mechanic.id, inventory));
                Assert.IsFalse(missions.Retry(mechanic.id, inventory));
                Assert.AreEqual(50 + mechanic.reward, wallet.Balance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(invObj);
            }
        }

        [Test]
        public void TimedMissionFailsCleanlyWithoutPayingAndAllowsSingleRetryPayout()
        {
            var wallet = new EconomyManager(100);
            var missions = new MissionManager(wallet);
            var delivery = Resources.Load<MissionDefinition>("Missions/VillageDelivery");
            missions.Register(delivery);

            var invObj = new GameObject("TestInventory");
            try
            {
                var inventory = invObj.AddComponent<PlayerInventory>();
                Assert.IsTrue(missions.Start(delivery.id, inventory));
                Assert.AreEqual(1, inventory.Count("delivery_ration_pack"));

                // Expire 10-hour delivery window
                missions.Tick(10.5f);
                Assert.IsTrue(missions.TryGetState(delivery.id, out var failedState));
                Assert.AreEqual(MissionStatus.Failed, failedState.status);
                Assert.IsFalse(failedState.completed);
                Assert.AreEqual(100, wallet.Balance);

                // Cannot complete while failed
                Assert.IsFalse(missions.TryCompleteObjective(delivery.id, "deliver_ration", inventory, out _, out _));
                Assert.AreEqual(100, wallet.Balance);

                // Retry cleanly and finish once
                Assert.IsTrue(missions.Retry(delivery.id, inventory));
                Assert.IsTrue(missions.TryCompleteObjective(delivery.id, "deliver_ration", inventory, out var completed, out _));
                Assert.NotNull(completed);
                Assert.AreEqual(100 + delivery.reward, wallet.Balance);
                Assert.IsFalse(missions.Fail(delivery.id, "Too late"));
                Assert.AreEqual(100 + delivery.reward, wallet.Balance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(invObj);
            }
        }

        [Test]
        public void ProgressionTracksStatsRanksAndAppliesUnlockedDiscountAndCourierBonus()
        {
            var wallet = new EconomyManager(100);
            var missions = new MissionManager(wallet);
            var delivery = Resources.Load<MissionDefinition>("Missions/VillageDelivery");
            var mechanic = Resources.Load<MissionDefinition>("Missions/MechanicJob");
            var errand = Resources.Load<MissionDefinition>("Missions/TownErrand");
            missions.Register(delivery);
            missions.Register(mechanic);
            missions.Register(errand);

            var progression = new ProgressionManager(missions, wallet);
            Assert.AreEqual(1, progression.PlayerLevel);
            Assert.AreEqual("Newcomer", progression.PlayerRank);
            Assert.AreEqual(0f, progression.KiranaDiscountFraction);

            // Complete Town Errand first -> unlocks Trusted Courier (+25 bonus on subsequent delivery/mechanic jobs)
            missions.Start(errand.id);
            missions.Advance(errand.id, 2);
            Assert.IsTrue(progression.IsUnlocked(ProgressionManager.TrustedCourierUnlockId));
            Assert.AreEqual(1, progression.CompletedCount);
            Assert.AreEqual("Village Helper", progression.PlayerRank);
            Assert.AreEqual(delivery.reward + 25, progression.CalculateMissionReward(delivery));

            // Complete Village Delivery -> earns base + 25 courier bonus, unlocks 10% Kirana discount
            int beforeDelivery = wallet.Balance;
            missions.Start(delivery.id);
            missions.Advance(delivery.id, 1);
            Assert.AreEqual(beforeDelivery + delivery.reward + 25, wallet.Balance);
            Assert.IsTrue(progression.IsUnlocked(ProgressionManager.KiranaDiscountUnlockId));
            Assert.AreEqual(0.10f, progression.KiranaDiscountFraction);

            var kirana = Resources.Load<ShopCatalog>("Shops/KiranaShop");
            int discountedChai = ShopCatalog.EffectivePrice(kirana.items[0], progression.KiranaDiscountFraction);
            Assert.AreEqual(9, discountedChai);

            // Complete Mechanic Job -> unlocks Bike Tuning and reaches Level 4 Saanjh Trusted
            missions.Start(mechanic.id);
            missions.Advance(mechanic.id, 2);
            Assert.AreEqual(3, progression.CoreMissionsCompleted);
            Assert.AreEqual(4, progression.PlayerLevel);
            Assert.AreEqual("Saanjh Trusted", progression.PlayerRank);
            Assert.IsTrue(progression.IsUnlocked(ProgressionManager.GarageTuningUnlockId));
            Assert.That(progression.BikeTuningMultiplier, Is.EqualTo(1.10f).Within(0.001f));
        }

        [Test]
        public void SaveRoundTripPreservesEconomyTotalsAndSinglePayoutHistory()
        {
            var wallet = new EconomyManager(100);
            var missions = new MissionManager(wallet);
            var delivery = Resources.Load<MissionDefinition>("Missions/VillageDelivery");
            missions.Register(delivery);
            missions.Start(delivery.id);
            missions.Advance(delivery.id, 1);
            wallet.TrySpend(30, "Shop: Poha");

            var saves = new SaveManager(tempDir);
            Assert.IsTrue(saves.Save(new SaveData
            {
                balance = wallet.Balance,
                totalEarned = wallet.TotalEarned,
                totalSpent = wallet.TotalSpent,
                hour = 10f,
                volume = 0.8f,
                missions = missions.Capture()
            }, out string err), err);

            Assert.IsTrue(saves.TryLoad(out var loaded, out err), err);
            Assert.AreEqual(250, loaded.balance);
            Assert.AreEqual(180, loaded.totalEarned);
            Assert.AreEqual(30, loaded.totalSpent);
            Assert.AreEqual(1, loaded.missions.Count);
            Assert.IsTrue(loaded.missions[0].rewardPaid);

            var restoredWallet = new EconomyManager(0);
            restoredWallet.Restore(loaded.balance, loaded.totalEarned, loaded.totalSpent);
            var restoredMissions = new MissionManager(restoredWallet);
            restoredMissions.Register(delivery);
            restoredMissions.Restore(loaded.missions);

            // Cannot re-earn reward after reload
            Assert.IsFalse(restoredMissions.Advance(delivery.id, 1));
            Assert.IsFalse(restoredMissions.Retry(delivery.id));
            Assert.AreEqual(250, restoredWallet.Balance);
        }
    }
}
