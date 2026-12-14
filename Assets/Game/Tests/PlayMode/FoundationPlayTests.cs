using System.Collections;
using NUnit.Framework;
using SheruBhai.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class FoundationPlayTests
    {
        [UnityTest]
        public IEnumerator BootstrapInitializesAllServicesWithoutDuplicatesAcrossScenes()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitForScene("MainMenu");
            var game = GameManager.Instance;
            Assert.NotNull(game); Assert.IsTrue(game.IsInitialized);
            Assert.NotNull(game.Scenes); Assert.NotNull(game.Players); Assert.NotNull(game.Input);
            Assert.NotNull(game.Audio); Assert.NotNull(game.UI); Assert.NotNull(game.Saves);
            Assert.NotNull(game.Missions); Assert.NotNull(game.Economy); Assert.NotNull(game.World);
            new GameObject("Duplicate bootstrap test").AddComponent<GameManager>();
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length);
            game.NewGame(); yield return WaitForScene(game.Settings.worldScene); yield return null;
            Assert.AreSame(game, GameManager.Instance); Assert.NotNull(game.Players.Current);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(GameState.Playing, game.State); Assert.IsTrue(game.Input.GameplayEnabled);
            game.TogglePause(); Assert.AreEqual(0f, Time.timeScale); Assert.IsFalse(game.Input.GameplayEnabled);
            float hour = game.World.Hour; yield return null; Assert.AreEqual(hour, game.World.Hour);
            game.TogglePause(); Assert.AreEqual(1f, Time.timeScale);
            // Load directly to avoid touching a developer's persistent save during a smoke test.
            yield return game.Scenes.Load("MainMenu"); yield return null;
            Assert.IsNull(game.Players.Current); Assert.AreEqual(GameState.MainMenu, game.State);
            Assert.AreEqual(1, Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length);
        }
        [UnityTest]
        public IEnumerator TouchBoundaryIsClampedAndResetsOnPause()
        {
            using (var input = new InputManager())
            {
                input.SetGameplayEnabled(true); input.SetMobileMove(new Vector2(5, 5));
                input.QueueMobileJump(); input.SetMobileRun(true);
                Assert.That(input.Move.magnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.IsTrue(input.JumpPressed); Assert.IsTrue(input.RunHeld);
                input.EndFrame(); Assert.IsFalse(input.JumpPressed);
                input.SetGameplayEnabled(false); Assert.AreEqual(Vector2.zero, input.Move);
                input.SetGameplayEnabled(true); Assert.IsFalse(input.RunHeld);
            }
            yield return null;
        }
        private static IEnumerator WaitForScene(string scene)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while ((SceneManager.GetActiveScene().name != scene || (GameManager.Instance != null && GameManager.Instance.Scenes.IsLoading)) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, "Scene load timeout");
        }
    }
}
