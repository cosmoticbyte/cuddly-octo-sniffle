using System.Collections;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using SheruBhai.NPC;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class Phase6MissionsPlayTests
    {
        private GameManager game;
        private WorldBootstrap world;
        private PlayerMotor motor;
        private PlayerInteractor interactor;
        private PlayerInventory inventory;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
            game = GameManager.Instance;
            game.NewGame();
            yield return WaitFor("SaanjhValley");
            yield return null;
            world = Object.FindFirstObjectByType<WorldBootstrap>();
            Assert.NotNull(world);
            motor = game.Players.Current.GetComponent<PlayerMotor>();
            interactor = motor.GetComponent<PlayerInteractor>();
            inventory = motor.GetComponent<PlayerInventory>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AllThreeMissionsCompleteEndToEndWithSinglePayoutAndProgressionUnlocks()
        {
            Assert.NotNull(world.MissionMarker);
            StringAssert.Contains("\u20B9", game.UI.Hud.WalletDisplayText);

            // =========================================================
            // MISSION 1: VILLAGE DELIVERY (Ramesh Kirana -> Neem House 3)
            // =========================================================
            var ramesh = FindNpc(NpcRole.Shopkeeper);
            Assert.NotNull(ramesh);
            int balance0 = game.Economy.Balance;

            yield return InteractWithNpc(ramesh);
            Assert.IsTrue(game.UI.Dialogue.IsOpen);
            Assert.IsTrue(game.UI.Dialogue.CurrentSession.HasSecondaryAction);
            game.UI.Dialogue.SecondaryActionButton.onClick.Invoke(); // Accept Village Delivery
            Assert.IsFalse(game.UI.Dialogue.IsOpen);
            Assert.AreEqual(1, inventory.Count("delivery_ration_pack"));
            Assert.IsTrue(world.MissionMarker.IsMarkerVisible);

            var deliveryPoint = FindObjective("saanjh.mission.village_delivery", "deliver_ration");
            Assert.NotNull(deliveryPoint);
            yield return InteractWithWorldPoint(deliveryPoint);

            Assert.AreEqual(0, inventory.Count("delivery_ration_pack"));
            Assert.AreEqual(balance0 + 180, game.Economy.Balance);
            Assert.IsTrue(game.UI.MissionComplete.IsOpen);
            StringAssert.Contains("Village Delivery", game.UI.MissionComplete.TitleText);
            StringAssert.Contains("\u20B9180", game.UI.MissionComplete.RewardText);
            game.UI.MissionComplete.ContinueButton.onClick.Invoke();
            Assert.IsFalse(game.UI.MissionComplete.IsOpen);

            // Repeated interaction with delivery box and Ramesh must NOT add money
            Assert.IsFalse(interactor.TryInteract());
            yield return InteractWithNpc(ramesh);
            Assert.IsFalse(game.UI.Dialogue.CurrentSession.HasSecondaryAction);
            game.UI.Dialogue.CloseButton.onClick.Invoke();
            Assert.AreEqual(balance0 + 180, game.Economy.Balance);

            // Verify Kirana 10% discount unlocked and applied cleanly
            Assert.IsTrue(game.Progression.IsUnlocked(ProgressionManager.KiranaDiscountUnlockId));
            yield return InteractWithNpc(ramesh);
            game.UI.Dialogue.ActionButton.onClick.Invoke(); // Open Shop
            Assert.IsTrue(game.UI.Shop.IsOpen);
            int beforeChai = game.Economy.Balance;
            game.UI.Shop.BuyButtons[0].onClick.Invoke(); // Masala Chai Rs 10 -> Rs 9 with 10% discount
            Assert.AreEqual(beforeChai - 9, game.Economy.Balance);
            game.UI.Shop.CloseButton.onClick.Invoke();

            // =========================================================
            // MISSION 2: MECHANIC JOB (Ustad Rafiq -> Parts Crate -> Repair Bay)
            // =========================================================
            var rafiq = FindNpc(NpcRole.Mechanic);
            Assert.NotNull(rafiq);
            int balance1 = game.Economy.Balance;

            yield return InteractWithNpc(rafiq);
            Assert.IsTrue(game.UI.Dialogue.CurrentSession.HasSecondaryAction);
            game.UI.Dialogue.SecondaryActionButton.onClick.Invoke(); // Accept Mechanic Job
            Assert.IsTrue(world.MissionMarker.IsMarkerVisible);

            var partsCrate = FindObjective("saanjh.mission.mechanic_job", "collect_parts");
            var repairBay = FindObjective("saanjh.mission.mechanic_job", "repair_workbench");
            Assert.NotNull(partsCrate); Assert.NotNull(repairBay);

            yield return InteractWithWorldPoint(partsCrate);
            Assert.AreEqual(1, inventory.Count("garage_repair_kit"));
            Assert.AreEqual(balance1, game.Economy.Balance);

            yield return InteractWithWorldPoint(repairBay);
            Assert.AreEqual(0, inventory.Count("garage_repair_kit"));
            Assert.AreEqual(balance1 + 260, game.Economy.Balance);
            Assert.IsTrue(game.UI.MissionComplete.IsOpen);
            game.UI.MissionComplete.ContinueButton.onClick.Invoke();

            // Repeated interaction must NOT pay again
            Assert.IsFalse(interactor.TryInteract());
            Assert.AreEqual(balance1 + 260, game.Economy.Balance);
            Assert.IsTrue(game.Progression.IsUnlocked(ProgressionManager.GarageTuningUnlockId));
            Assert.That(game.Progression.BikeTuningMultiplier, Is.EqualTo(1.10f).Within(0.001f));

            // =========================================================
            // MISSION 3: TOWN ERRAND (Kamla Chachi -> Saanjh Haat -> Kamla Chachi)
            // =========================================================
            var kamla = FindNpc(NpcRole.VillageResident);
            Assert.NotNull(kamla);
            int balance2 = game.Economy.Balance;

            yield return InteractWithNpc(kamla);
            Assert.IsTrue(game.UI.Dialogue.CurrentSession.HasAction);
            game.UI.Dialogue.ActionButton.onClick.Invoke(); // Accept Town Errand
            Assert.IsTrue(world.MissionMarker.IsMarkerVisible);

            var spiceStall = FindObjective("saanjh.mission.town_errand", "collect_spices");
            Assert.NotNull(spiceStall);
            yield return InteractWithWorldPoint(spiceStall);
            Assert.AreEqual(1, inventory.Count("haat_spice_bundle"));
            Assert.AreEqual(balance2, game.Economy.Balance);

            // Return to Kamla Chachi to complete and get paid
            yield return InteractWithNpc(kamla);
            Assert.IsTrue(game.UI.Dialogue.CurrentSession.HasAction);
            game.UI.Dialogue.ActionButton.onClick.Invoke(); // Complete Mission -> closes Dialogue and pops MissionComplete!
            Assert.IsFalse(game.UI.Dialogue.IsOpen);
            Assert.AreEqual(0, inventory.Count("haat_spice_bundle"));
            Assert.AreEqual(balance2 + 220, game.Economy.Balance);
            Assert.IsTrue(game.UI.MissionComplete.IsOpen);
            game.UI.MissionComplete.ContinueButton.onClick.Invoke();

            // Repeated conversation with Kamla Chachi must NEVER pay again
            yield return InteractWithNpc(kamla);
            Assert.IsFalse(game.UI.Dialogue.CurrentSession.HasAction);
            game.UI.Dialogue.CloseButton.onClick.Invoke();
            Assert.AreEqual(balance2 + 220, game.Economy.Balance);

            // Verify Progression & Mission Panel UI
            Assert.AreEqual(3, game.Progression.CoreMissionsCompleted);
            Assert.AreEqual(3, game.Progression.CompletedCount);
            Assert.AreEqual("Saanjh Trusted", game.Progression.PlayerRank);
            Assert.IsTrue(game.Progression.IsUnlocked(ProgressionManager.TrustedCourierUnlockId));

            game.UI.Hud.MissionsButton.onClick.Invoke();
            Assert.IsTrue(game.UI.Missions.IsOpen);
            StringAssert.Contains("Saanjh Trusted", game.UI.Missions.HeaderText);
            StringAssert.Contains("Kirana Discount", game.UI.Missions.UnlocksSummaryText);
            game.UI.Missions.CloseButton.onClick.Invoke();
            Assert.IsFalse(game.UI.Missions.IsOpen);
        }

        [UnityTest]
        public IEnumerator VillageDeliveryTimeoutFailsWithoutRewardAndAllowsCleanRetry()
        {
            var ramesh = FindNpc(NpcRole.Shopkeeper);
            int startMoney = game.Economy.Balance;

            yield return InteractWithNpc(ramesh);
            game.UI.Dialogue.SecondaryActionButton.onClick.Invoke(); // Accept Village Delivery

            // Expire 10-hour delivery window
            game.Missions.Tick(11f);
            Assert.IsTrue(game.Missions.TryGetState("saanjh.mission.village_delivery", out var st));
            Assert.AreEqual(MissionStatus.Failed, st.status);
            Assert.AreEqual(startMoney, game.Economy.Balance);

            // Retry with Ramesh and complete delivery once
            yield return InteractWithNpc(ramesh);
            Assert.AreEqual("Retry Mission", game.UI.Dialogue.CurrentSession.SecondaryActionLabel);
            game.UI.Dialogue.SecondaryActionButton.onClick.Invoke();

            var deliveryPoint = FindObjective("saanjh.mission.village_delivery", "deliver_ration");
            yield return InteractWithWorldPoint(deliveryPoint);
            Assert.AreEqual(startMoney + 180, game.Economy.Balance);
            if (game.UI.MissionComplete.IsOpen) game.UI.MissionComplete.ContinueButton.onClick.Invoke();
        }

        private NpcController FindNpc(NpcRole role)
        {
            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (npc.Definition != null && npc.Definition.role == role) return npc;
            return null;
        }

        private MissionObjectiveInteractable FindObjective(string missionId, string objectiveId)
        {
            foreach (var obj in Object.FindObjectsByType<MissionObjectiveInteractable>(FindObjectsSortMode.None))
                if (obj.missionId == missionId && obj.objectiveId == objectiveId) return obj;
            return null;
        }

        private IEnumerator InteractWithNpc(NpcController npc)
        {
            Vector3 front = npc.transform.position + npc.transform.forward * 1.4f + Vector3.up * 0.15f;
            game.Players.Teleport(front, Quaternion.LookRotation(npc.transform.position - front, Vector3.up));
            Physics.SyncTransforms();
            yield return null;
            interactor.Scan();
            Assert.IsTrue(interactor.TryInteract(), "Failed to talk to " + npc.Definition.npcName);
        }

        private IEnumerator InteractWithWorldPoint(MissionObjectiveInteractable target)
        {
            Vector3 stand = target.transform.position + new Vector3(-1.3f, 0.15f, -0.5f);
            game.Players.Teleport(stand, Quaternion.LookRotation(target.transform.position - stand, Vector3.up));
            Physics.SyncTransforms();
            yield return null;
            interactor.Scan();
            Assert.AreSame(target, interactor.Target, "Interactor did not target " + target.displayName);
            Assert.IsTrue(interactor.TryInteract(), "Failed to interact with " + target.displayName);
            yield return null;
        }

        private static IEnumerator WaitFor(string name)
        {
            float limit = Time.realtimeSinceStartup + 25f;
            while ((SceneManager.GetActiveScene().name != name || (GameManager.Instance != null && GameManager.Instance.Scenes.IsLoading)) && Time.realtimeSinceStartup < limit)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }
    }
}
