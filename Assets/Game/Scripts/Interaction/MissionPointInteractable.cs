using SheruBhai.Mission;
using SheruBhai.Player;

namespace SheruBhai.Interaction
{
    // A real controls tutorial: accept, perform an actual motor jump, return for one reward.
    public sealed class MissionPointInteractable : Interactable
    {
        public MissionDefinition definition;
        private int jumpBaseline;
        public override string Prompt => "Controls practice  |  " + displayName;
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context) || definition == null || context.Missions == null) return false;
            var motor = context.Actor.GetComponent<PlayerMotor>();
            if (motor == null) return false;
            context.Missions.Register(definition);
            if (context.Missions.Start(definition.id))
            {
                jumpBaseline = motor.JumpCount;
                context.Notify?.Invoke("Practice: jump once, then return here to finish."); return true;
            }
            foreach (var state in context.Missions.Capture())
                if (state.id == definition.id && state.completed) { context.Notify?.Invoke("Practice already completed."); return false; }
            if (motor.JumpCount <= jumpBaseline) { context.Notify?.Invoke("Jump once before reporting back."); return false; }
            if (!context.Missions.Advance(definition.id)) return false;
            context.Notify?.Invoke("Practice completed! Rs " + definition.reward + " earned."); return true;
        }
    }
}
