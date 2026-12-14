using System.Collections;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using SheruBhai.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class Phase7UiInventorySavePlayTests
    {
        [UnityTest]
        public IEnumerator FullSaveSurvivesSimulatedRestartAndRestoresPositionRotationMoneyInventoryMissionsAndTime()
        {
            yield return BootToMainMenu();
            var game = GameManager.Instance;
            game.NewGame(true);
            yield return WaitFor("SaanjhValley");
            yield return null;

            // Establish rich gameplay state to save
            Vector3 savedPos = new Vector3(16.5f, 0.25f, -54.0f);
            float savedYaw = 142f;
            game.Players.Teleport(savedPos, Quaternion.Euler(0f, savedYaw, 0f));
            Physics.SyncTransforms();

            var inv = game.Players.Current.GetComponent<PlayerInventory>();
            inv.Clear();
            Assert.IsTrue(inv.TryAdd("masala_chai", 3));
            Assert.IsTrue(inv.TryAdd("poha_plate", 2));
            game.Economy.Restore(740, 320, 80);
            game.World.Restore(15.5f);
            game.Needs.Restore(68f, 72f, 64f);

            // Complete Village Delivery and advance Mechanic Job to step 1
            game.Missions.Start("saanjh.mission.village_delivery");
            game.Missions.Advance("saanjh.mission.village_delivery", 1);
            game.Economy.Restore(740, 320, 80);
            game.Missions.Start("saanjh.mission.mechanic_job");
            game.Missions.Advance("saanjh.mission.mechanic_job", 1);

            Assert.IsTrue(game.SaveGame());
            Assert.IsTrue(game.HasSave());

            // Simulate full application restart: destroy GameManager and boot from Bootstrap
            Object.Destroy(game.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
            game = GameManager.Instance;
            Assert.IsTrue(game.HasSave());
            Assert.IsTrue(game.UI.ContinueButton.interactable);

            // Tap Continue on Main Menu
            game.UI.ContinueButton.onClick.Invoke();
            yield return WaitFor("SaanjhValley");
            yield return null;
            yield return null;

            // Verify every saved field restored accurately
            Assert.Less(Vector3.Distance(savedPos, game.Players.Current.position), 0.35f, "Player position not restored.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(savedYaw, game.Players.Current.eulerAngles.y)), 2.0f, "Player rotation not restored.");
            Assert.AreEqual(740, game.Economy.Balance);
            Assert.AreEqual(320, game.Economy.TotalEarned);
            Assert.AreEqual(80, game.Economy.TotalSpent);
            Assert.That(game.World.Hour, Is.EqualTo(15.5f).Within(0.15f));
            Assert.That(game.Needs.Energy, Is.EqualTo(68f).Within(1f));

            var restoredInv = game.Players.Current.GetComponent<PlayerInventory>();
            Assert.AreEqual(3, restoredInv.Count("masala_chai"));
            Assert.AreEqual(2, restoredInv.Count("poha_plate"));

            Assert.IsTrue(game.Missions.TryGetState("saanjh.mission.village_delivery", out var st1));
            Assert.IsTrue(st1.completed);
            Assert.IsTrue(st1.rewardPaid);
            Assert.IsTrue(game.Missions.TryGetState("saanjh.mission.mechanic_job", out var st2));
            Assert.AreEqual(1, st2.progress);
            Assert.IsFalse(st2.completed);
            Assert.AreEqual("saanjh.mission.mechanic_job", game.Missions.TrackedMissionId);

            // Verify New Game modal handles existing save properly
            game.ReturnToMenu();
            yield return WaitFor("MainMenu");
            yield return null;
            Assert.IsTrue(game.HasSave());
            game.UI.PlayButton.onClick.Invoke();
            Assert.IsTrue(game.UI.IsNewGameConfirmOpen);
            game.UI.ConfirmNewGameButton.onClick.Invoke();
            yield return WaitFor("SaanjhValley");
            yield return null;

            Assert.IsFalse(game.HasSave(), "Old save should be cleared when confirming New Game.");
            Assert.AreEqual(game.Settings.startingMoney, game.Economy.Balance);
            Assert.AreEqual(0, game.Players.Current.GetComponent<PlayerInventory>().DistinctItemCount);
            Assert.AreEqual(0, game.Progression.CompletedCount);
        }

        [UnityTest]
        public IEnumerator InventorySettingsAboutPauseAndResponsiveAndroidScalingWork()
        {
            yield return BootToMainMenu();
            var game = GameManager.Instance;

            // Main Menu About & Settings panels
            game.UI.AboutButton.onClick.Invoke();
            Assert.IsTrue(game.UI.About.IsOpen);
            game.UI.About.CloseButton.onClick.Invoke();
            Assert.IsFalse(game.UI.About.IsOpen);

            game.UI.MenuSettingsButton.onClick.Invoke();
            Assert.IsTrue(game.UI.Settings.IsOpen);
            game.UI.Settings.LowQualityButton.onClick.Invoke();
            Assert.AreEqual(GraphicsQualityPreset.Low, game.UserSettings.GraphicsQuality);
            game.UI.Settings.MusicDownButton.onClick.Invoke();
            game.UI.Settings.ControlUpButton.onClick.Invoke();
            game.UI.Settings.ResetButton.onClick.Invoke();
            Assert.AreEqual(GraphicsQualityPreset.Medium, game.UserSettings.GraphicsQuality);
            game.UI.Settings.CloseButton.onClick.Invoke();

            // Enter world & test HUD MiniMap + Inventory UI (Add / Use / Remove / Mission item lock)
            game.NewGame(true);
            yield return WaitFor("SaanjhValley");
            yield return null;
            Assert.IsTrue(game.UI.Hud.MiniMap.IsVisible);

            var inv = game.Players.Current.GetComponent<PlayerInventory>();
            inv.TryAdd("masala_chai", 2);
            inv.TryAdd("delivery_ration_pack", 1);
            game.Needs.Restore(50f, 60f, 40f);

            game.UI.Hud.InventoryButton.onClick.Invoke();
            Assert.IsTrue(game.UI.Inventory.IsOpen);
            // Slot 0 = delivery_ration_pack, Slot 1 = masala_chai (alphabetical)
            game.UI.Inventory.SelectSlot(0);
            Assert.IsFalse(game.UI.Inventory.UseSelected());
            Assert.IsFalse(game.UI.Inventory.RemoveSelected());

            game.UI.Inventory.SelectSlot(1);
            Assert.IsTrue(game.UI.Inventory.UseSelected());
            Assert.AreEqual(1, inv.Count("masala_chai"));
            Assert.Greater(game.Needs.Energy, 50f);
            Assert.IsTrue(game.UI.Inventory.RemoveSelected());
            Assert.AreEqual(0, inv.Count("masala_chai"));
            game.UI.Inventory.CloseButton.onClick.Invoke();

            // Pause menu Settings + Save + Resume
            game.TogglePause();
            Assert.AreEqual(GameState.Paused, game.State);
            game.UI.PauseSettingsButton.onClick.Invoke();
            Assert.IsTrue(game.UI.Settings.IsOpen);
            game.UI.Settings.CloseButton.onClick.Invoke();
            game.UI.SaveButton.onClick.Invoke();
            Assert.IsTrue(game.HasSave());
            game.UI.ResumeButton.onClick.Invoke();
            Assert.AreEqual(GameState.Playing, game.State);

            // Responsive scaling across Android screen sizes & notch safe areas
            var profiles = new[]
            {
                (1280, 720, new Rect(0, 0, 1280, 720)),       // 16:9 HD
                (2340, 1080, new Rect(88, 0, 2164, 1080)),    // 19.5:9 notched Android phone
                (2400, 1080, new Rect(96, 24, 2208, 1056)),   // 20:9 modern Android phone
                (1920, 1200, new Rect(0, 0, 1920, 1200))      // 16:10 Android tablet
            };
            foreach (var p in profiles)
            {
                game.UI.ApplySafeArea(p.Item3, p.Item1, p.Item2);
                Assert.GreaterOrEqual(game.UI.SafeAreaRect.anchorMin.x, 0f);
                Assert.LessOrEqual(game.UI.SafeAreaRect.anchorMax.x, 1f);
                Assert.Greater(game.UI.SafeAreaRect.anchorMax.x, game.UI.SafeAreaRect.anchorMin.x);
                Assert.Greater(game.UI.Scaler.matchWidthOrHeight, 0.3f);
                Assert.Less(game.UI.Scaler.matchWidthOrHeight, 0.8f);
            }

            // Cleanup test save
            game.Saves.DeleteSave();
            yield return null;
        }

        private static IEnumerator BootToMainMenu()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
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
