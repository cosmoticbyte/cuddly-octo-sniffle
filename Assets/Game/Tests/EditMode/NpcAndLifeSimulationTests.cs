using System;
using System.Collections.Generic;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.NPC;
using SheruBhai.Player;
using SheruBhai.UI;
using SheruBhai.World;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class NpcAndLifeSimulationTests
    {
        [Test]
        public void AllFiveNpcRolesLoadValidateAndHaveDistinctSchedules()
        {
            var world = Resources.Load<WorldDefinition>("World/SaanjhValley");
            Assert.NotNull(world);
            Assert.DoesNotThrow(world.Validate);
            Assert.GreaterOrEqual(world.npcs.Length, 5);

            var roles = new HashSet<NpcRole>();
            var ids = new HashSet<string>();
            var morningPositions = new HashSet<Vector3>();
            int multiSlotRoutines = 0;

            foreach (var npc in world.npcs)
            {
                Assert.NotNull(npc);
                Assert.DoesNotThrow(npc.Validate);
                Assert.IsTrue(ids.Add(npc.id));
                roles.Add(npc.role);
                var morning = NpcSchedule.ResolveSlot(npc.schedule, 9f);
                var midday = NpcSchedule.ResolveSlot(npc.schedule, 13.5f);
                var night = NpcSchedule.ResolveSlot(npc.schedule, 22f);
                Assert.NotNull(morning); Assert.NotNull(midday); Assert.NotNull(night);
                morningPositions.Add(morning.position);
                if (morning.position != midday.position || morning.position != night.position)
                    multiSlotRoutines++;
            }

            foreach (NpcRole role in Enum.GetValues(typeof(NpcRole)))
                Assert.IsTrue(roles.Contains(role), "Missing required NPC role: " + role);
            Assert.GreaterOrEqual(morningPositions.Count, 5);
            Assert.GreaterOrEqual(multiSlotRoutines, 5);
        }

        [Test]
        public void ScheduleResolverHandlesDaytimeAndOvernightWrapAround()
        {
            var slots = new[]
            {
                new NpcScheduleSlot { startHour = 6f, endHour = 14f, activityLabel = "Morning", position = Vector3.right },
                new NpcScheduleSlot { startHour = 14f, endHour = 20f, activityLabel = "Afternoon", position = Vector3.forward },
                new NpcScheduleSlot { startHour = 20f, endHour = 6f, activityLabel = "Night", position = Vector3.left }
            };

            Assert.AreEqual("Morning", NpcSchedule.ResolveSlot(slots, 8.5f).activityLabel);
            Assert.AreEqual("Afternoon", NpcSchedule.ResolveSlot(slots, 16f).activityLabel);
            Assert.AreEqual("Night", NpcSchedule.ResolveSlot(slots, 23f).activityLabel);
            Assert.AreEqual("Night", NpcSchedule.ResolveSlot(slots, 2.5f).activityLabel);
            Assert.IsTrue(NpcSchedule.IsNight(22f));
            Assert.IsTrue(NpcSchedule.IsNight(4f));
            Assert.IsFalse(NpcSchedule.IsNight(12f));
        }

        [Test]
        public void DialogueSessionAdvancesMultiLineTriggersActionAndClosesOnce()
        {
            int actionCalls = 0, closeCalls = 0;
            var session = new DialogueSession(
                "Sarpanch Meera Devi",
                "Village Sarpanch",
                new[] { "Line one.", "Line two.", "Line three." },
                "Accept Mission",
                () => actionCalls++,
                () => closeCalls++);

            Assert.AreEqual("Line one.", session.CurrentLine);
            Assert.IsTrue(session.HasNext);
            Assert.IsTrue(session.HasAction);
            Assert.IsTrue(session.TriggerAction());
            Assert.AreEqual(1, actionCalls);

            Assert.IsTrue(session.Advance());
            Assert.AreEqual("Line two.", session.CurrentLine);
            Assert.IsTrue(session.Advance());
            Assert.AreEqual("Line three.", session.CurrentLine);
            Assert.IsFalse(session.HasNext);

            Assert.IsFalse(session.Advance());
            Assert.IsTrue(session.IsClosed);
            Assert.AreEqual(1, closeCalls);
            session.Close();
            Assert.AreEqual(1, closeCalls);
        }

        [Test]
        public void PlayerNeedsDrainsOverTimeRestoresOnSleepAndAppliesTirednessMultiplier()
        {
            var settings = Resources.Load<LifeSimulationSettings>("LifeSimulationSettings");
            Assert.NotNull(settings);
            Assert.DoesNotThrow(settings.Validate);

            var needs = new PlayerNeeds(settings);
            Assert.AreEqual(100f, needs.Energy);
            Assert.AreEqual(1f, needs.SpeedMultiplier);

            needs.Tick(5f, false, 0f);
            Assert.Less(needs.Energy, 100f);
            Assert.Less(needs.Hunger, settings.startingHunger);
            Assert.Less(needs.Thirst, settings.startingThirst);

            needs.Restore(12f, 50f, 50f);
            Assert.AreEqual(NeedsStatus.Tired, needs.Status);
            Assert.Less(needs.SpeedMultiplier, 1f);

            var clock = new WorldManager(22f, 24f);
            float slept = needs.Sleep(clock);
            Assert.AreEqual(settings.sleepDurationHours, slept);
            Assert.That(clock.Hour, Is.EqualTo(5f).Within(0.01f));
            Assert.AreEqual(100f, needs.Energy);
            Assert.AreEqual(1f, needs.SpeedMultiplier);
        }

        [Test]
        public void ShopCatalogTransactionsEnforceFundsAndApplyConsumableBoosts()
        {
            var kirana = Resources.Load<ShopCatalog>("Shops/KiranaShop");
            var garage = Resources.Load<ShopCatalog>("Shops/GarageShop");
            Assert.NotNull(kirana); Assert.NotNull(garage);
            Assert.DoesNotThrow(kirana.Validate);
            Assert.DoesNotThrow(garage.Validate);

            var wallet = new EconomyManager(25);
            var needs = new PlayerNeeds();
            needs.Restore(50f, 40f, 30f);

            var chai = kirana.items[0]; // Rs 10
            Assert.IsTrue(ShopCatalog.TryPurchase(chai, wallet, null, needs, out string okMsg));
            Assert.AreEqual(15, wallet.Balance);
            Assert.Greater(needs.Energy, 50f);
            Assert.Greater(needs.Thirst, 30f);
            StringAssert.Contains("Bought", okMsg);

            var expensive = kirana.items[kirana.items.Length - 1]; // Rs 45
            Assert.IsFalse(ShopCatalog.TryPurchase(expensive, wallet, null, needs, out string failMsg));
            Assert.AreEqual(15, wallet.Balance);
            StringAssert.Contains("Not enough money", failMsg);
        }

        [Test]
        public void InputManagerUiOverlaySuppressesGameplayWithoutLosingVehicleMode()
        {
            using (var input = new InputManager())
            {
                input.SetGameplayEnabled(true);
                input.SetVehicleMode(true);
                input.SetMobileThrottle(true);
                Assert.AreEqual(1f, input.VehicleThrottle);

                input.SetUiOverlayOpen(true);
                Assert.AreEqual(0f, input.VehicleThrottle);
                Assert.AreEqual(Vector2.zero, input.Move);
                Assert.IsTrue(input.InVehicle);

                input.SetUiOverlayOpen(false);
                input.SetMobileThrottle(true);
                Assert.AreEqual(1f, input.VehicleThrottle);
            }
        }
    }
}
