using UnityEngine;

namespace SheruBhai.Vehicle
{
    public enum EngineState { Off, Starting, Running, Stopping }
    public enum RiderState { Vacant, Mounting, Riding, Dismounting }
    public enum DriveGear { Neutral, Reverse, First, Second, Third, Fourth, Fifth }

    public readonly struct MotorcycleInput
    {
        public readonly float Throttle;
        public readonly float Brake;
        public readonly float Steer;
        public readonly bool ExitPressed;
        public readonly bool EngineTogglePressed;

        public MotorcycleInput(float throttle, float brake, float steer, bool exitPressed, bool engineTogglePressed)
        {
            Throttle = Mathf.Clamp01(throttle);
            Brake = Mathf.Clamp01(brake);
            Steer = Mathf.Clamp(steer, -1f, 1f);
            ExitPressed = exitPressed;
            EngineTogglePressed = engineTogglePressed;
        }
    }

    public static class MotorcycleState
    {
        public static float ComputeSpeedKmh(float speedMs) => Mathf.Abs(speedMs) * 3.6f;

        public static DriveGear ComputeGear(EngineState engine, float forwardSpeedMs)
        {
            if (engine != EngineState.Running) return DriveGear.Neutral;
            if (forwardSpeedMs < -0.15f) return DriveGear.Reverse;
            float kmh = forwardSpeedMs * 3.6f;
            if (kmh < 0.8f) return DriveGear.Neutral;
            if (kmh < 15f) return DriveGear.First;
            if (kmh < 28f) return DriveGear.Second;
            if (kmh < 42f) return DriveGear.Third;
            if (kmh < 56f) return DriveGear.Fourth;
            return DriveGear.Fifth;
        }

        public static float ComputeSteerFactor(float forwardSpeedMs, float maxForwardSpeed)
        {
            float absSpeed = Mathf.Abs(forwardSpeedMs);
            if (absSpeed < 0.12f) return 0f;
            float lowRamp = Mathf.Clamp01(absSpeed / 2.2f);
            float highTaper = Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(absSpeed / Mathf.Max(1f, maxForwardSpeed)));
            return lowRamp * highTaper;
        }

        public static float ComputeTargetLean(float steerInput, float forwardSpeedMs, float maxForwardSpeed, float maxLeanAngle)
        {
            if (forwardSpeedMs <= 0.4f) return 0f;
            float speedFactor = Mathf.Clamp01((forwardSpeedMs - 0.4f) / Mathf.Max(1f, maxForwardSpeed * 0.55f));
            return -Mathf.Clamp(steerInput, -1f, 1f) * speedFactor * maxLeanAngle;
        }

        public static float EvaluateLongitudinal(
            EngineState engine,
            float forwardSpeedMs,
            float throttle,
            float brake,
            MotorcycleDefinition def,
            out bool isBraking,
            out bool isReversing)
        {
            isBraking = false;
            isReversing = false;
            float t = Mathf.Clamp01(throttle);
            float b = Mathf.Clamp01(brake);

            if (b > 0.05f)
            {
                if (forwardSpeedMs > 0.25f)
                {
                    isBraking = true;
                    return -def.brakeDeceleration * b;
                }
                if (engine == EngineState.Running && t < 0.05f)
                {
                    if (forwardSpeedMs > -def.maxReverseSpeed)
                    {
                        isReversing = true;
                        return -def.reverseAcceleration * b;
                    }
                    isReversing = true;
                    return 0f;
                }
                if (forwardSpeedMs < -0.05f)
                {
                    isBraking = true;
                    return def.brakeDeceleration * b;
                }
            }

            if (engine == EngineState.Running && t > 0.05f)
            {
                if (forwardSpeedMs < -0.15f)
                {
                    isBraking = true;
                    return def.brakeDeceleration * t;
                }
                if (forwardSpeedMs < def.maxForwardSpeed)
                {
                    float speedRatio = Mathf.Clamp01(forwardSpeedMs / def.maxForwardSpeed);
                    // Smooth commuter torque curve: strong low-end pull, gradual taper near top speed.
                    float curve = Mathf.Lerp(1.1f, 0.25f, speedRatio * speedRatio);
                    return def.acceleration * curve * t;
                }
                return 0f;
            }

            if (Mathf.Abs(forwardSpeedMs) <= 0.05f) return 0f;
            return -Mathf.Sign(forwardSpeedMs) * def.coastDeceleration;
        }

        public static float ComputeWheelSpinDelta(float forwardSpeedMs, float wheelRadius, float dt)
        {
            if (wheelRadius <= 0.01f || dt <= 0f) return 0f;
            return (forwardSpeedMs * dt / wheelRadius) * Mathf.Rad2Deg;
        }

        public static float ComputeEngineRpm(EngineState engine, float forwardSpeedMs, float maxForwardSpeed, float throttle, float startProgress)
        {
            if (engine == EngineState.Off || engine == EngineState.Stopping) return 0f;
            if (engine == EngineState.Starting) return Mathf.Lerp(0.15f, 0.32f, Mathf.Clamp01(startProgress));
            float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeedMs) / Mathf.Max(1f, maxForwardSpeed));
            // Simulate 5 commuter gear steps for realistic pitch sweep.
            float gearCycle = Mathf.Repeat(speedRatio * 4.5f, 1f);
            float baseRpm = Mathf.Lerp(0.18f, 0.88f, speedRatio * 0.65f + gearCycle * 0.35f);
            return Mathf.Clamp01(baseRpm + Mathf.Clamp01(throttle) * 0.14f);
        }

        public static string FormatStatus(EngineState engine, RiderState rider, DriveGear gear, bool braking, bool reversing, float speedKmh)
        {
            if (rider == RiderState.Mounting) return "MOUNTING...";
            if (rider == RiderState.Dismounting) return "DISMOUNTING...";
            if (engine == EngineState.Starting) return "STARTING ENGINE...";
            if (engine == EngineState.Stopping) return "STOPPING ENGINE...";
            if (engine == EngineState.Off) return "ENGINE OFF · TAP ENGINE";
            if (braking && speedKmh > 1f) return "BRAKING · " + GearLabel(gear);
            if (reversing || gear == DriveGear.Reverse) return "REVERSE";
            return "ENGINE ON · " + GearLabel(gear);
        }

        public static string GearLabel(DriveGear gear)
        {
            switch (gear)
            {
                case DriveGear.Reverse: return "REV";
                case DriveGear.First: return "GEAR 1";
                case DriveGear.Second: return "GEAR 2";
                case DriveGear.Third: return "GEAR 3";
                case DriveGear.Fourth: return "GEAR 4";
                case DriveGear.Fifth: return "GEAR 5";
                default: return "NEUTRAL";
            }
        }
    }
}
