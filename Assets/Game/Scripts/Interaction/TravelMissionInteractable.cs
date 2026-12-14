using SheruBhai.Mission;
using UnityEngine;

namespace SheruBhai.Interaction
{
    public sealed class TravelMissionInteractable : Interactable
    {
        public bool startsRoute;
        public MissionDefinition definition;
        public override string Prompt => startsRoute ? "Village-to-town errand" : "Report at Saanjh bus stop";
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context) || definition == null || context.Missions == null
                || Vector3.Distance(context.Actor.position + Vector3.up, InteractionPoint) > 3f) return false;
            context.Missions.Register(definition);
            if (startsRoute)
            {
                if (!context.Missions.Start(definition.id)) { context.Notify?.Invoke("Errand already accepted or completed."); return false; }
                context.Notify?.Invoke("Walk north to Saanjh Bazaar. Report at the bus stop board for Rs " + definition.reward + "."); return true;
            }
            foreach (var state in context.Missions.Capture())
                if (state.id == definition.id && !state.completed)
                {
                    if (!context.Missions.Advance(definition.id)) return false;
                    context.Notify?.Invoke("Route completed! Rs " + definition.reward + " earned."); return true;
                }
            context.Notify?.Invoke("Accept the errand at the village tea stall first. Completed errands pay only once."); return false;
        }
    }
}
