using System;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Vehicle;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class MotorcycleStateTests
    {
        private static MotorcycleDefinition CreateDef()
        {
            var def = ScriptableObject.CreateInstance<MotorcycleDefinition>();
            def.Validate();
            return def;
        }

        [Test]
        public void MotorcycleDefinitionAssetLoadsAndValidates()
        {
            var def = Resources.Load<MotorcycleDefinition>("Vehicles/Raahi125");
            Assert.NotNull(def);
            Assert.DoesNotThrow(def.Validate);
            Assert.NotNull(def.prefab);
            Assert.NotNull(def.engineLoopClip);
            Assert.NotNull(def.engineStartClip);
            Assert.NotNull(def.impactClip);

            var bad = ScriptableObject.CreateInstance<MotorcycleDefinition>();
            bad.maxForwardSpeed = -5f;
            Assert.Throws<InvalidOperationException>(bad.Validate);
            UnityEngine.Object.DestroyImmediate(bad);
        }

        [Test]
        public void AccelerationRequiresRunningEngineAndRespectsTopSpeed()
        {
            var def = CreateDef();
            try
            {
                float offAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Off, 0f, 1f, 0f, def, out bool braking, out bool reversing);
                Assert.AreEqual(0f, offAccel);
                Assert.IsFalse(braking);
                Assert.IsFalse(reversing);

                float lowAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Running, 2f, 1f, 0f, def, out _, out _);
                float highAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Running, def.maxForwardSpeed * 0.85f, 1f, 0f, def, out _, out _);
                float cappedAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Running, def.maxForwardSpeed, 1f, 0f, def, out _, out _);

                Assert.Greater(lowAccel, highAccel);
                Assert.Greater(highAccel, 0f);
                Assert.AreEqual(0f, cappedAccel);
            }
            finally { UnityEngine.Object.DestroyImmediate(def); }
        }

        [Test]
        public void BrakingSlowsForwardMotionAndTransitionsToReverseWhenStopped()
        {
            var def = CreateDef();
            try
            {
                float brakeAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Running, 8f, 0f, 1f, def, out bool braking, out bool reversing);
                Assert.Less(brakeAccel, -def.brakeDeceleration * 0.9f);
                Assert.IsTrue(braking);
                Assert.IsFalse(reversing);

                float revAccel = MotorcycleState.EvaluateLongitudinal(EngineState.Running, 0f, 0f, 1f, def, out braking, out reversing);
                Assert.Less(revAccel, 0f);
                Assert.IsFalse(braking);
                Assert.IsTrue(reversing);

                float revCap = MotorcycleState.EvaluateLongitudinal(EngineState.Running, -def.maxReverseSpeed, 0f, 1f, def, out _, out reversing);
                Assert.AreEqual(0f, revCap);
                Assert.IsTrue(reversing);
            }
            finally { UnityEngine.Object.DestroyImmediate(def); }
        }

        [Test]
        public void SteeringFactorAndLeanAngleScaleWithSpeedAndStayBounded()
        {
            Assert.AreEqual(0f, MotorcycleState.ComputeSteerFactor(0f, 19f));
            float lowFactor = MotorcycleState.ComputeSteerFactor(3f, 19f);
            float highFactor = MotorcycleState.ComputeSteerFactor(18f, 19f);
            Assert.Greater(lowFactor, highFactor);
            Assert.Greater(highFactor, 0.3f);

            Assert.AreEqual(0f, MotorcycleState.ComputeTargetLean(1f, 0.1f, 19f, 26f));
            float rightLean = MotorcycleState.ComputeTargetLean(1f, 12f, 19f, 26f);
            float leftLean = MotorcycleState.ComputeTargetLean(-1f, 12f, 19f, 26f);
            Assert.Less(rightLean, -10f);
            Assert.Greater(leftLean, 10f);
            Assert.LessOrEqual(Mathf.Abs(rightLean), 26f);
        }

        [Test]
        public void WheelSpinGearAndStatusFormattingMatchStates()
        {
            float spin = MotorcycleState.ComputeWheelSpinDelta(3.1f, 0.31f, 0.1f);
            Assert.That(spin, Is.EqualTo(1f * Mathf.Rad2Deg).Within(0.05f));

            Assert.AreEqual(DriveGear.Neutral, MotorcycleState.ComputeGear(EngineState.Off, 5f));
            Assert.AreEqual(DriveGear.Reverse, MotorcycleState.ComputeGear(EngineState.Running, -1f));
            Assert.AreEqual(DriveGear.First, MotorcycleState.ComputeGear(EngineState.Running, 3f));
            Assert.AreEqual(DriveGear.Fifth, MotorcycleState.ComputeGear(EngineState.Running, 18f));

            StringAssert.Contains("OFF", MotorcycleState.FormatStatus(EngineState.Off, RiderState.Riding, DriveGear.Neutral, false, false, 0f));
            StringAssert.Contains("BRAKING", MotorcycleState.FormatStatus(EngineState.Running, RiderState.Riding, DriveGear.Second, true, false, 20f));
            StringAssert.Contains("REVERSE", MotorcycleState.FormatStatus(EngineState.Running, RiderState.Riding, DriveGear.Reverse, false, true, 4f));
        }

        [Test]
        public void InputManagerVehicleModeEnforcesMutualExclusivityAndResetsOnSwitch()
        {
            using (var input = new InputManager())
            {
                input.SetGameplayEnabled(true);
                input.SetMobileMove(Vector2.up);
                input.SetMobileSprint(true);
                Assert.Greater(input.Move.y, 0.9f);
                Assert.AreEqual(0f, input.VehicleThrottle);

                input.SetVehicleMode(true);
                Assert.AreEqual(Vector2.zero, input.Move);
                Assert.IsFalse(input.SprintHeld);

                input.SetMobileThrottle(true);
                input.SetMobileSteerRight(true);
                input.SetMobileMove(Vector2.up);
                Assert.AreEqual(1f, input.VehicleThrottle);
                Assert.AreEqual(1f, input.VehicleSteer);
                Assert.AreEqual(Vector2.zero, input.Move);

                input.SetVehicleMode(false);
                Assert.AreEqual(0f, input.VehicleThrottle);
                Assert.AreEqual(0f, input.VehicleSteer);
            }
        }
    }
}
