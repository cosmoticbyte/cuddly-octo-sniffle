using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Player
{
    public enum CharacterMotion
    {
        Idle, Walk, Run, Sprint, TurnLeft, TurnRight, Jump, Fall, Land,
        MountBike, RideBike, SteerBike, DismountBike
    }

    // Original replaceable articulated placeholder. Real transform animation, NOT downloaded mocap.
    [DefaultExecutionOrder(150)]
    public sealed class ProceduralCharacter : MonoBehaviour
    {
        private PlayerMotor motor;
        private Animator animator;
        private Transform hips, torso, head, leftArm, rightArm, leftElbow, rightElbow;
        private Transform leftLeg, rightLeg, leftKnee, rightKnee, leftFoot, rightFoot;
        private readonly List<Material> materials = new List<Material>();
        private Renderer[] renderers;
        private float phase;
        private bool vehiclePoseActive;
        private CharacterMotion vehicleMotion;
        private float vehicleTransitionT, vehicleSteer, vehicleLean, vehicleSpeed;

        public CharacterMotion Motion { get; private set; }
        public bool IsVehiclePoseActive => vehiclePoseActive;
        // When an Animator with a generated controller drives the joints, procedural joint poses step
        // aside (vehicle poses excepted, which temporarily pause the Animator).
        public void UseAnimator(Animator source) => animator = source;
        public void Build(PlayerMotor source)
        {
            motor = source;
            var template = Resources.Load<Material>("FoundationLit");
            if (template == null) throw new System.InvalidOperationException("Missing FoundationLit material.");
            var skin = Material(template, new Color(0.48f, 0.29f, 0.17f));
            var shirt = Material(template, new Color(0.06f, 0.34f, 0.33f));
            var trousers = Material(template, new Color(0.22f, 0.18f, 0.14f));
            var dark = Material(template, new Color(0.045f, 0.035f, 0.025f));
            var white = Material(template, new Color(0.86f, 0.83f, 0.74f));
            hips = Joint("Hips", transform, new Vector3(0, 0.86f, 0));
            torso = Joint("Torso", hips, new Vector3(0, 0.12f, 0));
            Mesh("Shirt", torso, PrimitiveType.Cube, new Vector3(0, 0.20f, 0), new Vector3(0.48f, 0.51f, 0.27f), shirt);
            Mesh("Shirt placket", torso, PrimitiveType.Cube, new Vector3(0, 0.24f, 0.14f), new Vector3(0.025f, 0.30f, 0.01f), white);
            Mesh("Neck", torso, PrimitiveType.Cylinder, new Vector3(0, 0.49f, 0), new Vector3(0.11f, 0.07f, 0.11f), skin);
            head = Joint("Head", torso, new Vector3(0, 0.65f, 0));
            Mesh("Face", head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.29f, 0.35f, 0.28f), skin);
            Mesh("Hair", head, PrimitiveType.Sphere, new Vector3(0, 0.115f, -0.015f), new Vector3(0.30f, 0.16f, 0.27f), dark);
            Mesh("Moustache", head, PrimitiveType.Cube, new Vector3(0, -0.048f, 0.137f), new Vector3(0.115f, 0.025f, 0.025f), dark);
            Mesh("Nose", head, PrimitiveType.Cube, new Vector3(0, 0, 0.145f), new Vector3(0.045f, 0.07f, 0.05f), skin);
            foreach (float side in new[] { -1f, 1f })
                Mesh("Eye", head, PrimitiveType.Sphere, new Vector3(side * 0.063f, 0.045f, 0.123f), new Vector3(0.025f, 0.021f, 0.015f), dark);
            Arm("Left", -1, shirt, skin, out leftArm, out leftElbow);
            Arm("Right", 1, shirt, skin, out rightArm, out rightElbow);
            Leg("Left", -1, trousers, dark, out leftLeg, out leftKnee, out leftFoot);
            Leg("Right", 1, trousers, dark, out rightLeg, out rightKnee, out rightFoot);
            renderers = GetComponentsInChildren<Renderer>();
        }
        public void SetVehiclePose(bool active, CharacterMotion motion, float transitionT, float steerNormalized, float leanNormalized, float speedMs)
        {
            vehiclePoseActive = active;
            vehicleMotion = motion;
            vehicleTransitionT = Mathf.Clamp01(transitionT);
            vehicleSteer = Mathf.Clamp(steerNormalized, -1f, 1f);
            vehicleLean = Mathf.Clamp(leanNormalized, -1f, 1f);
            vehicleSpeed = Mathf.Max(0f, speedMs);
            if (active) Motion = motion;
        }
        public void ClearVehiclePose()
        {
            vehiclePoseActive = false;
            vehicleSteer = vehicleLean = vehicleSpeed = vehicleTransitionT = 0f;
        }
        private Material Material(Material template, Color color)
        {
            var material = new Material(template) { color = color }; materials.Add(material); return material;
        }
        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var joint = new GameObject(name).transform; joint.SetParent(parent, false); joint.localPosition = position; return joint;
        }
        private static void Mesh(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type); part.name = name; part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            part.GetComponent<Renderer>().sharedMaterial = material;
        }
        private void Arm(string label, float side, Material shirt, Material skin, out Transform shoulder, out Transform elbow)
        {
            shoulder = Joint(label + " Shoulder", torso, new Vector3(side * 0.29f, 0.36f, 0));
            Mesh("Sleeve", shoulder, PrimitiveType.Capsule, new Vector3(0, -0.13f, 0), new Vector3(0.15f, 0.15f, 0.15f), shirt);
            elbow = Joint(label + " Elbow", shoulder, new Vector3(0, -0.27f, 0));
            Mesh("Forearm", elbow, PrimitiveType.Capsule, new Vector3(0, -0.12f, 0), new Vector3(0.105f, 0.14f, 0.105f), skin);
            Mesh("Hand", elbow, PrimitiveType.Sphere, new Vector3(0, -0.27f, 0), new Vector3(0.105f, 0.14f, 0.09f), skin);
        }
        private void Leg(string label, float side, Material trousers, Material shoe, out Transform thigh, out Transform knee, out Transform foot)
        {
            thigh = Joint(label + " Hip", hips, new Vector3(side * 0.13f, 0, 0));
            Mesh("Trouser upper", thigh, PrimitiveType.Capsule, new Vector3(0, -0.21f, 0), new Vector3(0.18f, 0.23f, 0.18f), trousers);
            knee = Joint(label + " Knee", thigh, new Vector3(0, -0.42f, 0));
            Mesh("Trouser lower", knee, PrimitiveType.Capsule, new Vector3(0, -0.21f, 0), new Vector3(0.145f, 0.23f, 0.145f), trousers);
            foot = Joint(label + " Ankle", knee, new Vector3(0, -0.42f, 0));
            Mesh("Shoe", foot, PrimitiveType.Cube, new Vector3(0, -0.01f, 0.055f), new Vector3(0.17f, 0.1f, 0.28f), shoe);
        }
        public static CharacterMotion ResolveMotion(bool grounded, float speed, float vertical, float landing, float turn, bool sprint)
        {
            if (!grounded) return vertical > 0f ? CharacterMotion.Jump : CharacterMotion.Fall;
            if (landing > 0f) return CharacterMotion.Land;
            if (speed < 0.12f) return Mathf.Abs(turn) > 25f ? (turn < 0 ? CharacterMotion.TurnLeft : CharacterMotion.TurnRight) : CharacterMotion.Idle;
            if (sprint) return CharacterMotion.Sprint;
            return speed > 2.2f ? CharacterMotion.Run : CharacterMotion.Walk;
        }
        private void LateUpdate()
        {
            if (hips == null || Time.deltaTime <= 0f) return;
            float weight = 1f - Mathf.Exp(-18f * Time.deltaTime);
            if (vehiclePoseActive)
            {
                if (animator != null && animator.enabled) animator.enabled = false;
                AnimateVehiclePose(weight);
                return;
            }
            if (motor != null)
                Motion = ResolveMotion(motor.Grounded, motor.Speed, motor.VerticalSpeed, motor.LandingTime, motor.TurnRate, motor.IsSprinting);
            if (animator != null)
            {
                if (!animator.enabled) animator.enabled = true;
                if (animator.runtimeAnimatorController != null) return; // Animator + PlayerAnimatorDriver own the joints.
            }
            if (motor == null) return;
            bool moving = Motion == CharacterMotion.Walk || Motion == CharacterMotion.Run || Motion == CharacterMotion.Sprint;
            bool turning = Motion == CharacterMotion.TurnLeft || Motion == CharacterMotion.TurnRight;
            float stride = moving ? Mathf.Lerp(0.12f, 0.28f, Mathf.InverseLerp(0f, 6.3f, motor.Speed)) : turning ? 0.065f : 0f;
            phase += Time.deltaTime * (moving ? 4f + motor.Speed * 1.5f : turning ? 8f : 1.5f);
            float crouch = Motion == CharacterMotion.Land ? -0.08f : Motion == CharacterMotion.Jump ? 0.03f : 0f;
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0, 0.86f + crouch, 0), weight);
            float lift = moving ? 0.11f : turning ? 0.045f : 0f;
            AnimateLeg(leftLeg, leftKnee, leftFoot, phase, stride, lift, crouch, weight);
            AnimateLeg(rightLeg, rightKnee, rightFoot, phase + Mathf.PI, stride, lift, crouch, weight);
            float swing = moving ? Mathf.Sin(phase) * (Motion == CharacterMotion.Walk ? 22f : 40f) : 0f;
            float arms = Motion == CharacterMotion.Jump ? -48f : Motion == CharacterMotion.Fall ? -15f : 0f;
            Rotate(leftArm, new Vector3(arms + swing, 0, Motion == CharacterMotion.Fall ? 22f : 5f), weight);
            Rotate(rightArm, new Vector3(arms - swing, 0, Motion == CharacterMotion.Fall ? -22f : -5f), weight);
            float elbow = moving ? -35f : Motion == CharacterMotion.Jump ? -65f : -8f;
            Rotate(leftElbow, new Vector3(elbow, 0, 0), weight); Rotate(rightElbow, new Vector3(elbow, 0, 0), weight);
            Rotate(torso, new Vector3(moving ? motor.Speed * 1.2f : Mathf.Sin(phase) * 0.7f,
                Mathf.Clamp(motor.TurnRate * 0.025f, -12, 12), -Mathf.Clamp(motor.TurnRate * 0.012f, -5, 5)), weight);
            Rotate(head, new Vector3(0, -Mathf.Clamp(motor.TurnRate * 0.035f, -20, 20), 0), weight);
        }
        private void AnimateVehiclePose(float weight)
        {
            Motion = vehicleMotion;
            if (vehicleMotion == CharacterMotion.MountBike || vehicleMotion == CharacterMotion.DismountBike)
            {
                float progress = vehicleMotion == CharacterMotion.MountBike ? vehicleTransitionT : 1f - vehicleTransitionT;
                float swingArc = Mathf.Sin(progress * Mathf.PI);
                hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0, Mathf.Lerp(0.86f, 0.02f, progress) + swingArc * 0.12f, 0), weight);
                Rotate(torso, new Vector3(Mathf.Lerp(4f, 18f, progress), -swingArc * 14f, 0), weight);
                Rotate(head, new Vector3(-6f * progress, swingArc * 12f, 0), weight);
                Rotate(leftArm, new Vector3(Mathf.Lerp(-12f, -56f, progress), 0, 10f), weight);
                Rotate(rightArm, new Vector3(Mathf.Lerp(-12f, -56f, progress), 0, -10f), weight);
                Rotate(leftElbow, new Vector3(Mathf.Lerp(-10f, -28f, progress), 0, 0), weight);
                Rotate(rightElbow, new Vector3(Mathf.Lerp(-10f, -28f, progress), 0, 0), weight);
                // Left leg plants & bends onto peg while right leg swings cleanly over the seat.
                Rotate(leftLeg, new Vector3(Mathf.Lerp(0f, -64f, progress), 0, -14f * progress), weight);
                Rotate(leftKnee, new Vector3(Mathf.Lerp(0f, 76f, progress), 0, 0), weight);
                Rotate(leftFoot, new Vector3(Mathf.Lerp(0f, -10f, progress), 0, 0), weight);
                Rotate(rightLeg, new Vector3(Mathf.Lerp(0f, -64f, progress) - swingArc * 28f, 0, 14f * progress + swingArc * 48f), weight);
                Rotate(rightKnee, new Vector3(Mathf.Lerp(0f, 76f, progress) + swingArc * 22f, 0, 0), weight);
                Rotate(rightFoot, new Vector3(Mathf.Lerp(0f, -10f, progress), 0, 0), weight);
                return;
            }

            // Seated riding & active steering animation
            float speedTuck = Mathf.Clamp01(vehicleSpeed / 18f) * 8f;
            float steerPush = vehicleSteer * 14f;
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0, 0.02f, 0), weight);
            Rotate(torso, new Vector3(17f + speedTuck, vehicleSteer * 7f, -vehicleLean * 4f), weight);
            Rotate(head, new Vector3(-10f - speedTuck * 0.5f, vehicleSteer * 22f, vehicleLean * 5f), weight);
            // Asymmetric shoulder/elbow reach tracks left/right handlebar turn
            Rotate(leftArm, new Vector3(-58f - steerPush, 6f + vehicleSteer * 8f, 12f), weight);
            Rotate(rightArm, new Vector3(-58f + steerPush, -6f + vehicleSteer * 8f, -12f), weight);
            Rotate(leftElbow, new Vector3(-28f + steerPush * 0.75f, 0, 0), weight);
            Rotate(rightElbow, new Vector3(-28f - steerPush * 0.75f, 0, 0), weight);
            // Knees bent straddling tank, feet resting on pegs (lower left foot slightly when stopped)
            float idleFoot = vehicleSpeed < 0.2f ? 20f : 0f;
            Rotate(leftLeg, new Vector3(-62f + idleFoot, 0, -15f - idleFoot * 0.35f), weight);
            Rotate(leftKnee, new Vector3(74f - idleFoot * 1.1f, 0, 0), weight);
            Rotate(leftFoot, new Vector3(-10f, 0, 0), weight);
            Rotate(rightLeg, new Vector3(-64f, 0, 15f), weight);
            Rotate(rightKnee, new Vector3(76f, 0, 0), weight);
            Rotate(rightFoot, new Vector3(-10f, 0, 0), weight);
        }
        private void AnimateLeg(Transform thigh, Transform knee, Transform foot, float cycle, float stride, float lift, float crouch, float weight)
        {
            float y = -0.80f - crouch + Mathf.Max(0f, Mathf.Sin(cycle)) * lift;
            float z = -Mathf.Cos(cycle) * stride;
            if (Motion == CharacterMotion.Jump) { y += 0.14f; z = 0.1f; }
            if (Motion == CharacterMotion.Fall) { y += 0.04f; z = -0.04f; }
            float length = Mathf.Clamp(Mathf.Sqrt(y * y + z * z), 0.1f, 0.839f);
            float bend = Mathf.Acos(length / 0.84f) * Mathf.Rad2Deg;
            float upper = -Mathf.Atan2(z, -y) * Mathf.Rad2Deg - bend;
            Rotate(thigh, new Vector3(upper, 0, 0), weight);
            Rotate(knee, new Vector3(bend * 2f, 0, 0), weight);
            Rotate(foot, new Vector3(-upper - bend * 2f, 0, 0), weight);
        }
        private static void Rotate(Transform joint, Vector3 euler, float weight) => joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), weight);
        public void SetVisible(bool visible) { if (renderers != null) foreach (var renderer in renderers) renderer.enabled = visible; }
        private void OnDestroy() { foreach (var material in materials) if (material != null) Destroy(material); }
    }
}
