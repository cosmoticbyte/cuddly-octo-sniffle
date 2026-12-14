using System;
using SheruBhai.World;
using UnityEngine;

namespace SheruBhai.Player
{
    public enum NeedsStatus { Rested, Hungry, Thirsty, Tired, Exhausted }

    public sealed class PlayerNeeds
    {
        public LifeSimulationSettings Settings { get; }
        public float Energy { get; private set; }
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public event Action Changed;

        public PlayerNeeds(LifeSimulationSettings settings = null)
        {
            Settings = settings != null ? settings : ScriptableObject.CreateInstance<LifeSimulationSettings>();
            Settings.Validate();
            Reset();
        }

        public NeedsStatus Status
        {
            get
            {
                if (Energy < 8f) return NeedsStatus.Exhausted;
                if (Energy < Settings.lowEnergyThreshold) return NeedsStatus.Tired;
                if (Thirst < 25f) return NeedsStatus.Thirsty;
                if (Hunger < 25f) return NeedsStatus.Hungry;
                return NeedsStatus.Rested;
            }
        }

        public float SpeedMultiplier => Energy < Settings.lowEnergyThreshold ? Settings.lowEnergySpeedMultiplier : 1f;

        public void Reset()
        {
            Energy = Settings.startingEnergy;
            Hunger = Settings.startingHunger;
            Thirst = Settings.startingThirst;
            Changed?.Invoke();
        }

        public void Restore(float energy, float hunger, float thirst)
        {
            if (!Valid(energy) || !Valid(hunger) || !Valid(thirst))
                throw new ArgumentOutOfRangeException("Needs values must be finite within 0..100.");
            Energy = Mathf.Clamp(energy, 0f, 100f);
            Hunger = Mathf.Clamp(hunger, 0f, 100f);
            Thirst = Mathf.Clamp(thirst, 0f, 100f);
            Changed?.Invoke();
        }

        public void Tick(float gameHoursElapsed, bool isSprinting, float realSeconds)
        {
            if (float.IsNaN(gameHoursElapsed) || float.IsInfinity(gameHoursElapsed) || gameHoursElapsed < 0f) gameHoursElapsed = 0f;
            if (float.IsNaN(realSeconds) || float.IsInfinity(realSeconds) || realSeconds < 0f) realSeconds = 0f;
            if (gameHoursElapsed <= 0f && (!isSprinting || realSeconds <= 0f)) return;

            float energyLoss = gameHoursElapsed * Settings.energyDrainPerGameHour
                + (isSprinting ? realSeconds * Settings.sprintExtraEnergyDrainPerSecond : 0f);
            float hungerLoss = gameHoursElapsed * Settings.hungerDrainPerGameHour;
            float thirstLoss = gameHoursElapsed * Settings.thirstDrainPerGameHour;

            Energy = Mathf.Clamp(Energy - energyLoss, 0f, 100f);
            Hunger = Mathf.Clamp(Hunger - hungerLoss, 0f, 100f);
            Thirst = Mathf.Clamp(Thirst - thirstLoss, 0f, 100f);
            Changed?.Invoke();
        }

        public void Consume(float energyDelta, float hungerDelta, float thirstDelta)
        {
            if (!Finite(energyDelta) || !Finite(hungerDelta) || !Finite(thirstDelta)) return;
            Energy = Mathf.Clamp(Energy + energyDelta, 0f, 100f);
            Hunger = Mathf.Clamp(Hunger + hungerDelta, 0f, 100f);
            Thirst = Mathf.Clamp(Thirst + thirstDelta, 0f, 100f);
            Changed?.Invoke();
        }

        public float Sleep(WorldManager world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            float hours = Settings.sleepDurationHours;
            float nextHour = (float)(((double)world.Hour + hours) % 24.0);
            world.Restore(nextHour);
            Energy = Mathf.Clamp(Mathf.Max(Energy, Settings.sleepEnergyRestore), 0f, 100f);
            Hunger = Mathf.Clamp(Hunger - Settings.sleepHungerCost, 5f, 100f);
            Thirst = Mathf.Clamp(Thirst - Settings.sleepThirstCost, 5f, 100f);
            Changed?.Invoke();
            return hours;
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool Valid(float v) => Finite(v) && v >= 0f && v <= 100f;
    }
}
