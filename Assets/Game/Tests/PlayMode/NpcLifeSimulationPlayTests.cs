using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using SheruBhai.NPC;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class NpcLifeSimulationPlayTests
    {
        private GameManager game;
        private WorldBootstrap world;
        private PlayerMotor motor;
        private PlayerInteractor interactor;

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
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuntimeNavMeshBuildsAndAllFiveNpcsAreInteractable()
        {
            Assert.NotNull(world.NavMeshHost);
            Assert.IsTrue(world.NavMeshHost.IsBuilt, "Runtime NavMesh must be built for NPC movement.");

            var npcs = Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(npcs.Length, 5);
            var roles = new HashSet<NpcRole>();

            foreach (var npc in npcs)
            {
                roles.Add(npc.Definition.role);
                Assert.IsTrue(npc.Agent.isOnNavMesh, npc.Definition.npcName + " must be placed on NavMesh.");

                Vector3 front = npc.transform.position + npc.transform.forward * 1.4f + Vector3.up * 0.15f;
                game.Players.Teleport(front, Quaternion.LookRotation(npc.transform.position - front, Vector3.up));
                Physics.SyncTransforms();
                yield return null;

                interactor.Scan();
                Assert.AreSame(npc.GetComponent<NpcInteractable>(), interactor.Target, "Player should target " + npc.Definition.npcName);
                Assert.IsTrue(interactor.TryInteract());
                Assert.IsTrue(game.UI.Dialogue.IsOpen);
                Assert.IsTrue(npc.IsTalking);
                Assert.AreEqual(npc.Definition.npcName, game.UI.Dialogue.CurrentSession.SpeakerName);

                // Exercise Continue and Close buttons on Dialogue UI
                game.UI.Dialogue.ContinueButton.onClick.Invoke();
                if (game.UI.Dialogue.IsOpen) game.UI.Dialogue.CloseButton.onClick.Invoke();
                Assert.IsFalse(game.UI.Dialogue.IsOpen);
                Assert.IsFalse(npc.IsTalking);
            }

            Assert.AreEqual(5, roles.Count, "All five distinct NPC roles must be present.");
        }

        [UnityTest]
        public IEnumerator NpcSchedulesTriggerNavMeshWalkingAcrossTimeOfDay()
        {
            NpcController farmer = null;
            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (npc.Definition.role == NpcRole.Farmer) farmer = npc;
            Assert.NotNull(farmer);

            game.World.Restore(8f);
            farmer.TickAi(0.05f, 8f);
            string morningActivity = farmer.CurrentActivity;
            Vector3 startPos = farmer.transform.position;

            game.World.Restore(12.5f);
            farmer.TickAi(0.05f, 12.5f);
            Assert.AreNotEqual(morningActivity, farmer.CurrentActivity);
            Assert.AreEqual(NpcBehaviorState.Walking, farmer.Behavior);

            yield return new WaitForSeconds(0.9f);
            Assert.Greater(Vector3.Distance(startPos, farmer.transform.position), 0.35f, "Farmer NavMeshAgent should walk toward midday location.");
        }

        [UnityTest]
        public IEnumerator MissionGiverDialogueAndCommunityTalksCompleteMissionOnce()
        {
            NpcController sarpanch = null, ramesh = null, hariram = null;
            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
            {
                if (npc.Definition.role == NpcRole.MissionGiver) sarpanch = npc;
                if (npc.Definition.role == NpcRole.Shopkeeper) ramesh = npc;
                if (npc.Definition.role == NpcRole.Farmer) hariram = npc;
            }
            Assert.NotNull(sarpanch); Assert.NotNull(ramesh); Assert.NotNull(hariram);

            int startBalance = game.Economy.Balance;
            yield return InteractWithNpc(sarpanch);
            Assert.IsTrue(game.UI.Dialogue.IsOpen);
            Assert.IsTrue(game.UI.Dialogue.CurrentSession.HasAction);
            game.UI.Dialogue.ActionButton.onClick.Invoke();
            Assert.IsFalse(game.UI.Dialogue.IsOpen);
            Assert.IsTrue(game.Missions.TryGetState("saanjh.npc.community_check", out var progress));
            Assert.AreEqual(0, progress.progress);

            // Talk to Ramesh twice: must only count once
            yield return InteractWithNpc(ramesh);
            game.UI.Dialogue.CloseButton.onClick.Invoke();
            yield return InteractWithNpc(ramesh);
            game.UI.Dialogue.CloseButton.onClick.Invoke();
            Assert.IsTrue(game.Missions.TryGetState("saanjh.npc.community_check", out progress));
            Assert.AreEqual(1, progress.progress);
            Assert.IsFalse(progress.completed);

            // Talk to Hariram: completes mission and credits Rs 150 once
            yield return InteractWithNpc(hariram);
            game.UI.Dialogue.CloseButton.onClick.Invoke();
            Assert.IsTrue(game.Missions.TryGetState("saanjh.npc.community_check", out progress));
            Assert.IsTrue(progress.completed);
            Assert.AreEqual(startBalance + 150, game.Economy.Balance);
        }

        [UnityTest]
        public IEnumerator ShopUiDisplaysMoneyPurchasesAffordableItemsAndRejectsInsufficientFunds()
        {
            NpcController ramesh = null;
            foreach (var npc in Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (npc.Definition.role == NpcRole.Shopkeeper) ramesh = npc;
            Assert.NotNull(ramesh);

            game.Needs.Restore(50f, 50f, 40f);
            int balanceBefore = game.Economy.Balance;
            yield return InteractWithNpc(ramesh);
            Assert.IsTrue(game.UI.Dialogue.IsOpen);
            game.UI.Dialogue.ActionButton.onClick.Invoke(); // Open Shop

            Assert.IsFalse(game.UI.Dialogue.IsOpen);
            Assert.IsTrue(game.UI.Shop.IsOpen);
            Assert.IsTrue(ramesh.IsTalking, "Shopkeeper should remain engaged while player browses shop.");
            Assert.GreaterOrEqual(game.UI.Shop.BuyButtons.Count, 4);

            // Buy Masala Chai (Rs 10)
            game.UI.Shop.BuyButtons[0].onClick.Invoke();
            Assert.AreEqual(balanceBefore - 10, game.Economy.Balance);
            Assert.AreEqual(1, motor.GetComponent<PlayerInventory>().Count("masala_chai"));
            Assert.Greater(game.Needs.Energy, 50f);
            StringAssert.Contains("Bought", game.UI.Shop.ConfirmationText);

            // Insufficient funds rejected cleanly
            game.Economy.Restore(0);
            game.UI.Shop.BuyButtons[0].onClick.Invoke();
            Assert.AreEqual(0, game.Economy.Balance);
            StringAssert.Contains("Not enough money", game.UI.Shop.ConfirmationText);

            game.UI.Shop.CloseButton.onClick.Invoke();
            Assert.IsFalse(game.UI.Shop.IsOpen);
            Assert.IsFalse(ramesh.IsTalking);
        }

        [UnityTest]
        public IEnumerator HomeSleepAndFreshenUpUpdateClockLightingAndNeeds()
        {
            HomeBedInteractable bed = null, matka = null;
            foreach (var home in Object.FindObjectsByType<HomeBedInteractable>(FindObjectsSortMode.None))
            {
                if (home.actionKind == HomeActionKind.SleepBed) bed = home;
                if (home.actionKind == HomeActionKind.HomeFreshenUp) matka = home;
            }
            Assert.NotNull(bed); Assert.NotNull(matka);

            game.World.Restore(22f);
            game.Needs.Restore(25f, 70f, 45f);
            var ctx = new InteractionContext(motor.transform, game.Economy, game.Missions, _ => { });
            Assert.IsTrue(bed.Interact(ctx));
            Assert.That(game.World.Hour, Is.EqualTo(5f).Within(0.05f));
            Assert.AreEqual(100f, game.Needs.Energy);

            float thirstBefore = game.Needs.Thirst;
            Assert.IsTrue(matka.Interact(ctx));
            Assert.Greater(game.Needs.Thirst, thirstBefore);
            yield return null;
        }

        private IEnumerator InteractWithNpc(NpcController npc)
        {
            Vector3 front = npc.transform.position + npc.transform.forward * 1.4f + Vector3.up * 0.15f;
            game.Players.Teleport(front, Quaternion.LookRotation(npc.transform.position - front, Vector3.up));
            Physics.SyncTransforms();
            yield return null;
            interactor.Scan();
            Assert.IsTrue(interactor.TryInteract(), "Failed to interact with " + npc.Definition.npcName);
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
