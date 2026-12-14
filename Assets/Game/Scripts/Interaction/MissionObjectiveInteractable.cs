using SheruBhai.Core;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using UnityEngine;

namespace SheruBhai.Interaction
{
    public sealed class MissionObjectiveInteractable : Interactable
    {
        public string missionId;
        public string objectiveId;
        public string actionPrompt = "Complete Objective";

        public override float CustomRange => 3.2f;

        public override string Prompt => string.IsNullOrWhiteSpace(actionPrompt) ? "Use " + displayName : actionPrompt;

        public override bool CanInteract(InteractionContext context)
        {
            if (!base.CanInteract(context) || context.Missions == null
                || string.IsNullOrWhiteSpace(missionId) || string.IsNullOrWhiteSpace(objectiveId))
                return false;
            var activeObj = context.Missions.GetCurrentObjective(missionId);
            return activeObj != null && activeObj.objectiveId == objectiveId;
        }

        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var inventory = context.Actor != null ? context.Actor.GetComponent<PlayerInventory>() : null;
            bool ok = context.Missions.TryCompleteObjective(missionId, objectiveId, inventory, out var completed, out string feedback);
            if (!string.IsNullOrWhiteSpace(feedback))
                context.Notify?.Invoke(feedback);
            if (ok && completed != null && GameManager.Instance != null)
                GameManager.Instance.SaveGame();
            return ok;
        }
    }
}
