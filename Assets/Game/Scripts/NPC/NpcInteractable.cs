using System;
using System.Collections.Generic;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using SheruBhai.UI;
using UnityEngine;

namespace SheruBhai.NPC
{
    [RequireComponent(typeof(NpcController))]
    public sealed class NpcInteractable : Interactable
    {
        private NpcController controller;
        private bool missionContributionAwarded;

        public NpcController Controller => controller;

        public void Bind(NpcController owner)
        {
            controller = owner;
            if (owner != null && owner.Definition != null)
                displayName = owner.Definition.npcName;
            localPromptPoint = new Vector3(0f, 1.3f, 0f);
        }

        public override float CustomRange => controller != null && controller.Definition != null ? controller.Definition.interactionRange : 2.8f;

        public override string Prompt
        {
            get
            {
                if (controller == null || controller.Definition == null) return "Talk to " + displayName;
                return "Talk to " + controller.Definition.npcName + " (" + NpcSchedule.RoleDisplayName(controller.Definition.role) + ")";
            }
        }

        public override bool CanInteract(InteractionContext context)
        {
            if (!base.CanInteract(context) || controller == null || controller.Definition == null) return false;
            float maxRange = controller.Definition.interactionRange;
            Vector3 delta = InteractionPoint - (context.Actor.position + Vector3.up);
            return delta.sqrMagnitude <= maxRange * maxRange;
        }

        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var game = GameManager.Instance;
            if (game == null || game.UI == null) return false;

            var def = controller.Definition;
            controller.BeginConversation(context.Actor);

            var lines = new List<string>();
            string actionLabel = null;
            Action onAction = null;

            // Mission progress contribution when talking to community NPCs during an active mission.
            if (def.advancesMissionOnTalk && def.mission != null && !missionContributionAwarded
                && context.Missions != null
                && context.Missions.TryGetState(def.mission.id, out var sharedState) && !sharedState.completed)
            {
                if (context.Missions.Advance(def.mission.id, 1))
                {
                    missionContributionAwarded = true;
                    context.Missions.TryGetState(def.mission.id, out var updated);
                    if (updated != null && updated.completed)
                        context.Notify?.Invoke(def.mission.title + " complete! Reward: Rs " + def.mission.reward);
                    else if (updated != null)
                        context.Notify?.Invoke(def.mission.title + " progress: " + updated.progress + " / " + def.mission.requiredProgress);
                }
            }

            // Mission-giver dialogue branching
            if (def.role == NpcRole.MissionGiver && def.mission != null && context.Missions != null)
            {
                bool hasState = context.Missions.TryGetState(def.mission.id, out var progress);
                if (!hasState)
                {
                    AppendLines(lines, def.missionOfferLines, def.greetingLines);
                    actionLabel = "Accept Mission";
                    onAction = () =>
                    {
                        if (context.Missions.Start(def.mission.id))
                            context.Notify?.Invoke("Mission accepted: " + def.mission.title + " (Reward: Rs " + def.mission.reward + ")");
                        game.UI.Dialogue.Close();
                    };
                }
                else if (!progress.completed)
                {
                    AppendLines(lines, def.missionActiveLines, def.greetingLines);
                    lines.Add("Current progress: " + progress.progress + " / " + def.mission.requiredProgress + ".");
                }
                else
                {
                    AppendLines(lines, def.missionCompleteLines, def.greetingLines);
                }
            }
            else
            {
                bool isNight = NpcSchedule.IsNight(game.World.Hour);
                if (isNight && def.nightLines != null && def.nightLines.Length > 0)
                    AppendLines(lines, def.nightLines, def.greetingLines);
                else
                    AppendLines(lines, def.greetingLines, null);
            }

            bool handedOffToShop = false;
            // Optional Shop action for Shopkeeper / Mechanic NPCs
            if (def.shopCatalog != null && actionLabel == null)
            {
                var inventory = context.Actor.GetComponent<PlayerInventory>();
                actionLabel = "Open Shop";
                onAction = () =>
                {
                    handedOffToShop = true;
                    game.UI.OpenShop(def.shopCatalog, inventory, () => controller.EndConversation());
                };
            }

            var session = new DialogueSession(
                def.npcName,
                NpcSchedule.RoleDisplayName(def.role) + " · " + controller.CurrentActivity,
                lines,
                actionLabel,
                onAction,
                () =>
                {
                    if (!handedOffToShop) controller.EndConversation();
                });

            game.UI.OpenDialogue(session);
            return true;
        }

        private static void AppendLines(List<string> target, string[] primary, string[] fallback)
        {
            var source = primary != null && primary.Length > 0 ? primary : fallback;
            if (source == null) return;
            foreach (var line in source)
                if (!string.IsNullOrWhiteSpace(line)) target.Add(line);
        }
    }
}
