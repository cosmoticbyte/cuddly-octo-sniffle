namespace SheruBhai.Interaction
{
    public enum InformationKind { NPC, Vehicle, Noticeboard }
    public sealed class InfoInteractable : Interactable
    {
        public InformationKind kind;
        public string[] lines;
        private int line;
        public override string Prompt => (kind == InformationKind.NPC ? "Talk to " : "Inspect ") + displayName;
        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context) || lines == null || lines.Length == 0) return false;
            context.Notify?.Invoke(displayName + ": " + lines[line % lines.Length]); line = (line + 1) % lines.Length; return true;
        }
    }
}
