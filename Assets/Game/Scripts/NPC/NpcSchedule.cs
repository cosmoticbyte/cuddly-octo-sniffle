using UnityEngine;

namespace SheruBhai.NPC
{
    public enum NpcBehaviorState { Idle, Walking, Standing, LookingAround, Talking }

    public static class NpcSchedule
    {
        public static bool IsHourInSlot(float hour, float startHour, float endHour)
        {
            float h = Mathf.Repeat(hour, 24f);
            if (Mathf.Approximately(startHour, endHour)) return true;
            if (startHour < endHour) return h >= startHour && h < endHour;
            // Overnight wrap-around slot (e.g., 20:00 -> 06:00).
            return h >= startHour || h < endHour;
        }

        public static NpcScheduleSlot ResolveSlot(NpcScheduleSlot[] slots, float hour)
        {
            if (slots == null || slots.Length == 0) return null;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && IsHourInSlot(hour, slots[i].startHour, slots[i].endHour))
                    return slots[i];
            }
            return slots[0];
        }

        public static bool IsNight(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            return h < 6f || h >= 19.5f;
        }

        public static NpcBehaviorState PickStationaryBehavior(int cycleStep)
        {
            int mod = Mathf.Abs(cycleStep) % 3;
            if (mod == 0) return NpcBehaviorState.Standing;
            if (mod == 1) return NpcBehaviorState.LookingAround;
            return NpcBehaviorState.Idle;
        }

        public static string RoleDisplayName(NpcRole role)
        {
            switch (role)
            {
                case NpcRole.Shopkeeper: return "Shopkeeper";
                case NpcRole.Mechanic: return "Mechanic";
                case NpcRole.VillageResident: return "Village Resident";
                case NpcRole.Farmer: return "Farmer";
                case NpcRole.MissionGiver: return "Village Sarpanch";
                default: return "Resident";
            }
        }
    }
}
