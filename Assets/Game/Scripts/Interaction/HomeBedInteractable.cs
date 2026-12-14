using SheruBhai.Core;
using SheruBhai.World;
using UnityEngine;

namespace SheruBhai.Interaction
{
    public enum HomeActionKind { SleepBed, HomeFreshenUp }

    public sealed class HomeBedInteractable : Interactable
    {
        public HomeActionKind actionKind = HomeActionKind.SleepBed;

        public override string Prompt
        {
            get
            {
                if (actionKind == HomeActionKind.SleepBed) return "Sleep at Home (+7 hrs, Full Energy)";
                return "Freshen up at Home (Water +35, Energy +10)";
            }
        }

        public override bool CanInteract(InteractionContext context)
        {
            return base.CanInteract(context) && GameManager.Instance != null && GameManager.Instance.Needs != null;
        }

        public override bool Interact(InteractionContext context)
        {
            if (!CanInteract(context)) return false;
            var game = GameManager.Instance;
            if (actionKind == HomeActionKind.SleepBed)
            {
                float hours = game.Needs.Sleep(game.World);
                var env = Object.FindFirstObjectByType<WorldEnvironment>();
                if (env != null) env.Apply(game.World.Hour);
                game.SaveGame();
                int minute = (int)(game.World.Hour * 60f);
                string clock = (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
                context.Notify?.Invoke("Slept " + Mathf.RoundToInt(hours) + " hours. Time is now " + clock + ". Energy restored to " + Mathf.RoundToInt(game.Needs.Energy) + "%.");
                return true;
            }

            game.Needs.Consume(10f, 5f, 35f);
            context.Notify?.Invoke("Freshened up at home. Energy " + Mathf.RoundToInt(game.Needs.Energy) + "%, Water " + Mathf.RoundToInt(game.Needs.Thirst) + "%.");
            return true;
        }
    }
}
