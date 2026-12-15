using SheruBhai.CameraSystem;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using UnityEngine;

namespace SheruBhai.Player
{
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerRegistration), typeof(PlayerInteractor))]
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class PlayerAvatar : MonoBehaviour
    {
        private void Awake()
        {
            var motor = GetComponent<PlayerMotor>();
            var visual = new GameObject("Sheru — original articulated placeholder");
            visual.transform.SetParent(transform, false);
            var placeholder = visual.AddComponent<ProceduralCharacter>();
            placeholder.Build(motor);
            // Optional Animator Controller generated in the Editor (see PlayerAnimationSetup).
            // Without it the procedural joint animation above is the documented placeholder.
            var definition = Resources.Load<PlayerDefinition>("PlayerDefinition");
            if (definition != null && definition.animatorController != null)
            {
                var animator = visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = definition.animatorController;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                visual.AddComponent<PlayerAnimatorDriver>().Bind(motor, animator);
                placeholder.UseAnimator(animator);
            }
        }
        private void Start()
        {
            var game = GameManager.Instance;
            var camera = UnityEngine.Camera.main;
            if (game == null || !game.IsInitialized || camera == null) { Debug.LogError("Player needs initialized foundation and main camera.", this); enabled = false; return; }
            var motor = GetComponent<PlayerMotor>();
            motor.Bind(game.Input, camera.transform);
            var orbit = camera.GetComponent<ThirdPersonCamera>();
            if (orbit == null) orbit = camera.gameObject.AddComponent<ThirdPersonCamera>();
            orbit.Bind(motor, game.Input);
            GetComponent<PlayerInteractor>().Bind(game.Input,
                new InteractionContext(transform, game.Economy, game.Missions, game.UI.ShowMessage));
        }
    }
}
