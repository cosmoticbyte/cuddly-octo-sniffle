using System;
using SheruBhai.Economy;
using SheruBhai.Mission;
using UnityEngine;

namespace SheruBhai.Interaction
{
    public sealed class InteractionContext
    {
        public Transform Actor { get; }
        public EconomyManager Economy { get; }
        public MissionManager Missions { get; }
        public Action<string> Notify { get; }
        public InteractionContext(Transform actor, EconomyManager economy, MissionManager missions, Action<string> notify)
        { Actor = actor; Economy = economy; Missions = missions; Notify = notify; }
    }

    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Object";
        public Vector3 localPromptPoint = Vector3.up;
        public Vector3 InteractionPoint => transform.TransformPoint(localPromptPoint);
        public virtual float CustomRange => 0f;
        public virtual string Prompt => "Use " + displayName;
        public virtual bool CanInteract(InteractionContext context) => isActiveAndEnabled && context.Actor != null;
        public abstract bool Interact(InteractionContext context);
    }
}
