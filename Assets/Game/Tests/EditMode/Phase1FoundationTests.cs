using System;
using NUnit.Framework;
using SheruBhai.Core;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class Phase1FoundationTests
    {
        [Test]
        public void LocalizationTableProvidesEnglishAndHindiMenuText()
        {
            GameLanguage previous = Localization.Language;
            try
            {
                Localization.SetLanguage(GameLanguage.English);
                string playEn = Localization.Get("menu.play");
                string continueEn = Localization.Get("menu.continue");
                Assert.AreEqual("Play", playEn);
                Assert.AreEqual("Continue", continueEn);

                Localization.SetLanguage(GameLanguage.Hindi);
                string playHi = Localization.Get("menu.play");
                string continueHi = Localization.Get("menu.continue");
                Assert.IsFalse(string.IsNullOrWhiteSpace(playHi));
                Assert.IsFalse(string.IsNullOrWhiteSpace(continueHi));
                Assert.AreNotEqual(playEn, playHi, "Hindi entry should differ from English for menu.play.");
                Assert.AreNotEqual(continueEn, continueHi, "Hindi entry should differ from English for menu.continue.");
                // Every menu key used by the main menu needs both languages.
                foreach (string key in new[] { "menu.newGame", "menu.settings", "menu.language", "menu.credits", "menu.about", "menu.exit" })
                {
                    Localization.SetLanguage(GameLanguage.English);
                    string en = Localization.Get(key);
                    Localization.SetLanguage(GameLanguage.Hindi);
                    string hi = Localization.Get(key);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(en), key);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(hi), key);
                    Assert.AreNotEqual(key, en, "Missing English entry for " + key);
                    Assert.AreNotEqual(key, hi, "Missing Hindi entry for " + key);
                }
                Assert.AreEqual("fallback-value", Localization.Get("no.such.key", "fallback-value"));
            }
            finally
            {
                Localization.SetLanguage(previous);
            }
        }

        [Test]
        public void SceneManagerRejectsEmptySceneNamesBeforeTogglingLoadingState()
        {
            var settings = ScriptableObject.CreateInstance<FoundationSettings>();
            try
            {
                var scenes = new SceneManagerController(settings);
                Assert.IsFalse(scenes.IsLoading);
                Assert.AreEqual(0f, scenes.Progress);
                Assert.AreEqual("Loading", scenes.LoadingSceneName);
                Assert.Throws<ArgumentException>(() => scenes.Load("").MoveNext());
                Assert.Throws<ArgumentException>(() => scenes.Load("   ").MoveNext());
                Assert.IsFalse(scenes.IsLoading, "Rejected scene names must not leave IsLoading stuck on.");
                Assert.IsNull(scenes.TargetScene);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void FoundationSettingsExposeCentralizedLoadingConfiguration()
        {
            var settings = Resources.Load<FoundationSettings>("FoundationSettings");
            Assert.NotNull(settings, "Resources/FoundationSettings.asset is required.");
            Assert.AreEqual("MainMenu", settings.mainMenuScene);
            Assert.AreEqual("SaanjhValley", settings.worldScene);
            Assert.IsFalse(string.IsNullOrWhiteSpace(settings.loadingScene), "loadingScene must name the Loading scene.");
            Assert.GreaterOrEqual(settings.loadingScreenMinSeconds, 0f);
            Assert.Greater(settings.targetFrameRate, 0);
            Assert.Greater(settings.dayLengthMinutes, 0f);
        }

        [Test]
        public void GameStateEnumCoversMenuPlayPauseAndLoading()
        {
            Assert.AreEqual(0, (int)GameState.MainMenu);
            Assert.AreEqual(1, (int)GameState.Playing);
            Assert.AreEqual(2, (int)GameState.Paused);
            Assert.AreEqual(3, (int)GameState.Loading);
            Assert.IsTrue(Enum.IsDefined(typeof(GameState), GameState.Loading));
        }
    }
}
