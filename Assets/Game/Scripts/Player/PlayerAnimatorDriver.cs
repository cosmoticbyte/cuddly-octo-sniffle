using UnityEngine;

namespace SheruBhai.Player
{
    // Bridges PlayerMotor state into an Animator Controller. The clips and controller are generated
    // in the Editor by "Sheru Bhai -> Animation -> Build Player Animator" (PlayerAnimationSetup) and
    // assigned on Resources/PlayerDefinition.asset. When no controller is assigned, the
    // ProceduralCharacter placeholder owns the joints instead and this driver stays idle.
    [DefaultExecutionOrder(160)]
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        // Shared contract with the Editor generator so parameter/state names cannot drift apart.
        public const string SpeedParameter = "Speed";
        public const string VerticalSpeedParameter = "VerticalSpeed";
        public const string GroundedParameter = "Grounded";
        public const string SprintingParameter = "Sprinting";
        public const string LandTrigger = "Land";
        public const string IdleState = "Idle";
        public const string WalkState = "Walk";
        public const string RunState = "Run";
        public const string SprintState = "Sprint";
        public const string JumpState = "Jump";
        public const string FallState = "Fall";
        public const string LandState = "Land";

        private static readonly int SpeedId = Animator.StringToHash(SpeedParameter);
        private static readonly int VerticalSpeedId = Animator.StringToHash(VerticalSpeedParameter);
        private static readonly int GroundedId = Animator.StringToHash(GroundedParameter);
        private static readonly int SprintingId = Animator.StringToHash(SprintingParameter);
        private static readonly int LandId = Animator.StringToHash(LandTrigger);

        private Animator animator;
        private PlayerMotor motor;
        private ProceduralCharacter visual;
        private float previousLanding;

        public bool IsDriving => animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null
            && (visual == null || !visual.IsVehiclePoseActive);

        public void Bind(PlayerMotor source, Animator target)
        {
            motor = source;
            animator = target;
            visual = GetComponent<ProceduralCharacter>();
            previousLanding = motor != null ? motor.LandingTime : 0f;
        }

        private void Update()
        {
            if (!IsDriving || motor == null) return;
            animator.SetFloat(SpeedId, motor.Speed);
            animator.SetFloat(VerticalSpeedId, motor.VerticalSpeed);
            animator.SetBool(GroundedId, motor.Grounded);
            animator.SetBool(SprintingId, motor.IsSprinting);
            // LandingTime is a decaying pose window; one trigger per actual touchdown.
            if (motor.LandingTime > 0f && previousLanding <= 0f) animator.SetTrigger(LandId);
            previousLanding = motor.LandingTime;
        }

        private void OnDisable() => previousLanding = 0f;
    }
}
