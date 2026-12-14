using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SheruBhai.Economy;
using SheruBhai.Mission;
using SheruBhai.SaveSystem;
using SheruBhai.World;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class FoundationTests
    {
        private string directory;
        [SetUp] public void Setup() => directory = Path.Combine(Path.GetTempPath(), "SheruBhaiTests-" + Guid.NewGuid());
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        [Test] public void EconomyRejectsInvalidTransactionsAndOverflow()
        {
            var wallet = new EconomyManager(50);
            Assert.IsFalse(wallet.TrySpend(0)); Assert.IsFalse(wallet.TrySpend(-2));
            Assert.IsFalse(wallet.TrySpend(51)); Assert.AreEqual(50, wallet.Balance);
            Assert.IsTrue(wallet.TrySpend(10)); Assert.AreEqual(40, wallet.Balance);
            Assert.IsFalse(wallet.TryCredit(int.MaxValue)); Assert.IsFalse(wallet.TryCredit(-1));
            Assert.IsTrue(wallet.TryCredit(20)); Assert.AreEqual(60, wallet.Balance);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Restore(-1));
        }
        [Test] public void MissionsRewardOnlyOnceIncludingAfterRestore()
        {
            var wallet = new EconomyManager(10);
            var manager = new MissionManager(wallet);
            var definition = ScriptableObject.CreateInstance<MissionDefinition>();
            try
            {
                definition.id = "test.delivery"; definition.requiredProgress = 2; definition.reward = 25;
                manager.Register(definition);
                Assert.IsTrue(manager.Start(definition.id)); Assert.IsFalse(manager.Start(definition.id));
                Assert.IsTrue(manager.Advance(definition.id)); Assert.AreEqual(10, wallet.Balance);
                Assert.IsTrue(manager.Advance(definition.id)); Assert.AreEqual(35, wallet.Balance);
                var captured = manager.Capture(); manager.Restore(captured);
                captured[0].completed = false;
                Assert.IsFalse(manager.Advance(definition.id)); Assert.AreEqual(35, wallet.Balance);
            }
            finally { UnityEngine.Object.DestroyImmediate(definition); }
        }
        [Test] public void MissionOverflowDoesNotPartiallyComplete()
        {
            var wallet = new EconomyManager(int.MaxValue);
            var manager = new MissionManager(wallet);
            var definition = ScriptableObject.CreateInstance<MissionDefinition>();
            try
            {
                definition.id = "overflow"; definition.reward = 1;
                manager.Register(definition); manager.Start(definition.id);
                Assert.IsFalse(manager.Advance(definition.id));
                Assert.AreEqual(0, manager.Capture()[0].progress);
            }
            finally { UnityEngine.Object.DestroyImmediate(definition); }
        }
        [Test] public void InvalidMissionRestoreLeavesExistingStateIntact()
        {
            var manager = new MissionManager(new EconomyManager(0));
            manager.Restore(new List<MissionProgress> { new MissionProgress { id = "valid" } });
            Assert.Throws<ArgumentException>(() => manager.Restore(new List<MissionProgress> {
                new MissionProgress { id = "duplicate" }, new MissionProgress { id = "duplicate" } }));
            Assert.AreEqual("valid", manager.Capture()[0].id);
        }
        [Test] public void WorldClockWrapsAndRejectsInvalidTime()
        {
            var world = new WorldManager(23f, 1f); world.Tick(5f);
            Assert.That(world.Hour, Is.EqualTo(1f).Within(0.0001f));
            world.Tick(-10f); world.Tick(float.NaN); Assert.AreEqual(1f, world.Hour);
            Assert.Throws<ArgumentOutOfRangeException>(() => world.Restore(24f));
        }
        [Test] public void SaveRoundTripsAndDoesNotMutateOnInvalidWrite()
        {
            var saves = new SaveManager(directory);
            Assert.IsTrue(saves.Save(Data(120), out var error), error);
            Assert.IsTrue(saves.TryLoad(out var loaded, out error), error);
            Assert.AreEqual(120, loaded.balance); Assert.AreEqual("example", loaded.missions[0].id);
            Assert.IsFalse(saves.Save(Data(-1), out error));
            Assert.IsTrue(saves.TryLoad(out loaded, out error)); Assert.AreEqual(120, loaded.balance);
            Assert.IsFalse(File.Exists(saves.SavePath + ".tmp"));
        }
        [Test] public void CorruptPrimaryRecoversBackupAndPreservesItOnNextWrite()
        {
            var saves = new SaveManager(directory);
            Assert.IsTrue(saves.Save(Data(100), out var error), error);
            Assert.IsTrue(saves.Save(Data(200), out error), error);
            File.WriteAllText(saves.SavePath, "broken");
            Assert.IsTrue(saves.TryLoad(out var loaded, out error), error); Assert.AreEqual(100, loaded.balance);
            Assert.IsTrue(saves.Save(Data(300), out error), error);
            File.WriteAllText(saves.SavePath, "broken again");
            Assert.IsTrue(saves.TryLoad(out loaded, out error), error); Assert.AreEqual(100, loaded.balance);
        }
        [Test] public void MissingAndTamperedSavesFailWithoutInventingProgress()
        {
            var saves = new SaveManager(directory);
            Assert.IsFalse(saves.TryLoad(out var loaded, out _)); Assert.IsNull(loaded);
            Assert.IsTrue(saves.Save(Data(50), out _));
            string content = File.ReadAllText(saves.SavePath);
            File.WriteAllText(saves.SavePath, content.Replace("example", "tampered"));
            Assert.IsFalse(saves.TryLoad(out loaded, out _)); Assert.IsNull(loaded);
        }
        [Test] public void SaveValidationRejectsFutureVersionsAndNonFiniteValues()
        {
            var saves = new SaveManager(directory); var data = Data(1);
            data.version = 2; Assert.IsFalse(saves.Save(data, out _));
            data.version = 1; data.hour = float.NaN; Assert.IsFalse(saves.Save(data, out _));
            data.hour = 8f; data.volume = float.PositiveInfinity; Assert.IsFalse(saves.Save(data, out _));
        }
        private static SaveData Data(int balance) => new SaveData { balance = balance, hour = 9.5f, volume = 0.5f,
            missions = new List<MissionProgress> { new MissionProgress { id = "example", progress = 1 } } };
    }
}
