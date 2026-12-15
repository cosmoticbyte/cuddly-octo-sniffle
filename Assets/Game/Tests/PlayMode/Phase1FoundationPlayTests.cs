using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SheruBhai.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class Phase1FoundationPlayTests
    {
        [UnityTest]
        public IEnumerator BootstrapBootsThroughLoadingSceneIntoFunctionalMainMenu()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            var visited = new List<string>();
            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> recorder = (scene, mode) => visited.Add(scene.name);
            SceneManager.sceneLoaded += recorder;
            try
            {
                yield return SceneManager.LoadSceneAsync("Bootstrap");
                yield return WaitFor("MainMenu");
            }
            finally
            {
                SceneManager.sceneLoaded -= recorder;
            }

            var game = GameManager.Instance;
            Assert.NotNull(game);
            Assert.IsTrue(game.IsInitialized);
            Assert.AreEqual(GameState.MainMenu, game.State);
            Assert.IsTrue(visited.Contains("Loading"), "Transitions must be staged through the Loading scene.");
            Assert.IsTrue(game.Scenes.LoadingSceneName == "Loading");

            // A scene that is not in build settings must fail loudly without touching the loading flag.
            var rejected = false;
            try { game.Scenes.Load("SceneThatDoesNotExist").MoveNext(); }
            catch (System.ArgumentException) { rejected = true; }
            Assert.IsTrue(rejected, "Unknown scene names must throw ArgumentException.");
            Assert.IsFalse(game.Scenes.IsLoading);

            // Main menu content: logo + Play, Continue, New Game, Settings, Language, Credits, About, Exit.
            Assert.NotNull(game.UI.LogoSprite, "Sheru Bhai logo sprite must be present on the main menu.");
            Assert.NotNull(game.UI.PlayButton);
            Assert.NotNull(game.UI.ContinueButton);
            Assert.NotNull(game.UI.NewGameButton);
            Assert.NotNull(game.UI.MenuSettingsButton);
            Assert.NotNull(game.UI.LanguageButton);
            Assert.NotNull(game.UI.CreditsButton);
            Assert.NotNull(game.UI.AboutButton);
            Assert.NotNull(game.UI.ExitButton);
        }

        [UnityTest]
        public IEnumerator NewGameButtonAndLanguageAndCreditsFlowFromMainMenu()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
            var game = GameManager.Instance;
            GameLanguage previousLanguage = game.UserSettings.Language;

            try
            {
                // Language panel switches language and persists it in user settings.
                game.UI.LanguageButton.onClick.Invoke();
                Assert.IsTrue(game.UI.Language.IsOpen);
                game.UI.Language.EnglishButton.onClick.Invoke();
                Assert.AreEqual(GameLanguage.English, game.UserSettings.Language);
                Assert.AreEqual(GameLanguage.English, Localization.Language);
                game.UI.Language.HindiButton.onClick.Invoke();
                Assert.AreEqual(GameLanguage.Hindi, game.UserSettings.Language);
                Assert.AreEqual(GameLanguage.Hindi, Localization.Language);
                game.UI.Language.CloseButton.onClick.Invoke();
                Assert.IsFalse(game.UI.Language.IsOpen);

                // Credits panel opens with localized body text and closes cleanly.
                game.UI.CreditsButton.onClick.Invoke();
                Assert.IsTrue(game.UI.Credits.IsOpen);
                Assert.IsFalse(string.IsNullOrWhiteSpace(game.UI.Credits.BodyText));
                game.UI.Credits.CloseButton.onClick.Invoke();
                Assert.IsFalse(game.UI.Credits.IsOpen);
                Assert.IsFalse(game.UI.IsOverlayOpen);
            }
            finally
            {
                game.UserSettings.SetLanguage(previousLanguage);
            }

            // New Game button (no existing save) enters Saanjh Valley through Loading.
            game.Saves.DeleteSave();
            Assert.IsFalse(game.HasSave());
            game.UI.NewGameButton.onClick.Invoke();
            yield return WaitFor("SaanjhValley");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.IsTrue(game.Input.GameplayEnabled);
            Assert.IsFalse(game.UI.NewGameButton.gameObject.activeInHierarchy, "Main menu must hide while playing.");

            game.ReturnToMenu();
            yield return WaitFor("MainMenu");
            Assert.AreEqual(GameState.MainMenu, game.State);

            // ReturnToMenu saves; remove that test save so developer state stays clean.
            game.Saves.DeleteSave();
            game.UI.RefreshMenuSaveState();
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
