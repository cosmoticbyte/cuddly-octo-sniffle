using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Mission
{
    public enum MissionCategory { Story, Delivery, Mechanic, Errand, Practice }

    [Serializable]
    public sealed class MissionObjectiveDefinition
    {
        public string objectiveId;
        public string description;
        public bool hasMarker = true;
        public Vector3 markerPosition;
        public string targetNpcId;
        public string requiredItemId;
        public bool consumeRequiredItem;
        public string grantItemId;
    }

    [CreateAssetMenu(menuName = "Sheru Bhai/Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string description;
        public MissionCategory category = MissionCategory.Story;
        public string giverNpcId;
        [Min(1)] public int requiredProgress = 1;
        [Min(0)] public int reward;
        [Min(0)] public int bonusReward;
        [Min(0f)] public float timeLimitGameHours;
        public string startGrantItemId;
        public string unlockActivityId;
        public string unlockActivityTitle;
        public MissionObjectiveDefinition[] objectives;

        public int EffectiveStepCount => objectives != null && objectives.Length > 0 ? objectives.Length : Mathf.Max(1, requiredProgress);

        public MissionObjectiveDefinition ObjectiveAt(int index)
        {
            if (objectives == null || index < 0 || index >= objectives.Length) return null;
            return objectives[index];
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || requiredProgress < 1 || reward < 0 || bonusReward < 0
                || float.IsNaN(timeLimitGameHours) || float.IsInfinity(timeLimitGameHours) || timeLimitGameHours < 0f)
                throw new InvalidOperationException("Invalid MissionDefinition: " + id);

            if (objectives != null && objectives.Length > 0)
            {
                if (requiredProgress != objectives.Length)
                    throw new InvalidOperationException("MissionDefinition requiredProgress must match objectives.Length for " + id);
                var seen = new HashSet<string>();
                foreach (var obj in objectives)
                {
                    if (obj == null || string.IsNullOrWhiteSpace(obj.objectiveId) || string.IsNullOrWhiteSpace(obj.description)
                        || !seen.Add(obj.objectiveId)
                        || !Finite(obj.markerPosition))
                        throw new InvalidOperationException("Invalid or duplicate objective in mission " + id);
                }
            }
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x)
            && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
            && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }
}
