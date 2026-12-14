using System.Collections;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class Phase8ReleasePlayTests
    {
        [UnityTest]
        public IEnumerator OptimizationsQualityTiersPoolingAndPerformanceMonitorWorkInWorld()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
            var game = GameManager.Instance;
            game.NewGame(true);
            yield return WaitFor("SaanjhValley");

            // Collect live frame samples through PerformanceMonitor
            for (int i = 0; i < 15; i++) yield return null;
            Assert.NotNull(game.Performance);
            Assert.GreaterOrEqual(game.Performance.SampleCount, 10);
            Assert.Greater(game.Performance.AverageFps, 0f);

            // Verify static batch root exists
            var world = Object.FindFirstObjectByType<WorldBootstrap>();
            Assert.NotNull(world);
            Assert.NotNull(world.Content.Find("StaticWorldBatch"));

            // Verify Low / Medium / High presets dynamically tune camera & terrain
            game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.Low);
            Assert.That(UnityEngine.Camera.main.farClipPlane, Is.EqualTo(155f).Within(1f));
            Assert.That(Terrain.activeTerrain.heightmapPixelError, Is.EqualTo(14f).Within(0.5f));

            game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.High);
            Assert.That(UnityEngine.Camera.main.farClipPlane, Is.EqualTo(245f).Within(1f));
            Assert.That(Terrain.activeTerrain.heightmapPixelError, Is.EqualTo(5f).Within(0.5f));

            game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.Medium);
            Assert.That(UnityEngine.Camera.main.farClipPlane, Is.EqualTo(200f).Within(1f));

            // Verify pooled ShopPanel & MissionPanel reopen cleanly without errors
            var kirana = Resources.Load<ShopCatalog>("Shops/KiranaShop");
            var garage = Resources.Load<ShopCatalog>("Shops/GarageShop");
            var inv = game.Players.Current.GetComponent<PlayerInventory>();
            game.UI.OpenShop(kirana, inv);
            Assert.AreEqual(5, game.UI.Shop.BuyButtons.Count);
            game.UI.Shop.Close();
            game.UI.OpenShop(garage, inv);
            Assert.AreEqual(5, game.UI.Shop.BuyButtons.Count);
            game.UI.Shop.Close();

            game.UI.OpenMissions();
            Assert.IsTrue(game.UI.Missions.IsOpen);
            game.UI.Missions.Close();
            game.UI.OpenMissions();
            Assert.IsTrue(game.UI.Missions.IsOpen);
            game.UI.Missions.Close();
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
