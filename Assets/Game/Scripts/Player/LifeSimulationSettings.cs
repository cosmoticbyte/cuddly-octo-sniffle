using System;
using UnityEngine;

namespace SheruBhai.Player
{
    [CreateAssetMenu(menuName = "Sheru Bhai/Life Simulation Settings")]
    public sealed class LifeSimulationSettings : ScriptableObject
    {
        [Range(0f, 100f)] public float startingEnergy = 100f;
        [Range(0f, 100f)] public float startingHunger = 85f;
        [Range(0f, 100f)] public float startingThirst = 85f;
        public float energyDrainPerGameHour = 4.2f;
        public float sprintExtraEnergyDrainPerSecond = 1.6f;
        public float hungerDrainPerGameHour = 3.5f;
        public float thirstDrainPerGameHour = 4.8f;
        public float sleepDurationHours = 7f;
        public float sleepEnergyRestore = 100f;
        public float sleepHungerCost = 12f;
        public float sleepThirstCost = 15f;
        public float lowEnergyThreshold = 20f;
        [Range(0.4f, 1f)] public float lowEnergySpeedMultiplier = 0.72f;

        public void Validate()
        {
            if (!ValidPercent(startingEnergy) || !ValidPercent(startingHunger) || !ValidPercent(startingThirst)
                || !NonNegativeFinite(energyDrainPerGameHour) || !NonNegativeFinite(sprintExtraEnergyDrainPerSecond)
                || !NonNegativeFinite(hungerDrainPerGameHour) || !NonNegativeFinite(thirstDrainPerGameHour)
                || !Finite(sleepDurationHours) || sleepDurationHours <= 0f || sleepDurationHours > 16f
                || !ValidPercent(sleepEnergyRestore) || !NonNegativeFinite(sleepHungerCost) || !NonNegativeFinite(sleepThirstCost)
                || !ValidPercent(lowEnergyThreshold) || !Finite(lowEnergySpeedMultiplier)
                || lowEnergySpeedMultiplier < 0.4f || lowEnergySpeedMultiplier > 1f)
                throw new InvalidOperationException("LifeSimulationSettings contains invalid configuration values.");
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool NonNegativeFinite(float v) => Finite(v) && v >= 0f;
        private static bool ValidPercent(float v) => Finite(v) && v >= 0f && v <= 100f;
    }
}
