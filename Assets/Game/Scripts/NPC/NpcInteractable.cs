using System;
using System.Collections.Generic;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using SheruBhai.Mission;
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
            var inventory = context.Actor != null ? context.Actor.GetComponent<PlayerInventory>() : null;
            controller.BeginConversation(context.Actor);

            var lines = new List<string>();
            string primaryLabel = null;
            Action onPrimary = null;
            string secondaryLabel = null;
            Action onSecondary = null;

            // 1. Community check mission progress contribution (Phase 5 compatibility).
            if (def.advancesMissionOnTalk && def.mission != null && !missionContributionAwarded
                && context.Missions != null
                && context.Missions.TryGetState(def.mission.id, out var sharedState)
                && !sharedState.completed && sharedState.status == MissionStatus.Active)
            {
                if (context.Missions.Advance(def.mission.id, 1))
                {
                    missionContributionAwarded = true;
                    context.Missions.TryGetState(def.mission.id, out var updated);
                    if (updated != null && updated.completed)
                        context.Notify?.Invoke(def.mission.title + " complete! Reward: " + EconomyManager.FormatRupees(def.mission.reward));
                    else if (updated != null)
                        context.Notify?.Invoke(def.mission.title + " progress: " + updated.progress + " / " + def.mission.requiredProgress);
                }
            }

            // 2. Determine mission managed by this NPC (either Phase 6 offeredMission or Phase 5 MissionGiver mission).
            var job = def.offeredMission != null ? def.offeredMission : (def.role == NpcRole.MissionGiver ? def.mission : null);
            string missionActionLabel = null;
            Action onMissionAction = null;

            if (job != null && context.Missions != null)
            {
                bool hasState = context.Missions.TryGetState(job.id, out var progress);
                int previewReward = game.Progression != null ? game.Progression.CalculateMissionReward(job) : job.reward;

                if (!hasState)
                {
                    AppendLines(lines, def.missionOfferLines, def.greetingLines);
                    missionActionLabel = "Accept Mission";
                    onMissionAction = () =>
                    {
                        if (context.Missions.Start(job.id, inventory))
                            context.Notify?.Invoke("Mission accepted: " + job.title + " (" + EconomyManager.FormatRupees(previewReward) + ")");
                        game.UI.Dialogue.Close();
                    };
                }
                else if (progress.status == MissionStatus.Failed && !progress.completed)
                {
                    AppendLines(lines, def.missionFailedLines, def.missionOfferLines);
                    missionActionLabel = "Retry Mission";
                    onMissionAction = () =>
                    {
                        if (context.Missions.Retry(job.id, inventory))
                            context.Notify?.Invoke("Mission restarted: " + job.title);
                        game.UI.Dialogue.Close();
                    };
                }
                else if (!progress.completed && progress.status == MissionStatus.Active)
                {
                    var currentObj = context.Missions.GetCurrentObjective(job.id);
                    bool readyToTurnIn = currentObj != null
                        && string.Equals(currentObj.targetNpcId, def.id, StringComparison.Ordinal);

                    if (readyToTurnIn)
                    {
                        AppendLines(lines, def.missionReturnLines, def.missionCompleteLines);
                        missionActionLabel = "Complete Mission";
                        onMissionAction = () =>
                        {
                            if (context.Missions.TryCompleteObjective(job.id, currentObj.objectiveId, inventory, out var completed, out string fb))
                            {
                                if (!string.IsNullOrWhiteSpace(fb)) context.Notify?.Invoke(fb);
                                if (completed != null) game.SaveGame();
                            }
                            else if (!string.IsNullOrWhiteSpace(fb))
                            {
                                context.Notify?.Invoke(fb);
                            }
                            game.UI.Dialogue.Close();
                        };
                    }
                    else
                    {
                        AppendLines(lines, def.missionActiveLines, def.greetingLines);
                        if (currentObj != null)
                            lines.Add("Current objective: " + currentObj.description);
                        else
                            lines.Add("Current progress: " + progress.progress + " / " + job.EffectiveStepCount + ".");
                    }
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

            // 3. Assign primary & secondary action buttons cleanly:
            // Shopkeepers/Mechanics keep "Open Shop" on Primary ActionButton (Phase 5 compatibility)
            // and place their Mission action on SecondaryActionButton; non-shop NPCs use Primary ActionButton for Mission.
            bool handedOffToShop = false;
            if (def.shopCatalog != null)
            {
                primaryLabel = "Open Shop";
                onPrimary = () =>
                {
                    handedOffToShop = true;
                    game.UI.OpenShop(def.shopCatalog, inventory, () => controller.EndConversation());
                };
                if (missionActionLabel != null)
                {
                    secondaryLabel = missionActionLabel;
                    onSecondary = onMissionAction;
                }
            }
            else if (missionActionLabel != null)
            {
                primaryLabel = missionActionLabel;
                onPrimary = onMissionAction;
            }

            var session = new DialogueSession(
                def.npcName,
                NpcSchedule.RoleDisplayName(def.role) + " · " + controller.CurrentActivity,
                lines,
                primaryLabel,
                onPrimary,
                () =>
                {
                    if (!handedOffToShop) controller.EndConversation();
                },
                secondaryLabel,
                onSecondary);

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
