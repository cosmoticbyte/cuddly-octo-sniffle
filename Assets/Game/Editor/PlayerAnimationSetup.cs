using System;
using System.IO;
using SheruBhai.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SheruBhai.Editor
{
    // Generates the placeholder player's AnimationClips (Idle / Walk / Run / Sprint / Jump / Fall / Land)
    // and AnimatorController, then assigns the controller to Resources/PlayerDefinition.asset.
    // The clips drive the same joint names ProceduralCharacter builds at runtime, so the player is a
    // true Animator-driven character once this menu item has run in the Unity Editor. Until then the
    // procedural joint animation is the documented placeholder. Re-running replaces the generated assets.
    public static class PlayerAnimationSetup
    {
        private const string Folder = "Assets/Game/Animations/Player";
        private const string ControllerPath = Folder + "/PlayerAnimator.controller";
        private const string DefinitionPath = "Assets/Game/Resources/PlayerDefinition.asset";
        private const float SampleRate = 20f;
        private const float StandingHipsHeight = 0.86f;

        private const string Hips = "Hips";
        private const string Torso = "Hips/Torso";
        private const string Head = "Hips/Torso/Head";
        private const string LeftShoulder = "Hips/Torso/Left Shoulder";
        private const string LeftElbow = LeftShoulder + "/Left Elbow";
        private const string RightShoulder = "Hips/Torso/Right Shoulder";
        private const string RightElbow = RightShoulder + "/Right Elbow";
        private const string LeftHip = "Hips/Left Hip";
        private const string LeftKnee = LeftHip + "/Left Knee";
        private const string LeftAnkle = LeftKnee + "/Left Ankle";
        private const string RightHip = "Hips/Right Hip";
        private const string RightKnee = RightHip + "/Right Knee";
        private const string RightAnkle = RightKnee + "/Right Ankle";

        private static readonly string[] ClipNames =
        {
            PlayerAnimatorDriver.IdleState, PlayerAnimatorDriver.WalkState, PlayerAnimatorDriver.RunState,
            PlayerAnimatorDriver.SprintState, PlayerAnimatorDriver.JumpState, PlayerAnimatorDriver.FallState,
            PlayerAnimatorDriver.LandState
        };

        [MenuItem("Sheru Bhai/Animation/Build Player Animator")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before generating animation assets.");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            DeleteIfExists(ControllerPath);
            foreach (string clipName in ClipNames) DeleteIfExists(Folder + "/" + clipName + ".anim");

            var idle = CreateClip(PlayerAnimatorDriver.IdleState, 2.4f, true, IdlePose);
            var walk = CreateClip(PlayerAnimatorDriver.WalkState, 1.0f, true, Locomotion(1.0f, 24f, 42f, 22f, 30f, 3f, 0.012f, 4f));
            var run = CreateClip(PlayerAnimatorDriver.RunState, 0.62f, true, Locomotion(0.62f, 40f, 78f, 40f, 55f, 8f, 0.03f, 6f));
            var sprint = CreateClip(PlayerAnimatorDriver.SprintState, 0.5f, true, Locomotion(0.5f, 52f, 92f, 55f, 70f, 14f, 0.04f, 7f));
            var jump = CreateClip(PlayerAnimatorDriver.JumpState, 0.35f, false, JumpPose);
            var fall = CreateClip(PlayerAnimatorDriver.FallState, 0.5f, true, FallPose);
            var land = CreateClip(PlayerAnimatorDriver.LandState, 0.24f, false, LandPose);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(PlayerAnimatorDriver.SpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorDriver.VerticalSpeedParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorDriver.GroundedParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(PlayerAnimatorDriver.SprintingParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(PlayerAnimatorDriver.LandTrigger, AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idleState = AddState(machine, PlayerAnimatorDriver.IdleState, idle);
            var walkState = AddState(machine, PlayerAnimatorDriver.WalkState, walk);
            var runState = AddState(machine, PlayerAnimatorDriver.RunState, run);
            var sprintState = AddState(machine, PlayerAnimatorDriver.SprintState, sprint);
            var jumpState = AddState(machine, PlayerAnimatorDriver.JumpState, jump);
            var fallState = AddState(machine, PlayerAnimatorDriver.FallState, fall);
            var landState = AddState(machine, PlayerAnimatorDriver.LandState, land);
            machine.defaultState = idleState;

            // Grounded locomotion ladder. Thresholds match ProceduralCharacter.ResolveMotion elsewhere.
            Transition(idleState, walkState, 0.12f, AnimatorConditionMode.Greater, 0.12f, PlayerAnimatorDriver.SpeedParameter);
            Transition(walkState, idleState, 0.12f, AnimatorConditionMode.Less, 0.1f, PlayerAnimatorDriver.SpeedParameter);
            Transition(walkState, runState, 0.12f, AnimatorConditionMode.Greater, 2.2f, PlayerAnimatorDriver.SpeedParameter);
            Transition(runState, walkState, 0.12f, AnimatorConditionMode.Less, 2.0f, PlayerAnimatorDriver.SpeedParameter);
            Transition(runState, sprintState, 0.10f, AnimatorConditionMode.If, 0f, PlayerAnimatorDriver.SprintingParameter);
            Transition(sprintState, runState, 0.12f, AnimatorConditionMode.IfNot, 0f, PlayerAnimatorDriver.SprintingParameter);

            // Airborne states are reachable from any state.
            var toJump = machine.AddAnyStateTransition(jumpState);
            Configure(toJump, 0.05f);
            toJump.canTransitionToSelf = false;
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorDriver.GroundedParameter);
            toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, PlayerAnimatorDriver.VerticalSpeedParameter);

            Transition(jumpState, fallState, 0.08f, AnimatorConditionMode.Less, 0.05f, PlayerAnimatorDriver.VerticalSpeedParameter);
            var toFall = machine.AddAnyStateTransition(fallState);
            Configure(toFall, 0.08f);
            toFall.canTransitionToSelf = false;
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorDriver.GroundedParameter);
            toFall.AddCondition(AnimatorConditionMode.Less, -0.1f, PlayerAnimatorDriver.VerticalSpeedParameter);

            Transition(fallState, landState, 0.06f, AnimatorConditionMode.If, 0f, PlayerAnimatorDriver.GroundedParameter);
            var toLand = machine.AddAnyStateTransition(landState);
            Configure(toLand, 0.06f);
            toLand.canTransitionToSelf = false;
            toLand.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorDriver.LandTrigger);

            var landToRun = Transition(landState, runState, 0.12f, AnimatorConditionMode.Greater, 2.2f, PlayerAnimatorDriver.SpeedParameter);
            landToRun.hasExitTime = true; landToRun.exitTime = 0.55f;
            var landToWalk = Transition(landState, walkState, 0.12f, AnimatorConditionMode.Greater, 0.12f, PlayerAnimatorDriver.SpeedParameter);
            landToWalk.hasExitTime = true; landToWalk.exitTime = 0.45f;
            var landToIdle = Transition(landState, idleState, 0.15f);
            landToIdle.hasExitTime = true; landToIdle.exitTime = 0.55f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            var definition = AssetDatabase.LoadAssetAtPath<PlayerDefinition>(DefinitionPath);
            if (definition == null) throw new InvalidOperationException("Missing " + DefinitionPath);
            definition.animatorController = controller;
            EditorUtility.SetDirty(definition);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sheru Bhai] Player Animator generated at " + ControllerPath + " (" + ClipNames.Length
                + " clips) and assigned to " + DefinitionPath + ". ProceduralCharacter now defers to it for joint poses.");
        }

        // ------------------------------------------------------------------ controller helpers

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
        {
            var state = machine.AddState(name);
            state.motion = clip;
            state.writeDefaultValues = true;
            return state;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float duration,
            AnimatorConditionMode mode = AnimatorConditionMode.If, float threshold = 0f, string parameter = null)
        {
            var transition = from.AddTransition(to);
            Configure(transition, duration);
            if (!string.IsNullOrEmpty(parameter)) transition.AddCondition(mode, threshold, parameter);
            return transition;
        }

        private static void Configure(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.canTransitionToSelf = false;
        }

        // ------------------------------------------------------------------ clip building

        private struct Pose
        {
            public Vector3 hipsPosition, hipsEuler, torsoEuler, headEuler;
            public Vector3 leftShoulderEuler, leftElbowEuler, rightShoulderEuler, rightElbowEuler;
            public Vector3 leftHipEuler, leftKneeEuler, leftAnkleEuler, rightHipEuler, rightKneeEuler, rightAnkleEuler;

            public static Pose Neutral() => new Pose
            {
                hipsPosition = new Vector3(0f, StandingHipsHeight, 0f),
                leftShoulderEuler = new Vector3(0f, 0f, 5f),
                rightShoulderEuler = new Vector3(0f, 0f, -5f),
                leftElbowEuler = new Vector3(-10f, 0f, 0f),
                rightElbowEuler = new Vector3(-10f, 0f, 0f)
            };

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                t = Mathf.Clamp01(t);
                return new Pose
                {
                    hipsPosition = Vector3.Lerp(a.hipsPosition, b.hipsPosition, t),
                    hipsEuler = Vector3.Lerp(a.hipsEuler, b.hipsEuler, t),
                    torsoEuler = Vector3.Lerp(a.torsoEuler, b.torsoEuler, t),
                    headEuler = Vector3.Lerp(a.headEuler, b.headEuler, t),
                    leftShoulderEuler = Vector3.Lerp(a.leftShoulderEuler, b.leftShoulderEuler, t),
                    leftElbowEuler = Vector3.Lerp(a.leftElbowEuler, b.leftElbowEuler, t),
                    rightShoulderEuler = Vector3.Lerp(a.rightShoulderEuler, b.rightShoulderEuler, t),
                    rightElbowEuler = Vector3.Lerp(a.rightElbowEuler, b.rightElbowEuler, t),
                    leftHipEuler = Vector3.Lerp(a.leftHipEuler, b.leftHipEuler, t),
                    leftKneeEuler = Vector3.Lerp(a.leftKneeEuler, b.leftKneeEuler, t),
                    leftAnkleEuler = Vector3.Lerp(a.leftAnkleEuler, b.leftAnkleEuler, t),
                    rightHipEuler = Vector3.Lerp(a.rightHipEuler, b.rightHipEuler, t),
                    rightKneeEuler = Vector3.Lerp(a.rightKneeEuler, b.rightKneeEuler, t),
                    rightAnkleEuler = Vector3.Lerp(a.rightAnkleEuler, b.rightAnkleEuler, t)
                };
            }
        }

        private static AnimationClip CreateClip(string name, float duration, bool loop, Func<float, Pose> poseAt)
        {
            // LoopTime lives in the clip settings (the "Loop Time" checkbox); the legacy wrapMode is not used by Animator.
            var clip = new AnimationClip { name = name, frameRate = 30f };
            int samples = Mathf.Max(2, Mathf.CeilToInt(duration * SampleRate));
            Evaluate(clip, poseAt, duration, samples, loop);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Folder + "/" + name + ".anim");
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void Evaluate(AnimationClip clip, Func<float, Pose> poseAt, float duration, int samples, bool loop)
        {
            AddCurves(clip, Hips, p => p.hipsPosition, poseAt, duration, samples, loop, true);
            AddCurves(clip, Hips, p => p.hipsEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, Torso, p => p.torsoEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, Head, p => p.headEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, LeftShoulder, p => p.leftShoulderEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, LeftElbow, p => p.leftElbowEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, RightShoulder, p => p.rightShoulderEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, RightElbow, p => p.rightElbowEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, LeftHip, p => p.leftHipEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, LeftKnee, p => p.leftKneeEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, LeftAnkle, p => p.leftAnkleEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, RightHip, p => p.rightHipEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, RightKnee, p => p.rightKneeEuler, poseAt, duration, samples, loop, false);
            AddCurves(clip, RightAnkle, p => p.rightAnkleEuler, poseAt, duration, samples, loop, false);
        }

        private static void AddCurves(AnimationClip clip, string path, Func<Pose, Vector3> selector,
            Func<float, Pose> poseAt, float duration, int samples, bool loop, bool position)
        {
            var times = new float[samples + 1];
            var values = new Vector3[samples + 1];
            for (int i = 0; i <= samples; i++)
            {
                times[i] = duration * i / samples;
                values[i] = selector(poseAt(times[i]));
            }
            for (int axis = 0; axis < 3; axis++)
            {
                var curve = new AnimationCurve();
                for (int i = 0; i <= samples; i++)
                {
                    float tangent = TangentAt(values, times, i, axis, duration, loop);
                    curve.AddKey(new Keyframe(times[i], values[i][axis], tangent, tangent));
                }
                string property = (position ? "m_LocalPosition." : "localEulerAnglesRaw.") + "xyz"[axis];
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
            }
        }

        // Central-difference tangents. Looping clips use cyclic neighbours, so the seam velocity matches
        // and the wrap point does not hitch.
        private static float TangentAt(Vector3[] values, float[] times, int index, int axis, float duration, bool loop)
        {
            int last = values.Length - 1;
            if (loop && last >= 2)
            {
                float previous = index == 0 ? values[last - 1][axis] : values[index - 1][axis];
                float next = index == last ? values[1][axis] : values[index + 1][axis];
                float span = index == 0 || index == last
                    ? times[1] + (duration - times[last - 1])
                    : times[Mathf.Min(index + 1, last)] - times[index - 1];
                return span > 0.0001f ? (next - previous) / span : 0f;
            }
            if (index == 0) return (values[1][axis] - values[0][axis]) / Mathf.Max(0.0001f, times[1] - times[0]);
            if (index == last) return (values[last][axis] - values[last - 1][axis]) / Mathf.Max(0.0001f, times[last] - times[last - 1]);
            return (values[index + 1][axis] - values[index - 1][axis]) / Mathf.Max(0.0001f, times[index + 1] - times[index - 1]);
        }

        // ------------------------------------------------------------------ poses

        private static Pose IdlePose(float t)
        {
            float wave = t * Mathf.PI * 2f / 2.4f;
            float breathe = Mathf.Sin(wave);
            var pose = Pose.Neutral();
            pose.hipsPosition = new Vector3(0f, StandingHipsHeight + 0.004f * breathe, 0f);
            pose.torsoEuler = new Vector3(1.4f * breathe, 0f, 0f);
            pose.headEuler = new Vector3(-1.2f * breathe, 0f, 0f);
            pose.leftShoulderEuler = new Vector3(0f, 0f, 5f + 1.5f * breathe);
            pose.rightShoulderEuler = new Vector3(0f, 0f, -5f - 1.5f * breathe);
            pose.leftElbowEuler = new Vector3(-10f - 2f * breathe, 0f, 0f);
            pose.rightElbowEuler = new Vector3(-10f - 2f * breathe, 0f, 0f);
            return pose;
        }

        private static Func<float, Pose> Locomotion(float cycleSeconds, float hipSwing, float kneeBend, float armSwing,
            float elbow, float lean, float bob, float twist)
        {
            return t =>
            {
                float phase = t * Mathf.PI * 2f / cycleSeconds;
                float sin = Mathf.Sin(phase), cos = Mathf.Cos(phase);
                var pose = Pose.Neutral();
                pose.hipsPosition = new Vector3(0f, StandingHipsHeight + bob * Mathf.Sin(2f * phase), 0f);
                pose.torsoEuler = new Vector3(lean + 1.2f * Mathf.Sin(2f * phase), -twist * cos, 1.4f * sin);
                pose.headEuler = new Vector3(-lean * 0.4f, twist * 0.6f * cos, 0f);
                pose.leftHipEuler = new Vector3(-hipSwing * cos, 0f, -2f);
                pose.rightHipEuler = new Vector3(hipSwing * cos, 0f, 2f);
                pose.leftKneeEuler = new Vector3(kneeBend * Mathf.Max(0f, -sin), 0f, 0f);
                pose.rightKneeEuler = new Vector3(kneeBend * Mathf.Max(0f, sin), 0f, 0f);
                pose.leftAnkleEuler = new Vector3(-(pose.leftHipEuler.x + pose.leftKneeEuler.x) * 0.7f, 0f, 0f);
                pose.rightAnkleEuler = new Vector3(-(pose.rightHipEuler.x + pose.rightKneeEuler.x) * 0.7f, 0f, 0f);
                pose.leftShoulderEuler = new Vector3(armSwing * cos, 0f, 6f);
                pose.rightShoulderEuler = new Vector3(-armSwing * cos, 0f, -6f);
                pose.leftElbowEuler = new Vector3(-elbow - elbow * 0.35f * Mathf.Max(0f, -cos), 0f, 0f);
                pose.rightElbowEuler = new Vector3(-elbow - elbow * 0.35f * Mathf.Max(0f, cos), 0f, 0f);
                return pose;
            };
        }

        private static Pose JumpPose(float t)
        {
            var pose = Pose.Neutral();
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.12f));
            var air = Pose.Neutral();
            air.hipsPosition = new Vector3(0f, StandingHipsHeight + 0.04f, 0f);
            air.torsoEuler = new Vector3(-5f, 0f, 0f);
            air.headEuler = new Vector3(-4f, 0f, 0f);
            air.leftHipEuler = new Vector3(-14f, 0f, -3f);
            air.rightHipEuler = new Vector3(-14f, 0f, 3f);
            air.leftKneeEuler = new Vector3(28f, 0f, 0f);
            air.rightKneeEuler = new Vector3(28f, 0f, 0f);
            air.leftAnkleEuler = new Vector3(-10f, 0f, 0f);
            air.rightAnkleEuler = new Vector3(-10f, 0f, 0f);
            air.leftShoulderEuler = new Vector3(-48f, 0f, 8f);
            air.rightShoulderEuler = new Vector3(-48f, 0f, -8f);
            air.leftElbowEuler = new Vector3(-60f, 0f, 0f);
            air.rightElbowEuler = new Vector3(-60f, 0f, 0f);
            return Pose.Lerp(pose, air, ease);
        }

        private static Pose FallPose(float t)
        {
            float wave = t * Mathf.PI * 2f / 0.5f;
            var pose = Pose.Neutral();
            pose.hipsPosition = new Vector3(0f, StandingHipsHeight, 0f);
            pose.torsoEuler = new Vector3(5f + 1.5f * Mathf.Sin(wave), 0f, 0f);
            pose.headEuler = new Vector3(3f, 0f, 0f);
            pose.leftHipEuler = new Vector3(-6f, 0f, -2f);
            pose.rightHipEuler = new Vector3(-6f, 0f, 2f);
            pose.leftKneeEuler = new Vector3(22f, 0f, 0f);
            pose.rightKneeEuler = new Vector3(22f, 0f, 0f);
            pose.leftAnkleEuler = new Vector3(-10f, 0f, 0f);
            pose.rightAnkleEuler = new Vector3(-10f, 0f, 0f);
            pose.leftShoulderEuler = new Vector3(-15f, 0f, 22f + 2f * Mathf.Sin(wave));
            pose.rightShoulderEuler = new Vector3(-15f, 0f, -22f - 2f * Mathf.Sin(wave));
            pose.leftElbowEuler = new Vector3(-22f, 0f, 0f);
            pose.rightElbowEuler = new Vector3(-22f, 0f, 0f);
            return pose;
        }

        private static Pose LandPose(float t)
        {
            var crouch = Pose.Neutral();
            crouch.hipsPosition = new Vector3(0f, StandingHipsHeight - 0.08f, 0f);
            crouch.torsoEuler = new Vector3(20f, 0f, 0f);
            crouch.headEuler = new Vector3(-12f, 0f, 0f);
            crouch.leftHipEuler = new Vector3(-28f, 0f, -3f);
            crouch.rightHipEuler = new Vector3(-28f, 0f, 3f);
            crouch.leftKneeEuler = new Vector3(72f, 0f, 0f);
            crouch.rightKneeEuler = new Vector3(72f, 0f, 0f);
            crouch.leftAnkleEuler = new Vector3(-40f, 0f, 0f);
            crouch.rightAnkleEuler = new Vector3(-40f, 0f, 0f);
            crouch.leftShoulderEuler = new Vector3(-24f, 0f, 10f);
            crouch.rightShoulderEuler = new Vector3(-24f, 0f, -10f);
            crouch.leftElbowEuler = new Vector3(-45f, 0f, 0f);
            crouch.rightElbowEuler = new Vector3(-45f, 0f, 0f);
            float recover = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.24f));
            return Pose.Lerp(crouch, Pose.Neutral(), recover);
        }

        private static void DeleteIfExists(string assetPath)
        {
            if (File.Exists(assetPath)) AssetDatabase.DeleteAsset(assetPath);
        }
    }
}
