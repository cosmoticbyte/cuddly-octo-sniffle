using System;
using SheruBhai.Economy;
using SheruBhai.Mission;
using UnityEngine;

namespace SheruBhai.NPC
{
    public enum NpcRole { Shopkeeper, Mechanic, VillageResident, Farmer, MissionGiver }

    [Serializable]
    public sealed class NpcScheduleSlot
    {
        [Range(0f, 24f)] public float startHour;
        [Range(0f, 24f)] public float endHour;
        public string activityLabel;
        public Vector3 position;
        public float facingYaw;
        public float wanderRadius;
    }

    [CreateAssetMenu(menuName = "Sheru Bhai/NPC Definition")]
    public sealed class NpcDefinition : ScriptableObject
    {
        public string id;
        public string npcName;
        public NpcRole role;
        [Range(1.5f, 4f)] public float interactionRange = 2.8f;
        [Range(0.8f, 3.5f)] public float walkSpeed = 1.65f;
        public Color shirtColor = new Color(0.55f, 0.30f, 0.14f);
        public Color trouserColor = new Color(0.20f, 0.18f, 0.16f);
        public Color skinColor = new Color(0.52f, 0.33f, 0.20f);
        public Color accentColor = new Color(0.85f, 0.72f, 0.38f);
        public NpcScheduleSlot[] schedule;
        public string[] greetingLines;
        public string[] nightLines;
        public MissionDefinition mission;
        public bool advancesMissionOnTalk;
        public MissionDefinition offeredMission;
        public string[] missionOfferLines;
        public string[] missionActiveLines;
        public string[] missionReturnLines;
        public string[] missionCompleteLines;
        public string[] missionFailedLines;
        public ShopCatalog shopCatalog;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(npcName)
                || interactionRange < 1.5f || interactionRange > 5f
                || walkSpeed < 0.5f || walkSpeed > 4f
                || schedule == null || schedule.Length == 0
                || greetingLines == null || greetingLines.Length == 0)
                throw new InvalidOperationException("NpcDefinition is missing required identity, range, schedule or dialogue.");

            foreach (var slot in schedule)
            {
                if (slot == null || string.IsNullOrWhiteSpace(slot.activityLabel)
                    || slot.startHour < 0f || slot.startHour >= 24f
                    || slot.endHour < 0f || slot.endHour > 24f
                    || slot.wanderRadius < 0f
                    || Mathf.Abs(slot.position.x) >= 115f || Mathf.Abs(slot.position.z) >= 132f)
                    throw new InvalidOperationException("NpcDefinition has invalid or out-of-bounds schedule slot in " + id);
            }
        }
    }
}
