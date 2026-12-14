using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using SheruBhai.Player;
using SheruBhai.SaveSystem;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class SaveInventorySettingsTests
    {
        private string tempDir;

        [SetUp] public void Setup() => tempDir = Path.Combine(Path.GetTempPath(), "SheruBhaiPhase7-" + Guid.NewGuid());
        [TearDown] public void Cleanup() { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); }

        [Test]
        public void InventoryAddRemoveUseCaptureAndRestoreWorkWithValidation()
        {
            var go = new GameObject("InventoryTest");
            try
            {
                var inv = go.AddComponent<PlayerInventory>();
                var needs = new PlayerNeeds();
                needs.Restore(50f, 40f, 35f);

                Assert.IsTrue(inv.TryAdd("masala_chai", 3));
                Assert.IsTrue(inv.TryAdd("delivery_ration_pack", 1));
                Assert.IsFalse(inv.TryAdd("masala_chai", 98)); // Exceeds MaxStack 99
                Assert.AreEqual(3, inv.Count("masala_chai"));

                // Use consumable restores needs and decrements count
                Assert.IsTrue(inv.TryUse("masala_chai", needs, out string useMsg));
                Assert.AreEqual(2, inv.Count("masala_chai"));
                Assert.Greater(needs.Energy, 50f);
                Assert.Greater(needs.Thirst, 35f);
                StringAssert.Contains("Used Masala Chai", useMsg);

                // Mission item cannot be consumed
                Assert.IsFalse(inv.TryUse("delivery_ration_pack", needs, out string rejectMsg));
                Assert.AreEqual(1, inv.Count("delivery_ration_pack"));
                StringAssert.Contains("cannot be consumed", rejectMsg);

                // Capture & Restore round-trip
                var snapshot = inv.Capture();
                Assert.AreEqual(2, snapshot.Count);
                inv.Clear();
                Assert.AreEqual(0, inv.Count("masala_chai"));
                inv.Restore(snapshot);
                Assert.AreEqual(2, inv.Count("masala_chai"));
                Assert.AreEqual(1, inv.Count("delivery_ration_pack"));

                // Invalid restore leaves current state intact
                Assert.Throws<ArgumentException>(() => inv.Restore(new List<InventorySlotData>
                {
                    new InventorySlotData { id = "masala_chai", quantity = 0 }
                }));
                Assert.AreEqual(2, inv.Count("masala_chai"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SaveDataRoundTripsFullStateAndRejectsOutOfBoundsOrInvalidInventory()
        {
            var saves = new SaveManager(tempDir);
            Assert.IsFalse(saves.HasValidSave());

            var payload = new SaveData
            {
                version = 1,
                balance = 685,
                totalEarned = 440,
                totalSpent = 55,
                hour = 16.25f,
                volume = 0.75f,
                energy = 78f,
                hunger = 64f,
                thirst = 70f,
                hasPlayerTransform = true,
                playerPosition = new Vector3(14.5f, 0.25f, -48.2f),
                playerYaw = 212.5f,
                hasBikeTransform = true,
                bikePosition = new Vector3(5.2f, 0.1f, -50.0f),
                bikeYaw = 90f,
                trackedMissionId = "saanjh.mission.mechanic_job",
                savedAtUnixSeconds = 1797250000,
                inventory = new List<InventorySlotData>
                {
                    new InventorySlotData { id = "masala_chai", quantity = 2 },
                    new InventorySlotData { id = "poha_plate", quantity = 1 }
                },
                missions = new List<MissionProgress>
                {
                    new MissionProgress { id = "saanjh.mission.village_delivery", progress = 1, completed = true, status = MissionStatus.Completed, rewardPaid = true, paidReward = 180 },
                    new MissionProgress { id = "saanjh.mission.mechanic_job", progress = 1, completed = false, status = MissionStatus.Active }
                }
            };

            Assert.IsTrue(saves.Save(payload, out string err), err);
            Assert.IsTrue(saves.HasValidSave());
            Assert.IsTrue(saves.TryLoad(out var loaded, out err), err);

            Assert.AreEqual(685, loaded.balance);
            Assert.IsTrue(loaded.hasPlayerTransform);
            Assert.That(loaded.playerPosition.x, Is.EqualTo(14.5f).Within(0.001f));
            Assert.That(loaded.playerPosition.z, Is.EqualTo(-48.2f).Within(0.001f));
            Assert.That(loaded.playerYaw, Is.EqualTo(212.5f).Within(0.001f));
            Assert.AreEqual(2, loaded.inventory.Count);
            Assert.AreEqual("masala_chai", loaded.inventory[0].id);
            Assert.AreEqual(2, loaded.inventory[0].quantity);
            Assert.AreEqual("saanjh.mission.mechanic_job", loaded.trackedMissionId);
            Assert.AreEqual(2, loaded.missions.Count);

            // Reject out-of-bounds player position
            payload.playerPosition = new Vector3(9999f, 0f, 0f);
            Assert.IsFalse(saves.Save(payload, out _));

            // Reject invalid inventory quantity
            payload.playerPosition = Vector3.zero;
            payload.inventory.Add(new InventorySlotData { id = "bad", quantity = 500 });
            Assert.IsFalse(saves.Save(payload, out _));

            // DeleteSave removes primary & backup cleanly
            Assert.IsTrue(saves.DeleteSave());
            Assert.IsFalse(saves.HasValidSave());
        }

        [Test]
        public void SaveJsonContainsNoSensitivePersonalFields()
        {
            var saves = new SaveManager(tempDir);
            Assert.IsTrue(saves.Save(new SaveData { balance = 100, hour = 9f, volume = 0.8f }, out _));
            string raw = File.ReadAllText(saves.SavePath).ToLowerInvariant();
            foreach (string forbidden in new[] { "password", "token", "email", "deviceid", "imei", "phone" })
                StringAssert.DoesNotContain(forbidden, raw);
        }

        [Test]
        public void GameSettingsClampsPersistsAppliesAndResetsDefaults()
        {
            var settings = new GameSettings();
            using (var input = new InputManager())
            {
                settings.SetGraphicsQuality(GraphicsQualityPreset.High);
                settings.SetAudioVolume(0.55f);
                settings.SetMusicVolume(0.35f);
                settings.SetCameraSensitivity(1.75f, input);
                settings.SetControlSensitivity(1.40f, input);

                Assert.AreEqual(GraphicsQualityPreset.High, settings.GraphicsQuality);
                Assert.That(settings.AudioVolume, Is.EqualTo(0.55f).Within(0.001f));
                Assert.That(settings.MusicVolume, Is.EqualTo(0.35f).Within(0.001f));
                Assert.That(input.LookSensitivity, Is.EqualTo(1.75f).Within(0.001f));
                Assert.That(input.ControlSensitivity, Is.EqualTo(1.40f).Within(0.001f));

                var reloaded = new GameSettings();
                reloaded.Load();
                Assert.AreEqual(GraphicsQualityPreset.High, reloaded.GraphicsQuality);
                Assert.That(reloaded.MusicVolume, Is.EqualTo(0.35f).Within(0.001f));
                Assert.That(reloaded.ControlSensitivity, Is.EqualTo(1.40f).Within(0.001f));

                reloaded.ResetDefaults(null, input, 0.8f);
                Assert.AreEqual(GraphicsQualityPreset.Medium, reloaded.GraphicsQuality);
                Assert.That(reloaded.AudioVolume, Is.EqualTo(0.8f).Within(0.001f));
                Assert.That(input.ControlSensitivity, Is.EqualTo(1f).Within(0.001f));
            }
        }

        [Test]
        public void ItemCatalogProvidesMetadataAndProceduralIconForAllItems()
        {
            foreach (string id in new[] { "masala_chai", "poha_plate", "drinking_water", "engine_oil", "delivery_ration_pack", "garage_repair_kit", "haat_spice_bundle" })
            {
                var meta = ItemCatalog.Get(id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(meta.DisplayName));
                Assert.IsFalse(string.IsNullOrWhiteSpace(meta.Description));
                var tex = ItemCatalog.CreateIconTexture(meta.Category, meta.IconTint);
                try { Assert.AreEqual(32, tex.width); Assert.AreEqual(32, tex.height); }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
        }
    }
}
